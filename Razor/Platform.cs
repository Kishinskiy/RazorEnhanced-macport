using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace Assistant
{
    internal static unsafe class Win32Platform
    {

        internal static RazorEnhanced.ConfigFiles.KeyMap _keyMap = new();
        internal static int MapKey(int key)
        {
            int keycode;

            if (!_keyMap.Data.TryGetValue(key, out keycode))
            {
                keycode = key;
            }
            Utility.Logger.Debug($"MapKey: {key} to {keycode}");
            return keycode;
        }

        static readonly Dictionary<int, int> m_KeyModMap = new()
        {
            {3, 512},
            {192, 1024},
            {195, 1536},
            {768, 2048},
            {771, 2560},
            {960, 3072},
            {963, 3584},
        };

        [DllImport("Platform.dll")]
        internal static unsafe extern IntPtr CaptureScreen(IntPtr handle, bool isFullScreen, string msgStr);

        [DllImport("Platform.dll")]
        internal static unsafe extern void BringToFront(IntPtr hWnd);

        [DllImport("user32.dll")]
        internal static extern ushort GetAsyncKeyState(int key);

        [DllImport("user32.dll")]
        internal static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        internal static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        internal static extern bool GetCursorPos(ref Point lpPoint);

        [DllImport("user32.dll")]
        internal static extern void mouse_event(int dwFlags, int dx, int dy, int cButtons, int dwExtraInfo);

        [DllImport("user32.dll")]
        internal static extern bool ClientToScreen(IntPtr hWnd, ref Point lpPoint);

        [DllImport("user32.dll")]
        internal static extern bool ShowWindow(IntPtr handle, int flags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsIconic(IntPtr hWnd);
    }

    internal static unsafe class LinuxPlatform
    {
        internal static RazorEnhanced.ConfigFiles.KeyMap _keyMap = new();

        internal static int MapKey(int key)
        {
            int keycode;

            if (!_keyMap.Data.TryGetValue(key, out keycode))
            {
                keycode = key;
            }
            Utility.Logger.Debug($"MapKey: {key} to {keycode}");
            return keycode;
        }
        [DllImport("libX11")]
        private static extern IntPtr XOpenDisplay(IntPtr display);

        [DllImport("libX11")]
        private static extern IntPtr XCloseDisplay(IntPtr display);

        [DllImport("libX11")]
        private static extern int XRaiseWindow(IntPtr display, IntPtr window);

        [DllImport("libX11")]
        private static extern int XGetInputFocus(IntPtr display, IntPtr window, IntPtr focus_return);

        [DllImport("libX11")]
        private static extern int XQueryKeymap(IntPtr display, byte[] keys);

        [DllImport("libX11")]
        private static extern int XKeysymToKeycode(IntPtr display, int key);

        private static IntPtr m_Display;

        private static IntPtr Display
        {
            get
            {
                if (m_Display == IntPtr.Zero)
                    m_Display = XOpenDisplay(IntPtr.Zero);
                return m_Display;
            }
        }

        internal static void BringToFront(IntPtr window)
        {
            XRaiseWindow(Display, window);
        }

        internal static ushort GetAsyncKeyState(int key)
        {
            try
            {
                var szKey = new byte[32];
                int res = XQueryKeymap(Display, szKey);
                //foreach(var xx in szKey)
                //Utility.Logger.Debug(xx + "-");
                int code = XKeysymToKeycode(Display, key);
                bool pressed = (szKey[code >> 3] & (1 << (code & 7))) == 0;
                var r = szKey[code / 8];
                var s = (1 << (code % 8));
                var x = r & s;
                return r == s ? (ushort)0xFF00 : (ushort)0;
            }
            catch
            {
                return 0;
            }
        }

        internal static bool SetForegroundWindow(IntPtr hWnd)
        {
            XRaiseWindow(Display, hWnd);
            return true;
        }
    }

    /// <summary>
    /// macOS backend implemented on top of CoreGraphics / CoreFoundation /
    /// Objective-C runtime. Used when running under Mono on macOS (the
    /// Razor UI itself is rendered through XQuartz, while the ClassicUO
    /// client is a native Cocoa/SDL application).
    ///
    /// Notes on permissions:
    ///  - polling key state (CGEventSourceKeyState) works without extra grants;
    ///  - posting mouse/keyboard events requires Accessibility permission
    ///    (System Settings -> Privacy & Security -> Accessibility);
    ///  - capturing window contents requires Screen Recording permission.
    /// </summary>
    internal static unsafe class MacOSPlatform
    {
        private const string ApplicationServices =
            "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";
        private const string CoreFoundation =
            "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
        private const string ObjCLibrary = "/usr/lib/libobjc.dylib";

        internal static RazorEnhanced.ConfigFiles.KeyMap _keyMap = new();

        internal static int MapKey(int key)
        {
            // ClassicUO reports SDL keycodes, which are platform independent,
            // so the same mapping table as Linux is used (LinuxKeyMap.json).
            int keycode;

            if (!_keyMap.Data.TryGetValue(key, out keycode))
            {
                keycode = key;
            }
            Utility.Logger.Debug($"MapKey: {key} to {keycode}");
            return keycode;
        }

        #region CoreGraphics / CoreFoundation interop

        [StructLayout(LayoutKind.Sequential)]
        internal struct CGPoint
        {
            public double X;
            public double Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct CGSize
        {
            public double Width;
            public double Height;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct CGRect
        {
            public CGPoint Origin;
            public CGSize Size;

            internal static CGRect Null => new CGRect
            {
                Origin = new CGPoint { X = double.PositiveInfinity, Y = double.PositiveInfinity },
                Size = new CGSize { Width = 0, Height = 0 }
            };
        }

        // CGEventSourceStateID
        private const int kCGEventSourceStateHIDSystemState = 1;
        // CGEventTapLocation
        private const int kCGHIDEventTap = 0;
        // CGEventType (mouse)
        private const uint kCGEventLeftMouseDown = 1;
        private const uint kCGEventLeftMouseUp = 2;
        private const uint kCGEventRightMouseDown = 3;
        private const uint kCGEventRightMouseUp = 4;
        // CGMouseButton
        private const uint kCGMouseButtonLeft = 0;
        private const uint kCGMouseButtonRight = 1;
        // CGWindowListOption
        private const uint kCGWindowListOptionOnScreenOnly = 1;
        private const uint kCGWindowListOptionIncludingWindow = 8;
        private const uint kCGWindowListExcludeDesktopElements = 16;
        // CFNumberType
        private const int kCFNumberSInt64Type = 4;
        private const int kCFNumberFloat64Type = 13;
        private const uint kCFStringEncodingUTF8 = 0x08000100;

        [DllImport(ApplicationServices)]
        private static extern bool CGEventSourceKeyState(int stateID, ushort key);

        [DllImport(ApplicationServices)]
        private static extern IntPtr CGEventCreate(IntPtr source);

        [DllImport(ApplicationServices)]
        private static extern CGPoint CGEventGetLocation(IntPtr ev);

        [DllImport(ApplicationServices)]
        private static extern IntPtr CGEventCreateMouseEvent(IntPtr source, uint mouseType, CGPoint mouseCursorPosition, uint mouseButton);

        [DllImport(ApplicationServices)]
        private static extern IntPtr CGEventCreateKeyboardEvent(IntPtr source, ushort virtualKey, bool keyDown);

        [DllImport(ApplicationServices)]
        private static extern void CGEventKeyboardSetUnicodeString(IntPtr ev, uint length, char[] unicodeString);

        [DllImport(ApplicationServices)]
        private static extern void CGEventPost(int tap, IntPtr ev);

        [DllImport(ApplicationServices)]
        private static extern int CGWarpMouseCursorPosition(CGPoint newCursorPosition);

        [DllImport(ApplicationServices)]
        private static extern IntPtr CGWindowListCopyWindowInfo(uint option, uint relativeToWindow);

        [DllImport(ApplicationServices)]
        private static extern IntPtr CGWindowListCreateImage(CGRect screenBounds, uint listOption, uint windowID, uint imageOption);

        [DllImport(ApplicationServices)]
        private static extern nuint CGImageGetWidth(IntPtr image);

        [DllImport(ApplicationServices)]
        private static extern nuint CGImageGetHeight(IntPtr image);

        [DllImport(ApplicationServices)]
        private static extern nuint CGImageGetBytesPerRow(IntPtr image);

        [DllImport(ApplicationServices)]
        private static extern IntPtr CGImageGetDataProvider(IntPtr image);

        [DllImport(ApplicationServices)]
        private static extern IntPtr CGDataProviderCopyData(IntPtr provider);

        [DllImport(CoreFoundation)]
        private static extern void CFRelease(IntPtr cf);

        [DllImport(CoreFoundation)]
        private static extern nint CFArrayGetCount(IntPtr array);

        [DllImport(CoreFoundation)]
        private static extern IntPtr CFArrayGetValueAtIndex(IntPtr array, nint idx);

        [DllImport(CoreFoundation)]
        private static extern IntPtr CFDictionaryGetValue(IntPtr dict, IntPtr key);

        [DllImport(CoreFoundation)]
        private static extern IntPtr CFStringCreateWithCString(IntPtr alloc, string cStr, uint encoding);

        [DllImport(CoreFoundation)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CFNumberGetValue(IntPtr number, int theType, out long value);

        [DllImport(CoreFoundation)]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool CFNumberGetValue(IntPtr number, int theType, out double value);

        [DllImport(CoreFoundation)]
        private static extern IntPtr CFDataGetBytePtr(IntPtr data);

        [DllImport(CoreFoundation)]
        private static extern nint CFDataGetLength(IntPtr data);

        #endregion

        #region Objective-C runtime interop (window activation)

        [DllImport(ObjCLibrary)]
        private static extern IntPtr objc_getClass(string name);

        [DllImport(ObjCLibrary)]
        private static extern IntPtr sel_registerName(string name);

        [DllImport(ObjCLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr objc_msgSend(IntPtr receiver, IntPtr selector);

        [DllImport(ObjCLibrary, EntryPoint = "objc_msgSend")]
        private static extern IntPtr objc_msgSend_int(IntPtr receiver, IntPtr selector, int arg);

        [DllImport(ObjCLibrary, EntryPoint = "objc_msgSend")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool objc_msgSend_activate(IntPtr receiver, IntPtr selector, nuint options);

        // NSApplicationActivateAllWindows | NSApplicationActivateIgnoringOtherApps
        private const nuint NSApplicationActivateAll = 3;

        private static bool ActivateApplication(IntPtr runningApplication)
        {
            if (runningApplication == IntPtr.Zero)
                return false;
            return objc_msgSend_activate(runningApplication, sel_registerName("activateWithOptions:"), NSApplicationActivateAll);
        }

        /// <summary>
        /// Brings the ClassicUO application to the front. When Razor runs as a
        /// CUO plugin it lives inside the CUO process, so activating the
        /// current application is enough; otherwise the client process is
        /// looked up by PID or by name.
        /// </summary>
        internal static bool ActivateClient()
        {
            try
            {
                IntPtr cls = objc_getClass("NSRunningApplication");
                if (cls == IntPtr.Zero)
                    return false;

                int pid = ClientPid;
                if (pid > 0)
                {
                    IntPtr app = objc_msgSend_int(cls, sel_registerName("runningApplicationWithProcessIdentifier:"), pid);
                    if (ActivateApplication(app))
                        return true;
                }

                // Fallback: find the ClassicUO process by name.
                foreach (Process p in Process.GetProcesses())
                {
                    try
                    {
                        string name = p.ProcessName;
                        if (name.IndexOf("ClassicUO", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            IntPtr app = objc_msgSend_int(cls, sel_registerName("runningApplicationWithProcessIdentifier:"), p.Id);
                            if (ActivateApplication(app))
                                return true;
                        }
                    }
                    catch
                    {
                        // process may have exited
                    }
                }
            }
            catch (Exception e)
            {
                Utility.Logger.Debug($"MacOSPlatform.ActivateClient failed: {e.Message}");
            }
            return false;
        }

        private static int ClientPid
        {
            get
            {
                try
                {
                    Process client = Assistant.Client.Instance?.ClientProcess;
                    if (client != null && !client.HasExited)
                        return client.Id;
                }
                catch
                {
                }
                // Plugin mode: Razor is loaded into the ClassicUO process.
                return Process.GetCurrentProcess().Id;
            }
        }

        #endregion

        #region Window list helpers

        private static IntPtr CFString(string s)
        {
            return CFStringCreateWithCString(IntPtr.Zero, s, kCFStringEncodingUTF8);
        }

        private static readonly IntPtr kCGWindowOwnerPID = CFString("kCGWindowOwnerPID");
        private static readonly IntPtr kCGWindowOwnerName = CFString("kCGWindowOwnerName");
        private static readonly IntPtr kCGWindowNumber = CFString("kCGWindowNumber");
        private static readonly IntPtr kCGWindowLayer = CFString("kCGWindowLayer");
        private static readonly IntPtr kCGWindowBounds = CFString("kCGWindowBounds");
        private static readonly IntPtr kBoundsX = CFString("X");
        private static readonly IntPtr kBoundsY = CFString("Y");
        private static readonly IntPtr kBoundsWidth = CFString("Width");
        private static readonly IntPtr kBoundsHeight = CFString("Height");

        private static long GetNumber(IntPtr dict, IntPtr key)
        {
            IntPtr num = CFDictionaryGetValue(dict, key);
            if (num == IntPtr.Zero)
                return 0;
            CFNumberGetValue(num, kCFNumberSInt64Type, out long value);
            return value;
        }

        private static double GetDouble(IntPtr dict, IntPtr key)
        {
            IntPtr num = CFDictionaryGetValue(dict, key);
            if (num == IntPtr.Zero)
                return 0;
            CFNumberGetValue(num, kCFNumberFloat64Type, out double value);
            return value;
        }

        /// <summary>
        /// Finds the on-screen game window info dictionary (owned by the
        /// client process, or by a process named ClassicUO). Caller must
        /// CFRelease the returned array, not the dictionary.
        /// </summary>
        private static IntPtr FindClientWindow(out IntPtr windowList)
        {
            windowList = CGWindowListCopyWindowInfo(
                kCGWindowListOptionOnScreenOnly | kCGWindowListExcludeDesktopElements, 0);
            if (windowList == IntPtr.Zero)
                return IntPtr.Zero;

            int pid = ClientPid;
            IntPtr fallback = IntPtr.Zero;
            nint count = CFArrayGetCount(windowList);
            for (nint i = 0; i < count; i++)
            {
                IntPtr info = CFArrayGetValueAtIndex(windowList, i);
                if (GetNumber(info, kCGWindowLayer) != 0)
                    continue;

                if (GetNumber(info, kCGWindowOwnerPID) == pid)
                    return info;

                if (fallback == IntPtr.Zero)
                {
                    IntPtr ownerName = CFDictionaryGetValue(info, kCGWindowOwnerName);
                    if (ownerName != IntPtr.Zero)
                    {
                        string name = Marshal.PtrToStringAnsi(CFStringGetCStringPtrShim(ownerName));
                        if (name != null && name.IndexOf("ClassicUO", StringComparison.OrdinalIgnoreCase) >= 0)
                            fallback = info;
                    }
                }
            }
            return fallback;
        }

        // CFString -> ANSI C string pointer (does not allocate; valid while
        // the CFString lives). Declared here to keep the interop block tidy.
        [DllImport(CoreFoundation)]
        private static extern IntPtr CFStringGetCStringPtr(IntPtr theString, uint encoding);

        private static IntPtr CFStringGetCStringPtrShim(IntPtr cfString)
        {
            // kCFStringEncodingMacRoman = 0; ASCII-compatible for our use.
            IntPtr ptr = CFStringGetCStringPtr(cfString, 0);
            return ptr;
        }

        internal static Rectangle GetWindowRect(IntPtr handle)
        {
            IntPtr info = FindClientWindow(out IntPtr list);
            if (info == IntPtr.Zero)
            {
                if (list != IntPtr.Zero)
                    CFRelease(list);
                return Rectangle.Empty;
            }

            IntPtr bounds = CFDictionaryGetValue(info, kCGWindowBounds);
            Rectangle rect = Rectangle.Empty;
            if (bounds != IntPtr.Zero)
            {
                rect = new Rectangle(
                    (int)GetDouble(bounds, kBoundsX),
                    (int)GetDouble(bounds, kBoundsY),
                    (int)GetDouble(bounds, kBoundsWidth),
                    (int)GetDouble(bounds, kBoundsHeight));
            }
            CFRelease(list);
            return rect;
        }

        /// <summary>
        /// Captures the game window contents into a managed Bitmap.
        /// Requires Screen Recording permission on macOS 10.15+.
        /// </summary>
        internal static Image CaptureWindowImage(IntPtr handle)
        {
            IntPtr info = FindClientWindow(out IntPtr list);
            if (info == IntPtr.Zero)
            {
                if (list != IntPtr.Zero)
                    CFRelease(list);
                return null;
            }

            uint windowID = (uint)GetNumber(info, kCGWindowNumber);
            CFRelease(list);

            IntPtr cgImage = CGWindowListCreateImage(CGRect.Null, kCGWindowListOptionIncludingWindow, windowID, 0);
            if (cgImage == IntPtr.Zero)
                return null;

            try
            {
                int width = (int)CGImageGetWidth(cgImage);
                int height = (int)CGImageGetHeight(cgImage);
                int stride = (int)CGImageGetBytesPerRow(cgImage);
                if (width <= 0 || height <= 0)
                    return null;

                IntPtr provider = CGImageGetDataProvider(cgImage);
                IntPtr data = CGDataProviderCopyData(provider);
                if (data == IntPtr.Zero)
                    return null;

                try
                {
                    int length = (int)CFDataGetLength(data);
                    byte[] pixels = new byte[length];
                    Marshal.Copy(CFDataGetBytePtr(data), pixels, 0, length);

                    GCHandle pinned = GCHandle.Alloc(pixels, GCHandleType.Pinned);
                    try
                    {
                        using Bitmap tmp = new(width, height, stride, PixelFormat.Format32bppArgb,
                            pinned.AddrOfPinnedObject());
                        // Copy into a standalone bitmap so the pixel buffer can be freed.
                        return new Bitmap(tmp);
                    }
                    finally
                    {
                        pinned.Free();
                    }
                }
                finally
                {
                    CFRelease(data);
                }
            }
            finally
            {
                CFRelease(cgImage);
            }
        }

        #endregion

        #region Keyboard state

        // macOS virtual key codes (Carbon HIToolbox/Events.h kVK_*)
        private const ushort kVK_Return = 0x24, kVK_Tab = 0x30, kVK_Space = 0x31,
            kVK_Delete = 0x33, kVK_Escape = 0x35, kVK_Command = 0x37, kVK_Shift = 0x38,
            kVK_CapsLock = 0x39, kVK_Option = 0x3A, kVK_Control = 0x3B,
            kVK_RightShift = 0x3C, kVK_RightOption = 0x3D, kVK_RightControl = 0x3E,
            kVK_KeypadDecimal = 0x41, kVK_KeypadMultiply = 0x43, kVK_KeypadPlus = 0x45,
            kVK_KeypadClear = 0x47, kVK_KeypadDivide = 0x4B, kVK_KeypadEnter = 0x4C,
            kVK_KeypadMinus = 0x4E, kVK_Keypad0 = 0x52, kVK_Keypad1 = 0x53,
            kVK_Keypad2 = 0x54, kVK_Keypad3 = 0x55, kVK_Keypad4 = 0x56,
            kVK_Keypad5 = 0x57, kVK_Keypad6 = 0x58, kVK_Keypad7 = 0x59,
            kVK_Keypad8 = 0x5B, kVK_Keypad9 = 0x5C,
            kVK_F5 = 0x60, kVK_F6 = 0x61, kVK_F7 = 0x62, kVK_F3 = 0x63,
            kVK_F8 = 0x64, kVK_F9 = 0x65, kVK_F11 = 0x67, kVK_F10 = 0x6D,
            kVK_F12 = 0x6F, kVK_Help = 0x72, kVK_Home = 0x73, kVK_PageUp = 0x74,
            kVK_ForwardDelete = 0x75, kVK_F4 = 0x76, kVK_End = 0x77, kVK_F2 = 0x78,
            kVK_PageDown = 0x79, kVK_F1 = 0x7A, kVK_LeftArrow = 0x7B,
            kVK_RightArrow = 0x7C, kVK_DownArrow = 0x7D, kVK_UpArrow = 0x7E;

        // System.Windows.Forms.Keys -> macOS virtual keycode
        private static readonly Dictionary<int, ushort> s_KeysToVK = BuildKeyMap();

        private static Dictionary<int, ushort> BuildKeyMap()
        {
            var map = new Dictionary<int, ushort>();
            // ANSI letter keys (kVK_ANSI_* are scrambled, not alphabetical)
            int[] letters =
            {
                0x00, 0x0B, 0x08, 0x02, 0x0E, 0x03, 0x05, 0x04, 0x22, 0x26,
                0x28, 0x25, 0x2E, 0x2D, 0x1F, 0x23, 0x0C, 0x0F, 0x01, 0x11,
                0x20, 0x09, 0x0D, 0x07, 0x10, 0x06
            };
            for (int i = 0; i < 26; i++)
                map[65 + i] = (ushort)letters[i]; // Keys.A .. Keys.Z

            // Digits
            ushort[] digits = { 0x1D, 0x12, 0x13, 0x14, 0x15, 0x17, 0x16, 0x1A, 0x1C, 0x19 };
            for (int i = 0; i < 10; i++)
                map[48 + i] = digits[i]; // Keys.D0 .. Keys.D9

            // Function keys
            ushort[] fkeys =
            {
                kVK_F1, kVK_F2, kVK_F3, kVK_F4, kVK_F5, kVK_F6,
                kVK_F7, kVK_F8, kVK_F9, kVK_F10, kVK_F11, kVK_F12
            };
            for (int i = 0; i < 12; i++)
                map[112 + i] = fkeys[i]; // Keys.F1 .. Keys.F12

            // Numpad
            for (int i = 0; i < 10; i++)
                map[96 + i] = (ushort)(kVK_Keypad0 + i); // Keys.NumPad0..9 (note 8/9 are non-contiguous)
            map[104] = kVK_Keypad8;
            map[105] = kVK_Keypad9;
            map[106] = kVK_KeypadMultiply;
            map[107] = kVK_KeypadPlus;
            map[109] = kVK_KeypadMinus;
            map[110] = kVK_KeypadDecimal;
            map[111] = kVK_KeypadDivide;

            map[8] = kVK_Delete;            // Back
            map[9] = kVK_Tab;               // Tab
            map[13] = kVK_Return;           // Enter
            map[16] = kVK_Shift;            // ShiftKey
            map[17] = kVK_Control;          // ControlKey
            map[18] = kVK_Option;           // Menu (Alt)
            map[20] = kVK_CapsLock;         // CapsLock
            map[27] = kVK_Escape;           // Escape
            map[32] = kVK_Space;            // Space
            map[33] = kVK_PageUp;           // PageUp
            map[34] = kVK_PageDown;         // PageDown
            map[35] = kVK_End;              // End
            map[36] = kVK_Home;             // Home
            map[37] = kVK_LeftArrow;        // Left
            map[38] = kVK_UpArrow;          // Up
            map[39] = kVK_RightArrow;       // Right
            map[40] = kVK_DownArrow;        // Down
            map[45] = kVK_Help;             // Insert
            map[46] = kVK_ForwardDelete;    // Delete
            map[91] = kVK_Command;          // LWin
            map[92] = kVK_Command;          // RWin
            map[144] = kVK_KeypadClear;     // NumLock
            map[160] = kVK_Shift;           // LShiftKey
            map[161] = kVK_RightShift;      // RShiftKey
            map[162] = kVK_Control;         // LControlKey
            map[163] = kVK_RightControl;    // RControlKey
            map[164] = kVK_Option;          // LMenu
            map[165] = kVK_RightOption;     // RMenu

            // OEM keys (US layout)
            map[186] = 0x29;                // Oem1 ';'
            map[187] = 0x18;                // Oemplus '='
            map[188] = 0x2B;                // Oemcomma ','
            map[189] = 0x1B;                // OemMinus '-'
            map[190] = 0x2F;                // OemPeriod '.'
            map[191] = 0x2C;                // Oem2 '/'
            map[192] = 0x32;                // Oem3 '`'
            map[219] = 0x21;                // Oem4 '['
            map[220] = 0x2A;                // Oem5 '\'
            map[221] = 0x1E;                // Oem6 ']'
            map[222] = 0x27;                // Oem7 '\''
            map[226] = 0x2A;                // Oem102 / OemBackslash

            return map;
        }

        internal static ushort GetAsyncKeyState(int key)
        {
            try
            {
                if (!s_KeysToVK.TryGetValue(key, out ushort vk))
                    return 0;
                return CGEventSourceKeyState(kCGEventSourceStateHIDSystemState, vk) ? (ushort)0xFF00 : (ushort)0;
            }
            catch
            {
                return 0;
            }
        }

        #endregion

        #region Mouse / keyboard input synthesis

        internal static bool SetCursorPos(int x, int y)
        {
            return CGWarpMouseCursorPosition(new CGPoint { X = x, Y = y }) == 0;
        }

        internal static Point GetCursorPos()
        {
            IntPtr ev = CGEventCreate(IntPtr.Zero);
            if (ev == IntPtr.Zero)
                return Point.Empty;
            CGPoint p = CGEventGetLocation(ev);
            CFRelease(ev);
            return new Point((int)p.X, (int)p.Y);
        }

        internal static void MouseEvent(int dwFlags)
        {
            uint type;
            uint button;
            switch (dwFlags)
            {
                case 0x0002: type = kCGEventLeftMouseDown; button = kCGMouseButtonLeft; break;
                case 0x0004: type = kCGEventLeftMouseUp; button = kCGMouseButtonLeft; break;
                case 0x0008: type = kCGEventRightMouseDown; button = kCGMouseButtonRight; break;
                case 0x0010: type = kCGEventRightMouseUp; button = kCGMouseButtonRight; break;
                default: return;
            }

            Point pos = GetCursorPos();
            IntPtr ev = CGEventCreateMouseEvent(IntPtr.Zero, type,
                new CGPoint { X = pos.X, Y = pos.Y }, button);
            if (ev != IntPtr.Zero)
            {
                CGEventPost(kCGHIDEventTap, ev);
                CFRelease(ev);
            }
        }

        internal static bool ClientToScreen(IntPtr hWnd, ref Point point)
        {
            Rectangle rect = GetWindowRect(hWnd);
            if (rect.IsEmpty)
                return false;
            point.X += rect.X;
            point.Y += rect.Y;
            return true;
        }

        private static void TapKey(ushort vk)
        {
            IntPtr down = CGEventCreateKeyboardEvent(IntPtr.Zero, vk, true);
            IntPtr up = CGEventCreateKeyboardEvent(IntPtr.Zero, vk, false);
            if (down != IntPtr.Zero)
            {
                CGEventPost(kCGHIDEventTap, down);
                CFRelease(down);
            }
            if (up != IntPtr.Zero)
            {
                CGEventPost(kCGHIDEventTap, up);
                CFRelease(up);
            }
        }

        private static void TypeString(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            char[] chars = text.ToCharArray();
            IntPtr down = CGEventCreateKeyboardEvent(IntPtr.Zero, 0, true);
            IntPtr up = CGEventCreateKeyboardEvent(IntPtr.Zero, 0, false);
            if (down != IntPtr.Zero)
            {
                CGEventKeyboardSetUnicodeString(down, (uint)chars.Length, chars);
                CGEventPost(kCGHIDEventTap, down);
                CFRelease(down);
            }
            if (up != IntPtr.Zero)
            {
                CGEventPost(kCGHIDEventTap, up);
                CFRelease(up);
            }
        }

        private static readonly Dictionary<string, ushort> s_SpecialKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            { "ENTER", kVK_Return }, { "RETURN", kVK_Return },
            { "TAB", kVK_Tab }, { "ESC", kVK_Escape }, { "ESCAPE", kVK_Escape },
            { "BACKSPACE", kVK_Delete }, { "BS", kVK_Delete }, { "BKSP", kVK_Delete },
            { "DELETE", kVK_ForwardDelete }, { "DEL", kVK_ForwardDelete },
            { "INSERT", kVK_Help }, { "INS", kVK_Help },
            { "HOME", kVK_Home }, { "END", kVK_End },
            { "PGUP", kVK_PageUp }, { "PGDN", kVK_PageDown },
            { "UP", kVK_UpArrow }, { "DOWN", kVK_DownArrow },
            { "LEFT", kVK_LeftArrow }, { "RIGHT", kVK_RightArrow },
            { "SPACE", kVK_Space },
            { "ADD", kVK_KeypadPlus }, { "SUBTRACT", kVK_KeypadMinus },
            { "MULTIPLY", kVK_KeypadMultiply }, { "DIVIDE", kVK_KeypadDivide },
            { "NUMPAD0", kVK_Keypad0 }, { "NUMPAD1", kVK_Keypad1 },
            { "NUMPAD2", kVK_Keypad2 }, { "NUMPAD3", kVK_Keypad3 },
            { "NUMPAD4", kVK_Keypad4 }, { "NUMPAD5", kVK_Keypad5 },
            { "NUMPAD6", kVK_Keypad6 }, { "NUMPAD7", kVK_Keypad7 },
            { "NUMPAD8", kVK_Keypad8 }, { "NUMPAD9", kVK_Keypad9 },
            { "F1", kVK_F1 }, { "F2", kVK_F2 }, { "F3", kVK_F3 }, { "F4", kVK_F4 },
            { "F5", kVK_F5 }, { "F6", kVK_F6 }, { "F7", kVK_F7 }, { "F8", kVK_F8 },
            { "F9", kVK_F9 }, { "F10", kVK_F10 }, { "F11", kVK_F11 }, { "F12", kVK_F12 },
        };

        /// <summary>
        /// Minimal SendKeys-compatible input synthesis for the native CUO
        /// window (X11 SendKeys cannot reach a Cocoa application). Supports
        /// literal text and {KEY} tokens; modifier prefixes are typed as-is.
        /// </summary>
        internal static void SendKeys(string keys)
        {
            if (string.IsNullOrEmpty(keys))
                return;

            int i = 0;
            while (i < keys.Length)
            {
                char c = keys[i];
                if (c == '{')
                {
                    int end = keys.IndexOf('}', i + 1);
                    if (end > i + 1)
                    {
                        string token = keys.Substring(i + 1, end - i - 1).Trim();
                        // {KEY n} repeat syntax
                        int count = 1;
                        int space = token.LastIndexOf(' ');
                        if (space > 0 && int.TryParse(token.Substring(space + 1), out int n))
                        {
                            count = Math.Max(1, n);
                            token = token.Substring(0, space).Trim();
                        }
                        if (s_SpecialKeys.TryGetValue(token, out ushort vk))
                        {
                            for (int r = 0; r < count; r++)
                                TapKey(vk);
                            i = end + 1;
                            continue;
                        }
                    }
                    TypeString("{");
                    i++;
                }
                else if (c == '~')
                {
                    TapKey(kVK_Return);
                    i++;
                }
                else
                {
                    int j = i;
                    while (j < keys.Length && keys[j] != '{' && keys[j] != '~')
                        j++;
                    TypeString(keys.Substring(i, j - i));
                    i = j;
                }
            }
        }

        #endregion
    }

    internal static unsafe class Platform
    {
        // NOTE: on Mono/macOS Environment.OSVersion.Platform reports Unix,
        // so RuntimeInformation must be used to tell macOS and Linux apart.
        internal static readonly bool IsWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        internal static readonly bool IsMacOS = RuntimeInformation.IsOSPlatform(OSPlatform.OSX);
        internal static readonly bool IsLinux = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);

        internal static int MapKey(int key)
        {
            if (IsWindows)
                return Win32Platform.MapKey(key);
            if (IsMacOS)
                return MacOSPlatform.MapKey(key);
            return LinuxPlatform.MapKey(key);
        }

        internal static ushort GetAsyncKeyState(int key)
        {
            if (IsWindows)
                return Win32Platform.GetAsyncKeyState(key);
            if (IsMacOS)
                return MacOSPlatform.GetAsyncKeyState(key);
            if (IsLinux)
                return LinuxPlatform.GetAsyncKeyState(key);
            return 0;
        }

        internal static IntPtr CaptureScreen(IntPtr handle, bool isFullScreen, string msgStr)
        {
            if (IsWindows)
                return Win32Platform.CaptureScreen(handle, isFullScreen, msgStr);
            return IntPtr.Zero;
        }

        internal static void BringToFront(IntPtr window)
        {
            try
            {
                if (IsWindows)
                    Win32Platform.BringToFront(window);
                else if (IsMacOS)
                    MacOSPlatform.ActivateClient();
                else
                    LinuxPlatform.BringToFront(window);
            }
            catch
            {
            }
        }

        internal static bool SetForegroundWindow(IntPtr hWnd)
        {
            if (IsWindows)
                return Win32Platform.SetForegroundWindow(hWnd);
            if (IsMacOS)
                return MacOSPlatform.ActivateClient();
            if (IsLinux)
                return LinuxPlatform.SetForegroundWindow(hWnd);
            return false;
        }

        internal static bool ShowWindow(IntPtr handle, int flags)
        {
            if (IsWindows)
                return Win32Platform.ShowWindow(handle, flags);
            // On Unix, WinForms manages its own windows; only the native
            // client window can be "shown" by activating the application.
            if (Assistant.Client.Instance != null && handle == Assistant.Client.Instance.GetWindowHandle())
                return SetForegroundWindow(handle);
            return true;
        }

        internal static bool IsIconic(IntPtr hWnd)
        {
            if (IsWindows)
                return Win32Platform.IsIconic(hWnd);
            return false;
        }

        internal static bool SetCursorPos(int x, int y)
        {
            if (IsWindows)
                return Win32Platform.SetCursorPos(x, y);
            if (IsMacOS)
                return MacOSPlatform.SetCursorPos(x, y);
            return false;
        }

        internal static Point GetCursorPos()
        {
            if (IsWindows)
            {
                Point p = new();
                Win32Platform.GetCursorPos(ref p);
                return p;
            }
            if (IsMacOS)
                return MacOSPlatform.GetCursorPos();
            return Point.Empty;
        }

        internal static void MouseEvent(int dwFlags, int dx, int dy, int cButtons, int dwExtraInfo)
        {
            if (IsWindows)
                Win32Platform.mouse_event(dwFlags, dx, dy, cButtons, dwExtraInfo);
            else if (IsMacOS)
                MacOSPlatform.MouseEvent(dwFlags);
        }

        internal static bool ClientToScreen(IntPtr hWnd, ref Point point)
        {
            if (IsWindows)
                return Win32Platform.ClientToScreen(hWnd, ref point);
            if (IsMacOS)
                return MacOSPlatform.ClientToScreen(hWnd, ref point);
            return false;
        }

        /// <summary>
        /// Screen bounds of the game window (empty rectangle when unknown).
        /// </summary>
        internal static Rectangle GetWindowRect(IntPtr hWnd)
        {
            if (IsWindows)
            {
                if (DLLImport.Win.GetWindowRect(hWnd, out DLLImport.Win.RECT rect))
                    return new Rectangle(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
                return Rectangle.Empty;
            }
            if (IsMacOS)
                return MacOSPlatform.GetWindowRect(hWnd);
            return Rectangle.Empty;
        }

        /// <summary>
        /// Opens a URL in the default browser on any platform.
        /// </summary>
        internal static void LaunchBrowser(string url)
        {
            try
            {
                if (IsWindows)
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                else if (IsMacOS)
                    Process.Start("open", url);
                else
                    Process.Start("xdg-open", url);
            }
            catch (Exception e)
            {
                Utility.Logger.Debug($"LaunchBrowser({url}) failed: {e.Message}");
            }
        }

        [DllImport("User32.dll")]
        private static extern IntPtr GetSystemMenu(IntPtr wnd, bool reset);

        [DllImport("User32.dll")]
        private static extern IntPtr EnableMenuItem(IntPtr menu, uint item, uint options);


        [DllImport("msvcrt.dll")]
        internal static unsafe extern void memcpy(void* to, void* from, int len);

        [DllImport("user32.dll")]
        internal static extern uint PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);


        [DllImport("kernel32.dll")]
        internal static extern uint GlobalGetAtomName(ushort atom, StringBuilder buff, int bufLen);

        [DllImport("Advapi32.dll")]
        internal static extern int GetUserNameA(StringBuilder buff, int* len);

        [DllImport("user32.dll")]
        internal static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);


        public static string GetWindowsUserName()
        {
            if (!IsWindows)
                return Environment.UserName;

            int len = 1024;
            StringBuilder sb = new(len);
            if (GetUserNameA(sb, &len) != 0)
                return sb.ToString();
            else
                return "";
        }

        internal static void DisableCloseButton(IntPtr handle)
        {
            if (IsWindows)
            {
                IntPtr menu = GetSystemMenu(handle, false);
                EnableMenuItem(menu, 0xF060, 0x00000002); //menu, SC_CLOSE, MF_BYCOMMAND|MF_GRAYED
            }
        }
    }
}