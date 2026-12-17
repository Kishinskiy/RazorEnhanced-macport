![GitHub](https://img.shields.io/github/license/RazorEnhanced/RazorEnhanced)
![GitHub repo size](https://img.shields.io/github/repo-size/RazorEnhanced/RazorEnhanced)
![GitHub lines](https://tokei.rs/b1/github/RazorEnhanced/RazorEnhanced)
![GitHub commit activity](https://img.shields.io/github/commit-activity/y/RazorEnhanced/RazorEnhanced)
![GitHub contributors](https://img.shields.io/github/contributors/RazorEnhanced/RazorEnhanced)
![GitHub all releases](https://img.shields.io/github/downloads/RazorEnhanced/RazorEnhanced/total)


![drawing](dokuwiki/media/razor-enhanced-splash.png)

# Razor Enhanced 🪒

This repository houses the Razor Enhanced project, a new advanced version derived from Razor, the 2D .NET assistant for Ultima Online ( https://github.com/msturgill/razor ).  

Curently Requires: **.Net Framework 4.8**

## macOS (macOS-only)

This branch is focused exclusively on macOS. Windows/Linux platform backends,
the Windows-only classic OSI client injection (`Loader.dll` / `Crypt.dll`) and
their build files have been removed. Razor Enhanced runs its launcher UI under
Mono/WinForms through XQuartz and starts **ClassicUO directly** with Razor
loaded as a plugin — **ClassicUOLauncher is not required**.

Requirements:

- [Mono MDK](https://www.mono-project.com/download/stable/) (mono + msbuild)
- [XQuartz](https://www.xquartz.org/) (log out and back in after installing)
- [ClassicUO](https://www.classicuo.org/) installed with its native
  `ClassicUO.bin.osx` binary (for example in `/Applications/ClassicUO`)
- Ultima Online data files (for example `~/UOClassic` containing `client.exe`)

Build and run:

```sh
make            # restores NuGet packages and builds bin/x64/Debug
make run        # launches the Razor Enhanced macOS launcher
make app        # packages dist/Razor Enhanced.app
make install-app # packages and installs /Applications/Razor Enhanced.app
```

The `.app` bundle contains all managed binaries, configs, profiles, the
X11-enabled `libgdiplus` and a native launcher script that starts the Mono
WinForms UI through XQuartz. It can also be launched from Finder, Spotlight or
`open -a "Razor Enhanced"`.

If Mono is installed in a non-standard location, pass its prefix:

```sh
make MONO_PREFIX=$HOME/mono/Library/Frameworks/Mono.framework/Versions/Current
```

### Standalone macOS launcher

`make run` opens the Razor Enhanced Launcher. It auto-detects the UO folder
(`~/UOClassic`, `~/uo`, ...) and the ClassicUO native binary
(`/Applications/ClassicUO/ClassicUO.bin.osx`), and migrates old Windows-style
shard entries to the macOS paths. If ClassicUO's own `settings_*.json` is
present, its profile name, server, port and UO directory are used as defaults;
existing shard values can still be edited in the launcher or via
`Profiles/RazorEnhanced.shards`.

Pressing **Launch ClassicUO** starts `ClassicUO.bin.osx` directly with
`-plugins .../RazorEnhanced.exe`, without ClassicUOLauncher, using the required
macOS environment:

- `MONO_CONFIG` pointing at ClassicUO's own `monoconfig` (never the system
  Mono machine config, which breaks ClassicUO's embedded runtime);
- `MONO_MWF_MAC_FORCE_X11=1`, `DISPLAY` from XQuartz's launchd socket, and
  `DYLD_FALLBACK_LIBRARY_PATH` including Razor's output directory, XQuartz and
  the Mono framework libraries;
- working directory set to the ClassicUO installation directory.

ClassicUO then loads Razor Enhanced in-process and the Razor window opens.

### macOS specifics

- The stock macOS `libgdiplus` shipped with Mono has **no X11 support**, so
  the repository carries `macos/libgdiplus-x11.dylib` (libgdiplus 6.1 rebuilt
  against Mono's bundled cairo/glib/etc. and XQuartz). `make` copies it into
  the output, creates the `libgdiplus.0.dylib` / `libgdiplus.dylib` symlinks
  expected by ClassicUO's Mono dllmap, and generates a Mono machine config
  (`MONO_CONFIG`) that maps `gdiplus` to it and `libX11` to `/opt/X11/lib`.
  See `macos/README.md` for rebuild instructions.
- `make run` forces the X11 WinForms backend (`MONO_MWF_MAC_FORCE_X11=1`)
  and uses the socket registered by XQuartz with launchd.

macOS permissions (System Settings → Privacy & Security):

- **Accessibility** — required for synthesized mouse/keyboard input
  (`Misc.LeftMouseClick`, `Misc.SendToClient`, UOS `clickscreen`, …)
- **Screen Recording** — required for the screenshot hotkey

Notes:

- Hotkeys are delivered by ClassicUO itself (SDL keycodes), mapped through
  the platform-independent `Config/LinuxKeyMap.json`. The key map is loaded
  without `FileSystemWatcher` (unsupported for app-bundle paths on Mono/macOS
  and previously crashed the plugin on the first hotkey).
- XQuartz does not follow macOS input-source switches. The launcher configures
  US/Russian X11 layouts and keeps the active layout in sync with the current
  macOS input source. Inside Razor Enhanced switch with **Ctrl+Space** or
  **Alt+Shift**.
- Screenshots use `CGWindowListCreateImage`; video recording (Accord FFMPEG,
  Windows x86 natives) is disabled on macOS.
- `Misc.SendToClient` synthesizes CGEvents on macOS, since X11 `SendKeys`
  cannot reach the native Cocoa client window.

Performance profiling provided by NProfiler .. many thank for their support of open source developement

## Reference

- **Website:**  http://razorenhanced.net/
- **Discord:** https://discord.gg/BzbG26kaYD
- **Wiki:** http://razorenhanced.net/dokuwiki/doku.php
- **Scripting API:** https://razorenhanced.github.io/doc/api/

## Project History

Razor was originally designed by Bryan Pass, known as Zippy in the RunUO community as a replacement to UOAssist. Based on commit notes, active development on Razor ceased some time in the early 2010's with the source code being released in 2014.

The code initially didn't include Crypt.dll and Loader.dll which are required to full integrate with the UO client. At some point, the code for those projects released into the same [GitHub repo](https://github.com/msturgill/razor).

The original project was last updated May 2nd, 2014 and while over 50 forks exist on GitHub, none of them have been active or have made significant changes except for a few exceptions:

* [Jaedan](https://github.com/jaedan) (which this version is based on) who updated the project to compile and work in Visual Studio 2017 and made improvements to Crypt.dll that enabled this project to move forward.
* [SaschaKP](https://github.com/SaschaKP) who made several performance changes from generic to non-generic collections that I incorporated in the first release.

Razor Enhaced has been [developed](https://bitbucket.org/RazorFork/razor-enhanced/) mainly by [Alexdan2](https://github.com/alexdan) and MagnetoStaff from february 2015 untill january 2019. The actual repo is a fork from that.

## Bug Reporting

While the core of Razor Enhanced is to be considered mature and stable, the project it's very active and many new features are currently in beta.

To make sure that your bug report is properly handled, please follow these steps:\
1- Open an [issue](https://github.com/ultimarazorenhanced/RazorEnhanced/issues/new) on GitHub.\
2- Post the link of the issue in the discord [dedicated channel](https://discord.gg/eUrRpC2w5Y).\
   ( Automation is on the way )     

_In case you have multiple bugs you want to report, please open one issue for each one, separately._
Suggestions are very welcome too.

## Special Thanks

The optimization of the pathfinder utilized NProfiler to reduce an end to end traversal of britania from over 5 minutes to under 30 seconds.
The NProfiler company was nice enough to let me use their product, so if you can provide them business they are at [NProfiler Link](https://www.nprofiler.com).

## Contributions

Contributions are always welcome, feel free to fork the repository and send us a pull request.\
If you need an how-to for sending pull requests, try this git workflow tutorial from [Aaron Meurer](https://github.com/asmeurer/git-workflow).\
We suggest you to reach us on [discord](https://discord.gg/BzbG26kaYD) so we can discuss your ideas and adjust it to fit the current codebase in a graceful way.



