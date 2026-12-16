using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace CrosshairMaster.Views
{
    public partial class MainWindow : Window
    {
        private enum ButtonKind
        {
            Neutral,
            Primary,
            Danger
        }

        private class UiColorEditorItem
        {
            public Border Swatch;
            public TextBox TxtHex;
            public Func<string> Getter;
            public Action<string> Setter;
        }

        private sealed class QuickPresetDef
        {
            public readonly string ShortLabel;
            public readonly string FullLabel;
            public readonly string ModeKey;
            public QuickPresetDef(string shortLabel, string fullLabel, string modeKey)
            {
                ShortLabel = shortLabel;
                FullLabel = fullLabel;
                ModeKey = modeKey;
            }
        }

        private static readonly QuickPresetDef[] QuickReticlePresets = new QuickPresetDef[]
        {
            new QuickPresetDef("十字",   "十字准星", "Both"),
            new QuickPresetDef("中心点", "中心点",   "DotOnly"),
            new QuickPresetDef("方形",   "方形准星", "Square"),
            new QuickPresetDef("三角形", "三角形",   "Triangle"),
            new QuickPresetDef("爱心",   "爱心准星", "Heart"),
            new QuickPresetDef("樱花",   "樱花准星", "Sakura")
        };

        private WrapPanel BuildQuickCreateWrapPanel(bool compact)
        {
            WrapPanel panel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
            foreach (QuickPresetDef p in QuickReticlePresets)
            {
                QuickPresetDef preset = p;
                Button btn;
                if (compact)
                {
                    btn = CreateMiniButton("+ " + preset.ShortLabel, "创建" + preset.FullLabel, false);
                    btn.Width = double.NaN;
                    btn.Padding = new Thickness(8, 0, 8, 0);
                    btn.Margin = new Thickness(2);
                }
                else
                {
                    btn = CreateThemedActionButton("+ " + preset.FullLabel, double.NaN, 28);
                    btn.Padding = new Thickness(12, 0, 12, 0);
                    btn.Margin = new Thickness(4);
                }
                btn.Click += (s, e) => AddQuickLayer(preset.ModeKey, compact ? preset.ShortLabel : preset.FullLabel);
                panel.Children.Add(btn);
            }
            return panel;
        }

        private DialogThemeContext CreateDialogThemeContext()
        {
            return new DialogThemeContext
            {
                CardBrush = _themeCardBrush,
                HeaderBrush = _themeHeaderBrush,
                BorderBrush = _themeBorderBrush,
                InputBgBrush = _themeInputBgBrush,
                InputTextBrush = _themeInputTextBrush,
                AccentBrush = _themeAccentBrush,
                ButtonBrush = _themeButtonBrush,
                NeutralBtnBrush = _themeNeutralBtnBrush,
                TextBrush = _themeTextBrush,
                SubTextBrush = _themeSubTextBrush
            };
        }

        private void OpenColorPicker(string initialHex, Action<string> onColorChosen, Action<string> onLivePreview = null, Action onCancelled = null)
        {
            Dialogs.ShowColorPicker(
                this,
                _config,
                CreateDialogThemeContext(),
                CopyThemeResourcesToDialog,
                ScheduleSave,
                initialHex,
                onColorChosen,
                onLivePreview,
                onCancelled);
        }

        private string PromptInputDialog(string title, string prompt, string defaultValue)
        {
            return Dialogs.ShowPrompt(this, CreateDialogThemeContext(), CopyThemeResourcesToDialog, title, prompt, defaultValue);
        }

        private void BindColorControls(
            TextBox tb,
            Func<bool> canApply,
            Func<string> getter,
            Action<string> setter,
            Action<string> updateVisual,
            Action onCommit,
            Action onPreviewOrRevert)
        {
            bool updatingInternal = false;

            Action<string> applyHex = hex =>
            {
                updatingInternal = true;
                try
                {
                    setter(hex);
                    tb.Text = hex;
                    if (updateVisual != null) updateVisual(hex);
                }
                finally
                {
                    updatingInternal = false;
                }
            };

            tb.TextChanged += (s, e) =>
            {
                if (_isUpdatingUi || updatingInternal || !canApply()) return;
                string val = tb.Text.Trim();
                Color dummy;
                if (CrosshairRenderer.TryParseHexColor(val, out dummy))
                {
                    setter(val);
                    if (updateVisual != null) updateVisual(val);
                    if (onCommit != null) onCommit();
                }
            };

            tb.Tag = new Action(() =>
            {
                if (!canApply()) return;
                string beforeHex = getter();
                OpenColorPicker(beforeHex,
                    chosen =>
                    {
                        applyHex(chosen);
                        if (onCommit != null) onCommit();
                    },
                    liveHex =>
                    {
                        applyHex(liveHex);
                        if (onPreviewOrRevert != null) onPreviewOrRevert();
                    },
                    () =>
                    {
                        applyHex(beforeHex);
                        if (onPreviewOrRevert != null) onPreviewOrRevert();
                    });
            });
        }

        private static void InvokeBoundColorPicker(TextBox tb)
        {
            Action openAction = tb != null ? tb.Tag as Action : null;
            if (openAction != null) openAction();
        }

        private UIElement CreateUiColorRow(string title, Func<string> getter, Action<string> setter, Action onColorChanged)
        {
            Border rowBd = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(4, 3, 4, 3)
            };
            rowBd.SetResourceReference(Border.BackgroundProperty, "ThemeHeaderBrush");
            rowBd.SetResourceReference(Border.BorderBrushProperty, "ThemeBorderBrush");

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock lbl = CreateThemedText(title, 11.5, FontWeights.Medium);
            lbl.VerticalAlignment = VerticalAlignment.Center;
            lbl.TextTrimming = TextTrimming.CharacterEllipsis;

            string initialColor = getter() ?? "#FFFFFF";

            Border swatch = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(5),
                Margin = new Thickness(6, 0, 6, 0),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(1.2),
                Background = CrosshairRenderer.ParseBrush(initialColor, 1.0),
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand,
                ToolTip = "点击选择颜色"
            };

            TextBox txt = new TextBox
            {
                Width = 75,
                Height = 25,
                FontSize = 11.5,
                FontFamily = new FontFamily("Consolas, Courier New"),
                Text = initialColor,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };

            BindColorControls(
                txt,
                () => true,
                getter,
                setter,
                hex => { swatch.Background = CrosshairRenderer.ParseBrush(hex, 1.0); },
                onColorChanged,
                () => { ApplyThemeToAllControls(); });

            swatch.MouseLeftButtonDown += (s, e) => InvokeBoundColorPicker(txt);

            Button btnPick = CreateButton("选色", 54, 25, false);
            btnPick.FontSize = 11;
            btnPick.Click += (s, e) => InvokeBoundColorPicker(txt);

            Grid.SetColumn(lbl, 0);
            Grid.SetColumn(swatch, 1);
            Grid.SetColumn(txt, 2);
            Grid.SetColumn(btnPick, 3);
            g.Children.Add(lbl);
            g.Children.Add(swatch);
            g.Children.Add(txt);
            g.Children.Add(btnPick);

            rowBd.Child = g;
            _uiColorEditors.Add(new UiColorEditorItem { Swatch = swatch, TxtHex = txt, Getter = getter, Setter = setter });
            return rowBd;
        }

        private void SyncUiColorInputs()
        {
            bool wasUpdating = _isUpdatingUi;
            _isUpdatingUi = true;
            try
            {
                foreach (var item in _uiColorEditors)
                {
                    string color = item.Getter() ?? "#FFFFFF";
                    if (item.TxtHex != null && item.TxtHex.Text != color)
                    {
                        item.TxtHex.Text = color;
                    }
                    if (item.Swatch != null)
                    {
                        item.Swatch.Background = CrosshairRenderer.ParseBrush(color, 1.0);
                    }
                }
            }
            finally
            {
                _isUpdatingUi = wasUpdating;
            }
        }

        private WrapPanel CreateColorRow(string labelText, string[] presetHexes, double swatchSize, double tbWidth, Func<string> getter, Action<string> setter, out TextBox txtColor, UIElement trailingControl = null)
        {
            WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 0, 6) };
            if (!string.IsNullOrEmpty(labelText))
            {
                TextBlock lbl = CreateThemedText(labelText, 11, FontWeights.Normal);
                lbl.VerticalAlignment = VerticalAlignment.Center;
                lbl.Margin = new Thickness(0, 2, 4, 2);
                row.Children.Add(lbl);
            }

            TextBox tb = new TextBox
            {
                Width = tbWidth,
                Height = swatchSize >= 24 ? 24 : 22,
                Margin = new Thickness(4, 2, 0, 2)
            };

            bool swatchInternal = false;
            BindColorControls(
                tb,
                () => _selectedLayer != null,
                getter,
                setter,
                null,
                () => { UpdateAllViews(); ScheduleSave(); },
                () => { UpdateAllViews(); });
            txtColor = tb;

            foreach (string hex in presetHexes)
            {
                string targetHex = hex;
                Button btnSwatch = new Button
                {
                    Width = swatchSize,
                    Height = swatchSize,
                    Margin = new Thickness(0, 2, 4, 2),
                    Background = CrosshairRenderer.ParseBrush(targetHex, 1.0),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(1),
                    ToolTip = targetHex
                };
                btnSwatch.Click += (s, e) =>
                {
                    if (_selectedLayer != null && !swatchInternal)
                    {
                        swatchInternal = true;
                        bool prevUi = _isUpdatingUi;
                        _isUpdatingUi = true;
                        try
                        {
                            setter(targetHex);
                            tb.Text = targetHex;
                        }
                        finally
                        {
                            _isUpdatingUi = prevUi;
                            swatchInternal = false;
                        }
                        UpdateAllViews();
                        ScheduleSave();
                    }
                };
                row.Children.Add(btnSwatch);
            }

            Button btnDlg = CreateButton("调色板", swatchSize >= 24 ? 54 : 50, swatchSize >= 24 ? 24 : 22, false);
            btnDlg.Margin = new Thickness(0, 2, 2, 2);
            btnDlg.Click += (s, e) => InvokeBoundColorPicker(tb);
            row.Children.Add(btnDlg);
            row.Children.Add(tb);

            if (trailingControl != null) row.Children.Add(trailingControl);
            return row;
        }

        private sealed class SliderRowMeta
        {
            public double BaseMin;
            public double BaseMax;
            public double HardMin;
            public double HardMax;
            public bool IsDecimal3;
            public TextBox ValueBox;
            public double LastEmittedVal;
            public bool IsProgrammaticSync;
        }

        private static string FormatSliderValue(double val, bool isDecimal3)
        {
            return isDecimal3 ? Format3(val) : ((int)Math.Round(val)).ToString(CultureInfo.InvariantCulture);
        }

        private void SetSliderRangeAndValue(
            Slider slider,
            TextBox txtVal,
            double baseMin,
            double baseMax,
            double value,
            bool isDecimal3 = true,
            double? hardMin = null,
            double? hardMax = null)
        {
            if (slider == null) return;
            SliderRowMeta meta = slider.Tag as SliderRowMeta;
            double effHardMin = hardMin.HasValue ? hardMin.Value : (meta != null ? meta.HardMin : baseMin);
            double effHardMax = hardMax.HasValue ? hardMax.Value : (meta != null ? meta.HardMax : baseMax);
            if (effHardMin > effHardMax)
            {
                double tmp = effHardMin;
                effHardMin = effHardMax;
                effHardMax = tmp;
            }
            bool dec3 = meta != null ? meta.IsDecimal3 : isDecimal3;
            TextBox targetTxt = txtVal ?? (meta != null ? meta.ValueBox : null);

            if (double.IsNaN(value) || double.IsInfinity(value)) value = baseMin;
            double clamped = Math.Max(effHardMin, Math.Min(effHardMax, value));
            double rounded = dec3 ? Math.Round(clamped, 3) : Math.Round(clamped);

            double newMin = Math.Min(baseMin, clamped);
            double newMax = Math.Max(baseMax, clamped);

            if (meta != null) meta.IsProgrammaticSync = true;
            try
            {
                // Widen bounds before setting Value, then tighten to target bounds
                if (newMin < slider.Minimum) slider.Minimum = newMin;
                if (newMax > slider.Maximum) slider.Maximum = newMax;
                slider.Value = clamped;
                slider.Minimum = newMin;
                slider.Maximum = newMax;

                if (meta != null) meta.LastEmittedVal = rounded;
                if (targetTxt != null)
                {
                    string formatted = FormatSliderValue(rounded, dec3);
                    if (targetTxt.Text != formatted) targetTxt.Text = formatted;
                }
            }
            finally
            {
                if (meta != null) meta.IsProgrammaticSync = false;
            }
        }

        private Grid CreateSliderRow(string label, double min, double max, double defVal, out Slider slider, Action<double> onChanged, bool isDecimal3 = true, double? hardMin = null, double? hardMax = null)
        {
            TextBox unusedTxt;
            return CreateSliderRow(label, min, max, defVal, out slider, out unusedTxt, onChanged, isDecimal3, hardMin, hardMax);
        }

        private Grid CreateSliderRow(string label, double min, double max, double defVal, out Slider slider, out TextBox txtVal, Action<double> onChanged, bool isDecimal3 = true, double? hardMin = null, double? hardMax = null)
        {
            double effMin = hardMin.HasValue ? hardMin.Value : min;
            double effMax = hardMax.HasValue ? hardMax.Value : max;

            Grid g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(98) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });

            TextBlock lbl = CreateThemedText(label, 11, FontWeights.Normal);
            lbl.VerticalAlignment = VerticalAlignment.Center;
            lbl.TextTrimming = TextTrimming.CharacterEllipsis;
            lbl.ToolTip = label;

            double initVal = Math.Max(effMin, Math.Min(effMax, defVal));
            double initRounded = isDecimal3 ? Math.Round(initVal, 3) : Math.Round(initVal);

            txtVal = new TextBox
            {
                Text = FormatSliderValue(initRounded, isDecimal3),
                FontWeight = FontWeights.Bold,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Height = 22,
                Width = 56,
                Margin = new Thickness(4, 0, 0, 0),
                ToolTip = "支持直接输入数值 (按回车生效)，可滑动滚轮微调"
            };

            SliderRowMeta meta = new SliderRowMeta
            {
                BaseMin = min,
                BaseMax = max,
                HardMin = effMin,
                HardMax = effMax,
                IsDecimal3 = isDecimal3,
                ValueBox = txtVal,
                LastEmittedVal = initRounded,
                IsProgrammaticSync = false
            };

            slider = new Slider
            {
                Minimum = Math.Min(min, initVal),
                Maximum = Math.Max(max, initVal),
                Value = initVal,
                SmallChange = isDecimal3 ? 0.1 : 1.0,
                LargeChange = isDecimal3 ? 1.0 : 5.0,
                MinWidth = 45,
                IsSnapToTickEnabled = false,
                VerticalAlignment = VerticalAlignment.Center,
                Tag = meta
            };

            Slider sRef = slider;
            TextBox tRef = txtVal;

            Action<double> commitNumericValue = rawTarget =>
            {
                if (meta.IsProgrammaticSync) return;
                double clamped = Math.Max(effMin, Math.Min(effMax, rawTarget));
                double finalVal = isDecimal3 ? Math.Round(clamped, 3) : Math.Round(clamped);
                double prevVal = meta.LastEmittedVal;
                string formatted = FormatSliderValue(finalVal, isDecimal3);
                double targetMin = Math.Min(min, finalVal);
                double targetMax = Math.Max(max, finalVal);

                meta.IsProgrammaticSync = true;
                try
                {
                    if (targetMin < sRef.Minimum) sRef.Minimum = targetMin;
                    if (targetMax > sRef.Maximum) sRef.Maximum = targetMax;
                    sRef.Value = finalVal;
                    sRef.Minimum = targetMin;
                    sRef.Maximum = targetMax;
                    meta.LastEmittedVal = finalVal;
                    if (tRef.Text != formatted) tRef.Text = formatted;
                }
                finally
                {
                    meta.IsProgrammaticSync = false;
                }

                if (!_isUpdatingUi && Math.Abs(finalVal - prevVal) > 1e-9 && onChanged != null)
                {
                    onChanged(finalVal);
                }
            };

            Action applyTextValue = () =>
            {
                if (meta.IsProgrammaticSync) return;
                string raw = tRef.Text.Trim().Replace(',', '.');
                double parsed;
                if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) &&
                    !double.IsNaN(parsed) && !double.IsInfinity(parsed))
                {
                    commitNumericValue(parsed);
                }
                else
                {
                    tRef.Text = FormatSliderValue(sRef.Value, isDecimal3);
                }
            };

            tRef.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    applyTextValue();
                    tRef.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                    e.Handled = true;
                }
            };
            tRef.LostFocus += (s, e) => applyTextValue();

            tRef.MouseWheel += (s, e) =>
            {
                double stepVal = isDecimal3 ? 0.1 : 1.0;
                if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control) stepVal = 0.001;
                else if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift) stepVal = 1.0;
                commitNumericValue(sRef.Value + (e.Delta > 0 ? stepVal : -stepVal));
                e.Handled = true;
            };

            slider.ValueChanged += (s, e) =>
            {
                if (meta.IsProgrammaticSync) return;
                double roundVal = isDecimal3 ? Math.Round(sRef.Value, 3) : Math.Round(sRef.Value);
                if (!tRef.IsKeyboardFocusWithin)
                {
                    string formatted = FormatSliderValue(roundVal, isDecimal3);
                    if (tRef.Text != formatted) tRef.Text = formatted;
                }
                if (Math.Abs(roundVal - meta.LastEmittedVal) <= 1e-9) return;
                meta.LastEmittedVal = roundVal;
                if (!_isUpdatingUi && onChanged != null)
                {
                    onChanged(roundVal);
                }
            };

            Grid.SetColumn(lbl, 0);
            Grid.SetColumn(slider, 1);
            Grid.SetColumn(txtVal, 2);
            g.Children.Add(lbl);
            g.Children.Add(slider);
            g.Children.Add(txtVal);
            return g;
        }

        private Border CreateCardBorder()
        {
            Border b = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12)
            };
            b.SetResourceReference(Border.BackgroundProperty, "ThemeCardBrush");
            b.SetResourceReference(Border.BorderBrushProperty, "ThemeBorderBrush");
            return b;
        }

        private GridSplitter CreateThemedSplitter()
        {
            GridSplitter splitter = new GridSplitter { ResizeDirection = GridResizeDirection.Columns, ResizeBehavior = GridResizeBehavior.PreviousAndNext };
            splitter.DragCompleted += (s, e) => SaveColumnRatios();
            return splitter;
        }

        private Border CreateSettingsCard(string title, string description, UIElement content)
        {
            Border card = CreateCardBorder();
            card.Padding = new Thickness(15);
            card.Margin = new Thickness(0, 0, 0, 15);

            StackPanel cardStack = new StackPanel();
            TextBlock t = new TextBlock { Text = title, FontSize = 13.5, FontWeight = FontWeights.Bold };
            t.SetResourceReference(TextBlock.ForegroundProperty, "ThemeAccentBrush");

            TextBlock d = CreateThemedSubText(description, 11);
            d.Margin = new Thickness(0, 3, 0, 10);
            cardStack.Children.Add(t);
            cardStack.Children.Add(d);
            cardStack.Children.Add(content);

            card.Child = cardStack;
            return card;
        }

        private TextBlock CreateSectionHeader(string text)
        {
            TextBlock tb = new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                Margin = new Thickness(0, 8, 0, 3)
            };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "ThemeAccentBrush");
            return tb;
        }

        private TextBlock CreateThemedText(string text, double size, FontWeight weight)
        {
            TextBlock tb = new TextBlock { Text = text, FontSize = size, FontWeight = weight };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "ThemeTextBrush");
            return tb;
        }

        private TextBlock CreateThemedSubText(string text, double size)
        {
            TextBlock tb = new TextBlock { Text = text, FontSize = size };
            tb.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSubTextBrush");
            return tb;
        }

        private CheckBox CreateThemedCheckBox(string text, bool isChecked, double fontSize)
        {
            CheckBox chk = new CheckBox { Content = text, IsChecked = isChecked, FontSize = fontSize };
            chk.SetResourceReference(Control.ForegroundProperty, "ThemeTextBrush");
            return chk;
        }

        private void ApplyButtonStyleType(Button btn, ButtonKind kind)
        {
            if (btn == null) return;
            if (kind == ButtonKind.Primary)
            {
                btn.SetResourceReference(Control.BackgroundProperty, "ThemeButtonBrush");
                btn.SetResourceReference(Control.ForegroundProperty, "ThemeButtonFgBrush");
            }
            else if (kind == ButtonKind.Danger)
            {
                btn.SetResourceReference(Control.BackgroundProperty, "ThemeDangerBrush");
                btn.SetResourceReference(Control.ForegroundProperty, "ThemeDangerFgBrush");
            }
            else
            {
                btn.SetResourceReference(Control.BackgroundProperty, "ThemeNeutralBtnBrush");
                btn.SetResourceReference(Control.ForegroundProperty, "ThemeNeutralBtnFgBrush");
            }
        }

        private Button CreateButton(string text, double width, double height, bool isDanger)
        {
            Button btn = new Button
            {
                Content = text,
                Width = width,
                Height = height,
                FontWeight = FontWeights.SemiBold,
                FontSize = 11,
                BorderThickness = new Thickness(0)
            };
            ApplyButtonStyleType(btn, isDanger ? ButtonKind.Danger : ButtonKind.Neutral);
            return btn;
        }

        private Button CreateThemedActionButton(string text, double width, double height)
        {
            Button btn = new Button
            {
                Content = text,
                Width = width,
                Height = height,
                FontWeight = FontWeights.Bold,
                FontSize = 11.5,
                BorderThickness = new Thickness(0)
            };
            ApplyButtonStyleType(btn, ButtonKind.Primary);
            return btn;
        }

        private Button CreateTabNavButton(string text, bool isActive)
        {
            Button btn = new Button
            {
                Content = text,
                Height = 30,
                Padding = new Thickness(16, 0, 16, 0),
                Margin = new Thickness(2, 0, 2, 0),
                FontWeight = FontWeights.Bold,
                FontSize = 12
            };
            if (isActive)
            {
                btn.BorderThickness = new Thickness(0);
                btn.SetResourceReference(Control.BackgroundProperty, "ThemeAccentBrush");
                btn.SetResourceReference(Control.ForegroundProperty, "ThemeAccentFgBrush");
            }
            else
            {
                btn.BorderThickness = new Thickness(1);
                btn.SetResourceReference(Control.BackgroundProperty, "ThemeCardBrush");
                btn.SetResourceReference(Control.ForegroundProperty, "ThemeTextBrush");
                btn.SetResourceReference(Control.BorderBrushProperty, "ThemeBorderBrush");
            }
            return btn;
        }

        private Button CreateMiniButton(string text, string tooltip, bool isDanger)
        {
            Button btn = new Button
            {
                Content = text,
                Width = 24,
                Height = 22,
                Margin = new Thickness(2, 0, 0, 0),
                FontSize = 10,
                BorderThickness = new Thickness(0),
                ToolTip = tooltip
            };
            ApplyButtonStyleType(btn, isDanger ? ButtonKind.Danger : ButtonKind.Neutral);
            return btn;
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            e.Cancel = true;
            Hide();
        }
    }
}
