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
NATIVE_UI_SRC="$ROOT/macos/NativeUI/Sources"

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
rm -f "$APP/Contents/MacOS/libgdiplus.dylib"
rm -f "$APP/Contents/MacOS/libgdiplus.0.dylib"
rm -f "$APP/Contents/MacOS/RazorEnhanced"
chmod +x "$APP/Contents/MacOS/RazorEnhanced.exe"
find "$APP" -name '.DS_Store' -delete 2>/dev/null || true

# Stock Mono libgdiplus (CoreGraphics backend, no X11/XQuartz dependency).
# ClassicUO's embedded Mono monoconfig resolves libgdiplus.0.dylib from the
# plugin directory.
if [ -f "$MONO_PREFIX/lib/libgdiplus.0.dylib" ]; then
    cp "$MONO_PREFIX/lib/libgdiplus.0.dylib" "$APP/Contents/MacOS/libgdiplus.0.dylib"
    ln -sfn libgdiplus.0.dylib "$APP/Contents/MacOS/libgdiplus.dylib"
else
    echo "libgdiplus.0.dylib not found in $MONO_PREFIX/lib" >&2
    exit 1
fi

# Use Mono framework's WinForms/System.Drawing builds for the headless
# object-model UI (ClassicUO bundles variants that call CreateGraphics even
# for non-visible controls, which is unsupported without a window handle).
for dll in System.Drawing.dll System.Windows.Forms.dll; do
    if [ -f "$MONO_PREFIX/lib/mono/4.5/$dll" ]; then
        cp -L "$MONO_PREFIX/lib/mono/4.5/$dll" "$APP/Contents/MacOS/$dll"
    fi
done

# Native SwiftUI/AppKit host application (no XQuartz, no bash launcher).
if ! command -v /usr/bin/swiftc >/dev/null 2>&1; then
    echo "swiftc not found; install Xcode command line tools" >&2
    exit 1
fi
/usr/bin/swiftc -swift-version 5 -O \
    -framework SwiftUI -framework AppKit \
    "$NATIVE_UI_SRC"/*.swift \
    -o "$APP/Contents/MacOS/RazorEnhancedUI"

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
    <string>RazorEnhancedUI</string>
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
    <string>12.0</string>
    <key>NSPrincipalClass</key>
    <string>NSApplication</string>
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
