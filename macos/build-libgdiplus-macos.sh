#!/bin/bash
# Rebuild libgdiplus with X11 support for Mono WinForms on macOS.
# Usage: ./build-libgdiplus-macos.sh /path/to/libgdiplus-6.1-source
#
# Requires: clang (Xcode CLT), autoconf, automake, libtool, pkg-config,
#           Mono MDK (/Library/Frameworks/Mono.framework), XQuartz (/opt/X11).
set -e
SRC=${1:?usage: $0 /path/to/libgdiplus-6.1-source}
M=${MONO_PREFIX:-/Library/Frameworks/Mono.framework/Versions/Current}
OUT="$(cd "$(dirname "$0")" && pwd)"

# XQuartz's cairo is built WITH the xlib surface (Mono's bundled cairo is
# not), so prefer XQuartz for cairo/fontconfig/freetype/libpng; glib, jpeg,
# gif and tiff come from the Mono framework.
export PKG_CONFIG_PATH=/opt/X11/lib/pkgconfig:$M/lib/pkgconfig
export CPPFLAGS="-I$M/include/libpng14 -I/opt/X11/include -I$M/include"
export LDFLAGS="-L/opt/X11/lib -L$M/lib"
export CC=clang
export CXX=clang++

cd "$SRC"
# The build requires the googletest submodule (tests only). GitHub source
# archives do not include submodules, so fetch it when missing.
if [ ! -f external/googletest/README.md ]; then
  mkdir -p external
  curl -sL -o external/gt.tar.gz https://github.com/google/googletest/archive/refs/tags/release-1.8.1.tar.gz
  tar xzf external/gt.tar.gz -C external
  rm -rf external/googletest
  mv external/googletest-release-1.8.1 external/googletest
  rm external/gt.tar.gz
fi
# PKG_CHECK_MODULES comes from pkg.m4 (shipped with pkg-config). If the
# local autotools installation does not provide it, fetch a copy.
if [ ! -f "$(aclocal --print-ac-dir)/pkg.m4" ] && [ ! -f m4/pkg.m4 ]; then
  mkdir -p m4
  curl -sL -o m4/pkg.m4 https://raw.githubusercontent.com/pkgconf/pkgconf/master/pkg.m4
fi
if [ ! -f configure ]; then
  NOCONFIGURE=1 ./autogen.sh
fi
./configure --without-libexif --disable-static --enable-shared
# graphics.c includes <cairo/cairo-features.h>; the XQuartz include root
# must precede Mono's so the xlib-enabled feature header is picked up.
make -j8 GDIPLUS_CFLAGS="-I$M/include/libpng14 -I/opt/X11/include -I/opt/X11/include/cairo -I/opt/X11/include/freetype2 -I$M/include/glib-2.0 -I$M/lib/glib-2.0/include -I$M/include -Wall -Wextra -Wno-unused-parameter -Wno-sign-compare -std=gnu11"
cp src/.libs/libgdiplus.dylib "$OUT/libgdiplus-x11.dylib"
echo "Installed $OUT/libgdiplus-x11.dylib"