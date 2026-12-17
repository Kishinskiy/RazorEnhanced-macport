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

## macOS (experimental)

Razor Enhanced can be built and run on macOS through **Mono**. The Windows-only
OSI client integration (native `Loader.dll` / `Crypt.dll` injection) is not
available on macOS — use **ClassicUO** as the game client (the same path used
on Linux). The Razor UI is rendered by Mono's WinForms through X11.

Requirements:

- [Mono MDK](https://www.mono-project.com/download/stable/) (mono + msbuild)
- [XQuartz](https://www.xquartz.org/) (log out and back in after installing)
- [ClassicUO](https://www.classicuo.org/) with the RazorEnhanced plugin support

Build and run:

```sh
make            # restores NuGet packages and builds bin/x64/Debug
make run        # launches RazorEnhanced.exe under Mono (X11 backend)
```

If Mono is installed in a non-standard location, pass its prefix:

```sh
make MONO_PREFIX=$HOME/mono/Library/Frameworks/Mono.framework/Versions/Current
```

### macOS specifics

- The stock macOS `libgdiplus` shipped with Mono has **no X11 support**, so
  the repository carries `macos/libgdiplus-x11.dylib` (libgdiplus 6.1 rebuilt
  against Mono's bundled cairo/glib/etc. and XQuartz). `make` copies it into
  the output and generates a Mono machine config (`MONO_CONFIG`) that maps
  `gdiplus` to it and `libX11` to `/opt/X11/lib`. See `macos/README.md` for
  rebuild instructions.
- `make run` forces the X11 WinForms backend (`MONO_MWF_MAC_FORCE_X11=1`)
  and defaults `DISPLAY` to `:0` when unset.

macOS permissions (System Settings → Privacy & Security):

- **Accessibility** — required for synthesized mouse/keyboard input
  (`Misc.LeftMouseClick`, `Misc.SendToClient`, UOS `clickscreen`, …)
- **Screen Recording** — required for the screenshot hotkey

Notes:

- Hotkeys are delivered by ClassicUO itself (SDL keycodes), mapped through
  `Config/LinuxKeyMap.json` (shared with Linux).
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



