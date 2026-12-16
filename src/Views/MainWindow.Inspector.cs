using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;
using CrosshairMaster.Models;
using CrosshairMaster.Utils;

namespace CrosshairMaster.Views
{
    public partial class MainWindow : Window
    {
        private static int GetModeIndex(string mode)
        {
            for (int i = 0; i < LineModes.Length; i++)
            {
                if (LineModes[i].Key == mode) return i;
            }
            return 0;
        }

        private string GetModeDisplay(string mode)
        {
            for (int i = 0; i < LineModes.Length; i++)
            {
                if (LineModes[i].Key == mode) return LineModes[i].ShortLabel;
            }
            if (mode == "SolidCross") return "实心十字";
            if (mode == "SolidHorizontal") return "实心横线";
            if (mode == "SolidVertical") return "实心竖线";
            return "十字";
        }

        private void OnLineModeChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isUpdatingUi && _selectedLayer != null && _cboMode.SelectedIndex >= 0 && _cboMode.SelectedIndex < LineModes.Length)
            {
                string prevMode = _selectedLayer.LineMode;
                string newMode = LineModes[_cboMode.SelectedIndex].Key;
                _selectedLayer.LineMode = newMode;

                // Chevron tip aims cleanly at screen center (Gap = 0) when newly selected
                if (newMode == "Chevron" && prevMode != "Chevron")
                {
                    _selectedLayer.Gap = 0.0;
                }

                if (newMode == "DotOnly")
                {
                    _selectedLayer.ShowDot = true;
                    if (_selectedLayer.DotSize <= 0) _selectedLayer.DotSize = 2;
                }
                else if (prevMode == "DotOnly")
                {
                    _selectedLayer.ShowDot = false;
                }

                if (newMode == "CircleOnly")
                {
                    _selectedLayer.ShowCircle = true;
                    if (_selectedLayer.CircleRadius <= 0) _selectedLayer.CircleRadius = 20;
                    if (_selectedLayer.CircleThickness <= 0) _selectedLayer.CircleThickness = 2;
                }
                else if (prevMode == "CircleOnly")
                {
                    _selectedLayer.ShowCircle = false;
                }

                LoadSelectedLayerIntoInspector();
                RefreshLayerList();
                UpdateAllViews();
                ScheduleSave();
            }
        }

        public void AddQuickLayer(string modeKey, string baseName)
        {
            CrosshairLayer layer = new CrosshairLayer
            {
                Name = baseName,
                LineMode = modeKey,
                Gap = (modeKey == "Chevron") ? 0.0 : 5.0
            };
            if (modeKey == "DotOnly")
            {
                layer.ShowDot = true;
                layer.DotSize = 3;
            }
            else if (modeKey == "CircleOnly")
            {
                layer.ShowCircle = true;
            }
            else if (modeKey == "Heart")
            {
                layer.ColorHex = "#FF80AB";
                layer.Length = 14;
                layer.Thickness = 2;
            }
            else if (modeKey == "Sakura")
            {
                layer.ColorHex = "#FFB6C1";
                layer.Length = 16;
                layer.Thickness = 2;
            }
            else if (modeKey == "Square" || modeKey == "Triangle")
            {
                layer.Length = 14;
                layer.Thickness = 2;
            }

            _config.Layers.Add(layer);
            _selectedLayer = layer;
            _config.SelectedLayerId = layer.Id;
            _animateSelectedRowId = layer.Id;
            _animateInspectorReveal = true;

            RefreshLayerList();
            LoadSelectedLayerIntoInspector();
            UpdateAllViews();
            FlushSave();
        }

        public void ClearAllLayers()
        {
            if (_config.Layers.Count == 0) return;
            _config.Layers.Clear();
            _selectedLayer = null;
            _config.SelectedLayerId = "";
            RefreshLayerList();
            LoadSelectedLayerIntoInspector();
            UpdateAllViews();
            FlushSave();
        }

        public void RefreshLayerList()
        {
            if (_layerListPanel == null) return;
            _layerListPanel.Children.Clear();
            _layerNameLabels.Clear();

            if (_config.Layers.Count == 0)
            {
                Border emptyCard = CreateCardBorder();
                emptyCard.Padding = new Thickness(12);
                emptyCard.Margin = new Thickness(0, 4, 0, 4);
                StackPanel emptyStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                TextBlock emptyTxt = CreateThemedSubText("暂无图层，点击「+ 新建」或快速创建：", 10.5);
                emptyTxt.TextAlignment = TextAlignment.Center;
                emptyTxt.TextWrapping = TextWrapping.Wrap;
                emptyTxt.Margin = new Thickness(0, 0, 0, 8);
                emptyStack.Children.Add(emptyTxt);

                emptyStack.Children.Add(BuildQuickCreateWrapPanel(true));
                emptyCard.Child = emptyStack;
                _layerListPanel.Children.Add(emptyCard);
                return;
            }

            for (int i = 0; i < _config.Layers.Count; i++)
            {
                CrosshairLayer layer = _config.Layers[i];
                bool isSelected = (_selectedLayer != null && layer.Id == _selectedLayer.Id);

                Border itemBorder = new Border
                {
                    BorderThickness = new Thickness(isSelected ? 1.5 : 1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(8, 6, 8, 6),
                    Margin = new Thickness(0, 0, 0, 5),
                    Cursor = Cursors.Hand
                };
                itemBorder.SetResourceReference(Border.BackgroundProperty, isSelected ? "ThemeSelectedLayerBgBrush" : "ThemeHeaderBrush");
                itemBorder.SetResourceReference(Border.BorderBrushProperty, isSelected ? "ThemeAccentBrush" : "ThemeBorderBrush");

                Grid rowGrid = new Grid();
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                CheckBox chkEnable = new CheckBox
                {
                    IsChecked = layer.Enabled,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                };
                chkEnable.Checked += (s, e) => { layer.Enabled = true; UpdateAllViews(); ScheduleSave(); };
                chkEnable.Unchecked += (s, e) => { layer.Enabled = false; UpdateAllViews(); ScheduleSave(); };
                Grid.SetColumn(chkEnable, 0);

                StackPanel infoPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                TextBlock nameText = new TextBlock
                {
                    Text = layer.Name,
                    FontWeight = FontWeights.Bold,
                    FontSize = 11.5,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                nameText.SetResourceReference(TextBlock.ForegroundProperty, isSelected ? "ThemeAccentBrush" : "ThemeTextBrush");
                if (!string.IsNullOrEmpty(layer.Id)) _layerNameLabels[layer.Id] = nameText;

                string modeInfo = string.Format("[{0}{1}{2}{3}{4}]",
                    GetModeDisplay(layer.LineMode),
                    layer.HideOnLeftMouse ? " · 左隐" : "",
                    layer.HideOnRightMouse ? " · 右隐" : "",
                    layer.HideOnXButton1 ? " · 侧1隐" : "",
                    layer.HideOnXButton2 ? " · 侧2隐" : "");
                TextBlock modeText = CreateThemedSubText(modeInfo, 10);
                modeText.TextTrimming = TextTrimming.CharacterEllipsis;
                modeText.Margin = new Thickness(0, 1, 0, 0);
                infoPanel.Children.Add(nameText);
                infoPanel.Children.Add(modeText);
                Grid.SetColumn(infoPanel, 1);

                StackPanel actionPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                int currentIndex = i;

                Button btnSaveToGroup = CreateMiniButton("存方案", "保存到当前方案", false);
                btnSaveToGroup.Width = 46;
                btnSaveToGroup.Click += (s, e) =>
                {
                    if (_selectedGroup == null)
                    {
                        CrosshairGroup autoGrp = new CrosshairGroup
                        {
                            Name = string.Format("方案 {0}", _config.Groups.Count + 1)
                        };
                        _config.Groups.Add(autoGrp);
                        _selectedGroup = autoGrp;
                        _config.SelectedGroupId = autoGrp.Id;
                        RefreshGroupList();
                    }
                    if (_selectedGroup != null)
                    {
                        string customName = PromptInputDialog(
                            "保存至方案",
                            string.Format("请输入准星在方案「{0}」中的名称:", _selectedGroup.Name),
                            layer.Name);
                        if (string.IsNullOrEmpty(customName) || string.IsNullOrEmpty(customName.Trim())) return;

                        CrosshairLayer savedLayer = layer.Clone();
                        savedLayer.Name = customName.Trim();
                        _selectedGroup.Layers.Add(savedLayer);
                        RefreshGroupList();
                        FlushSave();
                        MessageBox.Show(string.Format("已保存至方案「{0}」", _selectedGroup.Name), "ScreenCrosshair " + AppConfig.AppVersion, MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                };

                Button btnClone = CreateMiniButton("复制", "复制图层", false);
                btnClone.Width = 34;
                btnClone.Click += (s, e) =>
                {
                    CrosshairLayer cloned = layer.Clone();
                    _config.Layers.Insert(currentIndex + 1, cloned);
                    _selectedLayer = cloned;
                    _config.SelectedLayerId = cloned.Id;
                    _animateSelectedRowId = cloned.Id;
                    _animateInspectorReveal = true;
                    RefreshLayerList();
                    LoadSelectedLayerIntoInspector();
                    UpdateAllViews();
                    FlushSave();
                };

                Button btnDelete = CreateMiniButton("✕", "删除图层", true);
                btnDelete.Click += (s, e) =>
                {
                    _config.Layers.Remove(layer);
                    if (_selectedLayer == layer)
                    {
                        _selectedLayer = _config.Layers.Count > 0 ? _config.Layers[0] : null;
                        _animateInspectorReveal = true;
                    }
                    _config.SelectedLayerId = _selectedLayer != null ? _selectedLayer.Id : "";
                    RefreshLayerList();
                    LoadSelectedLayerIntoInspector();
                    UpdateAllViews();
                    FlushSave();
                };

                actionPanel.Children.Add(btnSaveToGroup);
                actionPanel.Children.Add(btnClone);
                actionPanel.Children.Add(btnDelete);
                Grid.SetColumn(actionPanel, 2);

                rowGrid.Children.Add(chkEnable);
                rowGrid.Children.Add(infoPanel);
                rowGrid.Children.Add(actionPanel);
                itemBorder.Child = rowGrid;

                CrosshairLayer targetLayer = layer;
                itemBorder.MouseLeftButtonDown += (s, e) =>
                {
                    _selectedLayer = targetLayer;
                    _config.SelectedLayerId = targetLayer.Id;
                    _animateSelectedRowId = targetLayer.Id;
                    _animateInspectorReveal = true;
                    RefreshLayerList();
                    LoadSelectedLayerIntoInspector();
                    UpdatePreview();
                    ScheduleSave();
                };

                _layerListPanel.Children.Add(itemBorder);
                if (isSelected && !string.IsNullOrEmpty(_animateSelectedRowId) && layer.Id == _animateSelectedRowId)
                {
                    AnimateEntrance(itemBorder, -8.0, 0.0, 0.98, 170, 0, 0.45);
                }
            }
            _animateSelectedRowId = null;
        }

        private void UpdateInspectorSectionVisibility(string mode)
        {
            bool isCustom = (mode == "CustomImage");
            bool isDotOnly = (mode == "DotOnly");
            bool isCircleOnly = (mode == "CircleOnly");
            bool isShape = (mode == "Square" || mode == "Triangle" || mode == "Heart" || mode == "Sakura");
            bool isChevron = (mode == "Chevron");
            bool isSolidLegacy = (mode == "SolidHorizontal" || mode == "SolidVertical" || mode == "SolidCross");
            bool showLineDim = !isCustom && !isDotOnly && !isCircleOnly;

            if (_customImageBox != null) _customImageBox.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;
            if (_lineDimSection != null) _lineDimSection.Visibility = showLineDim ? Visibility.Visible : Visibility.Collapsed;
            if (_rowLineGap != null) _rowLineGap.Visibility = (showLineDim && !isShape && !isSolidLegacy) ? Visibility.Visible : Visibility.Collapsed;
            if (_rotationSection != null) _rotationSection.Visibility = showLineDim ? Visibility.Visible : Visibility.Collapsed;
            if (_lineColorSection != null) _lineColorSection.Visibility = showLineDim ? Visibility.Visible : Visibility.Collapsed;
            if (_outlineSection != null) _outlineSection.Visibility = isCustom ? Visibility.Collapsed : Visibility.Visible;

            if (_lblLengthTitle != null)
            {
                if (isShape) _lblLengthTitle.Text = "图形大小 (px):";
                else if (isChevron) _lblLengthTitle.Text = "箭头大小 (px):";
                else _lblLengthTitle.Text = "线条长度 (px):";
            }
            if (_lblThickTitle != null)
            {
                _lblThickTitle.Text = isShape ? "线框粗细 (px):" : "线条粗细 (px):";
            }
            if (_lblLineColorTitle != null)
            {
                _lblLineColorTitle.Text = isShape ? "主体颜色" : "线条颜色";
            }

            if (_dotSection != null) _dotSection.Visibility = isCustom ? Visibility.Collapsed : Visibility.Visible;
            if (_chkDot != null) _chkDot.Visibility = isDotOnly ? Visibility.Collapsed : Visibility.Visible;
            // In DotOnly mode, outline is already toggled cleanly via the single _chkOutline checkbox above
            if (_chkDotOutline != null) _chkDotOutline.Visibility = isDotOnly ? Visibility.Collapsed : Visibility.Visible;
            if (_dotDetailsPanel != null && _selectedLayer != null)
            {
                bool dotVisible = isDotOnly || _selectedLayer.ShowDot;
                _dotDetailsPanel.Visibility = (!isCustom && dotVisible) ? Visibility.Visible : Visibility.Collapsed;
            }

            if (_circleSection != null) _circleSection.Visibility = isCustom ? Visibility.Collapsed : Visibility.Visible;
            if (_circleSection != null && _chkCircle != null) _chkCircle.Visibility = isCircleOnly ? Visibility.Collapsed : Visibility.Visible;
            // In CircleOnly mode, outline is already toggled cleanly via the single _chkOutline checkbox above
            if (_chkCircleOutline != null) _chkCircleOutline.Visibility = isCircleOnly ? Visibility.Collapsed : Visibility.Visible;
            if (_circleDetailsPanel != null && _selectedLayer != null)
            {
                bool circleVisible = isCircleOnly || _selectedLayer.ShowCircle;
                _circleDetailsPanel.Visibility = (!isCustom && circleVisible) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void LoadSelectedLayerIntoInspector()
        {
            bool shouldAnimate = _animateInspectorReveal;
            _animateInspectorReveal = false;

            if (_selectedLayer == null)
            {
                if (_btnScreenDrag != null) _btnScreenDrag.IsEnabled = false;
                if (_inspScroll != null) _inspScroll.Visibility = Visibility.Collapsed;
                if (_inspectorEmptyPanel != null)
                {
                    _inspectorEmptyPanel.Visibility = Visibility.Visible;
                    if (shouldAnimate) AnimateEntrance(_inspectorEmptyPanel, 0.0, 10.0, 0.97, 190, 0, 0.25);
                }
                return;
            }

            if (_btnScreenDrag != null) _btnScreenDrag.IsEnabled = true;

            if (_inspScroll != null)
            {
                _inspScroll.Visibility = Visibility.Visible;
                if (shouldAnimate) AnimateEntrance(_inspScroll, 0.0, 8.0, 1.0, 160, 0, 0.55);
            }
            if (_inspectorEmptyPanel != null) _inspectorEmptyPanel.Visibility = Visibility.Collapsed;

            _isUpdatingUi = true;
            try
            {
                _txtName.Text = _selectedLayer.Name ?? "";

                string m = _selectedLayer.LineMode ?? "Both";
                while (_cboMode.Items.Count > LineModes.Length)
                {
                    _cboMode.Items.RemoveAt(_cboMode.Items.Count - 1);
                }
                if (m == "SolidCross" || m == "SolidHorizontal" || m == "SolidVertical")
                {
                    _cboMode.Items.Add(GetModeDisplay(m) + " (旧版)");
                    _cboMode.SelectedIndex = LineModes.Length;
                }
                else
                {
                    _cboMode.SelectedIndex = GetModeIndex(m);
                }

                if (m == "CustomImage" && _customImageBox != null)
                {
                    _txtCustomImagePath.Text = !string.IsNullOrEmpty(_selectedLayer.CustomImagePath) ? _selectedLayer.CustomImagePath : "(未选择图片)";
                    if (_chkLockAspectRatio != null) _chkLockAspectRatio.IsChecked = _selectedLayer.LockAspectRatio;
                    SetSliderRangeAndValue(_sliderImageW, _txtImageWVal, 4, 500, _selectedLayer.ImageWidth > 0 ? _selectedLayer.ImageWidth : 32);
                    SetSliderRangeAndValue(_sliderImageH, _txtImageHVal, 4, 500, _selectedLayer.ImageHeight > 0 ? _selectedLayer.ImageHeight : 32);
                    SetSliderRangeAndValue(_sliderImageRot, _txtImageRotVal, 0, 360, _selectedLayer.ImageRotation);
                }

                SetSliderRangeAndValue(_sliderLength, _txtLengthVal, 0, 500, _selectedLayer.Length);
                SetSliderRangeAndValue(_sliderThickness, _txtThicknessVal, 0.1, 60, _selectedLayer.Thickness);
                SetSliderRangeAndValue(_sliderGap, _txtGapVal, -50, 300, _selectedLayer.Gap);

                if (_sliderRotation != null)
                {
                    SetSliderRangeAndValue(_sliderRotation, _txtRotationVal, 0, 360, _selectedLayer.Rotation);
                }

                SetSliderRangeAndValue(_sliderAlpha, _txtAlphaVal, 0, 100, _selectedLayer.Alpha * 100.0);

                _txtColorHex.Text = _selectedLayer.ColorHex ?? "#00FF00";

                if (m == "DotOnly")
                {
                    _chkOutline.IsEnabled = true;
                    _chkOutline.Content = "启用外描边 (中心点)";
                    _chkOutline.IsChecked = _selectedLayer.DotOutline;
                }
                else if (m == "CircleOnly")
                {
                    _chkOutline.IsEnabled = true;
                    _chkOutline.Content = "启用外描边 (中心圆环)";
                    _chkOutline.IsChecked = _selectedLayer.CircleOutline;
                }
                else if (m == "CustomImage")
                {
                    _chkOutline.IsEnabled = false;
                    _chkOutline.Content = "启用外描边 (图片模式不适用)";
                    _chkOutline.IsChecked = false;
                }
                else
                {
                    _chkOutline.IsEnabled = true;
                    _chkOutline.Content = (m == "Square" || m == "Triangle" || m == "Heart" || m == "Sakura")
                        ? "启用图形外描边"
                        : "启用线条外描边";
                    _chkOutline.IsChecked = _selectedLayer.ShowOutline;
                }
                SetSliderRangeAndValue(_sliderOutline, _txtOutlineVal, 0.1, 20, _selectedLayer.OutlineThickness);
                if (_txtOutlineColor != null) _txtOutlineColor.Text = _selectedLayer.OutlineColorHex ?? "#000000";

                _chkDot.IsChecked = _selectedLayer.ShowDot || (_selectedLayer.LineMode == "DotOnly");
                _cboDotShape.SelectedIndex = (_selectedLayer.DotShape == "Circle" ? 1 : 0);
                SetSliderRangeAndValue(_sliderDotSize, _txtDotSizeVal, 0.1, 60, _selectedLayer.DotSize);
                _txtDotColor.Text = _selectedLayer.DotColorHex ?? "#FF0000";
                _chkDotOutline.IsChecked = _selectedLayer.DotOutline;

                _chkCircle.IsChecked = _selectedLayer.ShowCircle || (_selectedLayer.LineMode == "CircleOnly");
                SetSliderRangeAndValue(_sliderCircleRadius, _txtCircleRadiusVal, 0.5, 500, _selectedLayer.CircleRadius > 0 ? _selectedLayer.CircleRadius : 20);
                SetSliderRangeAndValue(_sliderCircleThick, _txtCircleThickVal, 0.1, 50, _selectedLayer.CircleThickness > 0 ? _selectedLayer.CircleThickness : 2);
                _txtCircleColor.Text = _selectedLayer.CircleColorHex ?? "#00FF00";
                if (_chkCircleOutline != null) _chkCircleOutline.IsChecked = _selectedLayer.CircleOutline;

                if (_chkLayerHideOnLeftMouse != null) _chkLayerHideOnLeftMouse.IsChecked = _selectedLayer.HideOnLeftMouse;
                if (_chkLayerHideOnRightMouse != null) _chkLayerHideOnRightMouse.IsChecked = _selectedLayer.HideOnRightMouse;
                if (_chkLayerHideOnXButton1 != null) _chkLayerHideOnXButton1.IsChecked = _selectedLayer.HideOnXButton1;
                if (_chkLayerHideOnXButton2 != null) _chkLayerHideOnXButton2.IsChecked = _selectedLayer.HideOnXButton2;
                if (_chkRightMouseToggleMode != null) _chkRightMouseToggleMode.IsChecked = _config.RightMouseHideToggleMode;

                UpdateInspectorSectionVisibility(m);
            }
            finally
            {
                _isUpdatingUi = false;
            }

            UpdateInspectorOffsets();
        }

        private double GetImageAspectRatio(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return 1.0;
            BitmapImage bi = CrosshairRenderer.GetCachedBitmap(path);
            if (bi != null && bi.PixelHeight > 0)
            {
                return (double)bi.PixelWidth / bi.PixelHeight;
            }
            return 1.0;
        }

        private void UpdateInspectorOffsets()
        {
            if (_selectedLayer != null)
            {
                _isUpdatingUi = true;
                try
                {
                    if (_txtOffsetX != null && !_txtOffsetX.IsKeyboardFocusWithin)
                    {
                        _txtOffsetX.Text = Format3(_selectedLayer.OffsetX);
                    }
                    if (_txtOffsetY != null && !_txtOffsetY.IsKeyboardFocusWithin)
                    {
                        _txtOffsetY.Text = Format3(_selectedLayer.OffsetY);
                    }
                }
                finally
                {
                    _isUpdatingUi = false;
                }
            }
        }

        public void AddNewLayer()
        {
            CrosshairLayer newLayer = new CrosshairLayer();
            newLayer.Name = string.Format("图层 #{0}", _config.Layers.Count + 1);
            _config.Layers.Add(newLayer);
            _selectedLayer = newLayer;
            _config.SelectedLayerId = newLayer.Id;
            _animateSelectedRowId = newLayer.Id;
            _animateInspectorReveal = true;

            RefreshLayerList();
            LoadSelectedLayerIntoInspector();
            UpdateAllViews();
            FlushSave();
        }

        private void UpdatePreview()
        {
            if (_previewCanvas == null) return;
            int zoomVal = _config.PreviewZoom > 0 ? _config.PreviewZoom : 10;
            double scale = zoomVal;

            if (_selectedLayer == null && _config.Layers != null && _config.Layers.Count > 0)
            {
                _selectedLayer = _config.Layers.Find(l => l.Id == _config.SelectedLayerId) ?? _config.Layers[0];
            }

            double viewW = (_previewScroll != null && _previewScroll.ViewportWidth > 20)
                ? _previewScroll.ViewportWidth
                : (_previewBox != null && _previewBox.ActualWidth > 20 ? _previewBox.ActualWidth - 4 : 340.0);
            double viewH = (_previewScroll != null && _previewScroll.ViewportHeight > 20)
                ? _previewScroll.ViewportHeight
                : (_previewBox != null && _previewBox.ActualHeight > 20 ? _previewBox.ActualHeight - 4 : 256.0);

            double maxHalfExtent = 0.0;
            if (_config.PreviewOnlySelected)
            {
                maxHalfExtent = CrosshairRenderer.EstimateLayerHalfExtentDip(_selectedLayer) * scale;
            }
            else if (_config.Layers != null)
            {
                foreach (CrosshairLayer l in _config.Layers)
                {
                    if (l != null && l.Enabled)
                    {
                        maxHalfExtent = Math.Max(maxHalfExtent, CrosshairRenderer.EstimateLayerHalfExtentDip(l) * scale);
                    }
                }
            }

            double neededSpan = Math.Min(2200.0, Math.Ceiling(maxHalfExtent * 2.0 + 40.0));
            double cw = Math.Max(viewW, neededSpan);
            double ch = Math.Max(viewH, neededSpan);
            bool sizeOrZoomChanged = Math.Abs(_previewCanvas.Width - cw) > 2.0 || Math.Abs(_previewCanvas.Height - ch) > 2.0 || _lastPreviewZoomForScroll != zoomVal;
            _previewCanvas.Width = cw;
            _previewCanvas.Height = ch;

            double cx = cw / 2.0;
            double cy = ch / 2.0;
            bool showGrid = _config.ShowPixelGrid;

            if (_config.PreviewOnlySelected)
            {
                _previewCanvas.Children.Clear();
                if (showGrid && scale >= 4.0) CrosshairRenderer.DrawPixelGrid(_previewCanvas, cx, cy, scale);
                if (_selectedLayer != null)
                {
                    CrosshairRenderer.RenderSingleLayer(_previewCanvas, _selectedLayer, cx, cy, scale, applyOffset: false);
                }
                if (showGrid && scale >= 6.0) CrosshairRenderer.DrawCenterMarker(_previewCanvas, cx, cy, scale);
            }
            else
            {
                CrosshairRenderer.RenderLayers(_previewCanvas, _config.Layers, cx, cy, scale, showGrid, applyOffset: false);
            }

            if (sizeOrZoomChanged && _previewScroll != null)
            {
                _lastPreviewZoomForScroll = zoomVal;
                if ((cw > viewW + 1.0 || ch > viewH + 1.0) && !_previewScrollCenterPending)
                {
                    _previewScrollCenterPending = true;
                    _previewScroll.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _previewScrollCenterPending = false;
                        if (_previewScroll == null || _previewCanvas == null) return;
                        double liveW = _previewCanvas.Width;
                        double liveH = _previewCanvas.Height;
                        _previewScroll.ScrollToHorizontalOffset(Math.Max(0.0, (liveW - _previewScroll.ViewportWidth) / 2.0));
                        _previewScroll.ScrollToVerticalOffset(Math.Max(0.0, (liveH - _previewScroll.ViewportHeight) / 2.0));
                    }), System.Windows.Threading.DispatcherPriority.Loaded);
                }
            }
        }

        public void UpdateAllViews()
        {
            UpdatePreview();
            if (_overlayWindow != null)
            {
                _overlayWindow.SetLayers(_config.Layers);
            }
        }

        private void UpdatePreviewBackground()
        {
            if (_previewBox == null) return;

            string bg = _config.PreviewBackground ?? "Dark";

            if (bg == "Checkerboard")
            {
                DrawingGroup dg = new DrawingGroup();
                dg.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(24, 24, 34)), null, new RectangleGeometry(new Rect(0, 0, 16, 16))));
                dg.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(36, 36, 48)), null, new RectangleGeometry(new Rect(0, 0, 8, 8))));
                dg.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(36, 36, 48)), null, new RectangleGeometry(new Rect(8, 8, 8, 8))));
                _previewBox.Background = new DrawingBrush(dg) { Viewport = new Rect(0, 0, 16, 16), ViewportUnits = BrushMappingMode.Absolute, TileMode = TileMode.Tile };
            }
            else if (bg == "Desert")
            {
                _previewBox.Background = new LinearGradientBrush(Color.FromRgb(95, 84, 68), Color.FromRgb(70, 62, 48), new Point(0, 0), new Point(1, 1));
            }
            else if (bg == "BrightSky")
            {
                _previewBox.Background = new LinearGradientBrush(Color.FromRgb(180, 205, 230), Color.FromRgb(140, 175, 210), new Point(0, 0), new Point(0, 1));
            }
            else if (bg == "DarkCorner")
            {
                _previewBox.Background = new RadialGradientBrush(Color.FromRgb(22, 22, 30), Color.FromRgb(8, 8, 12));
            }
            else if (bg == "CustomImage" && !string.IsNullOrEmpty(_config.CustomBgImagePath) && File.Exists(_config.CustomBgImagePath))
            {
                BitmapImage bi = CrosshairRenderer.GetCachedBitmap(_config.CustomBgImagePath);
                if (bi != null)
                {
                    _previewBox.Background = new ImageBrush(bi) { Stretch = Stretch.UniformToFill };
                    return;
                }
                _previewBox.Background = new SolidColorBrush(Color.FromRgb(14, 14, 18));
            }
            else
            {
                _previewBox.Background = new SolidColorBrush(Color.FromRgb(14, 14, 18));
            }
        }

        private void OnPreviewBgChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingUi) return;
            switch (_cboPreviewBg.SelectedIndex)
            {
                case 0: _config.PreviewBackground = "Dark"; break;
                case 1: _config.PreviewBackground = "Checkerboard"; break;
                case 2: _config.PreviewBackground = "Desert"; break;
                case 3: _config.PreviewBackground = "BrightSky"; break;
                case 4: _config.PreviewBackground = "DarkCorner"; break;
                case 5:
                    if (string.IsNullOrEmpty(_config.CustomBgImagePath) || !File.Exists(_config.CustomBgImagePath))
                    {
                        OpenFileDialog dlg = new OpenFileDialog
                        {
                            Title = "选择背景图片",
                            Filter = "图片文件 (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|所有文件 (*.*)|*.*"
                        };
                        if (dlg.ShowDialog() == true)
                        {
                            _config.CustomBgImagePath = dlg.FileName;
                            _config.PreviewBackground = "CustomImage";
                        }
                        else
                        {
                            _cboPreviewBg.SelectedIndex = 0;
                            _config.PreviewBackground = "Dark";
                        }
                    }
                    else
                    {
                        _config.PreviewBackground = "CustomImage";
                    }
                    break;
            }

            UpdatePreviewBackground();
            ScheduleSave();
        }

        private static int GetBgComboIndex(string bg)
        {
            if (bg == "Checkerboard") return 1;
            if (bg == "Desert") return 2;
            if (bg == "BrightSky") return 3;
            if (bg == "DarkCorner") return 4;
            if (bg == "CustomImage") return 5;
            return 0;
        }

        private void UpdateZoomPillsStyles(Panel panel)
        {
            foreach (UIElement child in panel.Children)
            {
                Button b = child as Button;
                if (b != null)
                {
                    bool isCur = b.Content.ToString() == string.Format("{0}x", _config.PreviewZoom);
                    b.SetResourceReference(Control.BackgroundProperty, isCur ? "ThemeAccentBrush" : "ThemeNeutralBtnBrush");
                    b.SetResourceReference(Control.ForegroundProperty, isCur ? "ThemeAccentFgBrush" : "ThemeNeutralBtnFgBrush");
                }
            }
        }

        private void UpdatePreviewSwitchStyles()
        {
            if (_btnPreviewSingle == null || _btnPreviewAll == null) return;
            bool onlySelected = _config.PreviewOnlySelected;

            if (onlySelected)
            {
                _btnPreviewSingle.SetResourceReference(Control.BackgroundProperty, "ThemeAccentBrush");
                _btnPreviewSingle.SetResourceReference(Control.ForegroundProperty, "ThemeAccentFgBrush");
                _btnPreviewAll.Background = Brushes.Transparent;
                _btnPreviewAll.SetResourceReference(Control.ForegroundProperty, "ThemeTextBrush");
            }
            else
            {
                _btnPreviewSingle.Background = Brushes.Transparent;
                _btnPreviewSingle.SetResourceReference(Control.ForegroundProperty, "ThemeTextBrush");
                _btnPreviewAll.SetResourceReference(Control.BackgroundProperty, "ThemeAccentBrush");
                _btnPreviewAll.SetResourceReference(Control.ForegroundProperty, "ThemeAccentFgBrush");
            }
            _btnPreviewSingle.FontWeight = onlySelected ? FontWeights.Bold : FontWeights.Normal;
            _btnPreviewAll.FontWeight = !onlySelected ? FontWeights.Bold : FontWeights.Normal;
        }

        private void UpdateStatusBadge()
        {
            if (_statusBadge != null)
            {
                _statusBadge.Text = _config.OverlayEnabled
                    ? string.Format("● 准星开启 ({0})", _config.ToggleHotKeyName)
                    : string.Format("○ 准星关闭 ({0})", _config.ToggleHotKeyName);
                if (_config.OverlayEnabled)
                {
                    _statusBadge.Foreground = MakeFrozenBrush(Color.FromRgb(52, 199, 89));
                }
                else
                {
                    _statusBadge.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSubTextBrush");
                }
            }
            if (_btnToggleOverlay != null)
            {
                _btnToggleOverlay.Content = _config.OverlayEnabled
                    ? string.Format("关闭准星 ({0})", _config.ToggleHotKeyName)
                    : string.Format("开启准星 ({0})", _config.ToggleHotKeyName);
                ApplyButtonStyleType(_btnToggleOverlay, _config.OverlayEnabled ? ButtonKind.Danger : ButtonKind.Neutral);
            }
            if (_txtHkOverlayHint != null)
            {
                _txtHkOverlayHint.Text = string.Format("快捷键: {0} 开关准星 | 方向键微调坐标", _config.ToggleHotKeyName);
            }
            if (_txtHkSettingsHint != null)
            {
                _txtHkSettingsHint.Text = string.Format("快捷键: {0} 呼出/隐藏面板 (可在设置页修改)", _config.SettingsHotKeyName);
            }
        }

        public void ToggleOverlay()
        {
            _config.OverlayEnabled = !_config.OverlayEnabled;
            _overlayWindow.SetOverlayActive(_config.OverlayEnabled);
            UpdateStatusBadge();
            UpdateOverlayDiagnosticUI();
            AnimatePulse(_statusBadge, 0.90, 180);
            AnimatePulse(_btnToggleOverlay, 0.93, 170);
            FlushSave();
        }
    }
}
