using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using CrosshairMaster.Models;
using CrosshairMaster.Utils;

namespace CrosshairMaster.Views
{
    public partial class MainWindow : Window
    {
        private ScrollViewer BuildSettingsTab()
        {
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(25, 15, 25, 20)
            };

            StackPanel settingsPanel = new StackPanel();

            settingsPanel.Children.Add(CreateSettingsCard(
                "全局快捷键",
                "支持单键与组合键（如 F8、Alt+F8），点击后按下按键绑定，按 ESC 取消。",
                BuildHotkeySettingsContent()
            ));

            settingsPanel.Children.Add(CreateSettingsCard(
                "外观与配色",
                "切换预设主题或自定义窗口、按钮与文字配色。",
                BuildThemeSettingsContent()
            ));

            settingsPanel.Children.Add(CreateSettingsCard(
                "面板背景图",
                "可导入本地图片作为控制面板背景并调整透明度。",
                BuildWindowWallpaperContent()
            ));

            settingsPanel.Children.Add(CreateSettingsCard(
                "屏幕与显示器",
                "多显示器选择、分辨率与 DPI 变更时自动对齐屏幕正中心。",
                BuildResolutionSettingsContent()
            ));

            settingsPanel.Children.Add(CreateSettingsCard(
                "配置备份与重置",
                "导出/导入 JSON 配置文件，或一键恢复初始设置。",
                BuildConfigManagerContent()
            ));

            settingsPanel.Children.Add(CreateSettingsCard(
                "启动与游戏兼容",
                "配置开机自启动、反作弊安全模式与低级鼠标钩子选项。",
                BuildAutoStartContent()
            ));

            scroll.Content = settingsPanel;
            return scroll;
        }

        private void PopulateMonitorComboBox()
        {
            if (_cboMonitor == null) return;
            bool wasUpdating = _isUpdatingUi;
            _isUpdatingUi = true;
            try
            {
                _cboMonitor.Items.Clear();
                var monitors = Win32Helper.GetAllScreenMetrics();
                if (monitors != null && monitors.Count > 0)
                {
                    for (int i = 0; i < monitors.Count; i++)
                    {
                        ScreenMetrics scr = monitors[i];
                        string scaleTag = scr.DpiPercent != 100 ? string.Format(" ({0}%)", scr.DpiPercent) : "";
                        _cboMonitor.Items.Add(string.Format("显示器 {0}: {1}×{2}{3} {4}",
                            i + 1, scr.PhysicalWidth, scr.PhysicalHeight, scaleTag, scr.IsPrimary ? "(主屏)" : "(副屏)"));
                    }
                    int targetIdx = (_config.TargetMonitorIndex >= 0 && _config.TargetMonitorIndex < monitors.Count)
                        ? _config.TargetMonitorIndex
                        : 0;
                    _config.TargetMonitorIndex = targetIdx;
                    _cboMonitor.SelectedIndex = targetIdx;
                }
            }
            finally
            {
                _isUpdatingUi = wasUpdating;
            }
        }

        private UIElement BuildResolutionSettingsContent()
        {
            StackPanel p = new StackPanel();

            _lblSettingsResInfo = CreateThemedText("", 12, FontWeights.Bold);
            _lblSettingsResInfo.Margin = new Thickness(0, 2, 0, 6);
            p.Children.Add(_lblSettingsResInfo);

            StackPanel monRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 8) };
            TextBlock lblMon = CreateThemedText("目标显示器：", 11.5, FontWeights.Normal);
            lblMon.VerticalAlignment = VerticalAlignment.Center;
            lblMon.Margin = new Thickness(0, 0, 8, 0);
            monRow.Children.Add(lblMon);

            _cboMonitor = new ComboBox { Width = 280, Height = 26 };
            PopulateMonitorComboBox();
            _cboMonitor.SelectionChanged += (s, e) =>
            {
                if (!_isUpdatingUi && _cboMonitor.SelectedIndex >= 0)
                {
                    _config.TargetMonitorIndex = _cboMonitor.SelectedIndex;
                    if (_overlayWindow != null)
                    {
                        _overlayWindow.TargetMonitorIndex = _config.TargetMonitorIndex;
                    }
                    FlushSave();
                    CheckAndRefreshResolution(false);
                }
            };
            monRow.Children.Add(_cboMonitor);
            p.Children.Add(monRow);

            _chkAutoRefreshRes = CreateThemedCheckBox("屏幕分辨率改变时自动重新对齐中心", _config.AutoRefreshOnResolutionChange, 11.5);
            _chkAutoRefreshRes.Margin = new Thickness(0, 4, 0, 8);
            _chkAutoRefreshRes.Checked += (s, e) =>
            {
                if (_isUpdatingUi) return;
                _config.AutoRefreshOnResolutionChange = true;
                if (_overlayWindow != null) _overlayWindow.AutoRefreshEnabled = true;
                FlushSave();
            };
            _chkAutoRefreshRes.Unchecked += (s, e) =>
            {
                if (_isUpdatingUi) return;
                _config.AutoRefreshOnResolutionChange = false;
                if (_overlayWindow != null) _overlayWindow.AutoRefreshEnabled = false;
                FlushSave();
            };
            p.Children.Add(_chkAutoRefreshRes);

            StackPanel btnRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 4) };
            Button btnManualCheck = CreateThemedActionButton("重新检测并对齐中心", double.NaN, 28);
            btnManualCheck.Padding = new Thickness(14, 0, 14, 0);
            btnManualCheck.Click += (s, e) => CheckAndRefreshResolution(true);
            btnRow.Children.Add(btnManualCheck);

            Button btnRefreshDiag = CreateButton("刷新实时诊断", double.NaN, 28, false);
            btnRefreshDiag.Padding = new Thickness(12, 0, 12, 0);
            btnRefreshDiag.Margin = new Thickness(8, 0, 0, 0);
            btnRefreshDiag.Click += (s, e) => UpdateOverlayDiagnosticUI();
            btnRow.Children.Add(btnRefreshDiag);
            p.Children.Add(btnRow);

            TextBlock desc = CreateThemedSubText("兼容说明：《三角洲行动》等 DX12/UE5 反作弊游戏请在游戏中设为「无边框窗口化 / 全屏窗口化」，并建议以管理员权限运行本程序；本软件零进程句柄读取、不注入任何游戏进程。", 10.5);
            desc.TextWrapping = TextWrapping.Wrap;
            desc.Margin = new Thickness(0, 8, 0, 6);
            p.Children.Add(desc);

            Border diagBox = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 2, 0, 0)
            };
            diagBox.SetResourceReference(Border.BackgroundProperty, "ThemeHeaderBrush");
            diagBox.SetResourceReference(Border.BorderBrushProperty, "ThemeBorderBrush");
            _lblOverlayDiagStatus = CreateThemedSubText("", 10.5);
            _lblOverlayDiagStatus.TextWrapping = TextWrapping.Wrap;
            diagBox.Child = _lblOverlayDiagStatus;
            p.Children.Add(diagBox);
            UpdateOverlayDiagnosticUI();

            return p;
        }

        private Grid CreateHotkeyRow(string labelText, string initialKeyName, string tipText, out Button recordBtn, Action<Button> onRecordStart)
        {
            Grid row = new Grid { Margin = new Thickness(0, 4, 0, 8) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock lbl = CreateThemedText(labelText, 12, FontWeights.Normal);
            lbl.VerticalAlignment = VerticalAlignment.Center;

            Button btn = CreateButton(string.Format("【{0}】点击修改", initialKeyName), 160, 30, false);
            btn.Click += (s, e) => onRecordStart(btn);
            recordBtn = btn;

            TextBlock tip = CreateThemedSubText(tipText, 11);
            tip.VerticalAlignment = VerticalAlignment.Center;
            tip.Margin = new Thickness(15, 0, 0, 0);

            Grid.SetColumn(lbl, 0);
            Grid.SetColumn(btn, 1);
            Grid.SetColumn(tip, 2);
            row.Children.Add(lbl);
            row.Children.Add(btn);
            row.Children.Add(tip);
            return row;
        }

        private UIElement BuildHotkeySettingsContent()
        {
            StackPanel p = new StackPanel();

            p.Children.Add(CreateHotkeyRow(
                "开关准星快捷键:",
                _config.ToggleHotKeyName,
                "默认按键为 F8，支持任意按键或组合键（如 Alt+F8）",
                out _btnRecordOverlayKey,
                btn =>
                {
                    _isRecordingOverlayKey = true;
                    _isRecordingSettingsKey = false;
                    btn.Content = "[请按下目标按键...]";
                    ApplyButtonStyleType(btn, ButtonKind.Danger);
                    if (_btnRecordSettingsKey != null)
                    {
                        _btnRecordSettingsKey.Content = string.Format("【{0}】点击修改", _config.SettingsHotKeyName);
                        ApplyButtonStyleType(_btnRecordSettingsKey, ButtonKind.Neutral);
                    }
                }));

            p.Children.Add(CreateHotkeyRow(
                "呼出/隐藏面板快捷键:",
                _config.SettingsHotKeyName,
                "默认按键为 F10",
                out _btnRecordSettingsKey,
                btn =>
                {
                    _isRecordingSettingsKey = true;
                    _isRecordingOverlayKey = false;
                    btn.Content = "[请按下目标按键...]";
                    ApplyButtonStyleType(btn, ButtonKind.Danger);
                    if (_btnRecordOverlayKey != null)
                    {
                        _btnRecordOverlayKey.Content = string.Format("【{0}】点击修改", _config.ToggleHotKeyName);
                        ApplyButtonStyleType(_btnRecordOverlayKey, ButtonKind.Neutral);
                    }
                }));

            Button btnResetHk = CreateButton("恢复默认快捷键 (F8 / F10)", 180, 28, false);
            btnResetHk.Margin = new Thickness(0, 4, 0, 0);
            btnResetHk.Click += (s, e) =>
            {
                _isRecordingOverlayKey = false;
                _isRecordingSettingsKey = false;
                _config.ToggleHotKeyVK = 0x77;
                _config.ToggleHotKeyMod = 0;
                _config.ToggleHotKeyName = "F8";
                _config.SettingsHotKeyVK = 0x79;
                _config.SettingsHotKeyMod = 0;
                _config.SettingsHotKeyName = "F10";

                RegisterHotKeysWithFeedback(true);
                _btnRecordOverlayKey.Content = "【F8】点击修改";
                _btnRecordSettingsKey.Content = "【F10】点击修改";
                ApplyButtonStyleType(_btnRecordOverlayKey, ButtonKind.Neutral);
                ApplyButtonStyleType(_btnRecordSettingsKey, ButtonKind.Neutral);
                Program.UpdateTrayHotKeyText(_config.ToggleHotKeyName, _config.SettingsHotKeyName);
                UpdateStatusBadge();
                FlushSave();
                MessageBox.Show("快捷键已恢复默认 (F8 / F10)", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            };
            p.Children.Add(btnResetHk);

            return p;
        }

        private sealed class UiColorFieldDef
        {
            public readonly string Title;
            public readonly Func<string> Getter;
            public readonly Action<string> Setter;
            public UiColorFieldDef(string title, Func<string> getter, Action<string> setter)
            {
                Title = title;
                Getter = getter;
                Setter = setter;
            }
        }

        private UIElement BuildThemeSettingsContent()
        {
            _uiColorEditors.Clear();
            StackPanel p = new StackPanel();

            Grid r1 = new Grid { Margin = new Thickness(0, 4, 0, 8) };
            r1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            r1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
            r1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBlock lbl1 = CreateThemedText("预设主题风格:", 12, FontWeights.Normal);
            lbl1.VerticalAlignment = VerticalAlignment.Center;
            _cboThemePresets = new ComboBox { Height = 28 };
            foreach (ThemePresetDef preset in ThemePresets)
            {
                _cboThemePresets.Items.Add(preset.ComboLabel);
            }
            _cboThemePresets.SelectedIndex = GetThemePresetIndex(_config.ThemePreset);
            _cboThemePresets.SelectionChanged += (s, e) =>
            {
                if (!_isUpdatingUi && _cboThemePresets.SelectedIndex >= 0 && _cboThemePresets.SelectedIndex < ThemePresets.Length)
                {
                    ApplyThemePreset(ThemePresets[_cboThemePresets.SelectedIndex].Key);
                }
            };
            Grid.SetColumn(lbl1, 0);
            Grid.SetColumn(_cboThemePresets, 1);
            r1.Children.Add(lbl1);
            r1.Children.Add(_cboThemePresets);
            p.Children.Add(r1);

            WrapPanel pillPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
            foreach (ThemePresetDef preset in ThemePresets)
            {
                if (!preset.ShowAsPill) continue;
                ThemePresetDef target = preset;
                Button btn = new Button
                {
                    Content = target.PillLabel,
                    Height = 26,
                    Padding = new Thickness(10, 2, 10, 2),
                    Margin = new Thickness(0, 0, 6, 6),
                    Background = new SolidColorBrush(target.PillColor),
                    Foreground = GetContrastForeground(target.PillColor),
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 11,
                    BorderThickness = new Thickness(0)
                };
                btn.Click += (s, e) => ApplyThemePreset(target.Key);
                pillPanel.Children.Add(btn);
            }
            p.Children.Add(pillPanel);

            Border sepHeader = new Border
            {
                BorderThickness = new Thickness(0, 1, 0, 1),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 4, 0, 8),
                CornerRadius = new CornerRadius(6)
            };
            sepHeader.SetResourceReference(Border.BackgroundProperty, "ThemeHeaderBrush");
            sepHeader.SetResourceReference(Border.BorderBrushProperty, "ThemeBorderBrush");
            sepHeader.Child = CreateThemedText("界面元素配色微调:", 12, FontWeights.Bold);
            p.Children.Add(sepHeader);

            Action onColorChanged = () =>
            {
                ApplyThemeToAllControls();
                ScheduleSave();
            };

            UiColorFieldDef[] colorFields = new UiColorFieldDef[]
            {
                new UiColorFieldDef("窗口背景", () => _config.UiBgColorHex, v => _config.UiBgColorHex = v),
                new UiColorFieldDef("卡片面板背景", () => _config.UiCardColorHex, v => _config.UiCardColorHex = v),
                new UiColorFieldDef("顶栏与底栏", () => _config.UiHeaderColorHex, v => _config.UiHeaderColorHex = v),
                new UiColorFieldDef("边框线条", () => _config.UiBorderColorHex, v => _config.UiBorderColorHex = v),
                new UiColorFieldDef("输入框与下拉框背景", () => _config.UiInputBgColorHex, v => _config.UiInputBgColorHex = v),
                new UiColorFieldDef("输入框文本颜色", () => _config.UiInputTextColorHex, v => _config.UiInputTextColorHex = v),
                new UiColorFieldDef("强调高亮色", () => _config.ThemeAccentHex, v => _config.ThemeAccentHex = v),
                new UiColorFieldDef("主按钮背景", () => _config.UiButtonBgColorHex, v => _config.UiButtonBgColorHex = v),
                new UiColorFieldDef("危险/删除按钮背景", () => _config.UiDangerColorHex, v => _config.UiDangerColorHex = v),
                new UiColorFieldDef("主要文字颜色", () => _config.UiTextColorHex, v => _config.UiTextColorHex = v),
                new UiColorFieldDef("次要说明文字", () => _config.UiSubTextColorHex, v => _config.UiSubTextColorHex = v)
            };

            UniformGrid gridColors = new UniformGrid { Columns = 2, Margin = new Thickness(-4, 0, -4, 8) };
            foreach (UiColorFieldDef field in colorFields)
            {
                gridColors.Children.Add(CreateUiColorRow(field.Title, field.Getter, field.Setter, onColorChanged));
            }
            p.Children.Add(gridColors);

            StackPanel bottomBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
            Button btnResetApple = CreateButton("重置为默认主题", double.NaN, 28, false);
            btnResetApple.Padding = new Thickness(12, 0, 12, 0);
            btnResetApple.Margin = new Thickness(0, 0, 8, 0);
            btnResetApple.Click += (s, e) => ApplyThemePreset("AppleDark");
            bottomBtns.Children.Add(btnResetApple);

            Button btnOledBlack = CreateButton("纯黑高对比模式", double.NaN, 28, false);
            btnOledBlack.Padding = new Thickness(12, 0, 12, 0);
            btnOledBlack.Margin = new Thickness(0, 0, 8, 0);
            btnOledBlack.Click += (s, e) => ApplyThemePreset("HighContrastBlack");
            bottomBtns.Children.Add(btnOledBlack);

            Button btnSaveColors = CreateThemedActionButton("保存配色", double.NaN, 28);
            btnSaveColors.Padding = new Thickness(16, 0, 16, 0);
            btnSaveColors.Click += (s, e) =>
            {
                FlushSave();
                MessageBox.Show("配色方案已保存", "ScreenCrosshair " + AppConfig.AppVersion, MessageBoxButton.OK, MessageBoxImage.Information);
            };
            bottomBtns.Children.Add(btnSaveColors);
            p.Children.Add(bottomBtns);

            return p;
        }

        private UIElement BuildWindowWallpaperContent()
        {
            StackPanel p = new StackPanel();

            StackPanel pathRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 6) };
            Button btnBrowseWp = CreateButton("选择壁纸图片...", 160, 28, false);
            btnBrowseWp.Click += (s, e) =>
            {
                OpenFileDialog dlg = new OpenFileDialog
                {
                    Title = "选择背景壁纸",
                    Filter = "图片文件 (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|所有文件 (*.*)|*.*"
                };
                if (dlg.ShowDialog() == true)
                {
                    _config.WindowBgImagePath = dlg.FileName;
                    _txtWindowWallpaperPath.Text = dlg.FileName;
                    UpdateWindowBackground(reloadImage: true);
                    FlushSave();
                }
            };
            pathRow.Children.Add(btnBrowseWp);

            Button btnClearWp = CreateButton("清除壁纸", 110, 28, false);
            btnClearWp.Margin = new Thickness(10, 0, 0, 0);
            btnClearWp.Click += (s, e) =>
            {
                _config.WindowBgImagePath = "";
                _txtWindowWallpaperPath.Text = "(未设置背景图片，使用主题底色)";
                UpdateWindowBackground(reloadImage: true);
                FlushSave();
            };
            pathRow.Children.Add(btnClearWp);
            p.Children.Add(pathRow);

            _txtWindowWallpaperPath = CreateThemedSubText(
                !string.IsNullOrEmpty(_config.WindowBgImagePath) ? _config.WindowBgImagePath : "(未设置背景图片，使用主题底色)", 11);
            _txtWindowWallpaperPath.Margin = new Thickness(0, 2, 0, 8);
            p.Children.Add(_txtWindowWallpaperPath);

            p.Children.Add(CreateSliderRow("壁纸不透明度 (%):", 5, 100, (_config.WindowBgOpacity > 0 ? _config.WindowBgOpacity * 100.0 : 35),
                out _sliderWindowWallpaperOpacity, val =>
                {
                    _config.WindowBgOpacity = Math.Max(0.05, Math.Min(1.0, val / 100.0));
                    UpdateWindowBackground(reloadImage: false);
                    ScheduleSave();
                }, true, 5, 100));

            return p;
        }

        private UIElement BuildConfigManagerContent()
        {
            StackPanel p = new StackPanel();
            StackPanel btnRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };

            Button btnExport = CreateButton("导出配置为 JSON 文件...", 180, 28, false);
            btnExport.Click += (s, e) =>
            {
                SaveFileDialog sfd = new SaveFileDialog
                {
                    Title = "导出准星配置文件",
                    Filter = "JSON 文件 (*.json)|*.json",
                    FileName = "CrosshairConfig.json"
                };
                if (sfd.ShowDialog() == true)
                {
                    try
                    {
                        string jsonPath = AppConfig.GetConfigPath();
                        FlushSave();
                        File.Copy(jsonPath, sfd.FileName, true);
                        MessageBox.Show("配置已导出", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("导出失败: " + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            };
            btnRow.Children.Add(btnExport);

            Button btnImport = CreateButton("导入外部 JSON 配置文件...", 180, 28, false);
            btnImport.Margin = new Thickness(10, 0, 0, 0);
            btnImport.Click += (s, e) =>
            {
                OpenFileDialog ofd = new OpenFileDialog
                {
                    Title = "导入准星配置文件",
                    Filter = "JSON 文件 (*.json)|*.json"
                };
                if (ofd.ShowDialog() == true)
                {
                    try
                    {
                        string json = File.ReadAllText(ofd.FileName);
                        AppConfig loaded = AppConfig.FromJson(json);
                        ApplyLoadedConfig(loaded);
                        MessageBox.Show("配置导入成功并已保存", "ScreenCrosshair " + AppConfig.AppVersion, MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("导入配置文件失败: " + ex.Message, "导入错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            };
            btnRow.Children.Add(btnImport);

            Button btnResetFactory = CreateButton("恢复出厂默认所有配置", 170, 28, true);
            btnResetFactory.Margin = new Thickness(10, 0, 0, 0);
            btnResetFactory.Click += (s, e) =>
            {
                if (MessageBox.Show("确定要重置所有准星、方案组与设置为默认出厂状态吗？", "确认重置", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    ApplyLoadedConfig(AppConfig.CreateDefaultConfig());
                    MessageBox.Show("已恢复出厂配置", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            };
            btnRow.Children.Add(btnResetFactory);

            p.Children.Add(btnRow);
            return p;
        }

        private UIElement BuildAutoStartContent()
        {
            StackPanel p = new StackPanel();
            _chkStartWithWindows = CreateThemedCheckBox("开机自动启动 (最小化到托盘)", _config.StartWithWindows, 11.5);
            _chkStartWithWindows.Margin = new Thickness(0, 4, 0, 8);
            _chkStartWithWindows.Checked += (s, e) =>
            {
                if (_isUpdatingUi) return;
                _config.StartWithWindows = true;
                SetAutoStartRegistry(true);
                FlushSave();
            };
            _chkStartWithWindows.Unchecked += (s, e) =>
            {
                if (_isUpdatingUi) return;
                _config.StartWithWindows = false;
                SetAutoStartRegistry(false);
                FlushSave();
            };
            p.Children.Add(_chkStartWithWindows);

            _chkAutoElevateOnStart = CreateThemedCheckBox("启动时自动请求管理员权限 (兼容高权限游戏，开机静默自启不弹窗)", _config.AutoElevateOnStart, 11.5);
            _chkAutoElevateOnStart.Margin = new Thickness(0, 0, 0, 8);
            _chkAutoElevateOnStart.ToolTip = "手动打开软件时自动申请管理员权限以兼容高权限反作弊游戏；开机静默托盘自启时不会弹出 UAC 窗口";
            _chkAutoElevateOnStart.Checked += (s, e) =>
            {
                if (_isUpdatingUi) return;
                _config.AutoElevateOnStart = true;
                FlushSave();
            };
            _chkAutoElevateOnStart.Unchecked += (s, e) =>
            {
                if (_isUpdatingUi) return;
                _config.AutoElevateOnStart = false;
                FlushSave();
            };
            p.Children.Add(_chkAutoElevateOnStart);

            _chkLegacyMouseHook = CreateThemedCheckBox("兼容旧游戏低级鼠标钩子 (WH_MOUSE_LL，默认关闭，ACE 等反作弊游戏建议关闭)", _config.EnableLegacyLowLevelMouseHook, 11.5);
            _chkLegacyMouseHook.Margin = new Thickness(0, 0, 0, 4);
            _chkLegacyMouseHook.Checked += (s, e) =>
            {
                if (_isUpdatingUi) return;
                _config.EnableLegacyLowLevelMouseHook = true;
                if (_overlayWindow != null) _overlayWindow.SetAllowLegacyLowLevelHook(true);
                UpdateOverlayDiagnosticUI();
                FlushSave();
            };
            _chkLegacyMouseHook.Unchecked += (s, e) =>
            {
                if (_isUpdatingUi) return;
                _config.EnableLegacyLowLevelMouseHook = false;
                if (_overlayWindow != null) _overlayWindow.SetAllowLegacyLowLevelHook(false);
                UpdateOverlayDiagnosticUI();
                FlushSave();
            };
            p.Children.Add(_chkLegacyMouseHook);

            TextBlock minimalTip = CreateThemedSubText("游戏安全极简模式：当全部启用图层均未勾选“开火/开镜自动隐蔽”时，不注册 Raw Input、不安装任何鼠标钩子、零轮询定时器，以 0% GPU 软件层渲染紧凑小窗叠加显示。", 10.5);
            minimalTip.TextWrapping = TextWrapping.Wrap;
            minimalTip.Margin = new Thickness(0, 0, 0, 10);
            p.Children.Add(minimalTip);

            bool isAdmin = Win32Helper.IsCurrentProcessElevated();
            StackPanel privRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) };
            TextBlock privInfo = CreateThemedSubText(
                isAdmin
                    ? "✓ 当前以管理员权限运行（全兼容管理员权限游戏中的热键与按住隐蔽）"
                    : "当前权限: 普通（若游戏以管理员权限运行，请点击右侧提权重启）",
                11);
            privInfo.VerticalAlignment = VerticalAlignment.Center;
            privRow.Children.Add(privInfo);

            if (!isAdmin)
            {
                Button btnAdmin = CreateThemedActionButton("以管理员权限重启", 145, 26);
                btnAdmin.FontSize = 11;
                btnAdmin.Margin = new Thickness(12, 0, 0, 0);
                btnAdmin.Click += (s, e) => Program.RestartAsAdmin(this);
                privRow.Children.Add(btnAdmin);
            }
            p.Children.Add(privRow);
            return p;
        }

        private static void SetAutoStartRegistry(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        if (enable)
                        {
                            string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                            key.SetValue("CrosshairMaster", "\"" + exePath + "\" --minimized");
                        }
                        else
                        {
                            key.DeleteValue("CrosshairMaster", false);
                        }
                    }
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
            catch (IOException) { }
        }
    }
}
