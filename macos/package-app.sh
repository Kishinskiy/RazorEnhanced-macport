#!/bin/bash
# Package the built Razor Enhanced binaries as a macOS .app bundle.
#
# Usage:
#   macos/package-app.sh [--install]
#
# Environment:
#   CONFIG            build configuration (default: Debug)
#   MONO_PREFIX       Mono framework prefix
#   APP_OUT_DIR       output directory (default: <repo>/dist)
#   APP_INSTALL_DIR   destination for --install (default: /Applications)

set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
CONFIG="${CONFIG:-Debug}"
MONO_PREFIX="${MONO_PREFIX:-/Library/Frameworks/Mono.framework/Versions/Current}"
APP_NAME="Razor Enhanced"
OUT_DIR="${APP_OUT_DIR:-$ROOT/dist}"
APP="$OUT_DIR/$APP_NAME.app"
SRC="$ROOT/bin/x64/$CONFIG"
LAUNCHER_SRC="$ROOT/macos/RazorEnhanced-launcher.sh"

if [ "${1:-}" = "--install" ]; then
    INSTALL_DIR="${APP_INSTALL_DIR:-/Applications}"
else
    INSTALL_DIR=""
fi

if [ ! -f "$SRC/RazorEnhanced.exe" ]; then
    echo "RazorEnhanced.exe not found in $SRC. Run 'make build' first." >&2
    exit 1
fi

VERSION="$(sed -n 's/.*AssemblyVersion("\([^"]*\)").*/\1/p' "$ROOT/Razor/Properties/AssemblyInfo.cs" | head -1)"
VERSION="${VERSION:-1.0.0}"

rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

# Managed binaries, dependencies, config and user profiles.
cp -R "$SRC/." "$APP/Contents/MacOS/"
rm -f "$APP/Contents/MacOS/mono-machine.config"
find "$APP" -name '.DS_Store' -delete 2>/dev/null || true

install -m 0755 "$LAUNCHER_SRC" "$APP/Contents/MacOS/RazorEnhanced"

# Mono machine config template; the launcher substitutes the current bundle
# path at startup so the app also works if moved outside /Applications.
sed \
    -e 's|target="[^"]*libgdiplus.dylib"|target="__APP_BUNDLE_DIR__/libgdiplus-x11.dylib"|g' \
    -e 's|<dllmap dll="libX11" target="libX11.dylib" os="!windows" />|<dllmap dll="libX11" target="/opt/X11/lib/libX11.6.dylib" os="!windows" />|' \
    "$MONO_PREFIX/etc/mono/config" > "$APP/Contents/Resources/mono-machine.config.in"

# App icon from the existing Razor Enhanced icon.
WORK="$(mktemp -d "${TMPDIR:-/tmp}/razor-icon.XXXXXX")"
trap 'rm -rf "$WORK"' EXIT
ICONSET="$WORK/RazorEnhanced.iconset"
mkdir -p "$ICONSET"
/usr/bin/sips -s format png "$ROOT/Razor/razor-enhanced.ico" --out "$WORK/icon.png" >/dev/null
make_icon() {
    /usr/bin/sips -z "$1" "$1" "$WORK/icon.png" --out "$ICONSET/$2" >/dev/null
}
make_icon 16 icon_16x16.png
make_icon 32 icon_16x16@2x.png
make_icon 32 icon_32x32.png
make_icon 64 icon_32x32@2x.png
make_icon 128 icon_128x128.png
make_icon 256 icon_128x128@2x.png
make_icon 256 icon_256x256.png
make_icon 512 icon_256x256@2x.png
make_icon 512 icon_512x512.png
make_icon 1024 icon_512x512@2x.png
/usr/bin/iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/RazorEnhanced.icns"

cat > "$APP/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>$APP_NAME</string>
    <key>CFBundleDisplayName</key>
    <string>$APP_NAME</string>
    <key>CFBundleExecutable</key>
    <string>RazorEnhanced</string>
    <key>CFBundleIdentifier</key>
    <string>com.razorenhanced.macos</string>
    <key>CFBundleInfoDictionaryVersion</key>
    <string>6.0</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>$VERSION</string>
    <key>CFBundleVersion</key>
    <string>$VERSION</string>
    <key>CFBundleIconFile</key>
    <string>RazorEnhanced</string>
    <key>LSMinimumSystemVersion</key>
    <string>10.15</string>
    <key>LSApplicationCategoryType</key>
    <string>public.app-category.games</string>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
PLIST

/usr/bin/plutil -lint "$APP/Contents/Info.plist" >/dev/null

echo "Created: $APP"

if [ -n "$INSTALL_DIR" ]; then
    DEST="$INSTALL_DIR/$APP_NAME.app"
    rm -rf "$DEST"
    /usr/bin/ditto "$APP" "$DEST"
    echo "Installed: $DEST"
fi
