using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using CrosshairMaster.Models;

namespace CrosshairMaster.Views
{
    internal sealed class DialogThemeContext
    {
        public SolidColorBrush CardBrush;
        public SolidColorBrush HeaderBrush;
        public SolidColorBrush BorderBrush;
        public SolidColorBrush InputBgBrush;
        public SolidColorBrush InputTextBrush;
        public SolidColorBrush AccentBrush;
        public SolidColorBrush ButtonBrush;
        public SolidColorBrush NeutralBtnBrush;
        public SolidColorBrush TextBrush;
        public SolidColorBrush SubTextBrush;
    }

    internal static class Dialogs
    {
        private static void ColorToHsv(Color c, out double h, out double s, out double v)
        {
            double r = c.R / 255.0;
            double g = c.G / 255.0;
            double b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double delta = max - min;

            h = 0;
            if (delta > 0.0001)
            {
                if (Math.Abs(max - r) < 0.0001) h = 60.0 * (((g - b) / delta) % 6.0);
                else if (Math.Abs(max - g) < 0.0001) h = 60.0 * (((b - r) / delta) + 2.0);
                else h = 60.0 * (((r - g) / delta) + 4.0);
            }
            if (h < 0) h += 360.0;
            s = max > 0.0001 ? delta / max : 0.0;
            v = max;
        }

        private static Color HsvToColor(double h, double s, double v)
        {
            h = ((h % 360.0) + 360.0) % 360.0;
            double c = v * s;
            double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
            double m = v - c;
            double r1 = 0, g1 = 0, b1 = 0;
            if (h < 60) { r1 = c; g1 = x; }
            else if (h < 120) { r1 = x; g1 = c; }
            else if (h < 180) { g1 = c; b1 = x; }
            else if (h < 240) { g1 = x; b1 = c; }
            else if (h < 300) { r1 = x; b1 = c; }
            else { r1 = c; b1 = x; }
            return Color.FromRgb(
                (byte)Math.Max(0, Math.Min(255, Math.Round((r1 + m) * 255.0))),
                (byte)Math.Max(0, Math.Min(255, Math.Round((g1 + m) * 255.0))),
                (byte)Math.Max(0, Math.Min(255, Math.Round((b1 + m) * 255.0))));
        }

        public static void ShowColorPicker(
            Window owner,
            AppConfig config,
            DialogThemeContext theme,
            Action<Window> applyResources,
            Action scheduleSave,
            string initialHex,
            Action<string> onColorChosen,
            Action<string> onLivePreview,
            Action onCancelled)
        {
            Color origColor = Colors.Lime;
            if (!CrosshairRenderer.TryParseHexColor(initialHex, out origColor))
            {
                origColor = Colors.Lime;
            }

            double h, s, v;
            ColorToHsv(origColor, out h, out s, out v);
            if (s < 0.001 && (origColor.R == origColor.G && origColor.G == origColor.B)) h = 120;

            Color curColor = origColor;
            bool isSyncing = false;
            bool committed = false;

            Window dlg = new Window
            {
                Title = "选择颜色",
                Width = 450,
                SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                WindowStartupLocation = (owner != null && owner.IsLoaded) ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                Owner = (owner != null && owner.IsLoaded) ? owner : null
            };

            Border outer = new Border
            {
                Background = theme.CardBrush,
                BorderBrush = theme.BorderBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16),
                Opacity = 0.0
            };
            outer.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 24, ShadowDepth = 4, Opacity = 0.5 };
            dlg.Loaded += (ls, le) => MainWindow.AnimateEntrance(outer, 0.0, 10.0, 0.94, 180, 0, 0.0);

            StackPanel root = new StackPanel();

            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 12), Background = Brushes.Transparent, Cursor = Cursors.SizeAll };
            hdr.MouseLeftButtonDown += (hdrSender, hdrArgs) =>
            {
                if (hdrArgs.ButtonState == MouseButtonState.Pressed)
                {
                    try { dlg.DragMove(); } catch (InvalidOperationException) { }
                }
            };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock titleTxt = new TextBlock { Text = "调色板", FontSize = 14, FontWeight = FontWeights.Bold, Foreground = theme.AccentBrush, VerticalAlignment = VerticalAlignment.Center };
            TextBlock origTip = new TextBlock { Text = "拖动实时生效", FontSize = 11, Foreground = theme.SubTextBrush, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(titleTxt, 0);
            Grid.SetColumn(origTip, 1);
            hdr.Children.Add(titleTxt);
            hdr.Children.Add(origTip);
            root.Children.Add(hdr);

            Grid body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(196) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            const double boxSize = 196.0;
            Border svBorder = new Border { Width = boxSize, Height = boxSize, CornerRadius = new CornerRadius(8), ClipToBounds = true, BorderBrush = theme.BorderBrush, BorderThickness = new Thickness(1), Cursor = Cursors.Cross };
            Grid svGrid = new Grid { Width = boxSize, Height = boxSize };
            Border hueLayer = new Border { Background = new SolidColorBrush(HsvToColor(h, 1, 1)) };
            Border satLayer = new Border { Background = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), new Point(0, 0), new Point(1, 0)) };
            Border valLayer = new Border { Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, new Point(0, 0), new Point(0, 1)) };
            Canvas svCanvas = new Canvas { Width = boxSize, Height = boxSize, IsHitTestVisible = false };
            System.Windows.Shapes.Ellipse svCursorOuter = new System.Windows.Shapes.Ellipse { Width = 14, Height = 14, Stroke = Brushes.White, StrokeThickness = 2 };
            System.Windows.Shapes.Ellipse svCursorInner = new System.Windows.Shapes.Ellipse { Width = 10, Height = 10, Stroke = Brushes.Black, StrokeThickness = 1 };
            svCanvas.Children.Add(svCursorOuter);
            svCanvas.Children.Add(svCursorInner);
            svGrid.Children.Add(hueLayer);
            svGrid.Children.Add(satLayer);
            svGrid.Children.Add(valLayer);
            svGrid.Children.Add(svCanvas);
            svBorder.Child = svGrid;
            Grid.SetColumn(svBorder, 0);
            body.Children.Add(svBorder);

            Border hueBorder = new Border { Width = 24, Height = boxSize, CornerRadius = new CornerRadius(6), ClipToBounds = true, BorderBrush = theme.BorderBrush, BorderThickness = new Thickness(1), Cursor = Cursors.SizeNS };
            LinearGradientBrush hueGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            hueGrad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 0), 0.000));
            hueGrad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 0), 0.167));
            hueGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 255, 0), 0.333));
            hueGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 255, 255), 0.500));
            hueGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0, 0, 255), 0.667));
            hueGrad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 255), 0.833));
            hueGrad.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 0), 1.000));
            Grid hueGrid = new Grid { Width = 24, Height = boxSize, Background = hueGrad };
            Canvas hueCanvas = new Canvas { Width = 24, Height = boxSize, IsHitTestVisible = false };
            Border hueMarker = new Border { Width = 22, Height = 6, CornerRadius = new CornerRadius(3), Background = Brushes.White, BorderBrush = Brushes.Black, BorderThickness = new Thickness(1) };
            hueCanvas.Children.Add(hueMarker);
            hueGrid.Children.Add(hueCanvas);
            hueBorder.Child = hueGrid;
            Grid.SetColumn(hueBorder, 2);
            body.Children.Add(hueBorder);

            StackPanel rightCol = new StackPanel { VerticalAlignment = VerticalAlignment.Top };

            Grid compareGrid = new Grid { Height = 32, Margin = new Thickness(0, 0, 0, 10) };
            compareGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            compareGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Border oldBox = new Border { Background = new SolidColorBrush(origColor), CornerRadius = new CornerRadius(6, 0, 0, 6), BorderBrush = theme.BorderBrush, BorderThickness = new Thickness(1, 1, 0, 1), Cursor = Cursors.Hand, ToolTip = "点击还原初始颜色" };
            oldBox.Child = new TextBlock { Text = "原色", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = MainWindow.GetContrastForeground(origColor), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            Border newBox = new Border { Background = new SolidColorBrush(curColor), CornerRadius = new CornerRadius(0, 6, 6, 0), BorderBrush = theme.BorderBrush, BorderThickness = new Thickness(1) };
            TextBlock newBoxLabel = new TextBlock { Text = "当前", FontSize = 10, FontWeight = FontWeights.Bold, Foreground = MainWindow.GetContrastForeground(curColor), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            newBox.Child = newBoxLabel;
            Grid.SetColumn(oldBox, 0);
            Grid.SetColumn(newBox, 1);
            compareGrid.Children.Add(oldBox);
            compareGrid.Children.Add(newBox);
            rightCol.Children.Add(compareGrid);

            Grid hexRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            hexRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
            hexRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock lblHex = new TextBlock { Text = "HEX", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = theme.SubTextBrush, VerticalAlignment = VerticalAlignment.Center };
            TextBox txtHex = new TextBox
            {
                Text = string.Format("#{0:X2}{1:X2}{2:X2}", curColor.R, curColor.G, curColor.B),
                Height = 26,
                FontSize = 12,
                FontFamily = new FontFamily("Consolas, Courier New"),
                FontWeight = FontWeights.Bold,
                VerticalContentAlignment = VerticalAlignment.Center,
                Background = theme.InputBgBrush,
                Foreground = theme.InputTextBrush,
                BorderBrush = theme.BorderBrush
            };
            Grid.SetColumn(lblHex, 0);
            Grid.SetColumn(txtHex, 1);
            hexRow.Children.Add(lblHex);
            hexRow.Children.Add(txtHex);
            rightCol.Children.Add(hexRow);

            Slider sR = new Slider { Minimum = 0, Maximum = 255, Value = curColor.R, IsSnapToTickEnabled = true, TickFrequency = 1 };
            Slider sG = new Slider { Minimum = 0, Maximum = 255, Value = curColor.G, IsSnapToTickEnabled = true, TickFrequency = 1 };
            Slider sB = new Slider { Minimum = 0, Maximum = 255, Value = curColor.B, IsSnapToTickEnabled = true, TickFrequency = 1 };
            TextBlock vR = new TextBlock { Text = curColor.R.ToString(), Width = 28, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = theme.TextBrush, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            TextBlock vG = new TextBlock { Text = curColor.G.ToString(), Width = 28, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = theme.TextBrush, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            TextBlock vB = new TextBlock { Text = curColor.B.ToString(), Width = 28, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = theme.TextBrush, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };

            Func<string, Slider, TextBlock, Grid> makeRgbRow = (chName, sl, valLbl) =>
            {
                Grid rg = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
                TextBlock ch = new TextBlock { Text = chName, FontSize = 11, FontWeight = FontWeights.Bold, Foreground = theme.SubTextBrush, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(ch, 0); Grid.SetColumn(sl, 1); Grid.SetColumn(valLbl, 2);
                rg.Children.Add(ch); rg.Children.Add(sl); rg.Children.Add(valLbl);
                return rg;
            };
            rightCol.Children.Add(makeRgbRow("R", sR, vR));
            rightCol.Children.Add(makeRgbRow("G", sG, vG));
            rightCol.Children.Add(makeRgbRow("B", sB, vB));

            Grid.SetColumn(rightCol, 4);
            body.Children.Add(rightCol);
            root.Children.Add(body);

            WrapPanel swatches = new WrapPanel { Margin = new Thickness(0, 12, 0, 4) };
            string[] quickPalette = { "#00FF00", "#00FF88", "#00E5FF", "#0A84FF", "#FFFF00", "#FF9F0A", "#FF2222", "#FF80AB", "#E040FB", "#FFFFFF", "#808080", "#000000" };

            WrapPanel recentPanel = new WrapPanel { Margin = new Thickness(0, 2, 0, 4) };
            WrapPanel favPanel = new WrapPanel { Margin = new Thickness(0, 2, 0, 2) };
            Button btnFavToggle = new Button
            {
                Content = "☆ 收藏此色",
                Height = 22,
                Padding = new Thickness(8, 0, 8, 0),
                Margin = new Thickness(6, 0, 0, 0),
                FontSize = 10.5,
                Background = theme.NeutralBtnBrush,
                Foreground = MainWindow.GetContrastForeground(theme.NeutralBtnBrush.Color),
                BorderThickness = new Thickness(0)
            };

            Action<bool> syncUi = null;
            Action updateFavToggleButton = () =>
            {
                string hex = string.Format("#{0:X2}{1:X2}{2:X2}", curColor.R, curColor.G, curColor.B);
                bool isFav = config != null && config.FavoriteColors != null &&
                    config.FavoriteColors.Exists(x => string.Equals(x, hex, StringComparison.OrdinalIgnoreCase));
                btnFavToggle.Content = isFav ? "★ 已收藏" : "☆ 收藏此色";
            };

            syncUi = (updateHexBox) =>
            {
                isSyncing = true;
                curColor = HsvToColor(h, s, v);
                hueLayer.Background = new SolidColorBrush(HsvToColor(h, 1, 1));
                double cx = Math.Max(0, Math.Min(boxSize, s * boxSize));
                double cy = Math.Max(0, Math.Min(boxSize, (1.0 - v) * boxSize));
                Canvas.SetLeft(svCursorOuter, cx - 7); Canvas.SetTop(svCursorOuter, cy - 7);
                Canvas.SetLeft(svCursorInner, cx - 5); Canvas.SetTop(svCursorInner, cy - 5);
                Canvas.SetLeft(hueMarker, 1); Canvas.SetTop(hueMarker, Math.Max(0, Math.Min(boxSize - 6, (h / 360.0) * (boxSize - 6))));

                newBox.Background = new SolidColorBrush(curColor);
                newBoxLabel.Foreground = MainWindow.GetContrastForeground(curColor);

                sR.Value = curColor.R; vR.Text = curColor.R.ToString();
                sG.Value = curColor.G; vG.Text = curColor.G.ToString();
                sB.Value = curColor.B; vB.Text = curColor.B.ToString();

                string hex = string.Format("#{0:X2}{1:X2}{2:X2}", curColor.R, curColor.G, curColor.B);
                if (updateHexBox) txtHex.Text = hex;
                updateFavToggleButton();
                isSyncing = false;

                if (onLivePreview != null) onLivePreview(hex);
            };

            Action refreshMemoryPanelsOnly = null;
            Action rebuildMemoryPanels = () =>
            {
                recentPanel.Children.Clear();
                if (config != null && config.RecentColors != null && config.RecentColors.Count > 0)
                {
                    foreach (string rcHex in config.RecentColors)
                    {
                        string targetHex = rcHex;
                        Button rb = new Button
                        {
                            Width = 22,
                            Height = 20,
                            Margin = new Thickness(0, 0, 5, 3),
                            Background = CrosshairRenderer.ParseBrush(targetHex, 1.0),
                            BorderBrush = theme.BorderBrush,
                            BorderThickness = new Thickness(1),
                            ToolTip = "最近: " + targetHex
                        };
                        rb.Click += (rs, re) =>
                        {
                            Color c;
                            if (CrosshairRenderer.TryParseHexColor(targetHex, out c))
                            {
                                ColorToHsv(c, out h, out s, out v);
                                syncUi(true);
                            }
                        };
                        recentPanel.Children.Add(rb);
                    }
                }
                else
                {
                    recentPanel.Children.Add(new TextBlock { Text = "暂无记录", FontSize = 10.5, Foreground = theme.SubTextBrush, VerticalAlignment = VerticalAlignment.Center });
                }

                favPanel.Children.Clear();
                if (config != null && config.FavoriteColors != null && config.FavoriteColors.Count > 0)
                {
                    foreach (string fcHex in config.FavoriteColors)
                    {
                        string targetHex = fcHex;
                        Button fb = new Button
                        {
                            Width = 22,
                            Height = 20,
                            Margin = new Thickness(0, 0, 5, 3),
                            Background = CrosshairRenderer.ParseBrush(targetHex, 1.0),
                            BorderBrush = theme.AccentBrush,
                            BorderThickness = new Thickness(1.2),
                            ToolTip = targetHex + "（左键使用，右键取消收藏）"
                        };
                        fb.Click += (fs, fe) =>
                        {
                            Color c;
                            if (CrosshairRenderer.TryParseHexColor(targetHex, out c))
                            {
                                ColorToHsv(c, out h, out s, out v);
                                syncUi(true);
                            }
                        };
                        fb.MouseRightButtonUp += (fs, fe) =>
                        {
                            if (config != null && config.FavoriteColors != null)
                            {
                                config.FavoriteColors.Remove(targetHex);
                                if (scheduleSave != null) scheduleSave();
                                fe.Handled = true;
                                if (refreshMemoryPanelsOnly != null)
                                {
                                    dlg.Dispatcher.BeginInvoke(refreshMemoryPanelsOnly);
                                }
                            }
                        };
                        favPanel.Children.Add(fb);
                    }
                }
                else
                {
                    favPanel.Children.Add(new TextBlock { Text = "暂无收藏 (点右侧按钮加入)", FontSize = 10.5, Foreground = theme.SubTextBrush, VerticalAlignment = VerticalAlignment.Center });
                }
            };

            refreshMemoryPanelsOnly = () =>
            {
                rebuildMemoryPanels();
                updateFavToggleButton();
            };

            btnFavToggle.Click += (fs, fe) =>
            {
                if (config == null) return;
                if (config.FavoriteColors == null) config.FavoriteColors = new List<string>();
                string hex = string.Format("#{0:X2}{1:X2}{2:X2}", curColor.R, curColor.G, curColor.B);
                int idx = config.FavoriteColors.FindIndex(x => string.Equals(x, hex, StringComparison.OrdinalIgnoreCase));
                if (idx >= 0) config.FavoriteColors.RemoveAt(idx);
                else
                {
                    config.FavoriteColors.Insert(0, hex);
                    if (config.FavoriteColors.Count > 16) config.FavoriteColors.RemoveRange(16, config.FavoriteColors.Count - 16);
                }
                if (scheduleSave != null) scheduleSave();
                refreshMemoryPanelsOnly();
            };

            foreach (string qHex in quickPalette)
            {
                string target = qHex;
                Button qb = new Button
                {
                    Width = 26,
                    Height = 22,
                    Margin = new Thickness(0, 0, 6, 4),
                    Background = CrosshairRenderer.ParseBrush(target, 1.0),
                    BorderBrush = theme.BorderBrush,
                    BorderThickness = new Thickness(1),
                    ToolTip = target
                };
                qb.Click += (qs, qe) =>
                {
                    Color qc;
                    if (CrosshairRenderer.TryParseHexColor(target, out qc))
                    {
                        ColorToHsv(qc, out h, out s, out v);
                        syncUi(true);
                    }
                };
                swatches.Children.Add(qb);
            }
            root.Children.Add(swatches);

            Border memBox = new Border
            {
                Background = theme.HeaderBrush,
                BorderBrush = theme.BorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 6, 0, 0)
            };
            StackPanel memStack = new StackPanel();
            TextBlock recHdr = new TextBlock { Text = "最近使用", FontSize = 10.5, FontWeight = FontWeights.Bold, Foreground = theme.SubTextBrush, Margin = new Thickness(0, 0, 0, 3) };
            memStack.Children.Add(recHdr);
            memStack.Children.Add(recentPanel);

            Grid favHdrGrid = new Grid { Margin = new Thickness(0, 5, 0, 3) };
            favHdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            favHdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock favHdr = new TextBlock { Text = "我的收藏", FontSize = 10.5, FontWeight = FontWeights.Bold, Foreground = theme.SubTextBrush, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(favHdr, 0);
            Grid.SetColumn(btnFavToggle, 1);
            favHdrGrid.Children.Add(favHdr);
            favHdrGrid.Children.Add(btnFavToggle);
            memStack.Children.Add(favHdrGrid);
            memStack.Children.Add(favPanel);
            memBox.Child = memStack;
            root.Children.Add(memBox);

            if (applyResources != null) applyResources(dlg);

            bool draggingSv = false;
            Action<Point> pickSv = pt =>
            {
                s = Math.Max(0.0, Math.Min(1.0, pt.X / boxSize));
                v = Math.Max(0.0, Math.Min(1.0, 1.0 - pt.Y / boxSize));
                syncUi(true);
            };
            svBorder.MouseLeftButtonDown += (ms, me) => { draggingSv = true; svBorder.CaptureMouse(); pickSv(me.GetPosition(svGrid)); };
            svBorder.MouseMove += (ms, me) => { if (draggingSv) pickSv(me.GetPosition(svGrid)); };
            svBorder.MouseLeftButtonUp += (ms, me) => { if (draggingSv) { draggingSv = false; svBorder.ReleaseMouseCapture(); } };
            svBorder.LostMouseCapture += (ms, me) => { draggingSv = false; };

            bool draggingHue = false;
            Action<Point> pickHue = pt =>
            {
                h = Math.Max(0.0, Math.Min(359.9, (pt.Y / boxSize) * 360.0));
                syncUi(true);
            };
            hueBorder.MouseLeftButtonDown += (ms, me) => { draggingHue = true; hueBorder.CaptureMouse(); pickHue(me.GetPosition(hueGrid)); };
            hueBorder.MouseMove += (ms, me) => { if (draggingHue) pickHue(me.GetPosition(hueGrid)); };
            hueBorder.MouseLeftButtonUp += (ms, me) => { if (draggingHue) { draggingHue = false; hueBorder.ReleaseMouseCapture(); } };
            hueBorder.LostMouseCapture += (ms, me) => { draggingHue = false; };

            oldBox.MouseLeftButtonDown += (os, oe) =>
            {
                ColorToHsv(origColor, out h, out s, out v);
                syncUi(true);
            };

            RoutedPropertyChangedEventHandler<double> rgbChanged = (rs, re) =>
            {
                if (isSyncing) return;
                Color nc = Color.FromRgb((byte)sR.Value, (byte)sG.Value, (byte)sB.Value);
                ColorToHsv(nc, out h, out s, out v);
                syncUi(true);
            };
            sR.ValueChanged += rgbChanged;
            sG.ValueChanged += rgbChanged;
            sB.ValueChanged += rgbChanged;

            txtHex.TextChanged += (ts, te) =>
            {
                if (isSyncing) return;
                Color pc;
                if (CrosshairRenderer.TryParseHexColor(txtHex.Text, out pc))
                {
                    ColorToHsv(pc, out h, out s, out v);
                    syncUi(false);
                }
            };

            StackPanel btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
            Button btnCancel = new Button { Content = "取消", Width = 76, Height = 28, Margin = new Thickness(0, 0, 8, 0), Background = theme.NeutralBtnBrush, Foreground = MainWindow.GetContrastForeground(theme.NeutralBtnBrush.Color), BorderThickness = new Thickness(0) };
            Button btnOk = new Button { Content = "确定", Width = 76, Height = 28, Background = theme.ButtonBrush, Foreground = MainWindow.GetContrastForeground(theme.ButtonBrush.Color), FontWeight = FontWeights.Bold, BorderThickness = new Thickness(0) };

            btnCancel.Click += (cs, ce) => { dlg.DialogResult = false; dlg.Close(); };
            btnOk.Click += (os, oe) => { committed = true; dlg.DialogResult = true; dlg.Close(); };
            dlg.KeyDown += (ks, ke) =>
            {
                if (ke.Key == Key.Enter) { committed = true; dlg.DialogResult = true; dlg.Close(); ke.Handled = true; }
                else if (ke.Key == Key.Escape) { dlg.DialogResult = false; dlg.Close(); ke.Handled = true; }
            };

            btnRow.Children.Add(btnCancel);
            btnRow.Children.Add(btnOk);
            root.Children.Add(btnRow);

            outer.Child = root;
            dlg.Content = outer;
            rebuildMemoryPanels();
            syncUi(true);

            dlg.ShowDialog();
            if (committed)
            {
                string finalHex = string.Format("#{0:X2}{1:X2}{2:X2}", curColor.R, curColor.G, curColor.B);
                if (config != null)
                {
                    if (config.RecentColors == null) config.RecentColors = new List<string>();
                    config.RecentColors.RemoveAll(x => string.Equals(x, finalHex, StringComparison.OrdinalIgnoreCase));
                    config.RecentColors.Insert(0, finalHex);
                    if (config.RecentColors.Count > 10) config.RecentColors.RemoveRange(10, config.RecentColors.Count - 10);
                }
                if (onColorChosen != null) onColorChosen(finalHex);
            }
            else
            {
                if (onCancelled != null) onCancelled();
            }
        }

        public static string ShowPrompt(
            Window owner,
            DialogThemeContext theme,
            Action<Window> applyResources,
            string title,
            string prompt,
            string defaultValue)
        {
            Window dlg = new Window
            {
                Title = title,
                Width = 380,
                SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                WindowStartupLocation = (owner != null && owner.IsLoaded) ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                Owner = (owner != null && owner.IsLoaded) ? owner : null
            };
            if (applyResources != null) applyResources(dlg);

            Border card = new Border
            {
                Background = theme.CardBrush,
                BorderBrush = theme.BorderBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16)
            };

            StackPanel stack = new StackPanel();
            Border titleDragBar = new Border
            {
                Background = Brushes.Transparent,
                Cursor = Cursors.SizeAll,
                Padding = new Thickness(0, 0, 0, 8),
                Child = new TextBlock { Text = title, FontSize = 13.5, FontWeight = FontWeights.Bold, Foreground = theme.AccentBrush }
            };
            titleDragBar.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { dlg.DragMove(); } catch (InvalidOperationException) { }
                }
            };
            stack.Children.Add(titleDragBar);
            stack.Children.Add(new TextBlock { Text = prompt, FontSize = 12, Foreground = theme.TextBrush, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });

            TextBox txtInput = new TextBox
            {
                Text = defaultValue ?? "",
                Height = 28,
                FontSize = 12,
                Padding = new Thickness(6, 3, 6, 3),
                Background = theme.InputBgBrush,
                Foreground = theme.InputTextBrush,
                BorderBrush = theme.BorderBrush,
                CaretBrush = theme.InputTextBrush
            };
            stack.Children.Add(txtInput);

            StackPanel btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            Button btnCancel = new Button
            {
                Content = "取消",
                Width = 72,
                Height = 28,
                Margin = new Thickness(0, 0, 8, 0),
                Background = theme.NeutralBtnBrush,
                Foreground = MainWindow.GetContrastForeground(theme.NeutralBtnBrush.Color),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            Button btnOk = new Button
            {
                Content = "确定",
                Width = 72,
                Height = 28,
                Background = theme.ButtonBrush,
                Foreground = MainWindow.GetContrastForeground(theme.ButtonBrush.Color),
                FontWeight = FontWeights.Bold,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };

            btnCancel.Click += (s, e) => { dlg.DialogResult = false; dlg.Close(); };
            btnOk.Click += (s, e) => { dlg.DialogResult = true; dlg.Close(); };
            dlg.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { dlg.DialogResult = true; dlg.Close(); e.Handled = true; }
                else if (e.Key == Key.Escape) { dlg.DialogResult = false; dlg.Close(); e.Handled = true; }
            };
            dlg.Loaded += (s, e) => { txtInput.Focus(); txtInput.SelectAll(); };

            btnRow.Children.Add(btnCancel);
            btnRow.Children.Add(btnOk);
            stack.Children.Add(btnRow);
            card.Child = stack;
            dlg.Content = card;

            return dlg.ShowDialog() == true ? txtInput.Text : null;
        }
    }
}
