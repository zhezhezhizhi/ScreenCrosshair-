using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CrosshairMaster.Models;
using CrosshairMaster.Utils;

namespace CrosshairMaster.Views
{
    public partial class MainWindow : Window
    {
        static MainWindow()
        {
            EventManager.RegisterClassHandler(typeof(ScrollBar), FrameworkElement.ContextMenuOpeningEvent, new ContextMenuEventHandler((s, e) => e.Handled = true));
            EventManager.RegisterClassHandler(typeof(ScrollBar), UIElement.PreviewMouseRightButtonDownEvent, new MouseButtonEventHandler((s, e) => e.Handled = true));
            EventManager.RegisterClassHandler(typeof(ScrollBar), UIElement.PreviewMouseRightButtonUpEvent, new MouseButtonEventHandler((s, e) => e.Handled = true));
        }

        private sealed class LineModeInfo
        {
            public readonly string Key;
            public readonly string ComboLabel;
            public readonly string ShortLabel;
            public LineModeInfo(string key, string comboLabel, string shortLabel)
            {
                Key = key;
                ComboLabel = comboLabel;
                ShortLabel = shortLabel;
            }
        }

        private static readonly LineModeInfo[] LineModes = new LineModeInfo[]
        {
            new LineModeInfo("Both",           "十字准星",   "十字"),
            new LineModeInfo("HorizontalOnly", "水平线",     "水平线"),
            new LineModeInfo("VerticalOnly",   "垂直线",     "垂直线"),
            new LineModeInfo("XCross",         "斜十字 (X)", "斜十字"),
            new LineModeInfo("TShape",         "T 型准星",   "T 型"),
            new LineModeInfo("Chevron",        "三角箭标",   "箭标"),
            new LineModeInfo("Triangle",       "三角形准星", "三角形"),
            new LineModeInfo("Square",         "方形准星",   "方形"),
            new LineModeInfo("Brackets",       "括号瞄具",   "括号"),
            new LineModeInfo("Heart",          "爱心准星",   "爱心"),
            new LineModeInfo("Sakura",         "樱花准星",   "樱花"),
            new LineModeInfo("DotOnly",        "中心点",     "中心点"),
            new LineModeInfo("CircleOnly",     "圆环准星",   "圆环"),
            new LineModeInfo("CustomImage",    "自定义图片", "图片")
        };

        private AppConfig _config;
        private OverlayWindow _overlayWindow;
        private HotKeyManager _hotKeyManager;
        private CrosshairLayer _selectedLayer;
        private CrosshairGroup _selectedGroup;

        private Grid _hostGrid;
        private DispatcherTimer _saveDebounceTimer;

        // Custom Window Wallpaper
        private Image _windowBgImage;
        private Border _windowDarkOverlay;
        private TextBlock _txtWindowWallpaperPath;
        private Slider _sliderWindowWallpaperOpacity;

        // UI Tabs & Containers
        private Grid _mainContentGrid;
        private Grid _designerTabGrid;
        private ScrollViewer _settingsTabScroll;
        private StackPanel _navPanel;
        private Button _tabBtnDesigner;
        private Button _tabBtnSettings;
        private bool _isHidingAnimated = false;
        private bool _animateInspectorReveal = false;
        private string _animateSelectedRowId = null;

        // Theme Brushes
        private SolidColorBrush _themeAccentBrush;
        private SolidColorBrush _themeBgBrush;
        private SolidColorBrush _themeCardBrush;
        private SolidColorBrush _themeHeaderBrush;
        private SolidColorBrush _themeBorderBrush;
        private SolidColorBrush _themeInputBgBrush;
        private SolidColorBrush _themeInputTextBrush;
        private SolidColorBrush _themeButtonBrush;
        private SolidColorBrush _themeDangerBrush;
        private SolidColorBrush _themeNeutralBtnBrush;
        private SolidColorBrush _themeTextBrush;
        private SolidColorBrush _themeSubTextBrush;

        private readonly List<UiColorEditorItem> _uiColorEditors = new List<UiColorEditorItem>();
        private readonly Dictionary<string, TextBlock> _layerNameLabels = new Dictionary<string, TextBlock>();
        private bool _themeResourcesInitialized = false;

        // Header Controls
        private TextBlock _logoText;
        private TextBlock _statusBadge;
        private Button _btnToggleOverlay;

        // Preview Controls
        private Border _previewBox;
        private ScrollViewer _previewScroll;
        private Canvas _previewCanvas;
        private Button _btnPreviewSingle;
        private Button _btnPreviewAll;
        private ComboBox _cboPreviewBg;
        private CheckBox _chkPixelGrid;
        private TextBlock _txtZoomVal;
        private TextBox _txtOffsetX;
        private TextBox _txtOffsetY;
        private TextBlock _txtHkOverlayHint;
        private TextBlock _txtHkSettingsHint;
        private WrapPanel _zoomPillsPanel;
        private int _lastPreviewZoomForScroll = -1;
        private bool _previewScrollCenterPending = false;

        // Screen Resolution & Auto Centering Controls
        private ComboBox _cboMonitor;
        private TextBlock _lblScreenResInfo;
        private TextBlock _lblSettingsResInfo;
        private CheckBox _chkAutoRefreshRes;
        private TextBlock _txtBottomStatus;

        // Position Dragging & Locking Controls
        private Button _btnLockPosition;
        private Button _btnScreenDrag;
        private TextBlock _txtLockStatus;
        private bool _isDraggingInPreview = false;
        private Point _dragStartPoint;
        private double _dragStartOffsetX;
        private double _dragStartOffsetY;

        // Layout Columns & Splitters
        private ColumnDefinition _colLeft;
        private ColumnDefinition _colCenter;
        private ColumnDefinition _colRight;
        private GridSplitter _splitterLeft;
        private GridSplitter _splitterRight;

        // Layer & Group Controls
        private StackPanel _layerListPanel;
        private ComboBox _cboGroups;
        private StackPanel _groupLayersPanel;

        // Inspector Controls
        private ScrollViewer _inspScroll;
        private Border _inspectorEmptyPanel;
        private StackPanel _lineDimSection;
        private Grid _rowLineLength;
        private Grid _rowLineThick;
        private Grid _rowLineGap;
        private TextBlock _lblLengthTitle;
        private TextBlock _lblThickTitle;
        private StackPanel _rotationSection;
        private StackPanel _lineColorSection;
        private TextBlock _lblLineColorTitle;
        private StackPanel _outlineSection;
        private TextBox _txtOutlineColor;
        private StackPanel _dotSection;
        private StackPanel _dotDetailsPanel;
        private StackPanel _circleSection;
        private StackPanel _circleDetailsPanel;

        private TextBox _txtName;
        private ComboBox _cboMode;
        private Slider _sliderLength;
        private TextBox _txtLengthVal;
        private Slider _sliderThickness;
        private TextBox _txtThicknessVal;
        private Slider _sliderGap;
        private TextBox _txtGapVal;
        private Slider _sliderRotation;
        private TextBox _txtRotationVal;
        private Slider _sliderAlpha;
        private TextBox _txtAlphaVal;
        private TextBox _txtColorHex;

        private CheckBox _chkOutline;
        private Slider _sliderOutline;
        private TextBox _txtOutlineVal;

        private CheckBox _chkDot;
        private ComboBox _cboDotShape;
        private Slider _sliderDotSize;
        private TextBox _txtDotSizeVal;
        private TextBox _txtDotColor;
        private CheckBox _chkDotOutline;

        private CheckBox _chkCircle;
        private Slider _sliderCircleRadius;
        private TextBox _txtCircleRadiusVal;
        private Slider _sliderCircleThick;
        private TextBox _txtCircleThickVal;
        private TextBox _txtCircleColor;
        private CheckBox _chkCircleOutline;

        private Border _customImageBox;
        private TextBlock _txtCustomImagePath;
        private CheckBox _chkLockAspectRatio;
        private Slider _sliderImageW;
        private TextBox _txtImageWVal;
        private Slider _sliderImageH;
        private TextBox _txtImageHVal;
        private Slider _sliderImageRot;
        private TextBox _txtImageRotVal;

        private CheckBox _chkLayerHideOnLeftMouse;
        private CheckBox _chkLayerHideOnRightMouse;
        private CheckBox _chkRightMouseToggleMode;
        private CheckBox _chkLayerHideOnXButton1;
        private CheckBox _chkLayerHideOnXButton2;
        private TextBlock _txtMouseHideLiveDiag;
        private TextBlock _txtMouseHidePrivTip;
        private Button _btnElevateRestart;

        // Hotkey Recording state
        private bool _isRecordingOverlayKey = false;
        private bool _isRecordingSettingsKey = false;
        private Button _btnRecordOverlayKey;
        private Button _btnRecordSettingsKey;

        // Settings Controls
        private ComboBox _cboThemePresets;
        private CheckBox _chkStartWithWindows;
        private CheckBox _chkAutoElevateOnStart;
        private CheckBox _chkLegacyMouseHook;
        private TextBlock _lblOverlayDiagStatus;

        private bool _isUpdatingUi = false;

        public AppConfig CurrentConfig { get { return _config; } }

        private static string Format3(double v)
        {
            return v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
        }

        public MainWindow(AppConfig config, OverlayWindow overlay, HotKeyManager hotkeys = null)
        {
            _config = config;
            _overlayWindow = overlay;
            _hotKeyManager = hotkeys;

            Title = "ScreenCrosshair " + AppConfig.AppVersion;
            Width = 1200;
            Height = 800;
            MinWidth = 1060;
            MinHeight = 720;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            ApplyThemeToAllControls();
            SyncSelectedRefs();

            PreviewKeyDown += OnWindowPreviewKeyDown;

            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);

            LoadAppIcon();
            SourceInitialized += (s, e) => ApplyNativeTitleBarTheme();
            Closing += (s, e) => FlushConfigOnExit();

            BuildUI();
            RefreshGroupList();
            RefreshLayerList();
            LoadSelectedLayerIntoInspector();
            UpdateStatusBadge();
            UpdateLockStatusUI();
            UpdatePreviewSwitchStyles();
            UpdateWindowBackground(reloadImage: true);
            UpdatePreviewBackground();
            UpdateAllViews();
            UpdateResolutionUI();

            if (_overlayWindow != null)
            {
                _overlayWindow.OnResolutionChanged += (metrics) =>
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        UpdateResolutionUI(metrics);
                        UpdatePreview();
                    }), DispatcherPriority.Render);
                };
            }
        }

        private void UpdateOverlayDiagnosticUI()
        {
            if (_overlayWindow == null) return;
            if (_lblOverlayDiagStatus != null)
            {
                _lblOverlayDiagStatus.Text = _overlayWindow.GetDiagnosticSummary();
            }
            if (_txtMouseHideLiveDiag != null)
            {
                _txtMouseHideLiveDiag.Text = _overlayWindow.GetMouseHideDiagnosticText();
            }
        }

        private void SyncSelectedRefs()
        {
            if (_config.Layers != null && _config.Layers.Count > 0)
            {
                _selectedLayer = _config.Layers.Find(l => l.Id == _config.SelectedLayerId) ?? _config.Layers[0];
                _config.SelectedLayerId = _selectedLayer.Id;
            }
            else
            {
                _selectedLayer = null;
                _config.SelectedLayerId = "";
            }

            if (_config.Groups != null && _config.Groups.Count > 0)
            {
                _selectedGroup = _config.Groups.Find(g => g.Id == _config.SelectedGroupId) ?? _config.Groups[0];
                _config.SelectedGroupId = _selectedGroup.Id;
            }
            else
            {
                _selectedGroup = null;
                _config.SelectedGroupId = "";
            }
        }

        private void ScheduleSave()
        {
            if (_saveDebounceTimer == null)
            {
                _saveDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
                _saveDebounceTimer.Tick += (s, e) =>
                {
                    _saveDebounceTimer.Stop();
                    _config.Save();
                };
            }
            _saveDebounceTimer.Stop();
            _saveDebounceTimer.Start();
        }

        private void FlushSave()
        {
            if (_saveDebounceTimer != null && _saveDebounceTimer.IsEnabled)
            {
                _saveDebounceTimer.Stop();
            }
            _config.Save();
        }

        public void FlushConfigOnExit()
        {
            SaveColumnRatios(saveImmediately: false);
            FlushSave();
        }

        public bool RegisterHotKeysWithFeedback(bool notifyOnFailure = true)
        {
            if (_hotKeyManager == null) return true;
            bool ok = false;
            try
            {
                ok = _hotKeyManager.Register(_config.ToggleHotKeyVK, _config.ToggleHotKeyMod, _config.SettingsHotKeyVK, _config.SettingsHotKeyMod);
            }
            catch
            {
                ok = false;
            }

            if (!ok && notifyOnFailure)
            {
                List<string> failed = new List<string>();
                if (!_hotKeyManager.LastOverlayRegistered) failed.Add("开关准星 (" + _config.ToggleHotKeyName + ")");
                if (!_hotKeyManager.LastSettingsRegistered) failed.Add("呼出面板 (" + _config.SettingsHotKeyName + ")");
                if (failed.Count == 0) failed.Add(_config.ToggleHotKeyName + " / " + _config.SettingsHotKeyName);
                MessageBox.Show(
                    "以下全局快捷键注册失败（可能已被游戏或其它软件占用）：\n" + string.Join("\n", failed.ToArray()) + "\n\n请在「常规设置」中更换为其他按键或组合键。",
                    "快捷键冲突提醒",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            return ok;
        }

        public void ApplyLoadedConfig(AppConfig newConfig)
        {
            if (newConfig == null) return;
            _config = newConfig;
            SyncSelectedRefs();
            FlushSave();

            _isUpdatingUi = true;
            try
            {
                if (_chkAutoRefreshRes != null) _chkAutoRefreshRes.IsChecked = _config.AutoRefreshOnResolutionChange;
                if (_chkStartWithWindows != null) _chkStartWithWindows.IsChecked = _config.StartWithWindows;
                if (_chkAutoElevateOnStart != null) _chkAutoElevateOnStart.IsChecked = _config.AutoElevateOnStart;
                if (_chkLegacyMouseHook != null) _chkLegacyMouseHook.IsChecked = _config.EnableLegacyLowLevelMouseHook;
                if (_chkRightMouseToggleMode != null) _chkRightMouseToggleMode.IsChecked = _config.RightMouseHideToggleMode;
                SetAutoStartRegistry(_config.StartWithWindows);
                PopulateMonitorComboBox();
                if (_cboThemePresets != null) _cboThemePresets.SelectedIndex = GetThemePresetIndex(_config.ThemePreset);
                if (_cboPreviewBg != null) _cboPreviewBg.SelectedIndex = GetBgComboIndex(_config.PreviewBackground);
                if (_chkPixelGrid != null) _chkPixelGrid.IsChecked = _config.ShowPixelGrid;
                if (_txtZoomVal != null) _txtZoomVal.Text = string.Format("{0}x", _config.PreviewZoom);
                if (_txtWindowWallpaperPath != null)
                {
                    _txtWindowWallpaperPath.Text = !string.IsNullOrEmpty(_config.WindowBgImagePath)
                        ? _config.WindowBgImagePath
                        : "(未设置背景图片，使用主题底色)";
                }
                if (_sliderWindowWallpaperOpacity != null)
                {
                    SetSliderRangeAndValue(_sliderWindowWallpaperOpacity, null, 5, 100,
                        _config.WindowBgOpacity > 0 ? _config.WindowBgOpacity * 100.0 : 35.0,
                        true, 5, 100);
                }
                if (_btnRecordOverlayKey != null)
                {
                    _btnRecordOverlayKey.Content = string.Format("【{0}】点击修改", _config.ToggleHotKeyName);
                }
                if (_btnRecordSettingsKey != null)
                {
                    _btnRecordSettingsKey.Content = string.Format("【{0}】点击修改", _config.SettingsHotKeyName);
                }
            }
            finally
            {
                _isUpdatingUi = false;
            }

            if (_overlayWindow != null)
            {
                _overlayWindow.TargetMonitorIndex = _config.TargetMonitorIndex;
                _overlayWindow.AutoRefreshEnabled = _config.AutoRefreshOnResolutionChange;
                _overlayWindow.AllowLegacyLowLevelHook = _config.EnableLegacyLowLevelMouseHook;
                _overlayWindow.SetRightMouseHideToggleMode(_config.RightMouseHideToggleMode);
                _overlayWindow.SetLayers(_config.Layers);
                _overlayWindow.SetOverlayActive(_config.OverlayEnabled);
                _overlayWindow.CheckAndRefreshResolution(false);
            }

            RegisterHotKeysWithFeedback(true);
            Program.UpdateTrayHotKeyText(_config.ToggleHotKeyName, _config.SettingsHotKeyName);

            SyncUiColorInputs();
            ApplyThemeToAllControls();
            UpdateLockStatusUI();
            if (_zoomPillsPanel != null) UpdateZoomPillsStyles(_zoomPillsPanel);
            UpdatePreviewSwitchStyles();
            RefreshGroupList();
            RefreshLayerList();
            LoadSelectedLayerIntoInspector();
            UpdateWindowBackground(reloadImage: true);
            UpdatePreviewBackground();
            UpdatePreview();
            UpdateResolutionUI();
        }

        // ======================= Screen Resolution & Centering Methods =======================
        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);
            Dispatcher.BeginInvoke(new Action(() =>
            {
                PopulateMonitorComboBox();
                UpdateResolutionUI();
                if (_overlayWindow != null && _config != null && _config.AutoRefreshOnResolutionChange)
                {
                    _overlayWindow.TriggerResolutionRefreshSequence();
                }
            }), DispatcherPriority.Render);
        }

        public void UpdateResolutionUI(ScreenMetrics m = null)
        {
            if (m == null) m = Win32Helper.GetPrimaryScreenMetrics(_config != null ? _config.TargetMonitorIndex : 0);

            string resDisplay = m.DpiPercent != 100
                ? string.Format("屏幕: {0}×{1} | 缩放: {2}% (中心: {3}, {4})",
                    m.PhysicalWidth, m.PhysicalHeight, m.DpiPercent, m.PhysicalCenterX, m.PhysicalCenterY)
                : string.Format("屏幕: {0}×{1} (中心: {2}, {3})",
                    m.PhysicalWidth, m.PhysicalHeight, m.PhysicalCenterX, m.PhysicalCenterY);

            if (_lblScreenResInfo != null) _lblScreenResInfo.Text = resDisplay;

            if (_lblSettingsResInfo != null)
            {
                _lblSettingsResInfo.Text = m.DpiPercent != 100
                    ? string.Format("物理屏幕分辨率: {0} × {1}  |  Windows 系统缩放: {2}%\n物理中心点: X = {3} px, Y = {4} px  (工作区视口: {5} × {6})",
                        m.PhysicalWidth, m.PhysicalHeight, m.DpiPercent, m.PhysicalCenterX, m.PhysicalCenterY, (int)m.DipWidth, (int)m.DipHeight)
                    : string.Format("物理屏幕分辨率: {0} × {1}  |  物理中心点: X = {2} px, Y = {3} px",
                        m.PhysicalWidth, m.PhysicalHeight, m.PhysicalCenterX, m.PhysicalCenterY);
            }

            if (_txtBottomStatus != null)
            {
                _txtBottomStatus.Text = m.DpiPercent != 100
                    ? string.Format("分辨率: {0}×{1} (缩放 {2}%) · {3}", m.PhysicalWidth, m.PhysicalHeight, m.DpiPercent, AppConfig.AppVersion)
                    : string.Format("分辨率: {0}×{1} · {2}", m.PhysicalWidth, m.PhysicalHeight, AppConfig.AppVersion);
            }

            UpdateOverlayDiagnosticUI();

            // Clamp against VirtualScreen across ALL monitors so secondary-monitor windows aren't pulled back
            double vLeft = SystemParameters.VirtualScreenLeft;
            double vTop = SystemParameters.VirtualScreenTop;
            double vRight = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop + SystemParameters.VirtualScreenHeight;

            if (Left > vRight - 80 || Left + Width < vLeft + 80 || Top > vBottom - 80 || Top + Height < vTop + 40)
            {
                Left = vLeft + Math.Max(0, (m.DipWidth - Width) / 2);
                Top = vTop + Math.Max(0, (m.DipHeight - Height) / 2);
            }
        }

        public void CheckAndRefreshResolution(bool isManual = false)
        {
            PopulateMonitorComboBox();
            if (_overlayWindow != null)
            {
                _overlayWindow.CheckAndRefreshResolution(true);
            }
            ScreenMetrics m = Win32Helper.GetPrimaryScreenMetrics(_config != null ? _config.TargetMonitorIndex : 0);
            UpdateResolutionUI(m);
            UpdatePreview();

            if (isManual)
            {
                string msg = m.DpiPercent != 100
                    ? string.Format("分辨率: {0}×{1} (缩放 {2}%)\n中心点: X={3}, Y={4}", m.PhysicalWidth, m.PhysicalHeight, m.DpiPercent, m.PhysicalCenterX, m.PhysicalCenterY)
                    : string.Format("分辨率: {0}×{1}\n中心点: X={2}, Y={3}", m.PhysicalWidth, m.PhysicalHeight, m.PhysicalCenterX, m.PhysicalCenterY);
                MessageBox.Show(msg, "分辨率已刷新", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        public void SetHotKeyManager(HotKeyManager hotkeys, bool registerNow = false)
        {
            _hotKeyManager = hotkeys;
            if (registerNow && _hotKeyManager != null)
            {
                RegisterHotKeysWithFeedback(true);
            }
        }

        private void LoadAppIcon()
        {
            try
            {
                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "app.ico");
                if (File.Exists(icoPath))
                {
                    Icon = BitmapFrame.Create(new Uri(icoPath, UriKind.Absolute));
                    return;
                }

                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                using (System.Drawing.Icon sysIcon = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                {
                    if (sysIcon != null)
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            sysIcon.Save(ms);
                            ms.Seek(0, SeekOrigin.Begin);
                            Icon = BitmapFrame.Create(ms, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                        }
                    }
                }
            }
            catch { }
        }

        public void ShowWindowAnimated()
        {
            _isHidingAnimated = false;
            Show();
            WindowState = WindowState.Normal;
            Activate();
            PlayStartupAnimation();
        }

        public void HideWindowAnimated()
        {
            if (!IsVisible) return;
            if (_hostGrid == null)
            {
                Hide();
                return;
            }
            _isHidingAnimated = true;
            try
            {
                ScaleTransform st = new ScaleTransform(1.0, 1.0);
                _hostGrid.RenderTransformOrigin = new Point(0.5, 0.5);
                _hostGrid.RenderTransform = st;
                CubicEase easeIn = new CubicEase { EasingMode = EasingMode.EaseIn };
                DoubleAnimation sAnim = new DoubleAnimation(1.0, 0.975, TimeSpan.FromMilliseconds(130)) { EasingFunction = easeIn };
                DoubleAnimation oAnim = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(130)) { EasingFunction = easeIn };
                oAnim.Completed += (s, e) =>
                {
                    if (!_isHidingAnimated) return;
                    _isHidingAnimated = false;
                    Hide();
                    _hostGrid.BeginAnimation(UIElement.OpacityProperty, null);
                    _hostGrid.Opacity = 1.0;
                    _hostGrid.RenderTransform = Transform.Identity;
                };
                st.BeginAnimation(ScaleTransform.ScaleXProperty, sAnim);
                st.BeginAnimation(ScaleTransform.ScaleYProperty, sAnim);
                _hostGrid.BeginAnimation(UIElement.OpacityProperty, oAnim);
            }
            catch
            {
                _isHidingAnimated = false;
                Hide();
            }
        }

        internal static void AnimateEntrance(UIElement target, double offsetX, double offsetY, double startScale, int durationMs, int beginDelayMs = 0, double startOpacity = 0.0)
        {
            if (target == null) return;
            CubicEase easeOut = new CubicEase { EasingMode = EasingMode.EaseOut };
            TimeSpan dur = TimeSpan.FromMilliseconds(durationMs);
            TimeSpan delay = TimeSpan.FromMilliseconds(beginDelayMs);

            TransformGroup tg = new TransformGroup();
            ScaleTransform st = new ScaleTransform(startScale, startScale);
            TranslateTransform tt = new TranslateTransform(offsetX, offsetY);
            tg.Children.Add(st);
            tg.Children.Add(tt);
            target.RenderTransformOrigin = new Point(0.5, 0.5);
            target.RenderTransform = tg;

            if (Math.Abs(startScale - 1.0) > 0.001)
            {
                DoubleAnimation sAnim = new DoubleAnimation(startScale, 1.0, dur) { BeginTime = delay, EasingFunction = easeOut };
                st.BeginAnimation(ScaleTransform.ScaleXProperty, sAnim);
                st.BeginAnimation(ScaleTransform.ScaleYProperty, sAnim);
            }
            if (Math.Abs(offsetX) > 0.01)
            {
                tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(offsetX, 0.0, dur) { BeginTime = delay, EasingFunction = easeOut });
            }
            if (Math.Abs(offsetY) > 0.01)
            {
                tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(offsetY, 0.0, dur) { BeginTime = delay, EasingFunction = easeOut });
            }
            target.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(startOpacity, 1.0, TimeSpan.FromMilliseconds(Math.Max(100, durationMs - 20)))
            {
                BeginTime = delay,
                EasingFunction = easeOut
            });
        }

        internal static void AnimatePulse(UIElement target, double startScale = 0.93, int durationMs = 170)
        {
            if (target == null) return;
            ScaleTransform st = new ScaleTransform(startScale, startScale);
            target.RenderTransformOrigin = new Point(0.5, 0.5);
            target.RenderTransform = st;
            DoubleAnimation sAnim = new DoubleAnimation(startScale, 1.0, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = new BackEase { Amplitude = 0.45, EasingMode = EasingMode.EaseOut }
            };
            st.BeginAnimation(ScaleTransform.ScaleXProperty, sAnim);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, sAnim);
        }

        public void PlayStartupAnimation()
        {
            if (_hostGrid == null) return;
            _hostGrid.BeginAnimation(UIElement.OpacityProperty, null);
            _hostGrid.Opacity = 1.0;
            AnimateEntrance(_hostGrid, 0.0, 14.0, 0.96, 280, 0, 0.0);

            if (_navPanel != null)
            {
                AnimateEntrance(_navPanel, -10.0, 0.0, 1.0, 260, 70, 0.35);
            }
            if (_logoText != null)
            {
                DoubleAnimation glowAnim = new DoubleAnimation(0.25, 1.0, TimeSpan.FromMilliseconds(380))
                {
                    BeginTime = TimeSpan.FromMilliseconds(60),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                _logoText.BeginAnimation(UIElement.OpacityProperty, glowAnim);
            }
        }

        private void BuildUI()
        {
            _hostGrid = new Grid();

            _windowBgImage = new Image { Stretch = Stretch.UniformToFill };
            _windowDarkOverlay = new Border { Background = new SolidColorBrush(Color.FromArgb(175, 14, 14, 22)) };
            _hostGrid.Children.Add(_windowBgImage);
            _hostGrid.Children.Add(_windowDarkOverlay);

            Grid rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(60) });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(42) });

            this.SetResourceReference(Control.BackgroundProperty, "ThemeBgBrush");

            // 1. Top Bar
            Border topBorder = new Border
            {
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(15, 10, 15, 10)
            };
            topBorder.SetResourceReference(Border.BackgroundProperty, "ThemeWindowBarBrush");
            topBorder.SetResourceReference(Border.BorderBrushProperty, "ThemeBorderBrush");
            Grid topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titlePanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            if (this.Icon != null)
            {
                Image imgLogo = new Image
                {
                    Source = this.Icon,
                    Width = 24,
                    Height = 24,
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    SnapsToDevicePixels = true
                };
                RenderOptions.SetBitmapScalingMode(imgLogo, BitmapScalingMode.HighQuality);
                titlePanel.Children.Add(imgLogo);
            }

            _logoText = new TextBlock
            {
                Text = "SCREEN CROSSHAIR",
                FontWeight = FontWeights.Bold,
                FontSize = 17,
                VerticalAlignment = VerticalAlignment.Center
            };
            _logoText.SetResourceReference(TextBlock.ForegroundProperty, "ThemeAccentBrush");
            titlePanel.Children.Add(_logoText);

            Border badgeVer = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(40, 10, 132, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(90, 10, 132, 255)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(7, 2, 7, 2),
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            TextBlock txtVer = new TextBlock
            {
                Text = AppConfig.AppVersion,
                FontSize = 11,
                FontWeight = FontWeights.Bold
            };
            txtVer.SetResourceReference(TextBlock.ForegroundProperty, "ThemeAccentBrush");
            badgeVer.Child = txtVer;
            titlePanel.Children.Add(badgeVer);

            TextBlock txtAuthorHeader = CreateThemedSubText("by zhezhi", 11);
            txtAuthorHeader.FontWeight = FontWeights.SemiBold;
            txtAuthorHeader.Margin = new Thickness(8, 1, 0, 0);
            txtAuthorHeader.VerticalAlignment = VerticalAlignment.Center;
            titlePanel.Children.Add(txtAuthorHeader);
            Grid.SetColumn(titlePanel, 0);

            _navPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(24, 0, 0, 0) };
            _tabBtnDesigner = CreateTabNavButton("准星设计", true);
            _tabBtnDesigner.Margin = new Thickness(0, 0, 8, 0);
            _tabBtnDesigner.Click += (s, e) => SwitchTab(true);

            _tabBtnSettings = CreateTabNavButton("常规设置", false);
            _tabBtnSettings.Click += (s, e) => SwitchTab(false);

            _navPanel.Children.Add(_tabBtnDesigner);
            _navPanel.Children.Add(_tabBtnSettings);
            Grid.SetColumn(_navPanel, 1);

            StackPanel topActions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _statusBadge = new TextBlock
            {
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Margin = new Thickness(0, 0, 12, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            _btnToggleOverlay = CreateButton("", 130, 32, false);
            _btnToggleOverlay.Click += (s, e) => ToggleOverlay();

            Button btnMinimize = CreateButton("最小化", 78, 32, false);
            btnMinimize.ToolTip = "隐藏主面板到系统托盘";
            btnMinimize.Margin = new Thickness(8, 0, 0, 0);
            btnMinimize.Click += (s, e) => HideWindowAnimated();

            topActions.Children.Add(_statusBadge);
            topActions.Children.Add(_btnToggleOverlay);
            topActions.Children.Add(btnMinimize);
            Grid.SetColumn(topActions, 2);

            topGrid.Children.Add(titlePanel);
            topGrid.Children.Add(_navPanel);
            topGrid.Children.Add(topActions);
            topBorder.Child = topGrid;
            Grid.SetRow(topBorder, 0);
            rootGrid.Children.Add(topBorder);

            // 2. Main Content Tabs
            _mainContentGrid = new Grid();

            _designerTabGrid = BuildDesignerTab();
            _mainContentGrid.Children.Add(_designerTabGrid);

            _settingsTabScroll = BuildSettingsTab();
            _settingsTabScroll.Visibility = Visibility.Collapsed;
            _mainContentGrid.Children.Add(_settingsTabScroll);

            Grid.SetRow(_mainContentGrid, 1);
            rootGrid.Children.Add(_mainContentGrid);

            // 3. Bottom Bar
            Border bottomBorder = new Border
            {
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(15, 6, 15, 6)
            };
            bottomBorder.SetResourceReference(Border.BackgroundProperty, "ThemeHeaderBrush");
            bottomBorder.SetResourceReference(Border.BorderBrushProperty, "ThemeBorderBrush");
            Grid bottomGrid = new Grid();
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel botLeftStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            Border badgeFree = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(40, 255, 69, 58)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(140, 255, 69, 58)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 2.5, 8, 2.5),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            TextBlock txtFree = new TextBlock
            {
                Text = "by zhezhi · 免费软件 禁止盗卖",
                Foreground = new SolidColorBrush(Color.FromRgb(255, 105, 97)),
                FontWeight = FontWeights.Bold,
                FontSize = 11.5
            };
            badgeFree.Child = txtFree;
            botLeftStack.Children.Add(badgeFree);

            _txtBottomStatus = CreateThemedSubText("", 11.5);
            _txtBottomStatus.FontWeight = FontWeights.SemiBold;
            _txtBottomStatus.VerticalAlignment = VerticalAlignment.Center;
            botLeftStack.Children.Add(_txtBottomStatus);
            Grid.SetColumn(botLeftStack, 0);

            StackPanel botActions = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnSave = CreateThemedActionButton("保存配置", 88, 28);
            btnSave.Click += (s, e) =>
            {
                SaveColumnRatios(saveImmediately: false);
                FlushSave();
                MessageBox.Show("配置已保存", "ScreenCrosshair " + AppConfig.AppVersion, MessageBoxButton.OK, MessageBoxImage.Information);
            };
            Button btnQuit = CreateButton("退出程序", 80, 28, false);
            btnQuit.Margin = new Thickness(8, 0, 0, 0);
            btnQuit.Click += (s, e) =>
            {
                SaveColumnRatios(saveImmediately: false);
                FlushSave();
                Application.Current.Shutdown();
            };
            botActions.Children.Add(btnSave);
            botActions.Children.Add(btnQuit);
            Grid.SetColumn(botActions, 1);

            bottomGrid.Children.Add(botLeftStack);
            bottomGrid.Children.Add(botActions);
            bottomBorder.Child = bottomGrid;
            Grid.SetRow(bottomBorder, 2);
            rootGrid.Children.Add(bottomBorder);

            _hostGrid.Children.Add(rootGrid);
            Content = _hostGrid;
        }

        private void SwitchTab(bool isDesigner)
        {
            _designerTabGrid.Visibility = isDesigner ? Visibility.Visible : Visibility.Collapsed;
            _settingsTabScroll.Visibility = isDesigner ? Visibility.Collapsed : Visibility.Visible;

            if (isDesigner)
            {
                _tabBtnDesigner.BorderThickness = new Thickness(0);
                _tabBtnDesigner.SetResourceReference(Control.BackgroundProperty, "ThemeAccentBrush");
                _tabBtnDesigner.SetResourceReference(Control.ForegroundProperty, "ThemeAccentFgBrush");

                _tabBtnSettings.BorderThickness = new Thickness(1);
                _tabBtnSettings.SetResourceReference(Control.BackgroundProperty, "ThemeCardBrush");
                _tabBtnSettings.SetResourceReference(Control.ForegroundProperty, "ThemeTextBrush");
                _tabBtnSettings.SetResourceReference(Control.BorderBrushProperty, "ThemeBorderBrush");

                UpdateOverlayDiagnosticUI();
                AnimatePulse(_tabBtnDesigner, 0.94, 170);
                AnimateEntrance(_designerTabGrid, -22.0, 0.0, 1.0, 220, 0, 0.4);
            }
            else
            {
                _tabBtnDesigner.BorderThickness = new Thickness(1);
                _tabBtnDesigner.SetResourceReference(Control.BackgroundProperty, "ThemeCardBrush");
                _tabBtnDesigner.SetResourceReference(Control.ForegroundProperty, "ThemeTextBrush");
                _tabBtnDesigner.SetResourceReference(Control.BorderBrushProperty, "ThemeBorderBrush");

                _tabBtnSettings.BorderThickness = new Thickness(0);
                _tabBtnSettings.SetResourceReference(Control.BackgroundProperty, "ThemeAccentBrush");
                _tabBtnSettings.SetResourceReference(Control.ForegroundProperty, "ThemeAccentFgBrush");

                UpdateOverlayDiagnosticUI();
                AnimatePulse(_tabBtnSettings, 0.94, 170);
                AnimateEntrance(_settingsTabScroll, 22.0, 0.0, 1.0, 220, 0, 0.4);
            }
        }
    }
}
