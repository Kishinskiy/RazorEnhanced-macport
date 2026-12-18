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
their build files have been removed. **XQuartz/X11 is not required**: the UI is
hosted by a native SwiftUI/AppKit application and starts **ClassicUO directly**
with Razor loaded as a plugin — **ClassicUOLauncher is not required**.

Requirements:

- [Mono MDK](https://www.mono-project.com/download/stable/)
- Xcode command line tools (`swiftc` with SwiftUI/AppKit)
- [ClassicUO](https://www.classicuo.org/) installed with its native
  `ClassicUO.bin.osx` binary (for example in `/Applications/ClassicUO`)
- Ultima Online data files (for example `~/UOClassic` containing `client.exe`)

Build and install:

```sh
make            # restores NuGet packages and builds bin/x64/Debug
make app        # packages dist/Razor Enhanced.app
make install-app # packages and installs /Applications/Razor Enhanced.app
make run        # builds the app and opens the launcher
```

Launch **Razor Enhanced** from Applications/Finder/Spotlight. The native
launcher lets you manage shards and starts `ClassicUO.bin.osx` with
`-plugins .../RazorEnhanced.exe`.

### Architecture

- `RazorEnhancedUI` — native SwiftUI/AppKit executable in the app bundle. It
  renders the launcher, starts a loopback TCP bridge and launches ClassicUO.
- `RazorEnhanced.exe` — the .NET plugin loaded into ClassicUO's embedded Mono.
  Its existing WinForms UI code runs as a **headless control model** on a
  dedicated UI thread (no X11, no window handles). It serializes form/control
  snapshots to the native host and applies user actions back to the headless
  controls, so all existing Razor logic and event handlers are reused.
- The native host renders standard controls (buttons, checkboxes, text fields,
  lists, tables, tabs, dialogs, …) as macOS controls. Modal dialogs such as
  `Select a Hue`, autoloot list editors and message boxes open as native windows.
- Mono's stock CoreGraphics `libgdiplus.0.dylib` is bundled — no XQuartz library
  is needed. ClassicUO itself is native Cocoa/SDL and never required XQuartz.
- If ClassicUO is started without the Razor Enhanced launcher, the plugin still
  runs in headless native mode (the game works, but no Razor windows are shown);
  use the Razor Enhanced app to get the full native UI.

macOS permissions (System Settings → Privacy & Security):

- **Accessibility** — required for synthesized mouse/keyboard input
  (`Misc.LeftMouseClick`, `Misc.SendToClient`, UOS `clickscreen`, …)
- **Screen Recording** — required for the screenshot hotkey

Notes:

- Hotkeys are delivered by ClassicUO itself (SDL keycodes), mapped through
  the platform-independent `Config/LinuxKeyMap.json`. The key map is loaded
  without `FileSystemWatcher` (unsupported for app-bundle paths on Mono/macOS
  and previously crashed the plugin on the first hotkey).
- The native host uses the macOS input source directly, so standard macOS
  layout switching works without X11-specific workarounds.
- The stock macOS `libgdiplus`/Mono WinForms are used only as a headless object
  model. File/folder pickers use native macOS panels (via `osascript`).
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



