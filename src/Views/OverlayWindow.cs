using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using CrosshairMaster.Models;
using CrosshairMaster.Utils;

namespace CrosshairMaster.Views
{
    public class OverlayWindow : Window
    {
        private sealed class LayerVisualSlot
        {
            public CrosshairLayer Layer;
            public Canvas Container;
            public TranslateTransform OffsetTransform;
        }

        private readonly Canvas _canvas;
        private readonly Canvas _calibrationCanvas;
        private readonly List<LayerVisualSlot> _layerSlots = new List<LayerVisualSlot>();

        private DispatcherTimer _topmostTimer;
        private int _pollCounter = 0;
        private List<CrosshairLayer> _layers = new List<CrosshairLayer>();
        private bool _isOverlayActive = false;

        // Screen Resolution & Auto Centering State
        public bool AutoRefreshEnabled { get; set; }
        public int TargetMonitorIndex { get; set; }
        public event Action<ScreenMetrics> OnResolutionChanged;

        private ScreenMetrics _cachedMetrics;
        private int _lastTrackedPhysicalW = 0;
        private int _lastTrackedPhysicalH = 0;
        private int _lastTrackedDpiPercent = 0;
        private int _lastTrackedScreenX = 0;
        private int _lastTrackedScreenY = 0;
        private double _lastTrackedWpfScale = 0;
        private int _targetWinX = 0;
        private int _targetWinY = 0;
        private int _targetWinW = 0;
        private int _targetWinH = 0;
        private double _renderedOriginCx = 0.0;
        private double _renderedOriginCy = 0.0;
        private bool _hasRenderedOrigin = false;
        private bool _isUpdatingBounds = false;
        private bool _isHookRegistered = false;
        private static readonly int[] SettleStageIntervalsMs = new int[] { 450, 650, 1100, 1300 };
        private DispatcherTimer _settleTimer;
        private int _settleStageIndex = 0;

        // Foreground Z-order recovery hook & PID tracker
        private IntPtr _fgWinEventHook = IntPtr.Zero;
        private Win32Helper.WinEventDelegate _fgWinEventProc;
        private DispatcherTimer _fgRecheckTimer;
        private int _fgRecheckStage = 0;
        private uint _lastForegroundPid = 0;
        private long _lastFgSwitchTimestamp = 0;

        // Mouse Hold Hiding State (Background RawMouseInputListener + optional legacy WH_MOUSE_LL + GetAsyncKeyState reconciler)
        private readonly object _mouseStateLock = new object();
        private DispatcherTimer _mousePollingTimer;
        private RawMouseInputListener _rawListener;
        private IntPtr _llMouseHook = IntPtr.Zero;
        private Win32Helper.LowLevelMouseProc _llMouseProc;
        private bool _hookLDown = false;
        private bool _hookRDown = false;
        private bool _hookX1Down = false;
        private bool _hookX2Down = false;
        private int _hookMissTicksL = 0;
        private int _hookMissTicksR = 0;
        private int _hookMissTicksX1 = 0;
        private int _hookMissTicksX2 = 0;
        private bool _lastLDown = false;
        private bool _lastRDown = false;
        private bool _lastX1Down = false;
        private bool _lastX2Down = false;
        private int _mouseVisUpdatePending = 0;
        private bool _sawPollAgreeL = false;
        private bool _sawPollAgreeR = false;
        private bool _sawPollAgreeX1 = false;
        private bool _sawPollAgreeX2 = false;
        private bool _lastDownFromRawL = false;
        private bool _lastDownFromRawR = false;
        private bool _lastDownFromRawX1 = false;
        private bool _lastDownFromRawX2 = false;
        private uint _downFgPidL = 0;
        private uint _downFgPidR = 0;
        private uint _downFgPidX1 = 0;
        private uint _downFgPidX2 = 0;
        private long _downTsL = 0;
        private long _downTsR = 0;
        private long _downTsX1 = 0;
        private long _downTsX2 = 0;
        private long _downAnyPktL = 0;
        private long _downAnyPktR = 0;
        private long _downAnyPktX1 = 0;
        private long _downAnyPktX2 = 0;
        private bool _rightMouseHideToggleMode = false;
        private bool _rightToggleHidden = false;
        private bool _prevPollRForToggle = false;
        private string _lastRightToggleSource = "";
        private long _lastRightToggleTimestamp = 0;
        private string _lastEventSource = "未触发";
        private bool _pollFilteredSuspected = false;
        private int _rawNoPollStreak = 0;
        public bool AllowLegacyLowLevelHook { get; set; }

        // Screen Calibration / Dragging State
        private bool _isCalibrationMode = false;
        private CrosshairLayer _calibrationLayer;
        private Action _onOffsetChangedCallback;
        private Action _onCalibrationFinishedCallback;

        private Border _calibrationAnchor;
        private Border _calibrationTopHud;
        private bool _isDraggingAnchor = false;
        private Point _anchorDragStartMouse;
        private double _anchorDragStartOffsetX;
        private double _anchorDragStartOffsetY;

        public OverlayWindow() : this(false)
        {
        }

        public OverlayWindow(bool initiallyActive)
        {
            _isOverlayActive = initiallyActive;
            AutoRefreshEnabled = true;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            IsHitTestVisible = false;
            SnapsToDevicePixels = false;
            UseLayoutRounding = false;

            Grid root = new Grid();
            _canvas = new Canvas
            {
                Background = Brushes.Transparent,
                IsHitTestVisible = false,
                SnapsToDevicePixels = false,
                UseLayoutRounding = false
            };
            root.Children.Add(_canvas);

            _calibrationCanvas = new Canvas
            {
                Background = Brushes.Transparent,
                IsHitTestVisible = false,
                SnapsToDevicePixels = false,
                UseLayoutRounding = false
            };
            root.Children.Add(_calibrationCanvas);

            Content = root;

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            SizeChanged += (s, e) => { if (!_isUpdatingBounds) Redraw(); };
            KeyDown += OnOverlayKeyDown;
        }

        public bool IsCalibrationMode { get { return _isCalibrationMode; } }
        public bool IsCompactMode { get { return !_isCalibrationMode; } }
        public bool IsLowLevelHookActive { get { return _llMouseHook != IntPtr.Zero; } }
        public bool IsRawMouseActive { get { return _rawListener != null && _rawListener.IsRegistered; } }
        public bool IsMouseHideTrackingActive { get { return NeedsMouseHideTracking() && _isOverlayActive; } }
        public int LastRawInputError { get { return _rawListener != null ? _rawListener.LastWin32Error : 0; } }
        public long RawMousePacketCount { get { return _rawListener != null ? _rawListener.ButtonPacketCount : 0; } }
        public bool IsRightToggleHidden { get { lock (_mouseStateLock) { return _rightToggleHidden; } } }
        public bool IsPollFilteredSuspected { get { lock (_mouseStateLock) { return _pollFilteredSuspected; } } }

        public bool RightMouseHideToggleMode
        {
            get { lock (_mouseStateLock) { return _rightMouseHideToggleMode; } }
            set { SetRightMouseHideToggleMode(value); }
        }

        public void SetRightMouseHideToggleMode(bool enabled)
        {
            bool changed = false;
            lock (_mouseStateLock)
            {
                if (_rightMouseHideToggleMode != enabled)
                {
                    _rightMouseHideToggleMode = enabled;
                    changed = true;
                }
                if (_rightToggleHidden)
                {
                    _rightToggleHidden = false;
                    changed = true;
                }
            }
            if (changed) UpdateLayerMouseVisibility();
        }

        public void SetAllowLegacyLowLevelHook(bool allow)
        {
            if (AllowLegacyLowLevelHook == allow) return;
            AllowLegacyLowLevelHook = allow;
            UpdateMouseHideTimerState();
        }

        public RenderMode? GetActiveRenderMode()
        {
            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            if (hWnd == IntPtr.Zero) return null;
            HwndSource source = HwndSource.FromHwnd(hWnd);
            if (source == null || source.CompositionTarget == null) return null;
            return source.CompositionTarget.RenderMode;
        }

        public string GetMouseHideDiagnosticText()
        {
            bool isAdmin = Win32Helper.IsCurrentProcessElevated();
            string privStr = isAdmin ? "管理员" : "普通用户(高权限游戏建议提权)";
            string rightModeStr;
            string lastSrc;
            bool pollFiltered;
            lock (_mouseStateLock)
            {
                rightModeStr = _rightMouseHideToggleMode
                    ? (_rightToggleHidden ? "切换开镜(当前隐藏)" : "切换开镜(当前显示)")
                    : "按住隐藏";
                lastSrc = _lastEventSource;
                pollFiltered = _pollFilteredSuspected;
            }

            if (!NeedsMouseHideTracking() || !_isOverlayActive)
            {
                return string.Format("权限: {0} | 状态: 未启用按键隐藏（零监听） | 右键模式: {1}", privStr, rightModeStr);
            }

            string rawStr;
            if (_rawListener != null && _rawListener.IsRegistered)
            {
                rawStr = string.Format("RawInput 后台正常(已收 {0} 包)", _rawListener.ButtonPacketCount);
            }
            else if (_rawListener != null && _rawListener.LastWin32Error != 0)
            {
                rawStr = string.Format("RawInput 注册失败(Win32={0})", _rawListener.LastWin32Error);
            }
            else
            {
                rawStr = "RawInput 未就绪";
            }

            string hookStr = _llMouseHook != IntPtr.Zero ? " + WH_MOUSE_LL" : "";
            string filterNote = pollFiltered ? " | GetAsyncKeyState 疑似被过滤(已由 RawInput 维持)" : "";
            return string.Format("权限: {0} | {1}{2} | 最近来源: {3} | 右键: {4}{5}",
                privStr, rawStr, hookStr, lastSrc, rightModeStr, filterNote);
        }

        public string GetDiagnosticSummary()
        {
            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            bool hasTopMost = Win32Helper.HasTopMostExStyle(hWnd);
            RenderMode? rm = GetActiveRenderMode();
            string privStr = Win32Helper.IsCurrentProcessElevated() ? "管理员" : "普通权限";
            string modeStr = _isCalibrationMode ? "校准全屏" : string.Format("紧凑小窗 ({0}×{1} px)", _targetWinW, _targetWinH);
            string topStr = (hWnd == IntPtr.Zero) ? "未创建句柄" : (hasTopMost ? "WS_EX_TOPMOST 正常" : "WS_EX_TOPMOST 待恢复");
            string renderStr = rm.HasValue ? rm.Value.ToString() : "SoftwareOnly(待初始化)";

            string mouseStr;
            if (!NeedsMouseHideTracking() || !_isOverlayActive)
            {
                mouseStr = "安全极简模式 (零钩子 / 零监听)";
            }
            else
            {
                string rawPart;
                if (_rawListener != null && _rawListener.IsRegistered)
                {
                    rawPart = string.Format("Raw Input 后台线程 ({0} 包)", _rawListener.ButtonPacketCount);
                }
                else if (_rawListener != null && _rawListener.LastWin32Error != 0)
                {
                    rawPart = string.Format("Raw Input 失败(Win32={0})", _rawListener.LastWin32Error);
                }
                else
                {
                    rawPart = "Raw Input 未注册";
                }
                mouseStr = (_llMouseHook != IntPtr.Zero)
                    ? (rawPart + " + WH_MOUSE_LL")
                    : (rawPart + " (无全局钩子)");
            }

            string lastSrc;
            bool pollFiltered;
            bool toggleMode;
            lock (_mouseStateLock)
            {
                lastSrc = _lastEventSource;
                pollFiltered = _pollFilteredSuspected;
                toggleMode = _rightMouseHideToggleMode;
            }
            string extraLine = string.Format("权限: {0}  |  右键: {1}  |  最近触发: {2}{3}",
                privStr,
                toggleMode ? "点击切换开镜" : "按住隐藏",
                lastSrc,
                pollFiltered ? "  |  GetAsyncKeyState疑似被过滤" : "");
            if (!string.IsNullOrEmpty(AppConfig.LastSaveError))
            {
                extraLine += "\n配置保存异常: " + AppConfig.LastSaveError;
            }

            return string.Format("Overlay 模式: {0}  |  置顶: {1}\n渲染通道: {2}  |  按键检测: {3}\n{4}",
                modeStr, topStr, renderStr, mouseStr, extraLine);
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            if (hWnd == IntPtr.Zero) return;

            Win32Helper.MakeClickThrough(hWnd);
            HwndSource source = HwndSource.FromHwnd(hWnd);
            if (source != null)
            {
                if (source.CompositionTarget != null)
                {
                    // Avoid D3D9Ex surface loss on DX12 fullscreen transitions/HDR switches & zero GPU contention
                    source.CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
                }
                if (!_isHookRegistered)
                {
                    source.AddHook(WndProc);
                    _isHookRegistered = true;
                }
            }

            try
            {
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            }
            catch { }

            if (_fgWinEventHook == IntPtr.Zero)
            {
                if (_fgWinEventProc == null) _fgWinEventProc = OnForegroundWinEvent;
                _fgWinEventHook = Win32Helper.SetWinEventHook(
                    Win32Helper.EVENT_SYSTEM_FOREGROUND,
                    Win32Helper.EVENT_SYSTEM_FOREGROUND,
                    IntPtr.Zero,
                    _fgWinEventProc,
                    0,
                    0,
                    Win32Helper.WINEVENT_OUTOFCONTEXT | Win32Helper.WINEVENT_SKIPOWNPROCESS);
            }
            _lastForegroundPid = Win32Helper.GetForegroundProcessId();
            Win32Helper.RefreshMouseButtonsSwappedCache();

            ScreenMetrics m = Win32Helper.GetPrimaryScreenMetrics(TargetMonitorIndex);
            ApplyMonitorBounds(m, _isOverlayActive || _isCalibrationMode);
            if (_isOverlayActive && NeedsMouseHideTracking())
            {
                EnsureMouseDetectionActive();
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ScreenMetrics m = Win32Helper.GetPrimaryScreenMetrics(TargetMonitorIndex);
            ApplyMonitorBounds(m, _isOverlayActive || _isCalibrationMode);

            if (_topmostTimer == null)
            {
                _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.0) };
                _topmostTimer.Tick += (s, ev) =>
                {
                    if (_isOverlayActive && Visibility == Visibility.Visible && !_isCalibrationMode)
                    {
                        IntPtr handle = new WindowInteropHelper(this).Handle;
                        if (handle != IntPtr.Zero)
                        {
                            Win32Helper.ForceTopMost(handle);
                        }
                    }

                    // Secondary fallback polling every ~4s (WM_DISPLAYCHANGE / SystemEvents handle instant changes)
                    _pollCounter++;
                    if (_pollCounter >= 2)
                    {
                        _pollCounter = 0;
                        CheckResolutionPolling();
                    }
                };
            }
            if (_isOverlayActive || _isCalibrationMode)
            {
                if (!_topmostTimer.IsEnabled) _topmostTimer.Start();
            }
            else if (_topmostTimer.IsEnabled)
            {
                _topmostTimer.Stop();
            }

            if (_isOverlayActive)
            {
                Redraw();
                UpdateMouseHideTimerState();
                PlayActivationAnimation();
            }
            else
            {
                UpdateMouseHideTimerState();
            }
        }

        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);
            if (AutoRefreshEnabled)
            {
                TriggerResolutionRefreshSequence();
            }
        }

        private void GetActualWpfScale(IntPtr hWnd, double fallbackScale, out double scaleX, out double scaleY)
        {
            scaleX = fallbackScale > 0.1 ? fallbackScale : 1.0;
            scaleY = scaleX;
            if (hWnd == IntPtr.Zero) return;
            try
            {
                HwndSource hs = HwndSource.FromHwnd(hWnd);
                if (hs != null && hs.CompositionTarget != null)
                {
                    Matrix ttd = hs.CompositionTarget.TransformToDevice;
                    if (ttd.M11 > 0.1 && ttd.M22 > 0.1)
                    {
                        scaleX = ttd.M11;
                        scaleY = ttd.M22;
                    }
                }
            }
            catch { }
        }

        private const double CompactHysteresisDip = 24.0;

        private bool TryComputeLayersPhysicalBounds(
            ScreenMetrics m,
            double wpfScaleX,
            double wpfScaleY,
            double extraMarginDip,
            out int outLeft,
            out int outTop,
            out int outRight,
            out int outBottom)
        {
            double minX = 0.0, maxX = 0.0, minY = 0.0, maxY = 0.0;
            bool hasEnabled = false;
            if (_layers != null)
            {
                foreach (CrosshairLayer l in _layers)
                {
                    if (l == null || !l.Enabled) continue;
                    double extent = CrosshairRenderer.EstimateLayerHalfExtentDip(l);
                    double pad = Math.Max(10.0, extent * 0.14 + 8.0) + extraMarginDip;
                    double r = extent + pad;
                    double ox = CrosshairLayer.ClampOffset(l.OffsetX);
                    double oy = CrosshairLayer.ClampOffset(l.OffsetY);

                    double lx0 = ox - r, lx1 = ox + r;
                    double ly0 = oy - r, ly1 = oy + r;
                    if (!hasEnabled)
                    {
                        minX = lx0; maxX = lx1;
                        minY = ly0; maxY = ly1;
                        hasEnabled = true;
                    }
                    else
                    {
                        if (lx0 < minX) minX = lx0;
                        if (lx1 > maxX) maxX = lx1;
                        if (ly0 < minY) minY = ly0;
                        if (ly1 > maxY) maxY = ly1;
                    }
                }
            }

            if (!hasEnabled)
            {
                minX = -32.0; maxX = 32.0;
                minY = -32.0; maxY = 32.0;
            }

            double sx = wpfScaleX > 0.1 ? wpfScaleX : 1.0;
            double sy = wpfScaleY > 0.1 ? wpfScaleY : 1.0;
            double physCenterX = m.ScreenX + m.PhysicalWidth / 2.0;
            double physCenterY = m.ScreenY + m.PhysicalHeight / 2.0;

            outLeft = (int)Math.Floor(physCenterX + minX * sx);
            outRight = (int)Math.Ceiling(physCenterX + maxX * sx);
            outTop = (int)Math.Floor(physCenterY + minY * sy);
            outBottom = (int)Math.Ceiling(physCenterY + maxY * sy);
            return hasEnabled;
        }

        internal void ComputeTargetPhysicalRect(
            ScreenMetrics m,
            double wpfScaleX,
            double wpfScaleY,
            out int outX,
            out int outY,
            out int outW,
            out int outH)
        {
            if (m == null)
            {
                outX = 0; outY = 0; outW = 64; outH = 64;
                return;
            }

            if (_isCalibrationMode)
            {
                outX = m.ScreenX;
                outY = m.ScreenY;
                outW = m.PhysicalWidth;
                outH = m.PhysicalHeight;
                return;
            }

            int left, top, right, bottom;
            TryComputeLayersPhysicalBounds(m, wpfScaleX, wpfScaleY, CompactHysteresisDip, out left, out top, out right, out bottom);

            int minW = Math.Min(64, m.PhysicalWidth);
            int minH = Math.Min(64, m.PhysicalHeight);

            int reqW = Math.Max(minW, Math.Min(m.PhysicalWidth, right - left));
            int reqH = Math.Max(minH, Math.Min(m.PhysicalHeight, bottom - top));

            int boxCx = (left + right) / 2;
            int boxCy = (top + bottom) / 2;

            int x = boxCx - reqW / 2;
            int y = boxCy - reqH / 2;
            if (x < m.ScreenX) x = m.ScreenX;
            if (y < m.ScreenY) y = m.ScreenY;
            if (x + reqW > m.ScreenX + m.PhysicalWidth) x = m.ScreenX + m.PhysicalWidth - reqW;
            if (y + reqH > m.ScreenY + m.PhysicalHeight) y = m.ScreenY + m.PhysicalHeight - reqH;

            outX = x;
            outY = y;
            outW = reqW;
            outH = reqH;
        }

        private void ApplyMonitorBounds(ScreenMetrics m, bool allowVisible)
        {
            if (m == null) return;
            _cachedMetrics = m;
            _lastTrackedPhysicalW = m.PhysicalWidth;
            _lastTrackedPhysicalH = m.PhysicalHeight;
            _lastTrackedDpiPercent = m.DpiPercent;
            _lastTrackedScreenX = m.ScreenX;
            _lastTrackedScreenY = m.ScreenY;

            double fallbackScale = m.DpiScale > 0 ? m.DpiScale : 1.0;
            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            double wpfScaleX, wpfScaleY;
            GetActualWpfScale(hWnd, fallbackScale, out wpfScaleX, out wpfScaleY);

            int targetX, targetY, targetW, targetH;
            ComputeTargetPhysicalRect(m, wpfScaleX, wpfScaleY, out targetX, out targetY, out targetW, out targetH);

            if (hWnd != IntPtr.Zero)
            {
                uint flags = Win32Helper.SWP_NOACTIVATE;
                if (allowVisible)
                {
                    flags |= Win32Helper.SWP_SHOWWINDOW;
                    Win32Helper.SetWindowPos(hWnd, Win32Helper.HWND_TOPMOST, targetX, targetY, targetW, targetH, flags);
                }
                else
                {
                    flags |= Win32Helper.SWP_NOZORDER | Win32Helper.SWP_HIDEWINDOW;
                    Win32Helper.SetWindowPos(hWnd, IntPtr.Zero, targetX, targetY, targetW, targetH, flags);
                }

                double postScaleX, postScaleY;
                GetActualWpfScale(hWnd, fallbackScale, out postScaleX, out postScaleY);
                if (Math.Abs(postScaleX - wpfScaleX) > 0.01 || Math.Abs(postScaleY - wpfScaleY) > 0.01)
                {
                    wpfScaleX = postScaleX;
                    wpfScaleY = postScaleY;
                    ComputeTargetPhysicalRect(m, wpfScaleX, wpfScaleY, out targetX, out targetY, out targetW, out targetH);
                    Win32Helper.SetWindowPos(hWnd, allowVisible ? Win32Helper.HWND_TOPMOST : IntPtr.Zero,
                        targetX, targetY, targetW, targetH, flags);
                }
            }

            _lastTrackedWpfScale = wpfScaleX;
            _targetWinX = targetX;
            _targetWinY = targetY;
            _targetWinW = targetW;
            _targetWinH = targetH;

            _isUpdatingBounds = true;
            try
            {
                Left = targetX / wpfScaleX;
                Top = targetY / wpfScaleY;
                Width = targetW / wpfScaleX;
                Height = targetH / wpfScaleY;
            }
            finally
            {
                _isUpdatingBounds = false;
            }

            // Ensure WPF Left/Width setters didn't shift HWND away from exact physical rect
            if (hWnd != IntPtr.Zero)
            {
                Win32Helper.RECT r;
                if (Win32Helper.GetWindowRect(hWnd, out r) &&
                    (r.left != targetX || r.top != targetY ||
                     (r.right - r.left) != targetW || (r.bottom - r.top) != targetH))
                {
                    uint flags = Win32Helper.SWP_NOACTIVATE;
                    flags |= allowVisible ? Win32Helper.SWP_SHOWWINDOW : (Win32Helper.SWP_NOZORDER | Win32Helper.SWP_HIDEWINDOW);
                    Win32Helper.SetWindowPos(hWnd, allowVisible ? Win32Helper.HWND_TOPMOST : IntPtr.Zero,
                        targetX, targetY, targetW, targetH, flags);
                }
            }
        }

        // ======================= Screen Resolution & Auto Centering =======================
        private const int WM_DISPLAYCHANGE = 0x007E;
        private const int WM_DPICHANGED = 0x02E0;

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if ((msg == WM_DISPLAYCHANGE || msg == WM_DPICHANGED) && AutoRefreshEnabled)
            {
                TriggerResolutionRefreshSequence();
            }
            else if (msg == Win32Helper.WM_SETTINGCHANGE)
            {
                Win32Helper.RefreshMouseButtonsSwappedCache();
            }
            return IntPtr.Zero;
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (AutoRefreshEnabled)
            {
                TriggerResolutionRefreshSequence();
            }
        }

        private void CheckResolutionPolling()
        {
            if (!AutoRefreshEnabled) return;

            ScreenMetrics m = Win32Helper.GetPrimaryScreenMetrics(TargetMonitorIndex);
            if (_lastTrackedPhysicalW <= 0 || _lastTrackedPhysicalH <= 0)
            {
                _cachedMetrics = m;
                _lastTrackedPhysicalW = m.PhysicalWidth;
                _lastTrackedPhysicalH = m.PhysicalHeight;
                _lastTrackedDpiPercent = m.DpiPercent;
                _lastTrackedScreenX = m.ScreenX;
                _lastTrackedScreenY = m.ScreenY;
                return;
            }

            bool metricsChanged =
                m.PhysicalWidth != _lastTrackedPhysicalW ||
                m.PhysicalHeight != _lastTrackedPhysicalH ||
                m.DpiPercent != _lastTrackedDpiPercent ||
                m.ScreenX != _lastTrackedScreenX ||
                m.ScreenY != _lastTrackedScreenY;

            bool boundsDrifted = false;
            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            if (hWnd != IntPtr.Zero)
            {
                double wpfScaleX, wpfScaleY;
                GetActualWpfScale(hWnd, m.DpiScale, out wpfScaleX, out wpfScaleY);
                if (Math.Abs(wpfScaleX - _lastTrackedWpfScale) > 0.01)
                {
                    boundsDrifted = true;
                }
                else if ((_isOverlayActive || _isCalibrationMode) && _targetWinW > 0 && _targetWinH > 0)
                {
                    Win32Helper.RECT r;
                    if (Win32Helper.GetWindowRect(hWnd, out r) &&
                        (Math.Abs(r.left - _targetWinX) > 1 || Math.Abs(r.top - _targetWinY) > 1 ||
                         Math.Abs((r.right - r.left) - _targetWinW) > 1 || Math.Abs((r.bottom - r.top) - _targetWinH) > 1))
                    {
                        boundsDrifted = true;
                    }
                }
            }

            if (metricsChanged || boundsDrifted)
            {
                TriggerResolutionRefreshSequence();
            }
        }

        public void TriggerResolutionRefreshSequence()
        {
            // All DispatcherTimer creation and .Start() must happen on the UI Dispatcher thread.
            // Single staged timer covers slow dual-mode monitor EDID / DisplayPort link re-training.
            Dispatcher.BeginInvoke(new Action(() =>
            {
                CheckAndRefreshResolution(true);
                if (!_isOverlayActive && !_isCalibrationMode)
                {
                    if (_settleTimer != null) _settleTimer.Stop();
                    return;
                }
                if (_settleTimer == null)
                {
                    _settleTimer = new DispatcherTimer();
                    _settleTimer.Tick += OnSettleTimerTick;
                }
                _settleTimer.Stop();
                _settleStageIndex = 0;
                _settleTimer.Interval = TimeSpan.FromMilliseconds(SettleStageIntervalsMs[0]);
                _settleTimer.Start();
            }), DispatcherPriority.Render);
        }

        private void OnSettleTimerTick(object sender, EventArgs e)
        {
            if (_settleTimer == null) return;
            _settleTimer.Stop();
            CheckAndRefreshResolution(true);
            _settleStageIndex++;
            if (_settleStageIndex < SettleStageIntervalsMs.Length)
            {
                _settleTimer.Interval = TimeSpan.FromMilliseconds(SettleStageIntervalsMs[_settleStageIndex]);
                _settleTimer.Start();
            }
        }

        public void CheckAndRefreshResolution(bool triggerEvent = true)
        {
            ScreenMetrics m = Win32Helper.GetPrimaryScreenMetrics(TargetMonitorIndex);
            bool shouldBeVisible = _isOverlayActive || _isCalibrationMode;
            ApplyMonitorBounds(m, shouldBeVisible);

            if (shouldBeVisible)
            {
                Visibility = Visibility.Visible;
                UpdateLayout();
                // Re-verify after UpdateLayout() in case DPI/Size changes triggered a WPF arrange adjustment
                IntPtr hWnd = new WindowInteropHelper(this).Handle;
                if (hWnd != IntPtr.Zero && _targetWinW > 0 && _targetWinH > 0)
                {
                    Win32Helper.RECT r;
                    if (Win32Helper.GetWindowRect(hWnd, out r) &&
                        (Math.Abs(r.left - _targetWinX) > 1 || Math.Abs(r.top - _targetWinY) > 1 ||
                         Math.Abs((r.right - r.left) - _targetWinW) > 1 || Math.Abs((r.bottom - r.top) - _targetWinH) > 1))
                    {
                        ApplyMonitorBounds(m, true);
                        UpdateLayout();
                    }
                }
                Redraw();
            }
            else
            {
                Visibility = Visibility.Collapsed;
            }

            if (triggerEvent && OnResolutionChanged != null)
            {
                OnResolutionChanged(m);
            }
        }

        public void SetLayers(List<CrosshairLayer> layers)
        {
            _layers = layers != null ? new List<CrosshairLayer>(layers) : new List<CrosshairLayer>();
            UpdateMouseHideTimerState();

            if ((_isOverlayActive || _isCalibrationMode) && !_isCalibrationMode)
            {
                ScreenMetrics m = _cachedMetrics ?? Win32Helper.GetPrimaryScreenMetrics(TargetMonitorIndex);
                double scaleX, scaleY;
                GetActualWpfScale(new WindowInteropHelper(this).Handle, m.DpiScale, out scaleX, out scaleY);
                int nx, ny, nw, nh;
                ComputeTargetPhysicalRect(m, scaleX, scaleY, out nx, out ny, out nw, out nh);
                if (nx != _targetWinX || ny != _targetWinY || nw != _targetWinW || nh != _targetWinH)
                {
                    ApplyMonitorBounds(m, _isOverlayActive);
                }
            }
            Redraw();
        }

        public void SetOverlayActive(bool active)
        {
            _isOverlayActive = active;
            lock (_mouseStateLock)
            {
                _rightToggleHidden = false;
            }
            if (active)
            {
                ScreenMetrics m = Win32Helper.GetPrimaryScreenMetrics(TargetMonitorIndex);
                ApplyMonitorBounds(m, true);
                Visibility = Visibility.Visible;
                if (_topmostTimer != null && !_topmostTimer.IsEnabled)
                {
                    _topmostTimer.Start();
                }
                if (!IsLoaded)
                {
                    Show();
                }
                else
                {
                    UpdateMouseHideTimerState();
                    Redraw();
                    PlayActivationAnimation();
                }
            }
            else
            {
                StopMouseDetection();
                if (!_isCalibrationMode)
                {
                    if (_topmostTimer != null && _topmostTimer.IsEnabled) _topmostTimer.Stop();
                    if (_fgRecheckTimer != null && _fgRecheckTimer.IsEnabled) _fgRecheckTimer.Stop();
                    if (_settleTimer != null && _settleTimer.IsEnabled) _settleTimer.Stop();
                }
                if (_canvas != null)
                {
                    _canvas.BeginAnimation(UIElement.OpacityProperty, null);
                    _canvas.Opacity = 1.0;
                    _canvas.RenderTransform = Transform.Identity;
                }
                Visibility = Visibility.Collapsed;
                IntPtr hWnd = new WindowInteropHelper(this).Handle;
                if (hWnd != IntPtr.Zero)
                {
                    Win32Helper.SetWindowPos(hWnd, IntPtr.Zero, 0, 0, 0, 0,
                        Win32Helper.SWP_NOMOVE | Win32Helper.SWP_NOSIZE | Win32Helper.SWP_NOZORDER | Win32Helper.SWP_NOACTIVATE | Win32Helper.SWP_HIDEWINDOW);
                }
            }
        }

        private bool NeedsMouseHideTracking()
        {
            if (_layers == null) return false;
            foreach (CrosshairLayer l in _layers)
            {
                if (l != null && l.Enabled &&
                    (l.HideOnLeftMouse || l.HideOnRightMouse || l.HideOnXButton1 || l.HideOnXButton2))
                {
                    return true;
                }
            }
            return false;
        }

        private bool ToggleRightHideLocked(string source)
        {
            if (!_rightMouseHideToggleMode) return false;
            long now = Stopwatch.GetTimestamp();
            if (!string.Equals(_lastRightToggleSource, source, StringComparison.Ordinal) && _lastRightToggleTimestamp != 0)
            {
                double elapsedMs = (now - _lastRightToggleTimestamp) * 1000.0 / Stopwatch.Frequency;
                if (elapsedMs < 35.0)
                {
                    return false;
                }
            }
            _lastRightToggleSource = source;
            _lastRightToggleTimestamp = now;
            _rightToggleHidden = !_rightToggleHidden;
            return true;
        }

        private void ScheduleMouseVisibilityUpdate()
        {
            if (System.Threading.Interlocked.Exchange(ref _mouseVisUpdatePending, 1) == 0)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    System.Threading.Interlocked.Exchange(ref _mouseVisUpdatePending, 0);
                    UpdateLayerMouseVisibility();
                }), DispatcherPriority.Send);
            }
        }

        internal void ProcessRawMouseButtonFlags(ushort btnFlags)
        {
            if (!_isOverlayActive || _isCalibrationMode) return;
            if ((btnFlags & Win32Helper.RI_MOUSE_ANY_TRACKED_BUTTON) == 0) return;

            bool pDown, pUp, sDown, sUp, x1Down, x1Up, x2Down, x2Up;
            Win32Helper.MapRawMouseButtonFlagsToLogical(
                btnFlags,
                Win32Helper.IsMouseButtonsSwapped(),
                out pDown, out pUp, out sDown, out sUp,
                out x1Down, out x1Up, out x2Down, out x2Up);

            uint curFgPid = Win32Helper.GetForegroundProcessId();
            long nowTs = Stopwatch.GetTimestamp();
            long curAnyPkt = _rawListener != null ? _rawListener.AnyPacketCount : 0;

            bool changed = false;
            lock (_mouseStateLock)
            {
                _lastEventSource = "RawInput(后台线程)";

                // Independent if(down) then if(up) — never else if — handles merged DOWN|UP packets cleanly.
                if (pDown)
                {
                    _hookLDown = true;
                    _sawPollAgreeL = false;
                    _lastDownFromRawL = true;
                    _hookMissTicksL = 0;
                    _downFgPidL = curFgPid;
                    _downTsL = nowTs;
                    _downAnyPktL = curAnyPkt;
                    if (!_lastLDown) { _lastLDown = true; changed = true; }
                }
                if (pUp)
                {
                    _hookLDown = false;
                    _sawPollAgreeL = false;
                    _lastDownFromRawL = false;
                    _hookMissTicksL = 0;
                    _downFgPidL = 0;
                    _downTsL = 0;
                    _downAnyPktL = 0;
                    if (_lastLDown) { _lastLDown = false; changed = true; }
                }

                if (sDown)
                {
                    if (!_hookRDown && ToggleRightHideLocked("RawInput"))
                    {
                        changed = true;
                    }
                    _hookRDown = true;
                    _sawPollAgreeR = false;
                    _lastDownFromRawR = true;
                    _hookMissTicksR = 0;
                    _downFgPidR = curFgPid;
                    _downTsR = nowTs;
                    _downAnyPktR = curAnyPkt;
                    if (!_lastRDown) { _lastRDown = true; changed = true; }
                }
                if (sUp)
                {
                    _hookRDown = false;
                    _sawPollAgreeR = false;
                    _lastDownFromRawR = false;
                    _hookMissTicksR = 0;
                    _downFgPidR = 0;
                    _downTsR = 0;
                    _downAnyPktR = 0;
                    if (_lastRDown) { _lastRDown = false; changed = true; }
                }

                if (x1Down)
                {
                    _hookX1Down = true;
                    _sawPollAgreeX1 = false;
                    _lastDownFromRawX1 = true;
                    _hookMissTicksX1 = 0;
                    _downFgPidX1 = curFgPid;
                    _downTsX1 = nowTs;
                    _downAnyPktX1 = curAnyPkt;
                    if (!_lastX1Down) { _lastX1Down = true; changed = true; }
                }
                if (x1Up)
                {
                    _hookX1Down = false;
                    _sawPollAgreeX1 = false;
                    _lastDownFromRawX1 = false;
                    _hookMissTicksX1 = 0;
                    _downFgPidX1 = 0;
                    _downTsX1 = 0;
                    _downAnyPktX1 = 0;
                    if (_lastX1Down) { _lastX1Down = false; changed = true; }
                }

                if (x2Down)
                {
                    _hookX2Down = true;
                    _sawPollAgreeX2 = false;
                    _lastDownFromRawX2 = true;
                    _hookMissTicksX2 = 0;
                    _downFgPidX2 = curFgPid;
                    _downTsX2 = nowTs;
                    _downAnyPktX2 = curAnyPkt;
                    if (!_lastX2Down) { _lastX2Down = true; changed = true; }
                }
                if (x2Up)
                {
                    _hookX2Down = false;
                    _sawPollAgreeX2 = false;
                    _lastDownFromRawX2 = false;
                    _hookMissTicksX2 = 0;
                    _downFgPidX2 = 0;
                    _downTsX2 = 0;
                    _downAnyPktX2 = 0;
                    if (_lastX2Down) { _lastX2Down = false; changed = true; }
                }
            }

            if (changed) ScheduleMouseVisibilityUpdate();
        }

        private IntPtr OnLowLevelMouseHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _isOverlayActive && !_isCalibrationMode)
            {
                int msg = wParam.ToInt32();
                bool changed = false;
                lock (_mouseStateLock)
                {
                    if (msg == Win32Helper.WM_LBUTTONDOWN)
                    {
                        _lastEventSource = "WH_MOUSE_LL";
                        _hookLDown = true;
                        _sawPollAgreeL = false;
                        _lastDownFromRawL = false;
                        _hookMissTicksL = 0;
                        if (!_lastLDown) { _lastLDown = true; changed = true; }
                    }
                    else if (msg == Win32Helper.WM_LBUTTONUP)
                    {
                        _lastEventSource = "WH_MOUSE_LL";
                        _hookLDown = false;
                        _sawPollAgreeL = false;
                        _lastDownFromRawL = false;
                        _hookMissTicksL = 0;
                        if (_lastLDown) { _lastLDown = false; changed = true; }
                    }
                    else if (msg == Win32Helper.WM_RBUTTONDOWN)
                    {
                        _lastEventSource = "WH_MOUSE_LL";
                        if (!_hookRDown && ToggleRightHideLocked("WH_MOUSE_LL"))
                        {
                            changed = true;
                        }
                        _hookRDown = true;
                        _sawPollAgreeR = false;
                        _lastDownFromRawR = false;
                        _hookMissTicksR = 0;
                        if (!_lastRDown) { _lastRDown = true; changed = true; }
                    }
                    else if (msg == Win32Helper.WM_RBUTTONUP)
                    {
                        _lastEventSource = "WH_MOUSE_LL";
                        _hookRDown = false;
                        _sawPollAgreeR = false;
                        _lastDownFromRawR = false;
                        _hookMissTicksR = 0;
                        if (_lastRDown) { _lastRDown = false; changed = true; }
                    }
                    else if ((msg == Win32Helper.WM_XBUTTONDOWN || msg == Win32Helper.WM_XBUTTONUP) && lParam != IntPtr.Zero)
                    {
                        int xBtn = (Marshal.ReadInt32(lParam, 8) >> 16) & 0xFFFF;
                        bool isDown = (msg == Win32Helper.WM_XBUTTONDOWN);
                        if (xBtn == 1)
                        {
                            _lastEventSource = "WH_MOUSE_LL";
                            _hookX1Down = isDown;
                            _sawPollAgreeX1 = false;
                            _lastDownFromRawX1 = false;
                            _hookMissTicksX1 = 0;
                            if (_lastX1Down != isDown) { _lastX1Down = isDown; changed = true; }
                        }
                        else if (xBtn == 2)
                        {
                            _lastEventSource = "WH_MOUSE_LL";
                            _hookX2Down = isDown;
                            _sawPollAgreeX2 = false;
                            _lastDownFromRawX2 = false;
                            _hookMissTicksX2 = 0;
                            if (_lastX2Down != isDown) { _lastX2Down = isDown; changed = true; }
                        }
                    }
                }

                if (changed) ScheduleMouseVisibilityUpdate();
            }
            return Win32Helper.CallNextHookEx(_llMouseHook, nCode, wParam, lParam);
        }

        private void EnsureMouseDetectionActive()
        {
            if (_lastForegroundPid == 0)
            {
                _lastForegroundPid = Win32Helper.GetForegroundProcessId();
            }
            Win32Helper.RefreshMouseButtonsSwappedCache();

            if (AllowLegacyLowLevelHook)
            {
                if (_llMouseHook == IntPtr.Zero)
                {
                    try
                    {
                        if (_llMouseProc == null) _llMouseProc = OnLowLevelMouseHook;
                        _llMouseHook = Win32Helper.SetWindowsHookEx(Win32Helper.WH_MOUSE_LL, _llMouseProc, Win32Helper.GetModuleHandle(null), 0);
                    }
                    catch { _llMouseHook = IntPtr.Zero; }
                }
            }
            else if (_llMouseHook != IntPtr.Zero)
            {
                try { Win32Helper.UnhookWindowsHookEx(_llMouseHook); } catch { }
                _llMouseHook = IntPtr.Zero;
            }

            if (_rawListener == null)
            {
                _rawListener = new RawMouseInputListener();
                _rawListener.OnButtonFlags += ProcessRawMouseButtonFlags;
                _rawListener.Start();
            }
            else if (!_rawListener.IsRegistered)
            {
                _rawListener.Stop();
                _rawListener.Start();
            }

            if (_mousePollingTimer == null)
            {
                _mousePollingTimer = new DispatcherTimer(DispatcherPriority.Input);
                _mousePollingTimer.Interval = TimeSpan.FromMilliseconds(20);
                _mousePollingTimer.Tick += OnMousePollingTick;
            }
            if (!_mousePollingTimer.IsEnabled)
            {
                _mousePollingTimer.Start();
            }
        }

        private void StopMouseDetection()
        {
            if (_mousePollingTimer != null && _mousePollingTimer.IsEnabled)
            {
                _mousePollingTimer.Stop();
            }
            if (_llMouseHook != IntPtr.Zero)
            {
                try { Win32Helper.UnhookWindowsHookEx(_llMouseHook); } catch { }
                _llMouseHook = IntPtr.Zero;
            }
            if (_rawListener != null)
            {
                _rawListener.OnButtonFlags -= ProcessRawMouseButtonFlags;
                _rawListener.Dispose();
                _rawListener = null;
            }
            lock (_mouseStateLock)
            {
                _hookLDown = false;
                _hookRDown = false;
                _hookX1Down = false;
                _hookX2Down = false;
                _sawPollAgreeL = false;
                _sawPollAgreeR = false;
                _sawPollAgreeX1 = false;
                _sawPollAgreeX2 = false;
                _lastDownFromRawL = false;
                _lastDownFromRawR = false;
                _lastDownFromRawX1 = false;
                _lastDownFromRawX2 = false;
                _downFgPidL = 0;
                _downFgPidR = 0;
                _downFgPidX1 = 0;
                _downFgPidX2 = 0;
                _downTsL = 0;
                _downTsR = 0;
                _downTsX1 = 0;
                _downTsX2 = 0;
                _downAnyPktL = 0;
                _downAnyPktR = 0;
                _downAnyPktX1 = 0;
                _downAnyPktX2 = 0;
                _hookMissTicksL = 0;
                _hookMissTicksR = 0;
                _hookMissTicksX1 = 0;
                _hookMissTicksX2 = 0;
                _lastLDown = false;
                _lastRDown = false;
                _lastX1Down = false;
                _lastX2Down = false;
                _rightToggleHidden = false;
                _prevPollRForToggle = false;
                _pollFilteredSuspected = false;
                _rawNoPollStreak = 0;
            }
        }

        public void UpdateMouseHideTimerState()
        {
            bool needsTimer = NeedsMouseHideTracking();

            if (needsTimer && _isOverlayActive)
            {
                EnsureMouseDetectionActive();
            }
            else
            {
                StopMouseDetection();
                UpdateLayerMouseVisibility();
            }
        }

        internal static bool ReconcileButtonState(
            bool pollDown,
            bool hasEventSource,
            ref bool hookDown,
            ref bool sawPollAgree,
            ref bool fromRaw,
            ref int missTicks)
        {
            if (!hasEventSource)
            {
                hookDown = false;
                sawPollAgree = false;
                fromRaw = false;
                missTicks = 0;
                return pollDown;
            }

            if (hookDown)
            {
                if (pollDown)
                {
                    sawPollAgree = true;
                    missTicks = 0;
                    return true;
                }

                // When press came from Raw Input and GetAsyncKeyState never agreed (e.g. anti-cheat filters GetAsyncKeyState),
                // NEVER force-unlock on missTicks; remain pressed until Raw Input UP or foreground process PID switch.
                if (fromRaw && !sawPollAgree)
                {
                    missTicks = 0;
                    return true;
                }

                // When GetAsyncKeyState previously agreed (4 ticks = 80ms) or event came from WH_MOUSE_LL (12 ticks = 240ms),
                // recover cleanly from a dropped UP event.
                missTicks++;
                int unlockThreshold = sawPollAgree ? 4 : 12;
                if (missTicks >= unlockThreshold)
                {
                    hookDown = false;
                    sawPollAgree = false;
                    fromRaw = false;
                    missTicks = 0;
                    return false;
                }
                return true;
            }

            sawPollAgree = false;
            fromRaw = false;
            missTicks = 0;
            return pollDown;
        }

        internal static bool ShouldAutoUnlockStaleRawHold(
            bool hookDown,
            bool fromRaw,
            bool sawPollAgree,
            bool pollDown,
            uint downFgPid,
            uint curFgPid,
            long downTimestamp,
            long lastFgSwitchTimestamp,
            long nowTimestamp,
            long stopwatchFreq,
            long downAnyPacketCount,
            long curAnyPacketCount)
        {
            if (!hookDown || !fromRaw || sawPollAgree || pollDown) return false;

            // 1. Foreground process changed since the button was pressed (e.g. clicked desktop/taskbar into elevated game)
            if (downFgPid != 0 && curFgPid != 0 && downFgPid != curFgPid)
            {
                return true;
            }

            // 2. Focus-click UIPI race: DOWN arrived within +/-200ms of a foreground switch (e.g. clicking an elevated
            //    game window to focus it), and after >=180ms zero further Raw Input packets (not even mouse movement)
            //    have arrived because UIPI silenced the sink once the elevated window took focus.
            if (lastFgSwitchTimestamp != 0 && downTimestamp != 0 && stopwatchFreq > 0)
            {
                double deltaFromSwitchMs = Math.Abs(downTimestamp - lastFgSwitchTimestamp) * 1000.0 / stopwatchFreq;
                double heldMs = (nowTimestamp - downTimestamp) * 1000.0 / stopwatchFreq;
                if (deltaFromSwitchMs <= 200.0 && heldMs >= 180.0 && curAnyPacketCount <= downAnyPacketCount)
                {
                    return true;
                }
            }

            return false;
        }

        internal void ResetStaleMouseHoldOnForegroundSwitch(uint newFgPid)
        {
            if (newFgPid == 0) newFgPid = Win32Helper.GetForegroundProcessId();
            uint prevPid = _lastForegroundPid;
            if (newFgPid != 0) _lastForegroundPid = newFgPid;

            // Only reset when foreground process PID actually changed; same-process in-game UI switches must not reset holds.
            if (prevPid == 0 || newFgPid == 0 || newFgPid == prevPid)
            {
                return;
            }

            long switchTs = Stopwatch.GetTimestamp();
            bool changed = false;
            lock (_mouseStateLock)
            {
                _lastFgSwitchTimestamp = switchTs;
                _pollFilteredSuspected = false;
                _rawNoPollStreak = 0;

                // Unconditionally clear prior-process holds on foreground PID transition: a mouse click used
                // to activate another process (e.g. clicking into an elevated game) must never remain locked
                // hidden if UIPI drops the subsequent UP packet while the click was still held during focus change.
                if (_rightToggleHidden)
                {
                    _rightToggleHidden = false;
                    changed = true;
                }
                if (_hookLDown || _lastLDown)
                {
                    _hookLDown = false;
                    _sawPollAgreeL = false;
                    _lastDownFromRawL = false;
                    _hookMissTicksL = 0;
                    _downFgPidL = 0;
                    _downTsL = 0;
                    _downAnyPktL = 0;
                    _lastLDown = false;
                    changed = true;
                }
                if (_hookRDown || _lastRDown)
                {
                    _hookRDown = false;
                    _sawPollAgreeR = false;
                    _lastDownFromRawR = false;
                    _hookMissTicksR = 0;
                    _downFgPidR = 0;
                    _downTsR = 0;
                    _downAnyPktR = 0;
                    _lastRDown = false;
                    changed = true;
                }
                if (_hookX1Down || _lastX1Down)
                {
                    _hookX1Down = false;
                    _sawPollAgreeX1 = false;
                    _lastDownFromRawX1 = false;
                    _hookMissTicksX1 = 0;
                    _downFgPidX1 = 0;
                    _downTsX1 = 0;
                    _downAnyPktX1 = 0;
                    _lastX1Down = false;
                    changed = true;
                }
                if (_hookX2Down || _lastX2Down)
                {
                    _hookX2Down = false;
                    _sawPollAgreeX2 = false;
                    _lastDownFromRawX2 = false;
                    _hookMissTicksX2 = 0;
                    _downFgPidX2 = 0;
                    _downTsX2 = 0;
                    _downAnyPktX2 = 0;
                    _lastX2Down = false;
                    changed = true;
                }
            }

            if (changed) UpdateLayerMouseVisibility();
        }

        private void OnForegroundWinEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            if (!_isOverlayActive || _isCalibrationMode) return;
            uint fgPid = (hwnd != IntPtr.Zero) ? Win32Helper.GetWindowProcessId(hwnd) : 0;
            if (fgPid == 0) fgPid = Win32Helper.GetForegroundProcessId();
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => HandleForegroundChanged(fgPid)), DispatcherPriority.Send);
                return;
            }
            HandleForegroundChanged(fgPid);
        }

        private void HandleForegroundChanged(uint fgPid)
        {
            if (!_isOverlayActive || _isCalibrationMode) return;
            ResetStaleMouseHoldOnForegroundSwitch(fgPid);

            IntPtr handle = new WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero || Visibility != Visibility.Visible) return;

            Win32Helper.ForceTopMost(handle, true);

            if (_fgRecheckTimer == null)
            {
                _fgRecheckTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
                _fgRecheckTimer.Tick += (s, ev) =>
                {
                    _fgRecheckTimer.Stop();
                    if (_isOverlayActive && Visibility == Visibility.Visible && !_isCalibrationMode)
                    {
                        IntPtr h = new WindowInteropHelper(this).Handle;
                        if (h != IntPtr.Zero) Win32Helper.ForceTopMost(h, true);
                        if (_fgRecheckStage == 0)
                        {
                            _fgRecheckStage = 1;
                            _fgRecheckTimer.Interval = TimeSpan.FromMilliseconds(350);
                            _fgRecheckTimer.Start();
                        }
                    }
                };
            }
            _fgRecheckTimer.Stop();
            _fgRecheckStage = 0;
            _fgRecheckTimer.Interval = TimeSpan.FromMilliseconds(120);
            _fgRecheckTimer.Start();
        }

        private void OnMousePollingTick(object sender, EventArgs e)
        {
            if (!_isOverlayActive || _isCalibrationMode) return;

            uint curFgPid = Win32Helper.GetForegroundProcessId();
            if (curFgPid != 0 && _lastForegroundPid != 0 && curFgPid != _lastForegroundPid)
            {
                ResetStaleMouseHoldOnForegroundSwitch(curFgPid);
            }
            else if (_lastForegroundPid == 0 && curFgPid != 0)
            {
                _lastForegroundPid = curFgPid;
            }

            bool pollL, pollR, pollX1, pollX2;
            Win32Helper.GetLogicalMouseButtons(out pollL, out pollR, out pollX1, out pollX2);

            bool hasEventSource = (_llMouseHook != IntPtr.Zero) || (_rawListener != null && _rawListener.IsRegistered);
            long nowTs = Stopwatch.GetTimestamp();
            long curAnyPkt = _rawListener != null ? _rawListener.AnyPacketCount : 0;
            bool changed = false;

            lock (_mouseStateLock)
            {
                if (!hasEventSource && _rightMouseHideToggleMode && pollR && !_prevPollRForToggle)
                {
                    if (ToggleRightHideLocked("Poll"))
                    {
                        _lastEventSource = "GetAsyncKeyState";
                        changed = true;
                    }
                }
                _prevPollRForToggle = pollR;

                if (ShouldAutoUnlockStaleRawHold(_hookLDown, _lastDownFromRawL, _sawPollAgreeL, pollL,
                    _downFgPidL, curFgPid, _downTsL, _lastFgSwitchTimestamp, nowTs, Stopwatch.Frequency, _downAnyPktL, curAnyPkt))
                {
                    _hookLDown = false; _lastDownFromRawL = false; _hookMissTicksL = 0;
                    _downFgPidL = 0; _downTsL = 0; _downAnyPktL = 0;
                }
                if (ShouldAutoUnlockStaleRawHold(_hookRDown, _lastDownFromRawR, _sawPollAgreeR, pollR,
                    _downFgPidR, curFgPid, _downTsR, _lastFgSwitchTimestamp, nowTs, Stopwatch.Frequency, _downAnyPktR, curAnyPkt))
                {
                    _hookRDown = false; _lastDownFromRawR = false; _hookMissTicksR = 0;
                    _downFgPidR = 0; _downTsR = 0; _downAnyPktR = 0;
                }
                if (ShouldAutoUnlockStaleRawHold(_hookX1Down, _lastDownFromRawX1, _sawPollAgreeX1, pollX1,
                    _downFgPidX1, curFgPid, _downTsX1, _lastFgSwitchTimestamp, nowTs, Stopwatch.Frequency, _downAnyPktX1, curAnyPkt))
                {
                    _hookX1Down = false; _lastDownFromRawX1 = false; _hookMissTicksX1 = 0;
                    _downFgPidX1 = 0; _downTsX1 = 0; _downAnyPktX1 = 0;
                }
                if (ShouldAutoUnlockStaleRawHold(_hookX2Down, _lastDownFromRawX2, _sawPollAgreeX2, pollX2,
                    _downFgPidX2, curFgPid, _downTsX2, _lastFgSwitchTimestamp, nowTs, Stopwatch.Frequency, _downAnyPktX2, curAnyPkt))
                {
                    _hookX2Down = false; _lastDownFromRawX2 = false; _hookMissTicksX2 = 0;
                    _downFgPidX2 = 0; _downTsX2 = 0; _downAnyPktX2 = 0;
                }

                bool effectiveL = ReconcileButtonState(pollL, hasEventSource, ref _hookLDown, ref _sawPollAgreeL, ref _lastDownFromRawL, ref _hookMissTicksL);
                bool effectiveR = ReconcileButtonState(pollR, hasEventSource, ref _hookRDown, ref _sawPollAgreeR, ref _lastDownFromRawR, ref _hookMissTicksR);
                bool effectiveX1 = ReconcileButtonState(pollX1, hasEventSource, ref _hookX1Down, ref _sawPollAgreeX1, ref _lastDownFromRawX1, ref _hookMissTicksX1);
                bool effectiveX2 = ReconcileButtonState(pollX2, hasEventSource, ref _hookX2Down, ref _sawPollAgreeX2, ref _lastDownFromRawX2, ref _hookMissTicksX2);

                if (pollL || pollR || pollX1 || pollX2)
                {
                    _rawNoPollStreak = 0;
                    _pollFilteredSuspected = false;
                    if (!hasEventSource) _lastEventSource = "GetAsyncKeyState";
                }
                else
                {
                    bool anyRawUnconfirmed =
                        (_hookLDown && _lastDownFromRawL && !_sawPollAgreeL) ||
                        (_hookRDown && _lastDownFromRawR && !_sawPollAgreeR) ||
                        (_hookX1Down && _lastDownFromRawX1 && !_sawPollAgreeX1) ||
                        (_hookX2Down && _lastDownFromRawX2 && !_sawPollAgreeX2);
                    if (anyRawUnconfirmed)
                    {
                        _rawNoPollStreak++;
                        if (_rawNoPollStreak >= 5) _pollFilteredSuspected = true;
                    }
                    else
                    {
                        _rawNoPollStreak = 0;
                    }
                }

                if (effectiveL != _lastLDown || effectiveR != _lastRDown ||
                    effectiveX1 != _lastX1Down || effectiveX2 != _lastX2Down)
                {
                    _lastLDown = effectiveL;
                    _lastRDown = effectiveR;
                    _lastX1Down = effectiveX1;
                    _lastX2Down = effectiveX2;
                    changed = true;
                }
            }

            if (changed) UpdateLayerMouseVisibility();
        }

        private void GetEffectiveHideFlags(out bool hideL, out bool hideR, out bool hideX1, out bool hideX2)
        {
            lock (_mouseStateLock)
            {
                hideL = _lastLDown;
                hideR = _rightMouseHideToggleMode ? _rightToggleHidden : _lastRDown;
                hideX1 = _lastX1Down;
                hideX2 = _lastX2Down;
            }
        }

        private void UpdateLayerMouseVisibility()
        {
            bool hideL, hideR, hideX1, hideX2;
            GetEffectiveHideFlags(out hideL, out hideR, out hideX1, out hideX2);
            bool activeMask = _isOverlayActive && !_isCalibrationMode;
            for (int i = 0; i < _layerSlots.Count; i++)
            {
                LayerVisualSlot slot = _layerSlots[i];
                bool hideNow = activeMask &&
                               ((slot.Layer.HideOnLeftMouse && hideL) ||
                                (slot.Layer.HideOnRightMouse && hideR) ||
                                (slot.Layer.HideOnXButton1 && hideX1) ||
                                (slot.Layer.HideOnXButton2 && hideX2));
                Visibility targetVis = hideNow ? Visibility.Collapsed : Visibility.Visible;
                if (slot.Container.Visibility != targetVis)
                {
                    slot.Container.Visibility = targetVis;
                }
            }
        }

        public void PlayActivationAnimation()
        {
            if (_canvas == null) return;
            _canvas.BeginAnimation(UIElement.OpacityProperty, null);
            _canvas.RenderTransform = Transform.Identity;
            _canvas.Opacity = 1.0;

            DoubleAnimation opacityAnim = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(100))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };
            opacityAnim.Completed += (s, e) =>
            {
                if (_canvas != null)
                {
                    _canvas.BeginAnimation(UIElement.OpacityProperty, null);
                    _canvas.Opacity = 1.0;
                }
            };
            _canvas.BeginAnimation(UIElement.OpacityProperty, opacityAnim);
        }

        private void GetOverlayCenterDip(out double w, out double h, out double cx, out double cy)
        {
            if (_cachedMetrics == null)
            {
                _cachedMetrics = Win32Helper.GetPrimaryScreenMetrics(TargetMonitorIndex);
            }

            w = ActualWidth > 0 ? ActualWidth : (Width > 0 ? Width : _cachedMetrics.DipWidth);
            h = ActualHeight > 0 ? ActualHeight : (Height > 0 ? Height : _cachedMetrics.DipHeight);
            double fallbackScale = _cachedMetrics.DpiScale > 0 ? _cachedMetrics.DpiScale : 1.0;
            if (_targetWinW > 0 && _targetWinH > 0)
            {
                cx = (_cachedMetrics.ScreenX + _cachedMetrics.PhysicalWidth / 2.0 - _targetWinX) / fallbackScale;
                cy = (_cachedMetrics.ScreenY + _cachedMetrics.PhysicalHeight / 2.0 - _targetWinY) / fallbackScale;
            }
            else
            {
                cx = w / 2.0;
                cy = h / 2.0;
            }

            try
            {
                IntPtr hWnd = new WindowInteropHelper(this).Handle;
                if (hWnd != IntPtr.Zero && IsLoaded)
                {
                    Win32Helper.RECT wr;
                    HwndSource hs = HwndSource.FromHwnd(hWnd);
                    if (Win32Helper.GetWindowRect(hWnd, out wr) &&
                        hs != null && hs.CompositionTarget != null &&
                        (wr.right - wr.left) > 0 && (wr.bottom - wr.top) > 0)
                    {
                        Matrix tfd = hs.CompositionTarget.TransformFromDevice;
                        if (tfd.M11 > 0.01 && tfd.M22 > 0.01)
                        {
                            double physCenterX = _cachedMetrics.ScreenX + _cachedMetrics.PhysicalWidth / 2.0;
                            double physCenterY = _cachedMetrics.ScreenY + _cachedMetrics.PhysicalHeight / 2.0;
                            double exactCx = (physCenterX - wr.left) * tfd.M11;
                            double exactCy = (physCenterY - wr.top) * tfd.M22;
                            // Compact offset windows can shift beyond monitor center, making exactCx/exactCy negative
                            if (!double.IsNaN(exactCx) && !double.IsNaN(exactCy) &&
                                Math.Abs(exactCx) < 65536 && Math.Abs(exactCy) < 65536)
                            {
                                cx = exactCx;
                                cy = exactCy;
                                w = (wr.right - wr.left) * tfd.M11;
                                h = (wr.bottom - wr.top) * tfd.M22;
                            }
                        }
                    }
                }
            }
            catch { }
        }

        public void Redraw()
        {
            if ((!_isOverlayActive && !_isCalibrationMode) || _canvas == null) return;

            double w, h, cx, cy;
            GetOverlayCenterDip(out w, out h, out cx, out cy);
            _renderedOriginCx = cx;
            _renderedOriginCy = cy;
            _hasRenderedOrigin = true;

            if (_isOverlayActive && NeedsMouseHideTracking())
            {
                bool pollL, pollR, pollX1, pollX2;
                Win32Helper.GetLogicalMouseButtons(out pollL, out pollR, out pollX1, out pollX2);
                lock (_mouseStateLock)
                {
                    _lastLDown = _hookLDown || pollL;
                    _lastRDown = _hookRDown || pollR;
                    _lastX1Down = _hookX1Down || pollX1;
                    _lastX2Down = _hookX2Down || pollX2;
                }
            }
            else
            {
                lock (_mouseStateLock)
                {
                    _lastLDown = false;
                    _lastRDown = false;
                    _lastX1Down = false;
                    _lastX2Down = false;
                }
            }

            bool hideL, hideR, hideX1, hideX2;
            GetEffectiveHideFlags(out hideL, out hideR, out hideX1, out hideX2);
            bool activeMask = _isOverlayActive && !_isCalibrationMode;

            _canvas.Children.Clear();
            _layerSlots.Clear();

            if (_layers != null)
            {
                foreach (CrosshairLayer l in _layers)
                {
                    if (l == null || !l.Enabled) continue;

                    double ox = (double.IsNaN(l.OffsetX) || double.IsInfinity(l.OffsetX)) ? 0.0 : l.OffsetX;
                    double oy = (double.IsNaN(l.OffsetY) || double.IsInfinity(l.OffsetY)) ? 0.0 : l.OffsetY;
                    TranslateTransform offsetTransform = new TranslateTransform(ox, oy);

                    Canvas slotCanvas = new Canvas
                    {
                        Background = Brushes.Transparent,
                        IsHitTestVisible = false,
                        SnapsToDevicePixels = false,
                        UseLayoutRounding = false,
                        RenderTransform = offsetTransform
                    };
                    CrosshairRenderer.RenderSingleLayer(slotCanvas, l, cx, cy, 1.0, applyOffset: false);

                    bool hideNow = activeMask &&
                                   ((l.HideOnLeftMouse && hideL) ||
                                    (l.HideOnRightMouse && hideR) ||
                                    (l.HideOnXButton1 && hideX1) ||
                                    (l.HideOnXButton2 && hideX2));
                    slotCanvas.Visibility = hideNow ? Visibility.Collapsed : Visibility.Visible;

                    _canvas.Children.Add(slotCanvas);
                    _layerSlots.Add(new LayerVisualSlot { Layer = l, Container = slotCanvas, OffsetTransform = offsetTransform });
                }
            }

            if (_isCalibrationMode && _calibrationLayer != null)
            {
                UpdateCalibrationUI(cx, cy, w);
            }
        }

        public void UpdateLayerOffsets()
        {
            double shiftX = 0.0;
            double shiftY = 0.0;

            if (_isOverlayActive && !_isCalibrationMode)
            {
                ScreenMetrics m = _cachedMetrics ?? Win32Helper.GetPrimaryScreenMetrics(TargetMonitorIndex);
                IntPtr hWnd = new WindowInteropHelper(this).Handle;
                double scaleX, scaleY;
                GetActualWpfScale(hWnd, m.DpiScale, out scaleX, out scaleY);

                int tightL, tightT, tightR, tightB;
                TryComputeLayersPhysicalBounds(m, scaleX, scaleY, 0.0, out tightL, out tightT, out tightR, out tightB);
                int monL = m.ScreenX;
                int monT = m.ScreenY;
                int monR = m.ScreenX + m.PhysicalWidth;
                int monB = m.ScreenY + m.PhysicalHeight;
                int clampedL = Math.Max(monL, Math.Min(monR, tightL));
                int clampedR = Math.Max(monL, Math.Min(monR, tightR));
                int clampedT = Math.Max(monT, Math.Min(monB, tightT));
                int clampedB = Math.Max(monT, Math.Min(monB, tightB));

                bool fitsCurrentWindow =
                    _targetWinW > 0 && _targetWinH > 0 &&
                    clampedL >= _targetWinX && clampedR <= _targetWinX + _targetWinW &&
                    clampedT >= _targetWinY && clampedB <= _targetWinY + _targetWinH;

                if (!fitsCurrentWindow)
                {
                    int nx, ny, nw, nh;
                    ComputeTargetPhysicalRect(m, scaleX, scaleY, out nx, out ny, out nw, out nh);
                    if (nw == _targetWinW && nh == _targetWinH && _hasRenderedOrigin && _layerSlots.Count > 0)
                    {
                        if (nx != _targetWinX || ny != _targetWinY)
                        {
                            if (hWnd != IntPtr.Zero)
                            {
                                Win32Helper.SetWindowPos(
                                    hWnd, IntPtr.Zero, nx, ny, 0, 0,
                                    Win32Helper.SWP_NOSIZE | Win32Helper.SWP_NOZORDER | Win32Helper.SWP_NOACTIVATE);
                            }
                            _targetWinX = nx;
                            _targetWinY = ny;
                            _isUpdatingBounds = true;
                            try
                            {
                                Left = nx / scaleX;
                                Top = ny / scaleY;
                            }
                            finally
                            {
                                _isUpdatingBounds = false;
                            }
                            if (hWnd != IntPtr.Zero)
                            {
                                Win32Helper.RECT wr;
                                if (Win32Helper.GetWindowRect(hWnd, out wr) && (wr.left != nx || wr.top != ny))
                                {
                                    Win32Helper.SetWindowPos(
                                        hWnd, IntPtr.Zero, nx, ny, 0, 0,
                                        Win32Helper.SWP_NOSIZE | Win32Helper.SWP_NOZORDER | Win32Helper.SWP_NOACTIVATE);
                                }
                            }
                        }
                    }
                    else if (nx != _targetWinX || ny != _targetWinY || nw != _targetWinW || nh != _targetWinH)
                    {
                        ApplyMonitorBounds(m, true);
                        Redraw();
                        return;
                    }
                }

                if (_hasRenderedOrigin)
                {
                    double cw, ch, curCx, curCy;
                    GetOverlayCenterDip(out cw, out ch, out curCx, out curCy);
                    shiftX = curCx - _renderedOriginCx;
                    shiftY = curCy - _renderedOriginCy;
                }
            }

            for (int i = 0; i < _layerSlots.Count; i++)
            {
                LayerVisualSlot slot = _layerSlots[i];
                if (slot.OffsetTransform != null && slot.Layer != null)
                {
                    double ox = (double.IsNaN(slot.Layer.OffsetX) || double.IsInfinity(slot.Layer.OffsetX)) ? 0.0 : slot.Layer.OffsetX;
                    double oy = (double.IsNaN(slot.Layer.OffsetY) || double.IsInfinity(slot.Layer.OffsetY)) ? 0.0 : slot.Layer.OffsetY;
                    slot.OffsetTransform.X = ox + shiftX;
                    slot.OffsetTransform.Y = oy + shiftY;
                }
            }

            if (_isCalibrationMode && _calibrationLayer != null)
            {
                double w, h, cx, cy;
                GetOverlayCenterDip(out w, out h, out cx, out cy);
                UpdateCalibrationUI(cx, cy, w);
            }
        }

        // ======================= Screen Dragging Calibration Mode =======================
        public void StartScreenCalibration(CrosshairLayer targetLayer, Action onOffsetChanged, Action onFinished)
        {
            _isDraggingAnchor = false;
            if (_calibrationCanvas != null && _calibrationCanvas.IsMouseCaptured)
            {
                _calibrationCanvas.ReleaseMouseCapture();
            }

            lock (_mouseStateLock)
            {
                _rightToggleHidden = false;
            }
            _isCalibrationMode = true;
            _calibrationLayer = targetLayer;
            _onOffsetChangedCallback = onOffsetChanged;
            _onCalibrationFinishedCallback = onFinished;

            Visibility = Visibility.Visible;
            if (_topmostTimer != null && !_topmostTimer.IsEnabled)
            {
                _topmostTimer.Start();
            }
            if (!IsLoaded)
            {
                Show();
            }

            IntPtr hWnd = new WindowInteropHelper(this).EnsureHandle();
            ApplyMonitorBounds(Win32Helper.GetPrimaryScreenMetrics(TargetMonitorIndex), true);

            IntPtr curExStyle = Win32Helper.GetWindowLongPtr(hWnd, Win32Helper.GWL_EXSTYLE);
            long newExStyle = curExStyle.ToInt64() & ~Win32Helper.WS_EX_TRANSPARENT & ~Win32Helper.WS_EX_NOACTIVATE;
            Win32Helper.SetWindowLongPtr(hWnd, Win32Helper.GWL_EXSTYLE, new IntPtr(newExStyle));

            IsHitTestVisible = true;
            Focusable = true;
            Activate();
            Focus();

            _calibrationCanvas.IsHitTestVisible = true;
            _calibrationCanvas.Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
            _calibrationCanvas.Cursor = Cursors.SizeAll;

            BuildCalibrationElements();
            Redraw();
        }

        private void DetachCalibrationHandlers()
        {
            if (_calibrationCanvas == null) return;
            _calibrationCanvas.MouseDown -= OnCalibrationMouseDown;
            _calibrationCanvas.MouseMove -= OnCalibrationMouseMove;
            _calibrationCanvas.MouseUp -= OnCalibrationMouseUp;
            _calibrationCanvas.LostMouseCapture -= OnCalibrationLostMouseCapture;
        }

        public void StopScreenCalibration()
        {
            if (!_isCalibrationMode) return;
            _isCalibrationMode = false;

            if (_isDraggingAnchor)
            {
                _isDraggingAnchor = false;
                _calibrationCanvas.ReleaseMouseCapture();
            }

            DetachCalibrationHandlers();

            _calibrationCanvas.Children.Clear();
            _calibrationAnchor = null;
            _calibrationTopHud = null;
            _calibrationCanvas.IsHitTestVisible = false;
            _calibrationCanvas.Background = Brushes.Transparent;
            _calibrationCanvas.Cursor = Cursors.Arrow;

            IntPtr hWnd = new WindowInteropHelper(this).Handle;
            if (hWnd != IntPtr.Zero)
            {
                Win32Helper.MakeClickThrough(hWnd);
            }

            IsHitTestVisible = false;
            Focusable = false;

            if (!_isOverlayActive)
            {
                SetOverlayActive(false);
            }
            else
            {
                ApplyMonitorBounds(Win32Helper.GetPrimaryScreenMetrics(TargetMonitorIndex), true);
                Redraw();
            }

            if (_onCalibrationFinishedCallback != null)
            {
                _onCalibrationFinishedCallback();
            }
        }

        private void BuildCalibrationElements()
        {
            DetachCalibrationHandlers();
            _calibrationCanvas.Children.Clear();

            _calibrationAnchor = new Border
            {
                Width = 100,
                Height = 100,
                Background = new SolidColorBrush(Color.FromArgb(45, 0, 229, 255)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0, 229, 255)),
                BorderThickness = new Thickness(2.5),
                CornerRadius = new CornerRadius(50),
                Cursor = Cursors.SizeAll,
                ToolTip = "在屏幕任意位置按住左键拖拽移动准星，按 ESC 或点击顶部完成"
            };

            StackPanel anchorStack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            anchorStack.Children.Add(new TextBlock
            {
                Text = "拖拽定位",
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                HorizontalAlignment = HorizontalAlignment.Center
            });
            _calibrationAnchor.Child = anchorStack;

            _calibrationCanvas.MouseDown += OnCalibrationMouseDown;
            _calibrationCanvas.MouseMove += OnCalibrationMouseMove;
            _calibrationCanvas.MouseUp += OnCalibrationMouseUp;
            _calibrationCanvas.LostMouseCapture += OnCalibrationLostMouseCapture;

            _calibrationCanvas.Children.Add(_calibrationAnchor);

            _calibrationTopHud = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(240, 18, 20, 30)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0, 229, 255)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(18, 10, 18, 10),
                HorizontalAlignment = HorizontalAlignment.Center,
                Cursor = Cursors.Arrow
            };
            _calibrationTopHud.MouseDown += (s, e) => { e.Handled = true; };

            StackPanel hudStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            hudStack.Children.Add(new TextBlock
            {
                Text = "按住鼠标左键拖动准星位置，调整完成后按 ESC 或点击右侧完成 ➔",
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 16, 0)
            });

            Button btnFinish = new Button
            {
                Content = "完成定位 (ESC)",
                Height = 32,
                Padding = new Thickness(16, 0, 16, 0),
                Background = new SolidColorBrush(Color.FromRgb(0, 180, 100)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 12.5,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            btnFinish.Click += (s, e) => StopScreenCalibration();
            hudStack.Children.Add(btnFinish);

            _calibrationTopHud.Child = hudStack;
            _calibrationCanvas.Children.Add(_calibrationTopHud);
            _calibrationTopHud.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        }

        private void OnCalibrationMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && _calibrationLayer != null)
            {
                _isDraggingAnchor = true;
                _anchorDragStartMouse = e.GetPosition(this);
                _anchorDragStartOffsetX = _calibrationLayer.OffsetX;
                _anchorDragStartOffsetY = _calibrationLayer.OffsetY;
                _calibrationCanvas.CaptureMouse();
            }
        }

        private void OnCalibrationMouseMove(object sender, MouseEventArgs e)
        {
            if (_isDraggingAnchor && _calibrationLayer != null)
            {
                Point curMouse = e.GetPosition(this);
                double dx = curMouse.X - _anchorDragStartMouse.X;
                double dy = curMouse.Y - _anchorDragStartMouse.Y;

                _calibrationLayer.OffsetX = CrosshairLayer.ClampOffset(_anchorDragStartOffsetX + dx);
                _calibrationLayer.OffsetY = CrosshairLayer.ClampOffset(_anchorDragStartOffsetY + dy);

                if (_onOffsetChangedCallback != null)
                {
                    _onOffsetChangedCallback();
                }
                UpdateLayerOffsets();
            }
        }

        private void OnCalibrationMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDraggingAnchor)
            {
                _isDraggingAnchor = false;
                _calibrationCanvas.ReleaseMouseCapture();
            }
        }

        private void OnCalibrationLostMouseCapture(object sender, MouseEventArgs e)
        {
            _isDraggingAnchor = false;
        }

        private void UpdateCalibrationUI(double cx, double cy, double canvasWidth)
        {
            if (_calibrationAnchor != null)
            {
                Canvas.SetLeft(_calibrationAnchor, cx + _calibrationLayer.OffsetX - 50);
                Canvas.SetTop(_calibrationAnchor, cy + _calibrationLayer.OffsetY - 50);
            }

            if (_calibrationTopHud != null)
            {
                double hudW = _calibrationTopHud.DesiredSize.Width > 0 ? _calibrationTopHud.DesiredSize.Width : 640;
                Canvas.SetLeft(_calibrationTopHud, Math.Max(10, (canvasWidth - hudW) / 2.0));
                Canvas.SetTop(_calibrationTopHud, 35);
            }
        }

        private void OnOverlayKeyDown(object sender, KeyEventArgs e)
        {
            if (_isCalibrationMode && (e.Key == Key.Escape || e.Key == Key.Enter))
            {
                StopScreenCalibration();
                e.Handled = true;
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            try
            {
                Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            }
            catch { }
            if (_fgWinEventHook != IntPtr.Zero)
            {
                Win32Helper.UnhookWinEvent(_fgWinEventHook);
                _fgWinEventHook = IntPtr.Zero;
            }
            if (_fgRecheckTimer != null) { _fgRecheckTimer.Stop(); _fgRecheckTimer = null; }
            if (_settleTimer != null) { _settleTimer.Stop(); _settleTimer = null; }
            if (_topmostTimer != null) { _topmostTimer.Stop(); _topmostTimer = null; }
            StopMouseDetection();
            _mousePollingTimer = null;

            if (_isHookRegistered)
            {
                IntPtr hWnd = new WindowInteropHelper(this).Handle;
                HwndSource source = hWnd != IntPtr.Zero ? HwndSource.FromHwnd(hWnd) : null;
                if (source != null)
                {
                    source.RemoveHook(WndProc);
                }
                _isHookRegistered = false;
            }

            base.OnClosed(e);
        }
    }
}
