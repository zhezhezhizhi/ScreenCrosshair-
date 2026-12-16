using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;

namespace CrosshairMaster.Utils
{
    public static class Win32Helper
    {
        private enum MonitorDpiType { EffectiveDpi = 0 }

        private static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);
        private const uint MONITORINFOF_PRIMARY = 0x00000001;
        private const uint MONITOR_DEFAULTTOPRIMARY = 0x00000001;
        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
        private const int ENUM_CURRENT_SETTINGS = -1;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int x, y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int left, top, right, bottom; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFOEX
        {
            public uint cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public ushort dmSpecVersion;
            public ushort dmDriverVersion;
            public ushort dmSize;
            public ushort dmDriverExtra;
            public uint dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public uint dmDisplayOrientation;
            public uint dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public ushort dmLogPixels;
            public uint dmBitsPerPel;
            public uint dmPelsWidth;
            public uint dmPelsHeight;
            public uint dmDisplayFlags;
            public uint dmDisplayFrequency;
            public uint dmICMMethod;
            public uint dmICMIntent;
            public uint dmMediaType;
            public uint dmDitherType;
            public uint dmReserved1;
            public uint dmReserved2;
            public uint dmPanningWidth;
            public uint dmPanningHeight;
        }

        [DllImport("shcore.dll", SetLastError = false)]
        private static extern int GetDpiForMonitor(IntPtr hMonitor, MonitorDpiType dpiType, out uint dpiX, out uint dpiY);

        [DllImport("shcore.dll", SetLastError = false)]
        private static extern int SetProcessDpiAwareness(int value);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("user32.dll")]
        private static extern IntPtr GetThreadDpiAwarenessContext();

        [DllImport("user32.dll")]
        private static extern int GetAwarenessFromDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

        private delegate bool EnumMonitorsProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);
        [DllImport("user32.dll")]
        private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, EnumMonitorsProc lpfnEnum, IntPtr dwData);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool EnumDisplaySettings(string lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        public const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        public const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
        private const uint GW_HWNDPREV = 3;
        private const int DWMWA_CLOAKED = 14;
        private const uint LWA_ALPHA = 0x00000002;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        public static readonly IntPtr HWND_MESSAGE = new IntPtr(-3);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_HIDEWINDOW = 0x0080;

        public const int WM_DESTROY = 0x0002;
        public const int WM_CLOSE = 0x0010;
        public const int WM_QUIT = 0x0012;
        public const int WM_SETTINGCHANGE = 0x001A;
        public const int WM_HOTKEY = 0x0312;
        public const int WM_INPUT = 0x00FF;

        public const int WH_MOUSE_LL = 14;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_RBUTTONUP = 0x0205;
        public const int WM_XBUTTONDOWN = 0x020B;
        public const int WM_XBUTTONUP = 0x020C;

        public const ushort RI_MOUSE_LEFT_BUTTON_DOWN = 0x0001;
        public const ushort RI_MOUSE_LEFT_BUTTON_UP = 0x0002;
        public const ushort RI_MOUSE_RIGHT_BUTTON_DOWN = 0x0004;
        public const ushort RI_MOUSE_RIGHT_BUTTON_UP = 0x0008;
        public const ushort RI_MOUSE_BUTTON_4_DOWN = 0x0040;
        public const ushort RI_MOUSE_BUTTON_4_UP = 0x0080;
        public const ushort RI_MOUSE_BUTTON_5_DOWN = 0x0100;
        public const ushort RI_MOUSE_BUTTON_5_UP = 0x0200;
        public const ushort RI_MOUSE_ANY_TRACKED_BUTTON =
            RI_MOUSE_LEFT_BUTTON_DOWN | RI_MOUSE_LEFT_BUTTON_UP |
            RI_MOUSE_RIGHT_BUTTON_DOWN | RI_MOUSE_RIGHT_BUTTON_UP |
            RI_MOUSE_BUTTON_4_DOWN | RI_MOUSE_BUTTON_4_UP |
            RI_MOUSE_BUTTON_5_DOWN | RI_MOUSE_BUTTON_5_UP;

        private const uint RIM_TYPEMOUSE = 0;
        private const uint RID_INPUT = 0x10000003;
        private const uint RIDEV_REMOVE = 0x00000001;
        private const uint RIDEV_INPUTSINK = 0x00000100;

        public const int VK_LBUTTON = 0x01;
        public const int VK_RBUTTON = 0x02;
        public const int VK_XBUTTON1 = 0x05;
        public const int VK_XBUTTON2 = 0x06;

        public const int SM_CXSCREEN = 0;
        public const int SM_CYSCREEN = 1;
        public const int SM_SWAPBUTTON = 23;

        public const int LOGPIXELSX = 88;

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTDEVICE
        {
            public ushort usUsagePage;
            public ushort usUsage;
            public uint dwFlags;
            public IntPtr hwndTarget;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTHEADER
        {
            public uint dwType;
            public uint dwSize;
            public IntPtr hDevice;
            public IntPtr wParam;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] pRawInputDevices, uint uiNumDevices, uint cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputData(IntPtr hRawInput, uint uiCommand, byte[] pData, ref uint pcbSize, uint cbSizeHeader);

        [DllImport("user32.dll")]
        public static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetLayeredWindowAttributes(IntPtr hwnd, out uint crKey, out byte bAlpha, out uint dwFlags);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern IntPtr GetWindowLongPtr32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        public static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : GetWindowLongPtr32(hWnd, nIndex);
        }

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern IntPtr SetWindowLongPtr32(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        public static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
        {
            return IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : SetWindowLongPtr32(hWnd, nIndex, dwNewLong);
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        /// <summary>
        /// Tints the native Win11 DWM title bar & border to follow the app's active accent/header colors.
        /// Fails harmlessly on Windows 10/older builds that don't support caption color attributes.
        /// </summary>
        public static void ApplyWindowTitleBarColors(IntPtr hWnd, byte capR, byte capG, byte capB, byte txtR, byte txtG, byte txtB, bool isDark)
        {
            if (hWnd == IntPtr.Zero) return;
            try
            {
                int darkMode = isDark ? 1 : 0;
                DwmSetWindowAttribute(hWnd, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref darkMode, sizeof(int));
            }
            catch { }
            try
            {
                int captionRef = (capB << 16) | (capG << 8) | capR;
                DwmSetWindowAttribute(hWnd, 35 /* DWMWA_CAPTION_COLOR */, ref captionRef, sizeof(int));
            }
            catch { }
            try
            {
                int textRef = (txtB << 16) | (txtG << 8) | txtR;
                DwmSetWindowAttribute(hWnd, 36 /* DWMWA_TEXT_COLOR */, ref textRef, sizeof(int));
            }
            catch { }
        }

        /// <summary>
        /// Ensures Per-Monitor DPI awareness and disables WPF's legacy DoNotScaleForDpiChanges quirk
        /// when compiled without a TargetFramework assembly attribute on .NET 4.6.2+.
        /// </summary>
        public static void EnablePerMonitorDpiAwareness()
        {
            try
            {
                Type appCtx = Type.GetType("System.AppContext, mscorlib");
                if (appCtx != null)
                {
                    MethodInfo setSwitch = appCtx.GetMethod("SetSwitch", new Type[] { typeof(string), typeof(bool) });
                    if (setSwitch != null)
                    {
                        setSwitch.Invoke(null, new object[] { "Switch.System.Windows.DoNotScaleForDpiChanges", false });
                        setSwitch.Invoke(null, new object[] { "Switch.System.Windows.DoNotUsePresentationDpiCapabilityTier2OrGreater", false });
                    }
                }
            }
            catch { }

            try
            {
                if (GetAwarenessFromDpiAwarenessContext(GetThreadDpiAwarenessContext()) == 2) return;
                if (SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2)) return;
            }
            catch { }

            try
            {
                if (SetProcessDpiAwareness(2) == 0) return;
            }
            catch { }

            try { SetProcessDPIAware(); } catch { }
        }

        public static void MakeClickThrough(IntPtr hWnd)
        {
            IntPtr curExStyle = GetWindowLongPtr(hWnd, GWL_EXSTYLE);
            long newExStyle = curExStyle.ToInt64()
                | WS_EX_TRANSPARENT
                | WS_EX_LAYERED
                | WS_EX_TOOLWINDOW
                | WS_EX_NOACTIVATE;
            SetWindowLongPtr(hWnd, GWL_EXSTYLE, new IntPtr(newExStyle));
        }

        public static bool HasTopMostExStyle(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return false;
            return (GetWindowLongPtr(hWnd, GWL_EXSTYLE).ToInt64() & WS_EX_TOPMOST) != 0;
        }

        public static bool IsCoveredByVisibleWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return false;
            RECT selfRect;
            if (!GetWindowRect(hWnd, out selfRect)) return false;
            if ((selfRect.right - selfRect.left) <= 0 || (selfRect.bottom - selfRect.top) <= 0) return false;

            IntPtr cur = hWnd;
            for (int step = 0; step < 64; step++)
            {
                IntPtr prev = GetWindow(cur, GW_HWNDPREV);
                if (prev == IntPtr.Zero) break;
                cur = prev;

                if (!IsWindowVisible(prev) || IsIconic(prev)) continue;

                // Ignore cloaked Win10/11 system/UWP windows (they report IsWindowVisible=true with full-screen rects)
                try
                {
                    int cloaked = 0;
                    if (DwmGetWindowAttribute(prev, DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0)
                    {
                        continue;
                    }
                }
                catch { }

                long prevEx = GetWindowLongPtr(prev, GWL_EXSTYLE).ToInt64();

                // Ignore transparent click-through HUD/overlay windows (Game Bar / WeGame / GPU / IME overlays)
                // that sit in peer or higher Z-order bands and do not visually occlude the crosshair
                const long transparentOverlayMask = WS_EX_TRANSPARENT | WS_EX_LAYERED;
                if ((prevEx & transparentOverlayMask) == transparentOverlayMask)
                {
                    continue;
                }

                // Ignore zero-opacity layered windows
                if ((prevEx & WS_EX_LAYERED) != 0)
                {
                    uint crKey, lwaFlags;
                    byte bAlpha;
                    if (GetLayeredWindowAttributes(prev, out crKey, out bAlpha, out lwaFlags) &&
                        (lwaFlags & LWA_ALPHA) != 0 && bAlpha == 0)
                    {
                        continue;
                    }
                }

                RECT r;
                if (!GetWindowRect(prev, out r)) continue;
                if ((r.right - r.left) <= 0 || (r.bottom - r.top) <= 0) continue;

                if (!(r.right <= selfRect.left || r.left >= selfRect.right || r.bottom <= selfRect.top || r.top >= selfRect.bottom))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool ForceTopMost(IntPtr hWnd)
        {
            return ForceTopMost(hWnd, false);
        }

        public static bool ForceTopMost(IntPtr hWnd, bool forceReassert)
        {
            if (hWnd == IntPtr.Zero) return false;

            long exStyle = GetWindowLongPtr(hWnd, GWL_EXSTYLE).ToInt64();
            const long requiredClickThrough = WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            bool missingStyle = (exStyle & requiredClickThrough) != requiredClickThrough;
            bool missingTopMost = (exStyle & WS_EX_TOPMOST) == 0;
            bool notVisible = !IsWindowVisible(hWnd);
            bool covered = !forceReassert && !notVisible && IsCoveredByVisibleWindow(hWnd);

            if (!forceReassert && !missingStyle && !missingTopMost && !notVisible && !covered)
            {
                return false;
            }

            if (missingStyle)
            {
                SetWindowLongPtr(hWnd, GWL_EXSTYLE, new IntPtr(exStyle | requiredClickThrough));
            }

            // Never demote via HWND_NOTOPMOST: on Win10/11 DX12 borderless / Independent Flip + elevated games,
            // dropping WS_EX_TOPMOST pushes the overlay behind the game and lets DXGI re-enter DirectFlip.
            SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            return true;
        }

        public static uint GetForegroundProcessId()
        {
            IntPtr fg = GetForegroundWindow();
            return GetWindowProcessId(fg);
        }

        public static uint GetWindowProcessId(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return 0;
            uint pid = 0;
            GetWindowThreadProcessId(hWnd, out pid);
            return pid;
        }

        [ThreadStatic]
        private static byte[] _rawInputBuffer;

        private static readonly uint _rawInputHeaderSize = (uint)Marshal.SizeOf(typeof(RAWINPUTHEADER));
        private static readonly bool _isCurrentProcessElevated = ComputeIsCurrentProcessElevated();
        private static volatile int _cachedSwapButton = -1;

        /// <summary>
        /// Refreshes the cached SM_SWAPBUTTON state (invoked on WM_SETTINGCHANGE or initial read).
        /// </summary>
        public static void RefreshMouseButtonsSwappedCache()
        {
            try
            {
                _cachedSwapButton = GetSystemMetrics(SM_SWAPBUTTON) != 0 ? 1 : 0;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                _cachedSwapButton = 0;
            }
        }

        /// <summary>
        /// Returns whether Windows primary/secondary mouse buttons are swapped (cached, refreshed on WM_SETTINGCHANGE).
        /// </summary>
        public static bool IsMouseButtonsSwapped()
        {
            int v = _cachedSwapButton;
            if (v < 0)
            {
                RefreshMouseButtonsSwappedCache();
                v = _cachedSwapButton;
            }
            return v != 0;
        }

        /// <summary>
        /// Reads logical primary/secondary mouse button state across all detection paths.
        /// GetAsyncKeyState returns physical left/right keys, so it is mapped by SM_SWAPBUTTON
        /// to match WH_MOUSE_LL (which reports logical buttons) and mapped Raw Input.
        /// </summary>
        public static void GetLogicalMouseButtons(out bool primaryDown, out bool secondaryDown)
        {
            bool unusedX1, unusedX2;
            GetLogicalMouseButtons(out primaryDown, out secondaryDown, out unusedX1, out unusedX2);
        }

        public static void GetLogicalMouseButtons(out bool primaryDown, out bool secondaryDown, out bool x1Down, out bool x2Down)
        {
            bool swapped = IsMouseButtonsSwapped();
            bool vk1 = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
            bool vk2 = (GetAsyncKeyState(VK_RBUTTON) & 0x8000) != 0;
            primaryDown = swapped ? vk2 : vk1;
            secondaryDown = swapped ? vk1 : vk2;
            x1Down = (GetAsyncKeyState(VK_XBUTTON1) & 0x8000) != 0;
            x2Down = (GetAsyncKeyState(VK_XBUTTON2) & 0x8000) != 0;
        }

        /// <summary>
        /// Maps Raw Input physical left/right button transition flags to logical primary/secondary buttons.
        /// </summary>
        public static void MapRawMouseButtonFlagsToLogical(
            ushort rawFlags,
            bool swapped,
            out bool primaryDown,
            out bool primaryUp,
            out bool secondaryDown,
            out bool secondaryUp)
        {
            bool u1, u2, u3, u4;
            MapRawMouseButtonFlagsToLogical(rawFlags, swapped,
                out primaryDown, out primaryUp, out secondaryDown, out secondaryUp,
                out u1, out u2, out u3, out u4);
        }

        public static void MapRawMouseButtonFlagsToLogical(
            ushort rawFlags,
            bool swapped,
            out bool primaryDown,
            out bool primaryUp,
            out bool secondaryDown,
            out bool secondaryUp,
            out bool x1Down,
            out bool x1Up,
            out bool x2Down,
            out bool x2Up)
        {
            bool physLDown = (rawFlags & RI_MOUSE_LEFT_BUTTON_DOWN) != 0;
            bool physLUp = (rawFlags & RI_MOUSE_LEFT_BUTTON_UP) != 0;
            bool physRDown = (rawFlags & RI_MOUSE_RIGHT_BUTTON_DOWN) != 0;
            bool physRUp = (rawFlags & RI_MOUSE_RIGHT_BUTTON_UP) != 0;

            if (swapped)
            {
                primaryDown = physRDown;
                primaryUp = physRUp;
                secondaryDown = physLDown;
                secondaryUp = physLUp;
            }
            else
            {
                primaryDown = physLDown;
                primaryUp = physLUp;
                secondaryDown = physRDown;
                secondaryUp = physRUp;
            }

            x1Down = (rawFlags & RI_MOUSE_BUTTON_4_DOWN) != 0;
            x1Up = (rawFlags & RI_MOUSE_BUTTON_4_UP) != 0;
            x2Down = (rawFlags & RI_MOUSE_BUTTON_5_DOWN) != 0;
            x2Up = (rawFlags & RI_MOUSE_BUTTON_5_UP) != 0;
        }

        public static bool RegisterRawMouseSink(IntPtr hwndTarget, bool enable)
        {
            int unusedErr;
            return RegisterRawMouseSink(hwndTarget, enable, out unusedErr);
        }

        public static bool RegisterRawMouseSink(IntPtr hwndTarget, bool enable, out int win32Error)
        {
            win32Error = 0;
            if (hwndTarget == IntPtr.Zero) return false;
            try
            {
                RAWINPUTDEVICE[] rid = new RAWINPUTDEVICE[1];
                rid[0].usUsagePage = 0x01; // Generic Desktop Controls
                rid[0].usUsage = 0x02;     // Mouse
                rid[0].dwFlags = enable ? RIDEV_INPUTSINK : RIDEV_REMOVE;
                rid[0].hwndTarget = enable ? hwndTarget : IntPtr.Zero;
                bool ok = RegisterRawInputDevices(rid, 1, (uint)Marshal.SizeOf(typeof(RAWINPUTDEVICE)));
                if (!ok) win32Error = Marshal.GetLastWin32Error();
                return ok;
            }
            catch
            {
                win32Error = -1;
                return false;
            }
        }

        public static bool TryReadRawMousePacket(IntPtr lParam, out ushort buttonFlags)
        {
            buttonFlags = 0;
            if (lParam == IntPtr.Zero) return false;
            try
            {
                uint minPacketSize = _rawInputHeaderSize + 8;
                if (_rawInputBuffer == null)
                {
                    _rawInputBuffer = new byte[128];
                }

                uint size = (uint)_rawInputBuffer.Length;
                uint copied = GetRawInputData(lParam, RID_INPUT, _rawInputBuffer, ref size, _rawInputHeaderSize);
                if (copied == unchecked((uint)-1))
                {
                    if (Marshal.GetLastWin32Error() != 122) return false; // ERROR_INSUFFICIENT_BUFFER
                    size = 0;
                    if (GetRawInputData(lParam, RID_INPUT, null, ref size, _rawInputHeaderSize) != 0) return false;
                    if (size < minPacketSize || size > 4096) return false;
                    _rawInputBuffer = new byte[size];
                    copied = GetRawInputData(lParam, RID_INPUT, _rawInputBuffer, ref size, _rawInputHeaderSize);
                    if (copied == unchecked((uint)-1) || copied < minPacketSize) return false;
                }
                else if (copied < minPacketSize)
                {
                    return false;
                }

                uint dwType = BitConverter.ToUInt32(_rawInputBuffer, 0);
                if (dwType != RIM_TYPEMOUSE) return false;

                buttonFlags = BitConverter.ToUInt16(_rawInputBuffer, (int)_rawInputHeaderSize + 4);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool TryReadRawMouseButtonFlags(IntPtr lParam, out ushort buttonFlags)
        {
            return TryReadRawMousePacket(lParam, out buttonFlags) && buttonFlags != 0;
        }

        private static bool ComputeIsCurrentProcessElevated()
        {
            try
            {
                using (System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent())
                {
                    if (id == null) return false;
                    System.Security.Principal.WindowsPrincipal wp = new System.Security.Principal.WindowsPrincipal(id);
                    return wp.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool IsCurrentProcessElevated()
        {
            return _isCurrentProcessElevated;
        }

        private static double GetDpiScaleForMonitor(IntPtr hMonitor)
        {
            try
            {
                uint dpiX, dpiY;
                if (hMonitor != IntPtr.Zero &&
                    GetDpiForMonitor(hMonitor, MonitorDpiType.EffectiveDpi, out dpiX, out dpiY) == 0 &&
                    dpiX > 0)
                {
                    return dpiX / 96.0;
                }
            }
            catch { }

            try
            {
                IntPtr hdc = GetDC(IntPtr.Zero);
                if (hdc != IntPtr.Zero)
                {
                    int lp = GetDeviceCaps(hdc, LOGPIXELSX);
                    ReleaseDC(IntPtr.Zero, hdc);
                    if (lp > 0) return lp / 96.0;
                }
            }
            catch { }
            return 1.0;
        }

        private static ScreenMetrics BuildMetricsFromValues(int posX, int posY, int physW, int physH, double scale, string devName, bool isPrimary, int index)
        {
            if (physW <= 0) physW = 1920;
            if (physH <= 0) physH = 1080;
            if (scale <= 0.1) scale = 1.0;

            int percent = (int)Math.Round(scale * 100.0);
            if (Math.Abs(percent - 100) <= 2)
            {
                percent = 100;
                scale = 1.0;
            }

            return new ScreenMetrics
            {
                ScreenX = posX,
                ScreenY = posY,
                PhysicalWidth = physW,
                PhysicalHeight = physH,
                DeviceName = string.IsNullOrEmpty(devName) ? "Primary" : devName,
                IsPrimary = isPrimary,
                MonitorIndex = index,
                DpiScale = scale,
                DpiPercent = percent,
                DipWidth = physW / scale,
                DipHeight = physH / scale
            };
        }

        public static List<ScreenMetrics> GetAllScreenMetrics()
        {
            List<ScreenMetrics> result = new List<ScreenMetrics>();

            try
            {
                List<IntPtr> handles = new List<IntPtr>();
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero,
                    (IntPtr hMon, IntPtr hdc, ref RECT rc, IntPtr data) => { handles.Add(hMon); return true; },
                    IntPtr.Zero);

                foreach (IntPtr hMon in handles)
                {
                    MONITORINFOEX mi = new MONITORINFOEX { cbSize = (uint)Marshal.SizeOf(typeof(MONITORINFOEX)) };
                    if (!GetMonitorInfo(hMon, ref mi)) continue;

                    int physW = mi.rcMonitor.right - mi.rcMonitor.left;
                    int physH = mi.rcMonitor.bottom - mi.rcMonitor.top;
                    int posX = mi.rcMonitor.left;
                    int posY = mi.rcMonitor.top;
                    bool isPrimary = (mi.dwFlags & MONITORINFOF_PRIMARY) != 0;
                    string devName = mi.szDevice;

                    // Cross-check active display mode when DPI virtualization might otherwise apply
                    if (physW <= 0 || physH <= 0)
                    {
                        DEVMODE dm = new DEVMODE { dmSize = (ushort)Marshal.SizeOf(typeof(DEVMODE)) };
                        if (!string.IsNullOrEmpty(devName) && EnumDisplaySettings(devName, ENUM_CURRENT_SETTINGS, ref dm) && dm.dmPelsWidth > 0 && dm.dmPelsHeight > 0)
                        {
                            physW = (int)dm.dmPelsWidth;
                            physH = (int)dm.dmPelsHeight;
                            posX = dm.dmPositionX;
                            posY = dm.dmPositionY;
                        }
                    }

                    double scale = GetDpiScaleForMonitor(hMon);
                    result.Add(BuildMetricsFromValues(posX, posY, physW, physH, scale, devName, isPrimary, 0));
                }
            }
            catch { }

            if (result.Count == 0)
            {
                try
                {
                    var screens = System.Windows.Forms.Screen.AllScreens;
                    if (screens != null && screens.Length > 0)
                    {
                        for (int i = 0; i < screens.Length; i++)
                        {
                            var scr = screens[i];
                            IntPtr hMon = MonitorFromPoint(
                                new POINT { x = scr.Bounds.X + scr.Bounds.Width / 2, y = scr.Bounds.Y + scr.Bounds.Height / 2 },
                                MONITOR_DEFAULTTONEAREST);
                            double scale = GetDpiScaleForMonitor(hMon);
                            result.Add(BuildMetricsFromValues(scr.Bounds.X, scr.Bounds.Y, scr.Bounds.Width, scr.Bounds.Height, scale, scr.DeviceName, scr.Primary, i));
                        }
                    }
                }
                catch { }
            }

            if (result.Count == 0)
            {
                int physW = 0, physH = 0, posX = 0, posY = 0;
                try
                {
                    DEVMODE dm = new DEVMODE { dmSize = (ushort)Marshal.SizeOf(typeof(DEVMODE)) };
                    if (EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref dm) && dm.dmPelsWidth > 0 && dm.dmPelsHeight > 0)
                    {
                        physW = (int)dm.dmPelsWidth;
                        physH = (int)dm.dmPelsHeight;
                        posX = dm.dmPositionX;
                        posY = dm.dmPositionY;
                    }
                }
                catch { }

                if (physW <= 0 || physH <= 0)
                {
                    try { physW = GetSystemMetrics(SM_CXSCREEN); physH = GetSystemMetrics(SM_CYSCREEN); } catch { }
                }
                IntPtr hMon = MonitorFromPoint(new POINT { x = posX, y = posY }, MONITOR_DEFAULTTOPRIMARY);
                result.Add(BuildMetricsFromValues(posX, posY, physW, physH, GetDpiScaleForMonitor(hMon), "Primary", true, 0));
            }

            // Deterministic ordering: Primary monitor is always index 0, then left-to-right, top-to-bottom
            result.Sort((a, b) =>
            {
                if (a.IsPrimary != b.IsPrimary) return a.IsPrimary ? -1 : 1;
                int cmpX = a.ScreenX.CompareTo(b.ScreenX);
                if (cmpX != 0) return cmpX;
                int cmpY = a.ScreenY.CompareTo(b.ScreenY);
                if (cmpY != 0) return cmpY;
                return string.CompareOrdinal(a.DeviceName, b.DeviceName);
            });

            for (int i = 0; i < result.Count; i++)
            {
                result[i].MonitorIndex = i;
            }
            return result;
        }

        public static ScreenMetrics GetPrimaryScreenMetrics(int monitorIndex = 0)
        {
            List<ScreenMetrics> all = GetAllScreenMetrics();
            int idx = (monitorIndex >= 0 && monitorIndex < all.Count) ? monitorIndex : 0;
            return all[idx];
        }
    }

    public class ScreenMetrics
    {
        public int ScreenX { get; set; }
        public int ScreenY { get; set; }
        public int MonitorIndex { get; set; }
        public string DeviceName { get; set; }
        public bool IsPrimary { get; set; }

        public int PhysicalWidth { get; set; }
        public int PhysicalHeight { get; set; }
        public double DpiScale { get; set; }
        public int DpiPercent { get; set; }
        public double DipWidth { get; set; }
        public double DipHeight { get; set; }

        public int PhysicalCenterX { get { return PhysicalWidth / 2; } }
        public int PhysicalCenterY { get { return PhysicalHeight / 2; } }

        public override string ToString()
        {
            if (DpiPercent != 100)
            {
                return string.Format("{0}×{1} (物理) · 缩放 {2}% (逻辑 {3}×{4})",
                    PhysicalWidth, PhysicalHeight, DpiPercent, (int)DipWidth, (int)DipHeight);
            }
            return string.Format("{0}×{1}", PhysicalWidth, PhysicalHeight);
        }
    }
}
