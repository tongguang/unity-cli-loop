#!/bin/sh
set -eu
# Prints the path of this checkout's development tloop binary for the current platform, and exits 2 when the
# platform has none or the binary is not built. The regression harnesses use it so that they run the code under
# review instead of the tloop installed on the machine.
#
# Usage: TLOOP_BIN=$(sh scripts/resolve-dev-tloop.sh)

SCRIPT_DIR=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
DIST_DIR=$(CDPATH= cd -- "$SCRIPT_DIR/.." && pwd)/dist

case "$(uname -s):$(uname -m)" in
    Darwin:arm64) TLOOP_BIN="$DIST_DIR/darwin-arm64/tloop" ;;
    Darwin:*) TLOOP_BIN="$DIST_DIR/darwin-amd64/tloop" ;;
    Linux:x86_64) TLOOP_BIN="$DIST_DIR/linux-amd64/tloop" ;;
    MINGW*|MSYS*|CYGWIN*) TLOOP_BIN="$DIST_DIR/windows-amd64/tloop.exe" ;;
    *)
        printf '%s\n' "Unsupported platform: $(uname -s) $(uname -m)" >&2
        exit 2
        ;;
esac

if [ ! -x "$TLOOP_BIN" ]; then
    printf '%s\n' "tloop binary not found or not executable: $TLOOP_BIN" >&2
    printf '%s\n' "Build with scripts/build-go-cli.sh first." >&2
    exit 2
fi
printf '%s\n' "$TLOOP_BIN"
