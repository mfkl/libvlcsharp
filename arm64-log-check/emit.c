#include <stdarg.h>
#include <stdio.h>
#include <string.h>

/* Same tail as libvlc_log_cb: the format, then a va_list passed by the C ABI. */
typedef void (*log_cb)(const char *fmt, va_list args);

static void emit(log_cb cb, const char *fmt, ...)
{
    va_list ap;
    va_start(ap, fmt);
    cb(fmt, ap);
    va_end(ap);
}

void emit_case(int n, log_cb cb)
{
    switch (n)
    {
    case 0: emit(cb, "no arguments"); break;
    case 1: emit(cb, "using %s module \"%s\"", "demux", "mp4"); break;
    case 2: emit(cb, "%s=%d ratio=%.3f", "width", -1920, 1.778); break;
    case 3: emit(cb, "%d %s %d %s %d %s %d %s %d %s %d %s", 1, "a", 2, "b", 3, "c", 4, "d", 5, "e", 6, "f"); break;
    case 4: emit(cb, "%.1f %.1f %.1f %.1f %.1f %.1f %.1f %.1f %.1f %.1f %s", 1., 2., 3., 4., 5., 6., 7., 8., 9., 10., "end"); break;
    case 5: emit(cb, "%lld %s %zu", 1234567890123LL, "h\xc3\xa9llo", (size_t)42); break;
    }
}

/* Calls vsnprintf the way P/Invoke does: with a raw pointer to one va_list, never copied.
 * Returns 1 if the call modified that va_list. */
static int probe(const char *fmt, ...)
{
    /* volatile: keep GCC from treating this as a direct, type-mismatched vsnprintf call. */
    int (*volatile raw)(char *, size_t, const char *, void *) = (void *)vsnprintf;
    char before[sizeof(va_list)];
    va_list ap;
    va_start(ap, fmt);
    memcpy(before, &ap, sizeof before);
    raw(NULL, 0, fmt, (void *)&ap);
    int changed = memcmp(before, &ap, sizeof before) != 0;
    va_end(ap);
    return changed;
}

int va_list_modified(void) { return probe("%s %d %.1f", "x", 1, 2.0); }

#ifdef STANDALONE
static void print_cb(const char *fmt, va_list args) { printf("  C: "); vprintf(fmt, args); puts(""); }
int main(void)
{
    setvbuf(stdout, NULL, _IONBF, 0);
    for (int i = 0; i < 6; i++) emit_case(i, print_cb);
    printf("sizeof(va_list)=%zu, vsnprintf modified the caller's va_list: %d\n", sizeof(va_list), va_list_modified());
    return 0;
}
#endif
