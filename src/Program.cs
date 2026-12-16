using System;
using System.Drawing;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using CrosshairMaster.Models;
using CrosshairMaster.Utils;
using CrosshairMaster.Views;
using Application = System.Windows.Application;

namespace CrosshairMaster
{
    public static class Program
    {
        private static Mutex _singleInstanceMutex;
        private static NotifyIcon _trayIcon;
        private static HotKeyManager _hotKeyManager;
        private static MenuItem _miShowSettings;
        private static MenuItem _miToggle;

        public static bool HasArg(string[] args, params string[] names)
        {
            if (args == null || names == null) return false;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                for (int j = 0; j < names.Length; j++)
                {
                    if (string.Equals(a, names[j], StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            return false;
        }

        public static bool HasMinimizedStartupArg(string[] args)
        {
            return HasArg(args, "--minimized", "--tray", "-minimized");
        }

        private static void ReleaseSingleInstanceMutex()
        {
            Mutex m = _singleInstanceMutex;
            _singleInstanceMutex = null;
            if (m == null) return;
            try { m.ReleaseMutex(); }
            catch (ApplicationException) { }
            catch (ObjectDisposedException) { }
            try { m.Close(); }
            catch (ObjectDisposedException) { }
        }

        public static bool RestartAsAdmin(MainWindow mainWindow)
        {
            return RestartAsAdmin(mainWindow, false, false);
        }

        public static bool RestartAsAdmin(MainWindow mainWindow, bool passElevateTried, bool startMinimized)
        {
            try
            {
                if (mainWindow != null) mainWindow.FlushConfigOnExit();
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                string args = "--restart";
                if (passElevateTried) args += " --elevate-tried";
                if (startMinimized) args += " --minimized";
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = args,
                    UseShellExecute = true,
                    Verb = "runas"
                };
                using (System.Diagnostics.Process proc = System.Diagnostics.Process.Start(psi))
                {
                    if (proc != null)
                    {
                        ReleaseSingleInstanceMutex();
                        if (Application.Current != null)
                        {
                            Application.Current.Shutdown();
                        }
                        return true;
                    }
                }
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // User cancelled UAC prompt
            }
            catch (InvalidOperationException)
            {
            }
            return false;
        }

        [STAThread]
        public static void Main(string[] args)
        {
            bool startMinimized = HasMinimizedStartupArg(args);
            bool waitRestart = HasArg(args, "--restart");
            bool elevateTried = HasArg(args, "--elevate-tried");
            Win32Helper.EnablePerMonitorDpiAwareness();

            bool isNewInstance;
            string mutexName = "ScreenCrosshair_" + AppConfig.AppVersion + "_SingleInstance_Mutex";
            _singleInstanceMutex = new Mutex(true, mutexName, out isNewInstance);
            if (!isNewInstance && waitRestart)
            {
                for (int w = 0; w < 60; w++)
                {
                    Thread.Sleep(50);
                    try { _singleInstanceMutex.Close(); }
                    catch (ObjectDisposedException) { }
                    _singleInstanceMutex = new Mutex(true, mutexName, out isNewInstance);
                    if (isNewInstance) break;
                }
            }
            if (!isNewInstance)
            {
                string settingsHk, toggleHk;
                AppConfig.ReadHotKeyNamesOrDefault(out settingsHk, out toggleHk);
                System.Windows.MessageBox.Show(
                    string.Format("ScreenCrosshair 已在运行中。\n快捷键：{0} 呼出面板，{1} 开关准星。",
                        settingsHk, toggleHk),
                    "ScreenCrosshair " + AppConfig.AppVersion,
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            AppConfig config = AppConfig.Load();
            if (config.AutoElevateOnStart &&
                !Win32Helper.IsCurrentProcessElevated() &&
                !elevateTried &&
                !startMinimized)
            {
                if (RestartAsAdmin(null, true, false))
                {
                    return;
                }
            }

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            // Keep _isOverlayActive=false until HWND is created so no hooks or redundant redraws run before Show()
            OverlayWindow overlayWindow = new OverlayWindow(false);
            overlayWindow.TargetMonitorIndex = config.TargetMonitorIndex;
            overlayWindow.AutoRefreshEnabled = config.AutoRefreshOnResolutionChange;
            overlayWindow.AllowLegacyLowLevelHook = config.EnableLegacyLowLevelMouseHook;
            overlayWindow.RightMouseHideToggleMode = config.RightMouseHideToggleMode;
            overlayWindow.SetLayers(config.Layers);

            if (config.OverlayEnabled)
            {
                overlayWindow.SetOverlayActive(true);
            }
            else
            {
                new WindowInteropHelper(overlayWindow).EnsureHandle();
                overlayWindow.SetOverlayActive(false);
            }

            MainWindow mainWindow = new MainWindow(config, overlayWindow);

            SetupTrayIcon(app, mainWindow);

            try
            {
                IntPtr mainHwnd = new WindowInteropHelper(mainWindow).EnsureHandle();
                _hotKeyManager = new HotKeyManager(mainHwnd);
                _hotKeyManager.OnToggleOverlay += () => mainWindow.ToggleOverlay();
                _hotKeyManager.OnToggleSettings += () =>
                {
                    if (mainWindow.IsVisible) mainWindow.HideWindowAnimated();
                    else mainWindow.ShowWindowAnimated();
                };
                mainWindow.SetHotKeyManager(_hotKeyManager, true);
            }
            catch (System.ComponentModel.Win32Exception) { }
            catch (InvalidOperationException) { }

            if (!startMinimized)
            {
                System.Windows.Media.Color? splashAccent = null;
                System.Windows.Media.Color parsedColor;
                if (!string.IsNullOrEmpty(config.ThemeAccentHex) &&
                    CrosshairRenderer.TryParseHexColor(config.ThemeAccentHex, out parsedColor))
                {
                    splashAccent = parsedColor;
                }

                StartupWindow startup = new StartupWindow(splashAccent);
                startup.OnAnimationCompleted += () => mainWindow.ShowWindowAnimated();
                startup.Show();
            }

            app.Exit += (s, e) =>
            {
                mainWindow.FlushConfigOnExit();
                if (_hotKeyManager != null) _hotKeyManager.Dispose();
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
                ReleaseSingleInstanceMutex();
            };

            app.Run();
        }

        public static void UpdateTrayHotKeyText(string toggleKeyName, string settingsKeyName)
        {
            string tName = string.IsNullOrEmpty(toggleKeyName) ? "F8" : toggleKeyName;
            string sName = string.IsNullOrEmpty(settingsKeyName) ? "F10" : settingsKeyName;
            if (_trayIcon != null)
            {
                string tip = string.Format("ScreenCrosshair {0} (按 {1} 呼出)", AppConfig.AppVersion, sName);
                _trayIcon.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
            }
            if (_miShowSettings != null)
            {
                _miShowSettings.Text = string.Format("显示面板 ({0})", sName);
            }
            if (_miToggle != null)
            {
                _miToggle.Text = string.Format("开启/隐藏准星 ({0})", tName);
            }
        }

        private static void SetupTrayIcon(Application app, MainWindow mainWin)
        {
            _trayIcon = new NotifyIcon();

            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                using (Icon sysIcon = Icon.ExtractAssociatedIcon(exePath))
                {
                    if (sysIcon != null)
                    {
                        _trayIcon.Icon = (Icon)sysIcon.Clone();
                    }
                }
            }
            catch { }

            if (_trayIcon.Icon == null)
            {
                using (Bitmap bmp = new Bitmap(32, 32))
                {
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.Transparent);
                        using (Pen greenPen = new Pen(Color.Lime, 3))
                        {
                            g.DrawLine(greenPen, 2, 16, 30, 16);
                            g.DrawLine(greenPen, 16, 2, 16, 30);
                        }
                        using (SolidBrush redDot = new SolidBrush(Color.Red))
                        {
                            g.FillEllipse(redDot, 13, 13, 6, 6);
                        }
                    }
                    IntPtr hIcon = bmp.GetHicon();
                    try
                    {
                        using (Icon icon = Icon.FromHandle(hIcon))
                        {
                            _trayIcon.Icon = (Icon)icon.Clone();
                        }
                    }
                    finally
                    {
                        Win32Helper.DestroyIcon(hIcon);
                    }
                }
            }

            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += (s, e) => mainWin.ShowWindowAnimated();

            ContextMenu menu = new ContextMenu();
            _miShowSettings = new MenuItem("", (s, e) => mainWin.ShowWindowAnimated());
            _miToggle = new MenuItem("", (s, e) => mainWin.ToggleOverlay());
            MenuItem miRefreshRes = new MenuItem("刷新分辨率", (s, e) => mainWin.CheckAndRefreshResolution(true));
            MenuItem miSep = new MenuItem("-");
            MenuItem miExit = new MenuItem("退出", (s, e) =>
            {
                mainWin.FlushConfigOnExit();
                app.Shutdown();
            });

            menu.MenuItems.Add(_miShowSettings);
            menu.MenuItems.Add(_miToggle);
            menu.MenuItems.Add(miRefreshRes);
            menu.MenuItems.Add(miSep);
            menu.MenuItems.Add(miExit);

            _trayIcon.ContextMenu = menu;
            AppConfig curCfg = mainWin.CurrentConfig;
            UpdateTrayHotKeyText(curCfg != null ? curCfg.ToggleHotKeyName : "F8", curCfg != null ? curCfg.SettingsHotKeyName : "F10");
        }
    }
}
