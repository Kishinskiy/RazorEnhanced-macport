# macOS native support files

## libgdiplus-x11.dylib

The libgdiplus shipped with the Mono MDK for macOS is built **without X11
support**, while Mono's WinForms on 64-bit macOS can only render through X11
(XQuartz). Without an X11-enabled libgdiplus the UI fails with:

```
EntryPointNotFoundException: GdipCreateFromXDrawable_linux
```

`libgdiplus-x11.dylib` is libgdiplus 6.1 rebuilt with X11 support, linked
against the libraries shipped inside the Mono framework (cairo, glib,
fontconfig, freetype, libpng14, libjpeg, libgif, libtiff) and XQuartz
(`/opt/X11`). It is used automatically by `make run` through a generated
Mono machine config (`MONO_CONFIG`).

### Rebuilding

Requirements: Xcode command line tools, autoconf/automake/libtool and
pkg-config (e.g. from Homebrew), Mono MDK, XQuartz.

```sh
./build-libgdiplus-macos.sh /path/to/libgdiplus-6.1-source
```

The script configures libgdiplus with `--without-libexif` (libexif is not
shipped with Mono) and installs the result next to this README.