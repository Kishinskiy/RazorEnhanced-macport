#!/bin/bash
# Launcher for Razor Enhanced.app on macOS.
#
# Runs RazorEnhanced.exe with Mono's X11 WinForms backend under XQuartz.
# All managed binaries and resources live next to this script in
# Contents/MacOS, so Engine.RootPath resolves to the bundle directory.

set -e

HERE="$(cd "$(dirname "$0")" && pwd)"
RESOURCES="$(cd "$HERE/../Resources" && pwd)"
MONO_PREFIX="${MONO_PREFIX:-/Library/Frameworks/Mono.framework/Versions/Current}"

if [ -x "$MONO_PREFIX/bin/mono" ]; then
    MONO="$MONO_PREFIX/bin/mono"
elif [ -x "$MONO_PREFIX/Commands/mono" ]; then
    MONO="$MONO_PREFIX/Commands/mono"
else
    MONO="$(command -v mono || true)"
fi

if [ -z "$MONO" ] || [ ! -x "$MONO" ]; then
    /usr/bin/osascript -e 'display alert "Razor Enhanced" message "Mono framework not found. Please install Mono MDK from https://www.mono-project.com/download/stable/." as critical' >/dev/null 2>&1 || true
    echo "Mono framework not found in $MONO_PREFIX" >&2
    exit 1
fi

export PATH="$MONO_PREFIX/bin:/opt/X11/bin:$PATH"
export FONTCONFIG_PATH="${FONTCONFIG_PATH:-$MONO_PREFIX/etc/fonts}"

DISPLAY_VALUE="${DISPLAY:-}"
if [ -z "$DISPLAY_VALUE" ] && [ -x /bin/launchctl ]; then
    DISPLAY_VALUE="$(/bin/launchctl getenv DISPLAY 2>/dev/null || true)"
fi
if [ -z "$DISPLAY_VALUE" ]; then
    DISPLAY_VALUE=":0"
fi
export DISPLAY="$DISPLAY_VALUE"

# Mono's 64-bit macOS WinForms requires the X11 backend (XQuartz).
export MONO_MWF_MAC_FORCE_X11=1

# Generate a Mono machine config for the current bundle location. The
# X11-enabled libgdiplus bundled with the app is required; the stock
# Mono libgdiplus has no X11 support.
CACHE_DIR="${TMPDIR:-/tmp}/RazorEnhanced-$(id -u)"
mkdir -p "$CACHE_DIR"
CONFIG="$CACHE_DIR/mono-machine.config"
sed "s|__APP_BUNDLE_DIR__|$HERE|g" \
    "$RESOURCES/mono-machine.config.in" > "$CONFIG"
export MONO_CONFIG="$CONFIG"

FALLBACK="$HERE:/opt/X11/lib:$MONO_PREFIX/lib:/usr/local/lib:/usr/lib"
if [ -n "${DYLD_FALLBACK_LIBRARY_PATH:-}" ]; then
    FALLBACK="$FALLBACK:$DYLD_FALLBACK_LIBRARY_PATH"
fi
export DYLD_FALLBACK_LIBRARY_PATH="$FALLBACK"

cd "$HERE"
exec "$MONO" "$HERE/RazorEnhanced.exe" "$@"
