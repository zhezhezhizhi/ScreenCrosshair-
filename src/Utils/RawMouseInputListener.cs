using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace CrosshairMaster.Utils
{
    /// <summary>
    /// Dedicated background thread hosting a native Win32 HWND_MESSAGE window for RIDEV_INPUTSINK raw mouse events.
    /// High-polling mouse movement packets (1000Hz-8000Hz) with zero button flags are dropped immediately with zero
    /// managed heap allocation so they never wake or stall the WPF UI / SoftwareOnly rendering thread.
    /// </summary>
    public sealed class RawMouseInputListener : IDisposable
    {
        private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WNDCLASSEX
        {
            public uint cbSize;
            public uint style;
            public WndProcDelegate lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            public string lpszMenuName;
            public string lpszClassName;
            public IntPtr hIconSm;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public Win32Helper.POINT pt;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern ushort RegisterClassEx(ref WNDCLASSEX lpwcx);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterClass(string lpClassName, IntPtr hInstance);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateWindowEx(
            uint dwExStyle, string lpClassName, string lpWindowName, uint dwStyle,
            int x, int y, int nWidth, int nHeight,
            IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr DefWindowProc(IntPtr hWnd, uint uMsg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr DispatchMessage(ref MSG lpMsg);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PostThreadMessage(uint idThread, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern void PostQuitMessage(int nExitCode);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        private readonly object _lifecycleLock = new object();
        private Thread _thread;
        private volatile IntPtr _hwnd = IntPtr.Zero;
        private volatile uint _nativeThreadId = 0;
        private volatile bool _isRunning = false;
        private volatile bool _isRegistered = false;
        private volatile int _lastWin32Error = 0;
        private volatile string _lastErrorDetail = "";
        private long _anyPacketCount = 0;
        private long _buttonPacketCount = 0;

        public event Action<ushort> OnButtonFlags;

        public bool IsRunning { get { return _isRunning; } }
        public bool IsRegistered { get { return _isRegistered; } }
        public int LastWin32Error { get { return _lastWin32Error; } }
        public string LastErrorDetail { get { return _lastErrorDetail ?? ""; } }
        public long AnyPacketCount { get { return Interlocked.Read(ref _anyPacketCount); } }
        public long ButtonPacketCount { get { return Interlocked.Read(ref _buttonPacketCount); } }
        public IntPtr WindowHandle { get { return _hwnd; } }

        public bool Start()
        {
            lock (_lifecycleLock)
            {
                if (_isRunning && _isRegistered && _hwnd != IntPtr.Zero)
                {
                    return true;
                }

                // Tear down any previous failed/stale run before retrying
                if (_thread != null)
                {
                    StopCoreNoLock();
                }

                _lastWin32Error = 0;
                _lastErrorDetail = "";
                using (ManualResetEventSlim ready = new ManualResetEventSlim(false))
                {
                    Thread worker = new Thread(() => RunMessageLoop(ready));
                    worker.IsBackground = true;
                    worker.Name = "CrosshairMaster.RawMouseInput";
                    _thread = worker;
                    worker.Start();
                    ready.Wait(2000);
                }

                if (!_isRegistered)
                {
                    StopCoreNoLock();
                    return false;
                }
                return true;
            }
        }

        public void Stop()
        {
            lock (_lifecycleLock)
            {
                StopCoreNoLock();
            }
        }

        private void StopCoreNoLock()
        {
            Thread worker = _thread;
            IntPtr h = _hwnd;
            uint tid = _nativeThreadId;

            if (h != IntPtr.Zero)
            {
                PostMessage(h, Win32Helper.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            }
            else if (tid != 0)
            {
                PostThreadMessage(tid, Win32Helper.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
            }

            if (worker != null && worker.IsAlive)
            {
                if (!worker.Join(600) && tid != 0)
                {
                    PostThreadMessage(tid, Win32Helper.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
                    worker.Join(1400);
                }
            }

            _thread = null;
            _hwnd = IntPtr.Zero;
            _nativeThreadId = 0;
            _isRunning = false;
            _isRegistered = false;
        }

        private void RunMessageLoop(ManualResetEventSlim ready)
        {
            IntPtr hInstance = Win32Helper.GetModuleHandle(null);
            string className = "ScreenCrosshair_RawMouse_" + Guid.NewGuid().ToString("N");
            WndProcDelegate wndProc = BackgroundWndProc; // keep delegate alive on thread stack for full lifetime
            ushort classAtom = 0;
            IntPtr hwnd = IntPtr.Zero;
            bool registered = false;

            try
            {
                _nativeThreadId = GetCurrentThreadId();

                WNDCLASSEX wc = new WNDCLASSEX
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(WNDCLASSEX)),
                    lpfnWndProc = wndProc,
                    hInstance = hInstance,
                    lpszClassName = className
                };
                classAtom = RegisterClassEx(ref wc);
                if (classAtom == 0)
                {
                    _lastWin32Error = Marshal.GetLastWin32Error();
                    _lastErrorDetail = "RegisterClassEx failed (" + _lastWin32Error + ")";
                    ready.Set();
                    return;
                }

                hwnd = CreateWindowEx(
                    0, className, "", 0,
                    0, 0, 0, 0,
                    Win32Helper.HWND_MESSAGE, IntPtr.Zero, hInstance, IntPtr.Zero);
                if (hwnd == IntPtr.Zero)
                {
                    _lastWin32Error = Marshal.GetLastWin32Error();
                    _lastErrorDetail = "CreateWindowEx(HWND_MESSAGE) failed (" + _lastWin32Error + ")";
                    ready.Set();
                    return;
                }

                _hwnd = hwnd;

                int regErr;
                registered = Win32Helper.RegisterRawMouseSink(hwnd, true, out regErr);
                _isRegistered = registered;
                if (!registered)
                {
                    _lastWin32Error = regErr;
                    _lastErrorDetail = "RegisterRawInputDevices failed (err=" + regErr + ")";
                    ready.Set();
                    return;
                }

                Win32Helper.RefreshMouseButtonsSwappedCache();
                _isRunning = true;
                ready.Set();

                MSG msg;
                while (GetMessage(out msg, IntPtr.Zero, 0, 0) > 0)
                {
                    DispatchMessage(ref msg);
                }
            }
            catch (Exception ex)
            {
                _lastErrorDetail = ex.Message;
                try { ready.Set(); } catch { }
            }
            finally
            {
                _isRunning = false;
                _isRegistered = false;
                if (registered && hwnd != IntPtr.Zero)
                {
                    int unused;
                    Win32Helper.RegisterRawMouseSink(hwnd, false, out unused);
                }
                if (hwnd != IntPtr.Zero && _hwnd != IntPtr.Zero)
                {
                    DestroyWindow(hwnd);
                }
                _hwnd = IntPtr.Zero;
                _nativeThreadId = 0;
                if (classAtom != 0)
                {
                    UnregisterClass(className, hInstance);
                }
                GC.KeepAlive(wndProc);
            }
        }

        private IntPtr BackgroundWndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            if (msg == Win32Helper.WM_INPUT)
            {
                ushort btnFlags;
                if (Win32Helper.TryReadRawMousePacket(lParam, out btnFlags))
                {
                    Interlocked.Increment(ref _anyPacketCount);
                    ushort tracked = (ushort)(btnFlags & Win32Helper.RI_MOUSE_ANY_TRACKED_BUTTON);
                    if (tracked != 0)
                    {
                        Interlocked.Increment(ref _buttonPacketCount);
                        Action<ushort> handler = OnButtonFlags;
                        if (handler != null)
                        {
                            handler(tracked);
                        }
                    }
                }
                return DefWindowProc(hWnd, msg, wParam, lParam);
            }
            if (msg == Win32Helper.WM_CLOSE)
            {
                _hwnd = IntPtr.Zero;
                DestroyWindow(hWnd);
                return IntPtr.Zero;
            }
            if (msg == Win32Helper.WM_DESTROY)
            {
                _hwnd = IntPtr.Zero;
                PostQuitMessage(0);
                return IntPtr.Zero;
            }
            if (msg == Win32Helper.WM_SETTINGCHANGE)
            {
                Win32Helper.RefreshMouseButtonsSwappedCache();
            }
            return DefWindowProc(hWnd, msg, wParam, lParam);
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
