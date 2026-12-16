using System;
using System.Windows.Interop;

namespace CrosshairMaster.Utils
{
    public class HotKeyManager : IDisposable
    {
        public const int HOTKEY_ID_OVERLAY = 9001;
        public const int HOTKEY_ID_SETTINGS = 9002;

        public const int MOD_ALT = 0x0001;
        public const int MOD_CONTROL = 0x0002;
        public const int MOD_SHIFT = 0x0004;
        public const int MOD_WIN = 0x0008;

        private IntPtr _hWnd;
        private HwndSource _source;

        public event Action OnToggleOverlay;
        public event Action OnToggleSettings;

        public bool LastOverlayRegistered { get; private set; }
        public bool LastSettingsRegistered { get; private set; }

        public HotKeyManager(IntPtr hWnd)
        {
            _hWnd = hWnd;
            LastOverlayRegistered = true;
            LastSettingsRegistered = true;
            _source = HwndSource.FromHwnd(hWnd);
            if (_source != null)
            {
                _source.AddHook(HwndHook);
            }
        }

        public bool Register(int overlayVK, int overlayMod, int settingsVK, int settingsMod)
        {
            Unregister();
            LastOverlayRegistered = overlayVK <= 0 || Win32Helper.RegisterHotKey(_hWnd, HOTKEY_ID_OVERLAY, (uint)overlayMod, (uint)overlayVK);
            LastSettingsRegistered = settingsVK <= 0 || Win32Helper.RegisterHotKey(_hWnd, HOTKEY_ID_SETTINGS, (uint)settingsMod, (uint)settingsVK);
            return LastOverlayRegistered && LastSettingsRegistered;
        }

        public void Unregister()
        {
            if (_hWnd != IntPtr.Zero)
            {
                Win32Helper.UnregisterHotKey(_hWnd, HOTKEY_ID_OVERLAY);
                Win32Helper.UnregisterHotKey(_hWnd, HOTKEY_ID_SETTINGS);
            }
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Win32Helper.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_ID_OVERLAY)
                {
                    if (OnToggleOverlay != null)
                    {
                        OnToggleOverlay();
                    }
                    handled = true;
                }
                else if (id == HOTKEY_ID_SETTINGS)
                {
                    if (OnToggleSettings != null)
                    {
                        OnToggleSettings();
                    }
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            Unregister();
            if (_source != null)
            {
                _source.RemoveHook(HwndHook);
                _source = null;
            }
        }
    }
}
