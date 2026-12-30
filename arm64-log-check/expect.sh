#!/bin/bash
# Runs the command; succeeds if it passes, or if it crashes on a signal when EXPECT_FAIL is true.
"$@"; code=$?
echo "exit code $code (139 = SIGSEGV, 134 = abort), expected failure: ${EXPECT_FAIL:-false}"
echo "- \`${*: 2:2}\`: exit $code, expected failure: ${EXPECT_FAIL:-false}" >> "${GITHUB_STEP_SUMMARY:-/dev/null}"
if [ "$EXPECT_FAIL" = true ]; then [ $code -ge 128 ]; else [ $code -eq 0 ]; fi
