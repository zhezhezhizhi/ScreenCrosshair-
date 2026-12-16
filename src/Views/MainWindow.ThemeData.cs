using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using CrosshairMaster.Models;
using CrosshairMaster.Utils;

namespace CrosshairMaster.Views
{
    public partial class MainWindow : Window
    {
        private sealed class ThemePresetDef
        {
            public string Key, ComboLabel, PillLabel;
            public string Bg, Card, Header, Border, InputBg, InputText, Accent, ButtonBg, Danger, Text, SubText;
            public Color PillColor;
            public bool ShowAsPill;
        }

        private static readonly ThemePresetDef[] ThemePresets = new ThemePresetDef[]
        {
            new ThemePresetDef { Key = "AppleDark", ComboLabel = "深空灰 (Dark)", PillLabel = "深空灰", PillColor = Color.FromRgb(44, 44, 46), ShowAsPill = true,
                Bg = "#1C1C1E", Card = "#2C2C2E", Header = "#242426", Border = "#38383A", InputBg = "#161618", InputText = "#FFFFFF", Accent = "#0A84FF", ButtonBg = "#0A84FF", Danger = "#FF453A", Text = "#FFFFFF", SubText = "#8E8E93" },
            new ThemePresetDef { Key = "AppleMint", ComboLabel = "薄荷绿 (Mint)", PillLabel = "薄荷绿", PillColor = Color.FromRgb(48, 209, 88), ShowAsPill = false,
                Bg = "#161C18", Card = "#222C25", Header = "#1D2620", Border = "#334237", InputBg = "#121A15", InputText = "#FFFFFF", Accent = "#30D158", ButtonBg = "#30D158", Danger = "#FF453A", Text = "#FFFFFF", SubText = "#98B5A0" },
            new ThemePresetDef { Key = "AppleOrange", ComboLabel = "日落橙 (Orange)", PillLabel = "日落橙", PillColor = Color.FromRgb(190, 100, 10), ShowAsPill = true,
                Bg = "#1F1A16", Card = "#2E2620", Header = "#26201B", Border = "#42382F", InputBg = "#1A1512", InputText = "#FFFFFF", Accent = "#FF9F0A", ButtonBg = "#FF9F0A", Danger = "#FF453A", Text = "#FFFFFF", SubText = "#B5A496" },
            new ThemePresetDef { Key = "ApplePurple", ComboLabel = "深夜紫 (Purple)", PillLabel = "深夜紫", PillColor = Color.FromRgb(140, 60, 180), ShowAsPill = true,
                Bg = "#1C1722", Card = "#2A2333", Header = "#231D2B", Border = "#3E344B", InputBg = "#17121C", InputText = "#FFFFFF", Accent = "#BF5AF2", ButtonBg = "#BF5AF2", Danger = "#FF453A", Text = "#FFFFFF", SubText = "#A89CB5" },
            new ThemePresetDef { Key = "AppleSilver", ComboLabel = "钛金属 (Silver)", PillLabel = "钛金属", PillColor = Color.FromRgb(100, 210, 255), ShowAsPill = false,
                Bg = "#1E2024", Card = "#2B2E33", Header = "#23262B", Border = "#3B4048", InputBg = "#181A1D", InputText = "#FFFFFF", Accent = "#64D2FF", ButtonBg = "#64D2FF", Danger = "#FF453A", Text = "#FFFFFF", SubText = "#9AA2B0" },
            new ThemePresetDef { Key = "CyberNeon", ComboLabel = "极光青 (Cyan)", PillLabel = "极光青", PillColor = Color.FromRgb(0, 160, 190), ShowAsPill = true,
                Bg = "#0A0D14", Card = "#121824", Header = "#0D131F", Border = "#1E293B", InputBg = "#0B111E", InputText = "#00FFFF", Accent = "#00E5FF", ButtonBg = "#00B4D8", Danger = "#FF2E93", Text = "#FFFFFF", SubText = "#8892B0" },
            new ThemePresetDef { Key = "CrimsonFury", ComboLabel = "赤红 (Crimson)", PillLabel = "赤红", PillColor = Color.FromRgb(190, 40, 40), ShowAsPill = true,
                Bg = "#140A0D", Card = "#221117", Header = "#1D0D13", Border = "#3B1B26", InputBg = "#180B10", InputText = "#FF7777", Accent = "#FF453A", ButtonBg = "#D32F2F", Danger = "#FF1744", Text = "#FFFFFF", SubText = "#B598A0" },
            new ThemePresetDef { Key = "EsportsEmerald", ComboLabel = "翡翠绿 (Emerald)", PillLabel = "翡翠绿", PillColor = Color.FromRgb(0, 150, 70), ShowAsPill = true,
                Bg = "#0D1410", Card = "#14221A", Header = "#101D16", Border = "#1E3B2C", InputBg = "#0B1911", InputText = "#55FF99", Accent = "#00E676", ButtonBg = "#00C853", Danger = "#FF3D00", Text = "#FFFFFF", SubText = "#98B5A5" },
            new ThemePresetDef { Key = "GoldenVanguard", ComboLabel = "琥珀金 (Gold)", PillLabel = "琥珀金", PillColor = Color.FromRgb(255, 193, 7), ShowAsPill = false,
                Bg = "#141208", Card = "#241F10", Header = "#1E1A0C", Border = "#3D3418", InputBg = "#161308", InputText = "#FFE57F", Accent = "#FFD600", ButtonBg = "#FFC107", Danger = "#FF5252", Text = "#FFFFFF", SubText = "#B8B095" },
            new ThemePresetDef { Key = "ApplePink", ComboLabel = "樱花粉 (Pink)", PillLabel = "樱花粉", PillColor = Color.FromRgb(225, 95, 145), ShowAsPill = true,
                Bg = "#1F181B", Card = "#2E2227", Header = "#261C20", Border = "#44323A", InputBg = "#1A1316", InputText = "#FFFFFF", Accent = "#FF80AB", ButtonBg = "#FF80AB", Danger = "#FF453A", Text = "#FFFFFF", SubText = "#C4A5B0" },
            new ThemePresetDef { Key = "HighContrastBlack", ComboLabel = "纯黑高对比 (OLED)", PillLabel = "纯黑高对比", PillColor = Color.FromRgb(16, 16, 16), ShowAsPill = false,
                Bg = "#000000", Card = "#101010", Header = "#050505", Border = "#404040", InputBg = "#000000", InputText = "#FFFFFF", Accent = "#00FF66", ButtonBg = "#1E88E5", Danger = "#FF3333", Text = "#FFFFFF", SubText = "#CCCCCC" }
        };

        private static int GetThemePresetIndex(string theme)
        {
            if (string.IsNullOrEmpty(theme)) return 0;
            for (int i = 0; i < ThemePresets.Length; i++)
            {
                if (ThemePresets[i].Key == theme) return i;
            }
            return 0;
        }

        internal static SolidColorBrush GetContrastForeground(Color bg)
        {
            double lum = 0.299 * bg.R + 0.587 * bg.G + 0.114 * bg.B;
            return lum > 160.0 ? Brushes.Black : Brushes.White;
        }

        private static Color LerpColor(Color a, Color b, double t)
        {
            return Color.FromRgb(
                (byte)Math.Max(0, Math.Min(255, Math.Round(a.R + (b.R - a.R) * t))),
                (byte)Math.Max(0, Math.Min(255, Math.Round(a.G + (b.G - a.G) * t))),
                (byte)Math.Max(0, Math.Min(255, Math.Round(a.B + (b.B - a.B) * t))));
        }

        private static SolidColorBrush MakeFrozenBrush(Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private void ComputeThemeBrushes()
        {
            _themeAccentBrush = CrosshairRenderer.ParseBrush(_config.ThemeAccentHex ?? "#0A84FF", 1.0);
            _themeBgBrush = CrosshairRenderer.ParseBrush(_config.UiBgColorHex ?? "#1C1C1E", 1.0);
            _themeCardBrush = CrosshairRenderer.ParseBrush(_config.UiCardColorHex ?? "#2C2C2E", 1.0);
            _themeHeaderBrush = CrosshairRenderer.ParseBrush(_config.UiHeaderColorHex ?? "#242426", 1.0);
            _themeBorderBrush = CrosshairRenderer.ParseBrush(_config.UiBorderColorHex ?? "#38383A", 1.0);
            _themeInputBgBrush = CrosshairRenderer.ParseBrush(_config.UiInputBgColorHex ?? "#161618", 1.0);
            _themeInputTextBrush = CrosshairRenderer.ParseBrush(_config.UiInputTextColorHex ?? "#FFFFFF", 1.0);
            _themeButtonBrush = CrosshairRenderer.ParseBrush(_config.UiButtonBgColorHex ?? "#0A84FF", 1.0);
            _themeDangerBrush = CrosshairRenderer.ParseBrush(_config.UiDangerColorHex ?? "#FF453A", 1.0);
            _themeTextBrush = CrosshairRenderer.ParseBrush(_config.UiTextColorHex ?? "#FFFFFF", 1.0);
            _themeSubTextBrush = CrosshairRenderer.ParseBrush(_config.UiSubTextColorHex ?? "#8E8E93", 1.0);

            Color cardC = _themeCardBrush.Color;
            int delta = (0.299 * cardC.R + 0.587 * cardC.G + 0.114 * cardC.B) < 128 ? 18 : -18;
            _themeNeutralBtnBrush = MakeFrozenBrush(Color.FromRgb(
                (byte)Math.Max(0, Math.Min(255, cardC.R + delta)),
                (byte)Math.Max(0, Math.Min(255, cardC.G + delta)),
                (byte)Math.Max(0, Math.Min(255, cardC.B + delta))));
        }

        private void ApplyThemeToAllControls()
        {
            ComputeThemeBrushes();
            EnsureThemeResourcesInitialized();

            Color accentC = _themeAccentBrush.Color;
            Color headerC = _themeHeaderBrush.Color;
            Color windowBarC = LerpColor(headerC, accentC, 0.22);
            SolidColorBrush windowBarBrush = MakeFrozenBrush(windowBarC);
            Color inputBgC = _themeInputBgBrush.Color;
            Color hoverC = LerpColor(inputBgC, accentC, 0.28);
            Color selC = LerpColor(inputBgC, accentC, 0.48);
            Color selHoverC = LerpColor(inputBgC, accentC, 0.65);

            this.Resources["ThemeAccentBrush"] = _themeAccentBrush;
            this.Resources["ThemeAccentFgBrush"] = GetContrastForeground(accentC);
            this.Resources["ThemeBgBrush"] = _themeBgBrush;
            this.Resources["ThemeCardBrush"] = _themeCardBrush;
            this.Resources["ThemeHeaderBrush"] = _themeHeaderBrush;
            this.Resources["ThemeWindowBarBrush"] = windowBarBrush;
            this.Resources["ThemeWindowBarFgBrush"] = GetContrastForeground(windowBarC);
            this.Resources["ThemeBorderBrush"] = _themeBorderBrush;
            this.Resources["ThemeInputBgBrush"] = _themeInputBgBrush;
            this.Resources["ThemeInputTextBrush"] = _themeInputTextBrush;
            this.Resources["ThemeButtonBrush"] = _themeButtonBrush;
            this.Resources["ThemeButtonFgBrush"] = GetContrastForeground(_themeButtonBrush.Color);
            this.Resources["ThemeDangerBrush"] = _themeDangerBrush;
            this.Resources["ThemeDangerFgBrush"] = GetContrastForeground(_themeDangerBrush.Color);
            this.Resources["ThemeNeutralBtnBrush"] = _themeNeutralBtnBrush;
            this.Resources["ThemeNeutralBtnFgBrush"] = GetContrastForeground(_themeNeutralBtnBrush.Color);
            this.Resources["ThemeTextBrush"] = _themeTextBrush;
            this.Resources["ThemeSubTextBrush"] = _themeSubTextBrush;
            this.Resources["ThemeSelectedLayerBgBrush"] = MakeFrozenBrush(Color.FromArgb(45, accentC.R, accentC.G, accentC.B));
            this.Resources["ThemeComboHoverBrush"] = MakeFrozenBrush(hoverC);
            this.Resources["ThemeComboHoverFgBrush"] = GetContrastForeground(hoverC);
            this.Resources["ThemeComboSelBrush"] = MakeFrozenBrush(selC);
            this.Resources["ThemeComboSelFgBrush"] = GetContrastForeground(selC);
            this.Resources["ThemeComboSelHoverBrush"] = MakeFrozenBrush(selHoverC);

            this.Resources[SystemColors.WindowBrushKey] = _themeBgBrush;
            this.Resources[SystemColors.WindowTextBrushKey] = _themeTextBrush;
            this.Resources[SystemColors.HighlightBrushKey] = _themeAccentBrush;
            this.Resources[SystemColors.HighlightTextBrushKey] = GetContrastForeground(accentC);
            this.Resources[SystemColors.ControlBrushKey] = _themeInputBgBrush;
            this.Resources[SystemColors.ControlTextBrushKey] = _themeInputTextBrush;
            this.Resources[SystemColors.WindowFrameBrushKey] = _themeBorderBrush;

            ApplyNativeTitleBarTheme();
            UpdateStatusBadge();
        }

        private void ApplyNativeTitleBarTheme()
        {
            try
            {
                IntPtr hWnd = new WindowInteropHelper(this).Handle;
                if (hWnd == IntPtr.Zero || _themeHeaderBrush == null || _themeAccentBrush == null) return;
                Color capC = LerpColor(_themeHeaderBrush.Color, _themeAccentBrush.Color, 0.28);
                Color txtC = GetContrastForeground(capC).Color;
                bool isDark = (0.299 * capC.R + 0.587 * capC.G + 0.114 * capC.B) < 160.0;
                Win32Helper.ApplyWindowTitleBarColors(hWnd, capC.R, capC.G, capC.B, txtC.R, txtC.G, txtC.B, isDark);
            }
            catch { }
        }

        private void CopyThemeResourcesToDialog(Window dlg)
        {
            if (dlg == null) return;
            foreach (ResourceDictionary md in this.Resources.MergedDictionaries)
            {
                dlg.Resources.MergedDictionaries.Add(md);
            }
            foreach (object key in this.Resources.Keys)
            {
                dlg.Resources[key] = this.Resources[key];
            }
        }

        private void ApplyThemePreset(string presetKey)
        {
            ThemePresetDef def = ThemePresets[0];
            for (int i = 0; i < ThemePresets.Length; i++)
            {
                if (ThemePresets[i].Key == presetKey) { def = ThemePresets[i]; break; }
            }

            _config.ThemePreset = def.Key;
            _config.UiBgColorHex = def.Bg;
            _config.UiCardColorHex = def.Card;
            _config.UiHeaderColorHex = def.Header;
            _config.UiBorderColorHex = def.Border;
            _config.UiInputBgColorHex = def.InputBg;
            _config.UiInputTextColorHex = def.InputText;
            _config.ThemeAccentHex = def.Accent;
            _config.UiButtonBgColorHex = def.ButtonBg;
            _config.UiDangerColorHex = def.Danger;
            _config.UiTextColorHex = def.Text;
            _config.UiSubTextColorHex = def.SubText;

            if (_cboThemePresets != null)
            {
                bool wasUpdating = _isUpdatingUi;
                _isUpdatingUi = true;
                try { _cboThemePresets.SelectedIndex = GetThemePresetIndex(def.Key); }
                finally { _isUpdatingUi = wasUpdating; }
            }

            SyncUiColorInputs();
            ApplyThemeToAllControls();
            ScheduleSave();
        }

        private void UpdateWindowBackground(bool reloadImage = true)
        {
            if (_windowBgImage == null) return;
            if (!string.IsNullOrEmpty(_config.WindowBgImagePath) && File.Exists(_config.WindowBgImagePath))
            {
                if (reloadImage || _windowBgImage.Source == null)
                {
                    _windowBgImage.Source = CrosshairRenderer.LoadUncachedBitmap(_config.WindowBgImagePath, 1920);
                }
                _windowBgImage.Opacity = _config.WindowBgOpacity > 0 ? _config.WindowBgOpacity : 0.35;
                if (_windowDarkOverlay != null)
                {
                    _windowDarkOverlay.Visibility = Visibility.Visible;
                    _windowDarkOverlay.Background = MakeFrozenBrush(Color.FromArgb(95, 12, 12, 20));
                }
            }
            else
            {
                _windowBgImage.Source = null;
                if (_windowDarkOverlay != null)
                {
                    _windowDarkOverlay.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void EnsureThemeResourcesInitialized()
        {
            if (_themeResourcesInitialized) return;
            _themeResourcesInitialized = true;

            const string xaml = @"
<ResourceDictionary xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation""
                    xmlns:x=""http://schemas.microsoft.com/winfx/2006/xaml""
                    xmlns:primitives=""clr-namespace:System.Windows.Controls.Primitives;assembly=PresentationFramework"">
    <Style TargetType=""{x:Type Button}"">
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Button}"">
                    <Border x:Name=""pressWrap"" RenderTransformOrigin=""0.5,0.5"" Background=""Transparent"">
                        <Border.RenderTransform>
                            <ScaleTransform ScaleX=""1"" ScaleY=""1"" />
                        </Border.RenderTransform>
                        <Border x:Name=""btnBd"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""8"">
                            <ContentPresenter HorizontalAlignment=""Center"" VerticalAlignment=""Center"" Margin=""4,2,4,2"" />
                        </Border>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Trigger.EnterActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""btnBd"" Storyboard.TargetProperty=""Opacity"" To=""0.86"" Duration=""0:0:0.12"" />
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.EnterActions>
                            <Trigger.ExitActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""btnBd"" Storyboard.TargetProperty=""Opacity"" To=""1.0"" Duration=""0:0:0.16"" />
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.ExitActions>
                        </Trigger>
                        <Trigger Property=""IsPressed"" Value=""True"">
                            <Trigger.EnterActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""pressWrap"" Storyboard.TargetProperty=""Opacity"" To=""0.78"" Duration=""0:0:0.06"" />
                                        <DoubleAnimation Storyboard.TargetName=""pressWrap"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleX)"" To=""0.965"" Duration=""0:0:0.07"" />
                                        <DoubleAnimation Storyboard.TargetName=""pressWrap"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleY)"" To=""0.965"" Duration=""0:0:0.07"" />
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.EnterActions>
                            <Trigger.ExitActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""pressWrap"" Storyboard.TargetProperty=""Opacity"" To=""1.0"" Duration=""0:0:0.14"" />
                                        <DoubleAnimation Storyboard.TargetName=""pressWrap"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleX)"" To=""1.0"" Duration=""0:0:0.16"">
                                            <DoubleAnimation.EasingFunction><CubicEase EasingMode=""EaseOut"" /></DoubleAnimation.EasingFunction>
                                        </DoubleAnimation>
                                        <DoubleAnimation Storyboard.TargetName=""pressWrap"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleY)"" To=""1.0"" Duration=""0:0:0.16"">
                                            <DoubleAnimation.EasingFunction><CubicEase EasingMode=""EaseOut"" /></DoubleAnimation.EasingFunction>
                                        </DoubleAnimation>
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.ExitActions>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style TargetType=""{x:Type TextBox}"">
        <Setter Property=""Background"" Value=""{DynamicResource ThemeInputBgBrush}"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource ThemeInputTextBrush}"" />
        <Setter Property=""BorderBrush"" Value=""{DynamicResource ThemeBorderBrush}"" />
        <Setter Property=""BorderThickness"" Value=""1"" />
        <Setter Property=""CaretBrush"" Value=""{DynamicResource ThemeInputTextBrush}"" />
        <Setter Property=""SelectionBrush"" Value=""{DynamicResource ThemeAccentBrush}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type TextBox}"">
                    <Border Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""7"">
                        <ScrollViewer x:Name=""PART_ContentHost"" Margin=""4,2,4,2"" VerticalAlignment=""Center"" />
                    </Border>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style x:Key=""ThemedComboBoxItemStyle"" TargetType=""{x:Type ComboBoxItem}"">
        <Setter Property=""SnapsToDevicePixels"" Value=""True"" />
        <Setter Property=""OverridesDefaultStyle"" Value=""True"" />
        <Setter Property=""FontSize"" Value=""12"" />
        <Setter Property=""FontWeight"" Value=""SemiBold"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource ThemeInputTextBrush}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type ComboBoxItem}"">
                    <Border x:Name=""Bd"" CornerRadius=""7"" Margin=""4,2,4,2"" Padding=""12,8,12,8"" BorderThickness=""1"" BorderBrush=""{DynamicResource ThemeBorderBrush}"" Background=""{DynamicResource ThemeInputBgBrush}"">
                        <Grid>
                            <Grid.ColumnDefinitions><ColumnDefinition Width=""Auto"" /><ColumnDefinition Width=""*"" /><ColumnDefinition Width=""Auto"" /></Grid.ColumnDefinitions>
                            <Border x:Name=""SelPill"" Width=""4"" Height=""16"" CornerRadius=""2"" Background=""{DynamicResource ThemeAccentBrush}"" Margin=""0,0,10,0"" Visibility=""Collapsed"" RenderTransformOrigin=""0.5,0.5"" Grid.Column=""0"">
                                <Border.RenderTransform><ScaleTransform ScaleY=""0.2"" /></Border.RenderTransform>
                            </Border>
                            <ContentPresenter x:Name=""CP"" VerticalAlignment=""Center"" HorizontalAlignment=""Left"" Grid.Column=""1"" />
                            <TextBlock x:Name=""SelCheck"" Text=""✔"" FontSize=""11"" FontWeight=""Bold"" Foreground=""{TemplateBinding Foreground}"" VerticalAlignment=""Center"" Margin=""8,0,0,0"" Visibility=""Collapsed"" Grid.Column=""2"" />
                        </Grid>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsHighlighted"" Value=""True""><Setter TargetName=""Bd"" Property=""Background"" Value=""{DynamicResource ThemeComboHoverBrush}"" /><Setter TargetName=""Bd"" Property=""BorderBrush"" Value=""{DynamicResource ThemeAccentBrush}"" /></Trigger>
                        <Trigger Property=""IsSelected"" Value=""True"">
                            <Setter TargetName=""Bd"" Property=""Background"" Value=""{DynamicResource ThemeComboSelBrush}"" />
                            <Setter TargetName=""Bd"" Property=""BorderBrush"" Value=""{DynamicResource ThemeAccentBrush}"" />
                            <Setter TargetName=""SelPill"" Property=""Visibility"" Value=""Visible"" />
                            <Setter TargetName=""SelCheck"" Property=""Visibility"" Value=""Visible"" />
                            <Trigger.EnterActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""SelPill"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleY)"" From=""0.2"" To=""1.0"" Duration=""0:0:0.15"">
                                            <DoubleAnimation.EasingFunction><CubicEase EasingMode=""EaseOut"" /></DoubleAnimation.EasingFunction>
                                        </DoubleAnimation>
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.EnterActions>
                        </Trigger>
                        <MultiTrigger><MultiTrigger.Conditions><Condition Property=""IsSelected"" Value=""True"" /><Condition Property=""IsHighlighted"" Value=""True"" /></MultiTrigger.Conditions><Setter TargetName=""Bd"" Property=""Background"" Value=""{DynamicResource ThemeComboSelHoverBrush}"" /><Setter TargetName=""Bd"" Property=""BorderBrush"" Value=""{DynamicResource ThemeAccentBrush}"" /><Setter TargetName=""SelPill"" Property=""Visibility"" Value=""Visible"" /><Setter TargetName=""SelCheck"" Property=""Visibility"" Value=""Visible"" /></MultiTrigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
        <Style.Triggers>
            <Trigger Property=""IsHighlighted"" Value=""True""><Setter Property=""Foreground"" Value=""{DynamicResource ThemeComboHoverFgBrush}"" /></Trigger>
            <Trigger Property=""IsSelected"" Value=""True""><Setter Property=""Foreground"" Value=""{DynamicResource ThemeComboSelFgBrush}"" /><Setter Property=""FontWeight"" Value=""Bold"" /></Trigger>
            <MultiTrigger><MultiTrigger.Conditions><Condition Property=""IsSelected"" Value=""True"" /><Condition Property=""IsHighlighted"" Value=""True"" /></MultiTrigger.Conditions><Setter Property=""Foreground"" Value=""{DynamicResource ThemeComboSelFgBrush}"" /><Setter Property=""FontWeight"" Value=""Bold"" /></MultiTrigger>
        </Style.Triggers>
    </Style>
    <Style TargetType=""{x:Type ComboBoxItem}"" BasedOn=""{StaticResource ThemedComboBoxItemStyle}"" />
    <ControlTemplate x:Key=""ThemedComboBoxTemplate"" TargetType=""{x:Type ComboBox}"">
        <Grid SnapsToDevicePixels=""True"" TextElement.Foreground=""{TemplateBinding Foreground}"" TextElement.FontWeight=""SemiBold"">
            <ToggleButton Name=""ToggleButton"" Focusable=""False"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" Foreground=""{TemplateBinding Foreground}"" IsChecked=""{Binding Path=IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"" ClickMode=""Press"">
                <ToggleButton.Template>
                    <ControlTemplate TargetType=""{x:Type ToggleButton}"">
                        <Border Name=""Border"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" CornerRadius=""8"">
                            <Grid>
                                <Grid.ColumnDefinitions><ColumnDefinition Width=""*""/><ColumnDefinition Width=""24""/></Grid.ColumnDefinitions>
                                <Path x:Name=""arrowPath"" Grid.Column=""1"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" Fill=""{TemplateBinding Foreground}"" Data=""M 0 0 L 4 4 L 8 0 Z"" RenderTransformOrigin=""0.5,0.5"">
                                    <Path.RenderTransform><RotateTransform Angle=""0"" /></Path.RenderTransform>
                                </Path>
                            </Grid>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property=""IsMouseOver"" Value=""True""><Setter TargetName=""Border"" Property=""Opacity"" Value=""0.88""/></Trigger>
                            <Trigger Property=""IsChecked"" Value=""True"">
                                <Setter TargetName=""Border"" Property=""Opacity"" Value=""0.95""/>
                                <Trigger.EnterActions>
                                    <BeginStoryboard>
                                        <Storyboard>
                                            <DoubleAnimation Storyboard.TargetName=""arrowPath"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(RotateTransform.Angle)"" To=""180"" Duration=""0:0:0.17"">
                                                <DoubleAnimation.EasingFunction><CubicEase EasingMode=""EaseOut"" /></DoubleAnimation.EasingFunction>
                                            </DoubleAnimation>
                                        </Storyboard>
                                    </BeginStoryboard>
                                </Trigger.EnterActions>
                                <Trigger.ExitActions>
                                    <BeginStoryboard>
                                        <Storyboard>
                                            <DoubleAnimation Storyboard.TargetName=""arrowPath"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(RotateTransform.Angle)"" To=""0"" Duration=""0:0:0.16"">
                                                <DoubleAnimation.EasingFunction><CubicEase EasingMode=""EaseOut"" /></DoubleAnimation.EasingFunction>
                                            </DoubleAnimation>
                                        </Storyboard>
                                    </BeginStoryboard>
                                </Trigger.ExitActions>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </ToggleButton.Template>
            </ToggleButton>
            <ContentPresenter Name=""ContentSite"" IsHitTestVisible=""False"" Content=""{TemplateBinding SelectionBoxItem}"" ContentTemplate=""{TemplateBinding SelectionBoxItemTemplate}"" ContentTemplateSelector=""{TemplateBinding ItemTemplateSelector}"" Margin=""10,2,26,2"" VerticalAlignment=""Center"" HorizontalAlignment=""Left"">
                <ContentPresenter.Resources><Style TargetType=""{x:Type TextBlock}""><Setter Property=""Foreground"" Value=""{Binding Path=Foreground, RelativeSource={RelativeSource AncestorType={x:Type ComboBox}}}""/> <Setter Property=""FontWeight"" Value=""SemiBold""/> <Setter Property=""FontSize"" Value=""11.5""/> <Setter Property=""TextTrimming"" Value=""CharacterEllipsis""/></Style></ContentPresenter.Resources>
            </ContentPresenter>
            <Popup Name=""Popup"" Placement=""Bottom"" IsOpen=""{TemplateBinding IsDropDownOpen}"" AllowsTransparency=""True"" Focusable=""False"" PopupAnimation=""Fade"">
                <Grid Name=""DropDown"" SnapsToDevicePixels=""True"" MinWidth=""{TemplateBinding ActualWidth}"" MaxHeight=""{TemplateBinding MaxDropDownHeight}"">
                    <Border Name=""DropDownBorder"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""1"" CornerRadius=""8"" Margin=""0,3,0,3"">
                        <Border.Effect><DropShadowEffect BlurRadius=""14"" ShadowDepth=""4"" Opacity=""0.5"" Color=""Black""/></Border.Effect>
                        <ScrollViewer Margin=""3"" SnapsToDevicePixels=""True""><StackPanel IsItemsHost=""True"" KeyboardNavigation.DirectionalNavigation=""Contained"" /></ScrollViewer>
                    </Border>
                </Grid>
            </Popup>
        </Grid>
    </ControlTemplate>
    <Style TargetType=""{x:Type ComboBox}"">
        <Setter Property=""Background"" Value=""{DynamicResource ThemeInputBgBrush}"" />
        <Setter Property=""Foreground"" Value=""{DynamicResource ThemeInputTextBrush}"" />
        <Setter Property=""BorderBrush"" Value=""{DynamicResource ThemeBorderBrush}"" />
        <Setter Property=""BorderThickness"" Value=""1"" />
        <Setter Property=""Template"" Value=""{StaticResource ThemedComboBoxTemplate}"" />
        <Setter Property=""ItemContainerStyle"" Value=""{StaticResource ThemedComboBoxItemStyle}"" />
    </Style>
    <Style TargetType=""{x:Type GridSplitter}"">
        <Setter Property=""Width"" Value=""8"" />
        <Setter Property=""HorizontalAlignment"" Value=""Center"" />
        <Setter Property=""VerticalAlignment"" Value=""Stretch"" />
        <Setter Property=""Background"" Value=""Transparent"" />
        <Setter Property=""Cursor"" Value=""SizeWE"" />
        <Setter Property=""ShowsPreview"" Value=""False"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type GridSplitter}"">
                    <Border Background=""Transparent"" HorizontalAlignment=""Stretch"" VerticalAlignment=""Stretch"">
                        <Border x:Name=""splitLine"" Width=""3"" CornerRadius=""1.5"" HorizontalAlignment=""Center"" VerticalAlignment=""Stretch"" Margin=""0,18,0,18"" Background=""#44FFFFFF"" Opacity=""0.75"" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""splitLine"" Property=""Background"" Value=""{DynamicResource ThemeAccentBrush}"" />
                            <Trigger.EnterActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""splitLine"" Storyboard.TargetProperty=""Width"" To=""4.5"" Duration=""0:0:0.11"" />
                                        <DoubleAnimation Storyboard.TargetName=""splitLine"" Storyboard.TargetProperty=""Opacity"" To=""1.0"" Duration=""0:0:0.11"" />
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.EnterActions>
                            <Trigger.ExitActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""splitLine"" Storyboard.TargetProperty=""Width"" To=""3.0"" Duration=""0:0:0.14"" />
                                        <DoubleAnimation Storyboard.TargetName=""splitLine"" Storyboard.TargetProperty=""Opacity"" To=""0.75"" Duration=""0:0:0.14"" />
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.ExitActions>
                        </Trigger>
                        <Trigger Property=""IsMouseCaptureWithin"" Value=""True""><Setter TargetName=""splitLine"" Property=""Background"" Value=""{DynamicResource ThemeAccentBrush}"" /><Setter TargetName=""splitLine"" Property=""Width"" Value=""4.5"" /><Setter TargetName=""splitLine"" Property=""Opacity"" Value=""1.0"" /></Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style x:Key=""SliderRepeatTrackButton"" TargetType=""{x:Type RepeatButton}"">
        <Setter Property=""OverridesDefaultStyle"" Value=""True"" />
        <Setter Property=""Focusable"" Value=""False"" />
        <Setter Property=""IsTabStop"" Value=""False"" />
        <Setter Property=""ContextMenu"" Value=""{x:Null}"" />
        <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""{x:Type RepeatButton}""><Border Height=""6"" CornerRadius=""3"" Background=""{TemplateBinding Background}"" BorderBrush=""{TemplateBinding BorderBrush}"" BorderThickness=""{TemplateBinding BorderThickness}"" VerticalAlignment=""Center"" /></ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style x:Key=""ThemedSliderThumbStyle"" TargetType=""{x:Type Thumb}"">
        <Setter Property=""OverridesDefaultStyle"" Value=""True"" />
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""ContextMenu"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Thumb}"">
                    <Grid Width=""14"" Height=""14"" ClipToBounds=""False"" Background=""Transparent"">
                        <Border x:Name=""thumbHalo"" Width=""16"" Height=""16"" Margin=""-1"" CornerRadius=""8"" Background=""{DynamicResource ThemeAccentBrush}"" Opacity=""0"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" RenderTransformOrigin=""0.5,0.5"">
                            <Border.RenderTransform><ScaleTransform ScaleX=""0.6"" ScaleY=""0.6"" /></Border.RenderTransform>
                        </Border>
                        <Border x:Name=""thumbCircle"" Width=""14"" Height=""14"" CornerRadius=""7"" Background=""#FFFFFFFF"" BorderBrush=""{DynamicResource ThemeAccentBrush}"" BorderThickness=""2.5"" HorizontalAlignment=""Center"" VerticalAlignment=""Center"" RenderTransformOrigin=""0.5,0.5"">
                            <Border.RenderTransform><ScaleTransform ScaleX=""1"" ScaleY=""1"" /></Border.RenderTransform>
                        </Border>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Trigger.EnterActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""thumbCircle"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleX)"" To=""1.18"" Duration=""0:0:0.11"">
                                            <DoubleAnimation.EasingFunction><CubicEase EasingMode=""EaseOut"" /></DoubleAnimation.EasingFunction>
                                        </DoubleAnimation>
                                        <DoubleAnimation Storyboard.TargetName=""thumbCircle"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleY)"" To=""1.18"" Duration=""0:0:0.11"">
                                            <DoubleAnimation.EasingFunction><CubicEase EasingMode=""EaseOut"" /></DoubleAnimation.EasingFunction>
                                        </DoubleAnimation>
                                        <DoubleAnimation Storyboard.TargetName=""thumbHalo"" Storyboard.TargetProperty=""Opacity"" To=""0.28"" Duration=""0:0:0.12"" />
                                        <DoubleAnimation Storyboard.TargetName=""thumbHalo"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleX)"" To=""1.35"" Duration=""0:0:0.14"" />
                                        <DoubleAnimation Storyboard.TargetName=""thumbHalo"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleY)"" To=""1.35"" Duration=""0:0:0.14"" />
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.EnterActions>
                            <Trigger.ExitActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""thumbCircle"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleX)"" To=""1.0"" Duration=""0:0:0.14"" />
                                        <DoubleAnimation Storyboard.TargetName=""thumbCircle"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleY)"" To=""1.0"" Duration=""0:0:0.14"" />
                                        <DoubleAnimation Storyboard.TargetName=""thumbHalo"" Storyboard.TargetProperty=""Opacity"" To=""0.0"" Duration=""0:0:0.14"" />
                                        <DoubleAnimation Storyboard.TargetName=""thumbHalo"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleX)"" To=""0.6"" Duration=""0:0:0.14"" />
                                        <DoubleAnimation Storyboard.TargetName=""thumbHalo"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleY)"" To=""0.6"" Duration=""0:0:0.14"" />
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.ExitActions>
                        </Trigger>
                        <Trigger Property=""IsDragging"" Value=""True"">
                            <Setter TargetName=""thumbCircle"" Property=""Background"" Value=""{DynamicResource ThemeAccentBrush}"" />
                            <Setter TargetName=""thumbCircle"" Property=""BorderBrush"" Value=""#FFFFFFFF"" />
                            <Trigger.EnterActions>
                                <BeginStoryboard>
                                    <Storyboard>
                                        <DoubleAnimation Storyboard.TargetName=""thumbHalo"" Storyboard.TargetProperty=""Opacity"" To=""0.42"" Duration=""0:0:0.08"" />
                                        <DoubleAnimation Storyboard.TargetName=""thumbHalo"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleX)"" To=""1.5"" Duration=""0:0:0.09"" />
                                        <DoubleAnimation Storyboard.TargetName=""thumbHalo"" Storyboard.TargetProperty=""(UIElement.RenderTransform).(ScaleTransform.ScaleY)"" To=""1.5"" Duration=""0:0:0.09"" />
                                    </Storyboard>
                                </BeginStoryboard>
                            </Trigger.EnterActions>
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style TargetType=""{x:Type Slider}"">
        <Setter Property=""OverridesDefaultStyle"" Value=""True"" />
        <Setter Property=""IsMoveToPointEnabled"" Value=""True"" />
        <Setter Property=""VerticalAlignment"" Value=""Center"" />
        <Setter Property=""MinHeight"" Value=""22"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Slider}"">
                    <Grid Background=""Transparent"" VerticalAlignment=""Center"">
                        <Border Height=""6"" CornerRadius=""3"" Background=""{DynamicResource ThemeInputBgBrush}"" BorderBrush=""{DynamicResource ThemeBorderBrush}"" BorderThickness=""1"" VerticalAlignment=""Center"" />
                        <Track x:Name=""PART_Track"">
                            <Track.DecreaseRepeatButton>
                                <RepeatButton Style=""{StaticResource SliderRepeatTrackButton}"" Margin=""0,0,-7,0"" Command=""Slider.DecreaseLarge"" Background=""{DynamicResource ThemeAccentBrush}"" BorderThickness=""0"" />
                            </Track.DecreaseRepeatButton>
                            <Track.Thumb>
                                <Thumb Style=""{StaticResource ThemedSliderThumbStyle}"" />
                            </Track.Thumb>
                            <Track.IncreaseRepeatButton>
                                <RepeatButton Style=""{StaticResource SliderRepeatTrackButton}"" Command=""Slider.IncreaseLarge"" Background=""Transparent"" BorderThickness=""0"" />
                            </Track.IncreaseRepeatButton>
                        </Track>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style TargetType=""{x:Type CheckBox}"">
        <Setter Property=""Cursor"" Value=""Hand"" />
        <Setter Property=""SnapsToDevicePixels"" Value=""True"" />
        <Setter Property=""VerticalContentAlignment"" Value=""Center"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type CheckBox}"">
                    <Grid Background=""Transparent"">
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width=""Auto"" />
                            <ColumnDefinition Width=""*"" />
                        </Grid.ColumnDefinitions>
                        <Border x:Name=""chkBox"" Grid.Column=""0"" Width=""15"" Height=""15"" CornerRadius=""4"" Background=""{DynamicResource ThemeInputBgBrush}"" BorderBrush=""{DynamicResource ThemeBorderBrush}"" BorderThickness=""1.2"" VerticalAlignment=""Center"">
                            <Path x:Name=""chkMark"" Data=""M 2.5,5.5 L 5.2,8.3 L 10.0,2.5"" Stroke=""{DynamicResource ThemeAccentFgBrush}"" StrokeThickness=""2"" StrokeStartLineCap=""Round"" StrokeEndLineCap=""Round"" StrokeLineJoin=""Round"" VerticalAlignment=""Center"" HorizontalAlignment=""Center"" Opacity=""0"" />
                        </Border>
                        <ContentPresenter Grid.Column=""1"" Margin=""7,0,0,0"" VerticalAlignment=""{TemplateBinding VerticalContentAlignment}"" HorizontalAlignment=""{TemplateBinding HorizontalContentAlignment}"" RecognizesAccessKey=""True"" />
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""chkBox"" Property=""BorderBrush"" Value=""{DynamicResource ThemeAccentBrush}"" />
                        </Trigger>
                        <Trigger Property=""IsChecked"" Value=""True"">
                            <Setter TargetName=""chkBox"" Property=""Background"" Value=""{DynamicResource ThemeAccentBrush}"" />
                            <Setter TargetName=""chkBox"" Property=""BorderBrush"" Value=""{DynamicResource ThemeAccentBrush}"" />
                            <Setter TargetName=""chkMark"" Property=""Opacity"" Value=""1"" />
                        </Trigger>
                        <Trigger Property=""IsEnabled"" Value=""False"">
                            <Setter Property=""Opacity"" Value=""0.45"" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style TargetType=""{x:Type ScrollViewer}""><Setter Property=""Background"" Value=""Transparent"" /><Setter Property=""BorderThickness"" Value=""0"" /></Style>
    <Style x:Key=""ScrollBarPageButton"" TargetType=""{x:Type RepeatButton}"">
        <Setter Property=""OverridesDefaultStyle"" Value=""True"" /><Setter Property=""Background"" Value=""Transparent"" /><Setter Property=""Focusable"" Value=""False"" /><Setter Property=""IsTabStop"" Value=""False"" /><Setter Property=""ContextMenu"" Value=""{x:Null}"" />
        <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""{x:Type RepeatButton}""><Rectangle Fill=""Transparent"" /></ControlTemplate></Setter.Value></Setter>
    </Style>
    <Style x:Key=""ScrollBarThumbStyle"" TargetType=""{x:Type Thumb}"">
        <Setter Property=""OverridesDefaultStyle"" Value=""True"" /><Setter Property=""IsTabStop"" Value=""False"" /><Setter Property=""ContextMenu"" Value=""{x:Null}"" />
        <Setter Property=""Template"">
            <Setter.Value>
                <ControlTemplate TargetType=""{x:Type Thumb}"">
                    <Border x:Name=""thumbBorder"" Background=""#48484A"" CornerRadius=""3.5"" Margin=""1.5"" Opacity=""0.75"" />
                    <ControlTemplate.Triggers>
                        <Trigger Property=""IsMouseOver"" Value=""True"">
                            <Setter TargetName=""thumbBorder"" Property=""Background"" Value=""#6E6E73"" />
                            <Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName=""thumbBorder"" Storyboard.TargetProperty=""Opacity"" To=""1.0"" Duration=""0:0:0.12"" /></Storyboard></BeginStoryboard></Trigger.EnterActions>
                            <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName=""thumbBorder"" Storyboard.TargetProperty=""Opacity"" To=""0.75"" Duration=""0:0:0.14"" /></Storyboard></BeginStoryboard></Trigger.ExitActions>
                        </Trigger>
                        <Trigger Property=""IsDragging"" Value=""True""><Setter TargetName=""thumbBorder"" Property=""Background"" Value=""{DynamicResource ThemeAccentBrush}"" /><Setter TargetName=""thumbBorder"" Property=""Opacity"" Value=""1.0"" /></Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
    <Style TargetType=""{x:Type ScrollBar}"">
        <Setter Property=""SnapsToDevicePixels"" Value=""True"" /><Setter Property=""OverridesDefaultStyle"" Value=""True"" /><Setter Property=""ContextMenu"" Value=""{x:Null}"" />
        <Style.Triggers>
            <Trigger Property=""Orientation"" Value=""Vertical"">
                <Setter Property=""Width"" Value=""7"" /><Setter Property=""Height"" Value=""Auto"" />
                <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""{x:Type ScrollBar}""><Grid Background=""Transparent"" ContextMenu=""{x:Null}""><Track x:Name=""PART_Track"" IsDirectionReversed=""True""><Track.DecreaseRepeatButton><RepeatButton Style=""{StaticResource ScrollBarPageButton}"" Command=""primitives:ScrollBar.PageUpCommand"" /></Track.DecreaseRepeatButton><Track.Thumb><Thumb Style=""{StaticResource ScrollBarThumbStyle}"" /></Track.Thumb><Track.IncreaseRepeatButton><RepeatButton Style=""{StaticResource ScrollBarPageButton}"" Command=""primitives:ScrollBar.PageDownCommand"" /></Track.IncreaseRepeatButton></Track></Grid></ControlTemplate></Setter.Value></Setter>
            </Trigger>
            <Trigger Property=""Orientation"" Value=""Horizontal"">
                <Setter Property=""Width"" Value=""Auto"" /><Setter Property=""Height"" Value=""7"" />
                <Setter Property=""Template""><Setter.Value><ControlTemplate TargetType=""{x:Type ScrollBar}""><Grid Background=""Transparent"" ContextMenu=""{x:Null}""><Track x:Name=""PART_Track"" IsDirectionReversed=""False""><Track.DecreaseRepeatButton><RepeatButton Style=""{StaticResource ScrollBarPageButton}"" Command=""primitives:ScrollBar.PageLeftCommand"" /></Track.DecreaseRepeatButton><Track.Thumb><Thumb Style=""{StaticResource ScrollBarThumbStyle}"" /></Track.Thumb><Track.IncreaseRepeatButton><RepeatButton Style=""{StaticResource ScrollBarPageButton}"" Command=""primitives:ScrollBar.PageRightCommand"" /></Track.IncreaseRepeatButton></Track></Grid></ControlTemplate></Setter.Value></Setter>
            </Trigger>
        </Style.Triggers>
    </Style>
</ResourceDictionary>";

            using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(xaml)))
            {
                ResourceDictionary dict = (ResourceDictionary)XamlReader.Load(ms);
                this.Resources.MergedDictionaries.Add(dict);
            }
        }
    }
}
