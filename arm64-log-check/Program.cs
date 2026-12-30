using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using LibVLCSharp.Shared;

// format: format known messages through MarshalUtils.GetLogMessage and compare the exact text.
// libvlc <file>: play a file with verbose logs and check the messages LibVLC.Log delivers.
Console.WriteLine($"{RuntimeInformation.ProcessArchitecture}, {RuntimeInformation.OSDescription}, {RuntimeInformation.FrameworkDescription}");
return args[0] == "format" ? Checks.Format() : Checks.LibVlc(args[1]);

static class Checks
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate void LogCb(IntPtr format, IntPtr args);

    [DllImport("emit")] static extern void emit_case(int n, LogCb cb);
    [DllImport("emit")] static extern int va_list_modified();

    static readonly string[] Expected =
    {
        "no arguments",
        "using demux module \"mp4\"",
        "width=-1920 ratio=1.778",
        "1 a 2 b 3 c 4 d 5 e 6 f",
        "1.0 2.0 3.0 4.0 5.0 6.0 7.0 8.0 9.0 10.0 end",
        "1234567890123 héllo 42",
    };

    public static int Format()
    {
        Console.WriteLine($"vsnprintf modified the caller's va_list: {va_list_modified() == 1}");
        var getLogMessage = typeof(LibVLC).Assembly
            .GetType("LibVLCSharp.Shared.Helpers.MarshalUtils", true)!
            .GetMethod("GetLogMessage", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!
            .CreateDelegate<Func<IntPtr, IntPtr, string>>();

        var failures = 0;
        for (var i = 0; i < Expected.Length; i++)
        {
            Console.WriteLine($"case {i}: expect [{Expected[i]}]");
            var actual = "";
            LogCb cb = (f, a) => actual = getLogMessage(f, a);
            emit_case(i, cb);
            GC.KeepAlive(cb);
            var ok = actual == Expected[i];
            if (!ok) failures++;
            Console.WriteLine($"  {(ok ? "OK" : "WRONG")} [{actual}]");
        }
        return failures == 0 ? 0 : 1;
    }

    public static int LibVlc(string file)
    {
        Core.Initialize();
        var messages = new List<string>();
        using var libvlc = new LibVLC("--verbose=2", "--aout=dummy", "--no-video");
        Console.WriteLine($"libvlc {libvlc.Version}");
        libvlc.Log += (_, e) => { lock (messages) messages.Add(e.Message); };
        using var player = new MediaPlayer(libvlc);
        using var done = new ManualResetEventSlim();
        var failed = false;
        player.EndReached += (_, _) => done.Set();
        player.EncounteredError += (_, _) => { failed = true; done.Set(); };
        using var media = new Media(libvlc, file, FromType.FromPath, ":stop-time=3");
        player.Play(media);
        var ended = done.Wait(TimeSpan.FromSeconds(20));
        player.Stop();

        string[] all;
        lock (messages) all = messages.ToArray();
        var module = new Regex("^using [\\w ]+ module \"\\w+\"$");
        var modules = all.Where(m => module.IsMatch(m)).ToArray();
        var garbled = all.Where(m => m.Length == 0 || m.Any(c => c == '\uFFFD' || (char.IsControl(c) && c is not ('\n' or '\r' or '\t')))).ToArray();
        foreach (var m in all.Take(25)) Console.WriteLine("  | " + m);
        Console.WriteLine($"ended={ended} error={failed} messages={all.Length} moduleLines={modules.Length} emptyOrGarbled={garbled.Length}");
        foreach (var m in garbled.Take(5)) Console.WriteLine($"  garbled: [{m}]");
        return ended && !failed && modules.Length >= 3 && garbled.Length == 0 ? 0 : 1;
    }
}
