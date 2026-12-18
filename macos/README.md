# macOS native support files

Razor Enhanced uses a native SwiftUI/AppKit host application (`RazorEnhancedUI`)
for its launcher and in-game UI. The .NET plugin (`RazorEnhanced.exe`) runs
inside ClassicUO's embedded Mono runtime and keeps WinForms as a **headless
object model**: no X11 window or XQuartz installation is needed.

How it works:

- `RazorEnhancedUI` starts a loopback TCP bridge, launches `ClassicUO.bin.osx`
  with `-plugins .../RazorEnhanced.exe`, and renders every form the plugin opens
  as a real macOS window. User actions are sent back to the headless controls.
- The launcher UI and shard configuration are implemented directly in SwiftUI.
- `package-app.sh` builds the Swift host with `swiftc`, copies the Mono
  framework's `System.Drawing.dll` / `System.Windows.Forms.dll` (the headless
  object model behaves predictably with those builds) and copies Mono's stock
  CoreGraphics `libgdiplus.0.dylib` (no X11 dependency).

Prerequisites: Mono MDK and Xcode command line tools. XQuartz is not required.
