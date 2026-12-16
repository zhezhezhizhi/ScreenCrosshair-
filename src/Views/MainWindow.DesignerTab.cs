using System;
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
        private Grid BuildDesignerTab()
        {
            Grid mainGrid = new Grid { Margin = new Thickness(12) };

            double rLeft = _config.ColumnLeftRatio > 50 ? _config.ColumnLeftRatio : 290.0;
            double rCenter = _config.ColumnCenterRatio > 50 ? _config.ColumnCenterRatio : 380.0;
            double rRight = _config.ColumnRightRatio > 50 ? _config.ColumnRightRatio : 480.0;

            _colLeft = new ColumnDefinition { Width = new GridLength(rLeft, GridUnitType.Star), MinWidth = 190 };
            ColumnDefinition colSplitLeft = new ColumnDefinition { Width = new GridLength(8, GridUnitType.Pixel) };
            _colCenter = new ColumnDefinition { Width = new GridLength(rCenter, GridUnitType.Star), MinWidth = 220 };
            ColumnDefinition colSplitRight = new ColumnDefinition { Width = new GridLength(8, GridUnitType.Pixel) };
            _colRight = new ColumnDefinition { Width = new GridLength(rRight, GridUnitType.Star), MinWidth = 230 };

            mainGrid.ColumnDefinitions.Add(_colLeft);
            mainGrid.ColumnDefinitions.Add(colSplitLeft);
            mainGrid.ColumnDefinitions.Add(_colCenter);
            mainGrid.ColumnDefinitions.Add(colSplitRight);
            mainGrid.ColumnDefinitions.Add(_colRight);

            Border leftBorder = BuildDesignerLeftPanel();
            Grid.SetColumn(leftBorder, 0);
            mainGrid.Children.Add(leftBorder);

            _splitterLeft = CreateThemedSplitter();
            Grid.SetColumn(_splitterLeft, 1);
            mainGrid.Children.Add(_splitterLeft);

            Border centerBorder = BuildDesignerCenterPanel();
            Grid.SetColumn(centerBorder, 2);
            mainGrid.Children.Add(centerBorder);

            _splitterRight = CreateThemedSplitter();
            Grid.SetColumn(_splitterRight, 3);
            mainGrid.Children.Add(_splitterRight);

            Border rightBorder = BuildDesignerRightPanel();
            Grid.SetColumn(rightBorder, 4);
            mainGrid.Children.Add(rightBorder);

            return mainGrid;
        }

        private Border BuildDesignerLeftPanel()
        {
            Border leftBorder = CreateCardBorder();
            Grid leftGrid = new Grid();
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.1, GridUnitType.Star) });
            leftGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.0, GridUnitType.Star) });

            StackPanel leftHeader = new StackPanel { Margin = new Thickness(10, 8, 10, 6) };
            Grid lhGrid = new Grid();
            lhGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            lhGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock txtLayerTitle = CreateThemedText("准星图层", 12.5, FontWeights.Bold);
            txtLayerTitle.VerticalAlignment = VerticalAlignment.Center;
            StackPanel layerHdrBtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnAddLayer = CreateThemedActionButton("+ 新建", 62, 26);
            btnAddLayer.ToolTip = "新建准星图层";
            btnAddLayer.Click += (s, e) => AddNewLayer();
            Button btnClearLayers = CreateMiniButton("清空", "删除全部图层", true);
            btnClearLayers.Width = 42;
            btnClearLayers.Height = 26;
            btnClearLayers.Margin = new Thickness(5, 0, 0, 0);
            btnClearLayers.Click += (s, e) => ClearAllLayers();
            layerHdrBtns.Children.Add(btnAddLayer);
            layerHdrBtns.Children.Add(btnClearLayers);

            Grid.SetColumn(txtLayerTitle, 0);
            Grid.SetColumn(layerHdrBtns, 1);
            lhGrid.Children.Add(txtLayerTitle);
            lhGrid.Children.Add(layerHdrBtns);
            leftHeader.Children.Add(lhGrid);
            Grid.SetRow(leftHeader, 0);

            _layerListPanel = new StackPanel();
            ScrollViewer listScroll = new ScrollViewer
            {
                Content = _layerListPanel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(8, 0, 8, 4)
            };
            Grid.SetRow(listScroll, 1);

            Border groupBox = CreateCardBorder();
            groupBox.Margin = new Thickness(6, 4, 6, 6);
            groupBox.Padding = new Thickness(8);
            Grid groupGrid = new Grid();
            groupGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            groupGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            groupGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel groupHeader = new StackPanel { Margin = new Thickness(0, 0, 0, 6) };
            WrapPanel ghTop = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            TextBlock txtGroupTitle = CreateSectionHeader("方案预设");
            txtGroupTitle.Margin = new Thickness(0, 2, 8, 2);
            txtGroupTitle.FontSize = 12;
            txtGroupTitle.VerticalAlignment = VerticalAlignment.Center;

            StackPanel groupBtns = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 1, 0, 1) };
            Button btnNewGroup = CreateMiniButton("新建", "新建方案", false);
            btnNewGroup.Width = 42;
            btnNewGroup.Click += (s, e) => CreateNewGroup();

            Button btnRenameGroup = CreateMiniButton("改名", "重命名当前方案", false);
            btnRenameGroup.Width = 40;
            btnRenameGroup.Click += (s, e) => RenameCurrentGroup();

            Button btnDelGroup = CreateMiniButton("删除", "删除当前方案", true);
            btnDelGroup.Width = 40;
            btnDelGroup.Click += (s, e) => DeleteCurrentGroup();

            groupBtns.Children.Add(btnNewGroup);
            groupBtns.Children.Add(btnRenameGroup);
            groupBtns.Children.Add(btnDelGroup);

            ghTop.Children.Add(txtGroupTitle);
            ghTop.Children.Add(groupBtns);
            groupHeader.Children.Add(ghTop);

            _cboGroups = new ComboBox { Height = 26, Margin = new Thickness(0, 4, 0, 0) };
            _cboGroups.SelectionChanged += OnGroupSelectionChanged;
            groupHeader.Children.Add(_cboGroups);

            Grid.SetRow(groupHeader, 0);
            groupGrid.Children.Add(groupHeader);

            _groupLayersPanel = new StackPanel();
            ScrollViewer groupLayersScroll = new ScrollViewer
            {
                Content = _groupLayersPanel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 2, 0, 4)
            };
            Grid.SetRow(groupLayersScroll, 1);
            groupGrid.Children.Add(groupLayersScroll);

            StackPanel groupFlowPanel = new StackPanel { Margin = new Thickness(0, 4, 0, 0) };
            Button btnApplyGroup = CreateThemedActionButton("应用到屏幕", double.NaN, 26);
            btnApplyGroup.HorizontalAlignment = HorizontalAlignment.Stretch;
            btnApplyGroup.Click += (s, e) => ApplyGroupToScreen();

            Button btnSaveToGroup = CreateButton("存为当前方案", double.NaN, 24, false);
            btnSaveToGroup.HorizontalAlignment = HorizontalAlignment.Stretch;
            btnSaveToGroup.Margin = new Thickness(0, 4, 0, 0);
            btnSaveToGroup.Click += (s, e) => SaveScreenLayersToCurrentGroup();

            groupFlowPanel.Children.Add(btnApplyGroup);
            groupFlowPanel.Children.Add(btnSaveToGroup);
            Grid.SetRow(groupFlowPanel, 2);
            groupGrid.Children.Add(groupFlowPanel);

            groupBox.Child = groupGrid;
            Grid.SetRow(groupBox, 2);

            leftGrid.Children.Add(leftHeader);
            leftGrid.Children.Add(listScroll);
            leftGrid.Children.Add(groupBox);
            leftBorder.Child = leftGrid;
            return leftBorder;
        }

        private Border BuildDesignerCenterPanel()
        {
            Border centerBorder = CreateCardBorder();
            centerBorder.Margin = new Thickness(0);
            StackPanel centerPanel = new StackPanel { Margin = new Thickness(10) };

            WrapPanel prevHeadPanel = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            TextBlock txtPreviewTitle = CreateThemedText("准星预览", 12.5, FontWeights.Bold);
            txtPreviewTitle.VerticalAlignment = VerticalAlignment.Center;
            txtPreviewTitle.Margin = new Thickness(0, 2, 12, 2);

            StackPanel bgSelectPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 0, 2) };
            TextBlock lblBg = CreateThemedText("背景: ", 11, FontWeights.Normal);
            lblBg.VerticalAlignment = VerticalAlignment.Center;
            _cboPreviewBg = new ComboBox { Height = 24, Width = 110, FontSize = 11 };
            _cboPreviewBg.Items.Add("纯黑");
            _cboPreviewBg.Items.Add("棋盘格");
            _cboPreviewBg.Items.Add("灰色场景");
            _cboPreviewBg.Items.Add("高亮背景");
            _cboPreviewBg.Items.Add("暗光场景");
            _cboPreviewBg.Items.Add("自定义图片...");
            _cboPreviewBg.SelectedIndex = GetBgComboIndex(_config.PreviewBackground);
            _cboPreviewBg.SelectionChanged += OnPreviewBgChanged;
            bgSelectPanel.Children.Add(lblBg);
            bgSelectPanel.Children.Add(_cboPreviewBg);

            prevHeadPanel.Children.Add(txtPreviewTitle);
            prevHeadPanel.Children.Add(bgSelectPanel);
            centerPanel.Children.Add(prevHeadPanel);

            _previewBox = new Border
            {
                Height = 260,
                MinWidth = 140,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(14),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                ClipToBounds = true
            };
            _previewBox.SetResourceReference(Border.BorderBrushProperty, "ThemeBorderBrush");
            _previewCanvas = new Canvas
            {
                Width = 340,
                Height = 256,
                Background = Brushes.Transparent,
                Cursor = Cursors.Cross,
                SnapsToDevicePixels = false,
                UseLayoutRounding = false
            };
            _previewScroll = new ScrollViewer
            {
                Content = _previewCanvas,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = Brushes.Transparent
            };
            _previewBox.Child = _previewScroll;
            _previewBox.SizeChanged += (s, e) => UpdatePreview();

            _previewCanvas.MouseDown += OnPreviewMouseDown;
            _previewCanvas.MouseMove += OnPreviewMouseMove;
            _previewCanvas.MouseUp += OnPreviewMouseUp;
            _previewCanvas.LostMouseCapture += OnPreviewLostMouseCapture;
            centerPanel.Children.Add(_previewBox);

            // Zoom Controls
            Border zoomBox = CreateCardBorder();
            zoomBox.Padding = new Thickness(8, 6, 8, 6);
            zoomBox.Margin = new Thickness(0, 6, 0, 0);
            StackPanel zoomStack = new StackPanel();

            Grid zoomRow1 = new Grid();
            zoomRow1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            zoomRow1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock lblZoom = CreateThemedText("预览缩放:", 11, FontWeights.Normal);
            lblZoom.VerticalAlignment = VerticalAlignment.Center;
            _txtZoomVal = new TextBlock
            {
                Text = string.Format("{0}x", _config.PreviewZoom),
                FontWeight = FontWeights.Bold,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center
            };
            _txtZoomVal.SetResourceReference(TextBlock.ForegroundProperty, "ThemeAccentBrush");

            Grid.SetColumn(lblZoom, 0);
            Grid.SetColumn(_txtZoomVal, 1);
            zoomRow1.Children.Add(lblZoom);
            zoomRow1.Children.Add(_txtZoomVal);
            zoomStack.Children.Add(zoomRow1);

            _zoomPillsPanel = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 2) };
            int[] zoomValues = new int[] { 1, 2, 4, 8, 10, 12, 16 };
            foreach (int z in zoomValues)
            {
                int curZ = z;
                Button btnZ = new Button
                {
                    Content = string.Format("{0}x", z),
                    Width = 42,
                    Height = 22,
                    Margin = new Thickness(0, 0, 4, 4),
                    FontSize = 10.5,
                    FontWeight = curZ == 10 ? FontWeights.Bold : FontWeights.Normal,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand
                };
                btnZ.Click += (s, e) =>
                {
                    _config.PreviewZoom = curZ;
                    _txtZoomVal.Text = string.Format("{0}x", curZ);
                    UpdateZoomPillsStyles(_zoomPillsPanel);
                    AnimatePulse(btnZ, 0.90, 160);
                    AnimatePulse(_txtZoomVal, 0.88, 160);
                    UpdatePreview();
                    ScheduleSave();
                };
                _zoomPillsPanel.Children.Add(btnZ);
            }
            UpdateZoomPillsStyles(_zoomPillsPanel);
            zoomStack.Children.Add(_zoomPillsPanel);

            WrapPanel gridChkRow = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) };

            _chkPixelGrid = CreateThemedCheckBox("显示网格线", _config.ShowPixelGrid, 11);
            _chkPixelGrid.VerticalAlignment = VerticalAlignment.Center;
            _chkPixelGrid.Margin = new Thickness(0, 2, 10, 2);
            _chkPixelGrid.Checked += (s, e) => { if (!_isUpdatingUi) { _config.ShowPixelGrid = true; UpdatePreview(); ScheduleSave(); } };
            _chkPixelGrid.Unchecked += (s, e) => { if (!_isUpdatingUi) { _config.ShowPixelGrid = false; UpdatePreview(); ScheduleSave(); } };

            Border segPillBox = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(2),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 2)
            };
            StackPanel segPanel = new StackPanel { Orientation = Orientation.Horizontal };

            _btnPreviewSingle = new Button
            {
                Content = "当前图层",
                Height = 22,
                Margin = new Thickness(0, 0, 2, 0),
                Padding = new Thickness(7, 0, 7, 0),
                FontSize = 10.5,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            _btnPreviewSingle.Click += (s, e) =>
            {
                _config.PreviewOnlySelected = true;
                UpdatePreviewSwitchStyles();
                AnimatePulse(_btnPreviewSingle, 0.92, 160);
                UpdatePreview();
                ScheduleSave();
            };

            _btnPreviewAll = new Button
            {
                Content = "全部图层",
                Height = 22,
                Margin = new Thickness(2, 0, 0, 0),
                Padding = new Thickness(7, 0, 7, 0),
                FontSize = 10.5,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            _btnPreviewAll.Click += (s, e) =>
            {
                _config.PreviewOnlySelected = false;
                UpdatePreviewSwitchStyles();
                AnimatePulse(_btnPreviewAll, 0.92, 160);
                UpdatePreview();
                ScheduleSave();
            };

            segPanel.Children.Add(_btnPreviewSingle);
            segPanel.Children.Add(_btnPreviewAll);
            segPillBox.Child = segPanel;

            gridChkRow.Children.Add(_chkPixelGrid);
            gridChkRow.Children.Add(segPillBox);
            zoomStack.Children.Add(gridChkRow);

            zoomBox.Child = zoomStack;
            centerPanel.Children.Add(zoomBox);

            // Calibration & Mouse Drag Box
            Border offsetBox = CreateCardBorder();
            offsetBox.Padding = new Thickness(8);
            offsetBox.Margin = new Thickness(0, 6, 0, 0);
            StackPanel offsetPanel = new StackPanel();

            WrapPanel lockTitleWrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 2) };
            TextBlock txtCalibTitle = CreateThemedText("坐标校准", 11.5, FontWeights.Bold);
            txtCalibTitle.VerticalAlignment = VerticalAlignment.Center;
            txtCalibTitle.Margin = new Thickness(0, 2, 10, 2);

            _btnLockPosition = CreateButton("", 108, 24, false);
            _btnLockPosition.Margin = new Thickness(0, 2, 0, 2);
            _btnLockPosition.Click += (s, e) => TogglePositionLock();

            lockTitleWrap.Children.Add(txtCalibTitle);
            lockTitleWrap.Children.Add(_btnLockPosition);
            offsetPanel.Children.Add(lockTitleWrap);

            _txtLockStatus = new TextBlock
            {
                FontSize = 10,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 4)
            };
            offsetPanel.Children.Add(_txtLockStatus);
            UpdateLockStatusUI();

            _btnScreenDrag = CreateButton("屏幕拖动校准", double.NaN, 28, false);
            _btnScreenDrag.HorizontalAlignment = HorizontalAlignment.Stretch;
            _btnScreenDrag.Margin = new Thickness(0, 2, 0, 6);
            _btnScreenDrag.ToolTip = "在屏幕上直接拖动准星位置，按 ESC 或 Enter 退出并保存";
            _btnScreenDrag.Click += (s, e) =>
            {
                if (_config.IsPositionLocked)
                {
                    MessageBox.Show("当前坐标已锁定！如需拖动校准请先点击上方【解锁】按钮。", "ScreenCrosshair", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (_selectedLayer == null)
                {
                    MessageBox.Show("当前尚未选择准星图层，请先新建或选择一个图层后再进行屏幕拖动校准。", "ScreenCrosshair", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (!_config.OverlayEnabled)
                {
                    ToggleOverlay();
                }
                _overlayWindow.StartScreenCalibration(_selectedLayer,
                    () => { UpdateInspectorOffsets(); },
                    () => { UpdateInspectorOffsets(); UpdateOverlayDiagnosticUI(); FlushSave(); });
                UpdateOverlayDiagnosticUI();
            };
            offsetPanel.Children.Add(_btnScreenDrag);

            // Shared X / Y axis offset rows
            offsetPanel.Children.Add(CreateAxisOffsetRow("水平 X:", out _txtOffsetX, true));
            offsetPanel.Children.Add(CreateAxisOffsetRow("垂直 Y:", out _txtOffsetY, false));

            Button btnResetOffset = CreateButton("归零居中 (0, 0)", double.NaN, 24, false);
            btnResetOffset.HorizontalAlignment = HorizontalAlignment.Stretch;
            btnResetOffset.Margin = new Thickness(0, 4, 0, 0);
            btnResetOffset.Click += (s, e) =>
            {
                if (_config.IsPositionLocked)
                {
                    MessageBox.Show("当前坐标已锁定！如需重置中心请先点击上方【解锁】按钮。", "ScreenCrosshair", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (_selectedLayer != null)
                {
                    _selectedLayer.OffsetX = 0.0;
                    _selectedLayer.OffsetY = 0.0;
                    UpdateInspectorOffsets();
                    if (_overlayWindow != null) _overlayWindow.UpdateLayerOffsets();
                    FlushSave();
                }
            };
            offsetPanel.Children.Add(btnResetOffset);

            Border resBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(25, 255, 255, 255)),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 5, 8, 5),
                Margin = new Thickness(0, 5, 0, 0)
            };
            Grid resGrid = new Grid();
            resGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            resGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _lblScreenResInfo = CreateThemedSubText("", 10.5);
            _lblScreenResInfo.VerticalAlignment = VerticalAlignment.Center;
            _lblScreenResInfo.TextWrapping = TextWrapping.Wrap;

            Button btnRefreshRes = CreateButton("刷新分辨率", double.NaN, 22, false);
            btnRefreshRes.FontSize = 10;
            btnRefreshRes.Padding = new Thickness(8, 0, 8, 0);
            btnRefreshRes.Margin = new Thickness(6, 0, 0, 0);
            btnRefreshRes.Click += (s, e) => CheckAndRefreshResolution(true);

            Grid.SetColumn(_lblScreenResInfo, 0);
            Grid.SetColumn(btnRefreshRes, 1);
            resGrid.Children.Add(_lblScreenResInfo);
            resGrid.Children.Add(btnRefreshRes);
            resBorder.Child = resGrid;
            offsetPanel.Children.Add(resBorder);

            offsetBox.Child = offsetPanel;
            centerPanel.Children.Add(offsetBox);

            // Hotkey Hint Box
            Border hkBox = CreateCardBorder();
            hkBox.Padding = new Thickness(8);
            hkBox.Margin = new Thickness(0, 6, 0, 0);
            StackPanel hkStack = new StackPanel();
            _txtHkOverlayHint = new TextBlock
            {
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap
            };
            _txtHkOverlayHint.SetResourceReference(TextBlock.ForegroundProperty, "ThemeAccentBrush");

            _txtHkSettingsHint = CreateThemedText("", 10, FontWeights.Normal);
            _txtHkSettingsHint.TextWrapping = TextWrapping.Wrap;
            _txtHkSettingsHint.Margin = new Thickness(0, 2, 0, 0);
            hkStack.Children.Add(_txtHkOverlayHint);
            hkStack.Children.Add(_txtHkSettingsHint);
            hkBox.Child = hkStack;
            centerPanel.Children.Add(hkBox);

            ScrollViewer centerScroll = new ScrollViewer
            {
                Content = centerPanel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            centerBorder.Child = centerScroll;
            return centerBorder;
        }

        private Border BuildDesignerRightPanel()
        {
            Border rightBorder = CreateCardBorder();
            Grid rightGrid = new Grid();
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rightGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            TextBlock txtInspectorTitle = CreateThemedText("参数调节", 13, FontWeights.Bold);
            txtInspectorTitle.Margin = new Thickness(12, 8, 12, 4);
            Grid.SetRow(txtInspectorTitle, 0);
            rightGrid.Children.Add(txtInspectorTitle);

            // Empty canvas placeholder when 0 layers exist
            _inspectorEmptyPanel = new Border
            {
                Margin = new Thickness(14),
                Padding = new Thickness(16),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            _inspectorEmptyPanel.SetResourceReference(Border.BackgroundProperty, "ThemeHeaderBrush");
            _inspectorEmptyPanel.SetResourceReference(Border.BorderBrushProperty, "ThemeBorderBrush");
            StackPanel emptyInspStack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            TextBlock emptyTitle = CreateThemedText("当前画布暂无图层", 13.5, FontWeights.Bold);
            emptyTitle.HorizontalAlignment = HorizontalAlignment.Center;
            TextBlock emptySub = CreateThemedSubText("你可以快速添加一个常用准星开始设计：", 11);
            emptySub.Margin = new Thickness(0, 6, 0, 12);
            emptySub.HorizontalAlignment = HorizontalAlignment.Center;
            WrapPanel emptyQuick = BuildQuickCreateWrapPanel(false);
            emptyInspStack.Children.Add(emptyTitle);
            emptyInspStack.Children.Add(emptySub);
            emptyInspStack.Children.Add(emptyQuick);
            _inspectorEmptyPanel.Child = emptyInspStack;
            Grid.SetRow(_inspectorEmptyPanel, 1);
            rightGrid.Children.Add(_inspectorEmptyPanel);

            _inspScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(12, 0, 12, 10)
            };
            StackPanel inspPanel = new StackPanel();

            inspPanel.Children.Add(CreateSectionHeader("基本设置"));

            Grid nameGrid = new Grid { Margin = new Thickness(0, 2, 0, 4) };
            nameGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(75) });
            nameGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock lblName = CreateThemedText("图层名称:", 11.5, FontWeights.Normal);
            lblName.VerticalAlignment = VerticalAlignment.Center;
            _txtName = new TextBox { Height = 26 };
            _txtName.TextChanged += (s, e) =>
            {
                if (!_isUpdatingUi && _selectedLayer != null)
                {
                    _selectedLayer.Name = _txtName.Text;
                    TextBlock lbl;
                    if (!string.IsNullOrEmpty(_selectedLayer.Id) && _layerNameLabels.TryGetValue(_selectedLayer.Id, out lbl))
                    {
                        lbl.Text = _selectedLayer.Name;
                    }
                    ScheduleSave();
                }
            };
            Grid.SetColumn(lblName, 0);
            Grid.SetColumn(_txtName, 1);
            nameGrid.Children.Add(lblName);
            nameGrid.Children.Add(_txtName);
            inspPanel.Children.Add(nameGrid);

            Grid modeGrid = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            modeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(75) });
            modeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock lblMode = CreateSectionHeader("准星选择:");
            lblMode.Margin = new Thickness(0);
            lblMode.VerticalAlignment = VerticalAlignment.Center;

            _cboMode = new ComboBox { Height = 26 };
            for (int i = 0; i < LineModes.Length; i++)
            {
                _cboMode.Items.Add(LineModes[i].ComboLabel);
            }
            _cboMode.SelectionChanged += OnLineModeChanged;
            Grid.SetColumn(lblMode, 0);
            Grid.SetColumn(_cboMode, 1);
            modeGrid.Children.Add(lblMode);
            modeGrid.Children.Add(_cboMode);
            inspPanel.Children.Add(modeGrid);

            // Custom Image Panel
            _customImageBox = BuildCustomImageSection();
            inspPanel.Children.Add(_customImageBox);

            // Line / Shape Dimensions
            _lineDimSection = new StackPanel();
            _lineDimSection.Children.Add(CreateSectionHeader("尺寸调节"));
            _rowLineLength = CreateSliderRow("线条长度 (px):", 0, 500, 10, out _sliderLength, out _txtLengthVal, val => { if (_selectedLayer != null) { _selectedLayer.Length = val; UpdateAllViews(); ScheduleSave(); } }, true, 0, 2000);
            _lblLengthTitle = _rowLineLength.Children[0] as TextBlock;
            _rowLineThick = CreateSliderRow("线条粗细 (px):", 0.1, 60, 2, out _sliderThickness, out _txtThicknessVal, val => { if (_selectedLayer != null) { _selectedLayer.Thickness = val; UpdateAllViews(); ScheduleSave(); } }, true, 0.1, 200);
            _lblThickTitle = _rowLineThick.Children[0] as TextBlock;
            _rowLineGap = CreateSliderRow("中心间隙 (px):", -50, 300, 5, out _sliderGap, out _txtGapVal, val => { if (_selectedLayer != null) { _selectedLayer.Gap = val; UpdateAllViews(); ScheduleSave(); } }, true, -500, 1000);
            _lineDimSection.Children.Add(_rowLineLength);
            _lineDimSection.Children.Add(_rowLineThick);
            _lineDimSection.Children.Add(_rowLineGap);
            inspPanel.Children.Add(_lineDimSection);

            // Rotation Section
            _rotationSection = new StackPanel();
            _rotationSection.Children.Add(CreateSectionHeader("旋转角度"));
            _rotationSection.Children.Add(CreateSliderRow("准星旋转 (°):", 0, 360, 0, out _sliderRotation, out _txtRotationVal, val =>
            {
                if (_selectedLayer != null) { _selectedLayer.Rotation = val; UpdateAllViews(); ScheduleSave(); }
            }, true, -3600, 3600));

            WrapPanel rotPresetRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 1, 0, 4) };
            double[] quickAngles = new double[] { 0, 45, 90, 135, 180, 270 };
            foreach (double ang in quickAngles)
            {
                Button btnAng = CreateMiniButton(string.Format("{0}°", (int)ang), string.Format("旋转至 {0} 度", (int)ang), false);
                btnAng.Width = 38;
                btnAng.Height = 22;
                btnAng.Margin = new Thickness(0, 2, 4, 2);
                double targetAng = ang;
                btnAng.Click += (s, e) =>
                {
                    if (_selectedLayer != null)
                    {
                        _selectedLayer.Rotation = targetAng;
                        bool prev = _isUpdatingUi;
                        _isUpdatingUi = true;
                        try { SetSliderRangeAndValue(_sliderRotation, _txtRotationVal, 0, 360, targetAng); }
                        finally { _isUpdatingUi = prev; }
                        UpdateAllViews();
                        ScheduleSave();
                    }
                };
                rotPresetRow.Children.Add(btnAng);
            }
            _rotationSection.Children.Add(rotPresetRow);
            inspPanel.Children.Add(_rotationSection);

            // Global Layer Opacity (applies to all modes)
            inspPanel.Children.Add(CreateSliderRow("不透明度 (%):", 0, 100, 100, out _sliderAlpha, out _txtAlphaVal, val =>
            {
                if (_selectedLayer != null) { _selectedLayer.Alpha = val / 100.0; UpdateAllViews(); ScheduleSave(); }
            }, true));

            // Line / Shape Main Color Row
            _lineColorSection = new StackPanel();
            _lblLineColorTitle = CreateSectionHeader("主体颜色");
            _lineColorSection.Children.Add(_lblLineColorTitle);
            _lineColorSection.Children.Add(CreateColorRow(
                null,
                new[] { "#00FF00", "#FF2222", "#00E5FF", "#FFFF00", "#E040FB", "#FFB6C1", "#FFFFFF" },
                24, 70,
                () => _selectedLayer != null ? _selectedLayer.ColorHex : "#00FF00",
                hex => { if (_selectedLayer != null) _selectedLayer.ColorHex = hex; },
                out _txtColorHex));
            inspPanel.Children.Add(_lineColorSection);

            // Outline Settings
            _outlineSection = new StackPanel();
            _outlineSection.Children.Add(CreateSectionHeader("外描边轮廓"));
            _chkOutline = CreateThemedCheckBox("启用线条外描边", true, 11.5);
            _chkOutline.Margin = new Thickness(0, 2, 0, 2);
            Action<bool> handlePrimaryOutlineToggle = isChecked =>
            {
                if (_isUpdatingUi || _selectedLayer == null) return;
                string mode = _selectedLayer.LineMode ?? "Both";
                if (mode == "DotOnly")
                {
                    _selectedLayer.DotOutline = isChecked;
                    if (_chkDotOutline != null && _chkDotOutline.IsChecked != isChecked)
                    {
                        bool prev = _isUpdatingUi;
                        _isUpdatingUi = true;
                        _chkDotOutline.IsChecked = isChecked;
                        _isUpdatingUi = prev;
                    }
                }
                else if (mode == "CircleOnly")
                {
                    _selectedLayer.CircleOutline = isChecked;
                    if (_chkCircleOutline != null && _chkCircleOutline.IsChecked != isChecked)
                    {
                        bool prev = _isUpdatingUi;
                        _isUpdatingUi = true;
                        _chkCircleOutline.IsChecked = isChecked;
                        _isUpdatingUi = prev;
                    }
                }
                else
                {
                    _selectedLayer.ShowOutline = isChecked;
                }
                UpdateAllViews();
                ScheduleSave();
            };
            _chkOutline.Checked += (s, e) => handlePrimaryOutlineToggle(true);
            _chkOutline.Unchecked += (s, e) => handlePrimaryOutlineToggle(false);
            _outlineSection.Children.Add(_chkOutline);
            _outlineSection.Children.Add(CreateSliderRow("描边粗细 (px):", 0.1, 20, 1, out _sliderOutline, out _txtOutlineVal, val =>
            {
                if (_selectedLayer != null) { _selectedLayer.OutlineThickness = val; UpdateAllViews(); ScheduleSave(); }
            }, true, 0.1, 100));
            _outlineSection.Children.Add(CreateColorRow(
                "描边颜色: ",
                new[] { "#000000", "#1C1C1E", "#FFFFFF", "#00E5FF", "#FF2222" },
                20, 68,
                () => _selectedLayer != null ? _selectedLayer.OutlineColorHex : "#000000",
                hex => { if (_selectedLayer != null) _selectedLayer.OutlineColorHex = hex; },
                out _txtOutlineColor));
            inspPanel.Children.Add(_outlineSection);

            // Center Dot Settings
            _dotSection = new StackPanel();
            _dotSection.Children.Add(CreateSectionHeader("中心瞄点"));
            _chkDot = CreateThemedCheckBox("启用中心点", false, 11.5);
            _chkDot.Margin = new Thickness(0, 2, 0, 2);
            Action<bool> handleDotEnable = isChecked =>
            {
                if (!_isUpdatingUi && _selectedLayer != null)
                {
                    _selectedLayer.ShowDot = isChecked;
                    if (_dotDetailsPanel != null) _dotDetailsPanel.Visibility = isChecked ? Visibility.Visible : Visibility.Collapsed;
                    UpdateAllViews();
                    ScheduleSave();
                }
            };
            _chkDot.Checked += (s, e) => handleDotEnable(true);
            _chkDot.Unchecked += (s, e) => handleDotEnable(false);
            _dotSection.Children.Add(_chkDot);

            _dotDetailsPanel = new StackPanel();
            Grid dotShapeGrid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
            dotShapeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            dotShapeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock lblDotShape = CreateThemedText("瞄点形状:", 11, FontWeights.Normal);
            lblDotShape.VerticalAlignment = VerticalAlignment.Center;
            _cboDotShape = new ComboBox { Height = 24 };
            _cboDotShape.Items.Add("方形");
            _cboDotShape.Items.Add("圆形");
            _cboDotShape.SelectionChanged += (s, e) =>
            {
                if (!_isUpdatingUi && _selectedLayer != null)
                {
                    _selectedLayer.DotShape = _cboDotShape.SelectedIndex == 0 ? "Square" : "Circle";
                    UpdateAllViews();
                    ScheduleSave();
                }
            };
            Grid.SetColumn(lblDotShape, 0);
            Grid.SetColumn(_cboDotShape, 1);
            dotShapeGrid.Children.Add(lblDotShape);
            dotShapeGrid.Children.Add(_cboDotShape);
            _dotDetailsPanel.Children.Add(dotShapeGrid);

            _dotDetailsPanel.Children.Add(CreateSliderRow("瞄点大小 (px):", 0.1, 60, 2, out _sliderDotSize, out _txtDotSizeVal, val =>
            {
                if (_selectedLayer != null) { _selectedLayer.DotSize = val; UpdateAllViews(); ScheduleSave(); }
            }, true, 0.1, 200));

            _dotDetailsPanel.Children.Add(CreateColorRow(
                "瞄点颜色: ",
                new[] { "#FF2222", "#00FF00", "#00E5FF", "#FFB6C1", "#FFFFFF" },
                20, 68,
                () => _selectedLayer != null ? _selectedLayer.DotColorHex : "#FF0000",
                hex => { if (_selectedLayer != null) _selectedLayer.DotColorHex = hex; },
                out _txtDotColor));

            _chkDotOutline = CreateThemedCheckBox("启用中心点描边", true, 11);
            _chkDotOutline.Margin = new Thickness(0, 0, 0, 4);
            Action<bool> handleDotOutlineToggle = isChecked =>
            {
                if (_isUpdatingUi || _selectedLayer == null) return;
                _selectedLayer.DotOutline = isChecked;
                if ((_selectedLayer.LineMode ?? "Both") == "DotOnly" && _chkOutline != null && _chkOutline.IsChecked != isChecked)
                {
                    bool prev = _isUpdatingUi;
                    _isUpdatingUi = true;
                    _chkOutline.IsChecked = isChecked;
                    _isUpdatingUi = prev;
                }
                UpdateAllViews();
                ScheduleSave();
            };
            _chkDotOutline.Checked += (s, e) => handleDotOutlineToggle(true);
            _chkDotOutline.Unchecked += (s, e) => handleDotOutlineToggle(false);
            _dotDetailsPanel.Children.Add(_chkDotOutline);
            _dotSection.Children.Add(_dotDetailsPanel);
            inspPanel.Children.Add(_dotSection);

            // Center Circle Settings
            _circleSection = new StackPanel();
            _circleSection.Children.Add(CreateSectionHeader("中心圆环"));
            _chkCircle = CreateThemedCheckBox("启用中心圆环", false, 11.5);
            _chkCircle.Margin = new Thickness(0, 2, 0, 2);
            Action<bool> handleCircleEnable = isChecked =>
            {
                if (!_isUpdatingUi && _selectedLayer != null)
                {
                    _selectedLayer.ShowCircle = isChecked;
                    if (_circleDetailsPanel != null) _circleDetailsPanel.Visibility = isChecked ? Visibility.Visible : Visibility.Collapsed;
                    UpdateAllViews();
                    ScheduleSave();
                }
            };
            _chkCircle.Checked += (s, e) => handleCircleEnable(true);
            _chkCircle.Unchecked += (s, e) => handleCircleEnable(false);
            _circleSection.Children.Add(_chkCircle);

            _circleDetailsPanel = new StackPanel();
            _circleDetailsPanel.Children.Add(CreateSliderRow("圆环半径 (px):", 0.5, 500, 20, out _sliderCircleRadius, out _txtCircleRadiusVal, val => { if (_selectedLayer != null) { _selectedLayer.CircleRadius = val; UpdateAllViews(); ScheduleSave(); } }, true, 0.1, 2000));
            _circleDetailsPanel.Children.Add(CreateSliderRow("圆环线宽 (px):", 0.1, 50, 2, out _sliderCircleThick, out _txtCircleThickVal, val => { if (_selectedLayer != null) { _selectedLayer.CircleThickness = val; UpdateAllViews(); ScheduleSave(); } }, true, 0.1, 200));

            _circleDetailsPanel.Children.Add(CreateColorRow(
                "圆环颜色: ",
                new[] { "#00FF00", "#00E5FF", "#FF2222", "#FFFF00", "#FFB6C1" },
                20, 68,
                () => _selectedLayer != null ? _selectedLayer.CircleColorHex : "#00FF00",
                hex => { if (_selectedLayer != null) _selectedLayer.CircleColorHex = hex; },
                out _txtCircleColor));

            _chkCircleOutline = CreateThemedCheckBox("启用圆环描边", false, 11);
            _chkCircleOutline.Margin = new Thickness(0, 0, 0, 4);
            Action<bool> handleCircleOutlineToggle = isChecked =>
            {
                if (_isUpdatingUi || _selectedLayer == null) return;
                _selectedLayer.CircleOutline = isChecked;
                if ((_selectedLayer.LineMode ?? "Both") == "CircleOnly" && _chkOutline != null && _chkOutline.IsChecked != isChecked)
                {
                    bool prev = _isUpdatingUi;
                    _isUpdatingUi = true;
                    _chkOutline.IsChecked = isChecked;
                    _isUpdatingUi = prev;
                }
                UpdateAllViews();
                ScheduleSave();
            };
            _chkCircleOutline.Checked += (s, e) => handleCircleOutlineToggle(true);
            _chkCircleOutline.Unchecked += (s, e) => handleCircleOutlineToggle(false);
            _circleDetailsPanel.Children.Add(_chkCircleOutline);
            _circleSection.Children.Add(_circleDetailsPanel);
            inspPanel.Children.Add(_circleSection);

            // Mouse Button Auto-Hide
            inspPanel.Children.Add(CreateSectionHeader("按键自动隐蔽"));
            inspPanel.Children.Add(BuildMouseHideSection());

            _inspScroll.Content = inspPanel;
            Grid.SetRow(_inspScroll, 1);
            rightGrid.Children.Add(_inspScroll);

            rightBorder.Child = rightGrid;
            return rightBorder;
        }

        private Border BuildCustomImageSection()
        {
            Border customImageBox = CreateCardBorder();
            customImageBox.Padding = new Thickness(8);
            customImageBox.Margin = new Thickness(0, 2, 0, 6);
            customImageBox.Visibility = Visibility.Collapsed;
            StackPanel imageStack = new StackPanel();

            TextBlock imgHeader = CreateSectionHeader("图片准星设置");
            imgHeader.Margin = new Thickness(0);
            imgHeader.FontSize = 11;
            imageStack.Children.Add(imgHeader);

            StackPanel imgBtnRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
            Button btnSelectImage = CreateButton("选择图片文件...", 150, 26, false);
            btnSelectImage.Click += (s, e) =>
            {
                OpenFileDialog ofd = new OpenFileDialog
                {
                    Title = "选择准星图片文件",
                    Filter = "图片文件 (*.png;*.jpg;*.gif;*.ico;*.bmp)|*.png;*.jpg;*.gif;*.ico;*.bmp|所有文件 (*.*)|*.*"
                };
                if (ofd.ShowDialog() == true && _selectedLayer != null)
                {
                    _selectedLayer.CustomImagePath = ofd.FileName;
                    _txtCustomImagePath.Text = ofd.FileName;
                    SyncImageDimensions(true, _selectedLayer.ImageWidth);
                    UpdateAllViews();
                    FlushSave();
                }
            };
            imgBtnRow.Children.Add(btnSelectImage);
            imageStack.Children.Add(imgBtnRow);

            _txtCustomImagePath = CreateThemedSubText("(未选择图片)", 10);
            _txtCustomImagePath.Margin = new Thickness(0, 0, 0, 4);
            imageStack.Children.Add(_txtCustomImagePath);

            _chkLockAspectRatio = CreateThemedCheckBox("锁定宽高比例", true, 11);
            _chkLockAspectRatio.FontWeight = FontWeights.Bold;
            _chkLockAspectRatio.Margin = new Thickness(0, 2, 0, 6);
            _chkLockAspectRatio.Checked += (s, e) =>
            {
                if (!_isUpdatingUi && _selectedLayer != null)
                {
                    _selectedLayer.LockAspectRatio = true;
                    SyncImageDimensions(true, _selectedLayer.ImageWidth);
                    UpdateAllViews();
                    ScheduleSave();
                }
            };
            _chkLockAspectRatio.Unchecked += (s, e) => { if (!_isUpdatingUi && _selectedLayer != null) { _selectedLayer.LockAspectRatio = false; UpdateAllViews(); ScheduleSave(); } };
            imageStack.Children.Add(_chkLockAspectRatio);

            imageStack.Children.Add(CreateSliderRow("图片宽度 (px):", 4, 500, 32, out _sliderImageW, out _txtImageWVal, val =>
            {
                if (_selectedLayer != null && !_isUpdatingUi)
                {
                    SyncImageDimensions(true, val);
                    UpdateAllViews();
                    ScheduleSave();
                }
            }, true, 4, 2000));

            imageStack.Children.Add(CreateSliderRow("图片高度 (px):", 4, 500, 32, out _sliderImageH, out _txtImageHVal, val =>
            {
                if (_selectedLayer != null && !_isUpdatingUi)
                {
                    SyncImageDimensions(false, val);
                    UpdateAllViews();
                    ScheduleSave();
                }
            }, true, 4, 2000));

            imageStack.Children.Add(CreateSliderRow("旋转角度 (°):", 0, 360, 0, out _sliderImageRot, out _txtImageRotVal, val =>
            {
                if (_selectedLayer != null) { _selectedLayer.ImageRotation = val; UpdateAllViews(); ScheduleSave(); }
            }, true, -3600, 3600));

            customImageBox.Child = imageStack;
            return customImageBox;
        }

        private StackPanel BuildMouseHideSection()
        {
            StackPanel layerMouseStack = new StackPanel { Margin = new Thickness(0, 2, 0, 8) };

            _chkLayerHideOnLeftMouse = CreateThemedCheckBox("开火时隐蔽 (按住鼠标左键)", false, 11);
            _chkLayerHideOnLeftMouse.Margin = new Thickness(0, 2, 0, 4);
            _chkLayerHideOnLeftMouse.ToolTip = "按住鼠标左键时临时隐藏此图层";
            Action<bool> onLeftHideToggle = isChecked =>
            {
                if (!_isUpdatingUi && _selectedLayer != null)
                {
                    _selectedLayer.HideOnLeftMouse = isChecked;
                    _overlayWindow.SetLayers(_config.Layers);
                    RefreshLayerList();
                    UpdateOverlayDiagnosticUI();
                    FlushSave();
                }
            };
            _chkLayerHideOnLeftMouse.Checked += (s, e) => onLeftHideToggle(true);
            _chkLayerHideOnLeftMouse.Unchecked += (s, e) => onLeftHideToggle(false);
            layerMouseStack.Children.Add(_chkLayerHideOnLeftMouse);

            _chkLayerHideOnRightMouse = CreateThemedCheckBox("开镜时隐蔽 (鼠标右键)", false, 11);
            _chkLayerHideOnRightMouse.Margin = new Thickness(0, 2, 0, 4);
            _chkLayerHideOnRightMouse.ToolTip = "按下或切换鼠标右键开镜时临时隐藏此图层";
            Action<bool> onRightHideToggle = isChecked =>
            {
                if (!_isUpdatingUi && _selectedLayer != null)
                {
                    _selectedLayer.HideOnRightMouse = isChecked;
                    _overlayWindow.SetLayers(_config.Layers);
                    RefreshLayerList();
                    UpdateOverlayDiagnosticUI();
                    FlushSave();
                }
            };
            _chkLayerHideOnRightMouse.Checked += (s, e) => onRightHideToggle(true);
            _chkLayerHideOnRightMouse.Unchecked += (s, e) => onRightHideToggle(false);
            layerMouseStack.Children.Add(_chkLayerHideOnRightMouse);

            _chkRightMouseToggleMode = CreateThemedCheckBox("右键改为「点击切换」开镜模式 (按一次隐藏，再按恢复)", _config.RightMouseHideToggleMode, 10.5);
            _chkRightMouseToggleMode.Margin = new Thickness(14, 0, 0, 5);
            _chkRightMouseToggleMode.ToolTip = "适配游戏内“点击切换开镜（Toggle ADS）”设置；切窗或开关准星会自动复位显示";
            Action<bool> onRightToggleModeChanged = isChecked =>
            {
                if (!_isUpdatingUi)
                {
                    _config.RightMouseHideToggleMode = isChecked;
                    if (_overlayWindow != null) _overlayWindow.SetRightMouseHideToggleMode(isChecked);
                    UpdateOverlayDiagnosticUI();
                    FlushSave();
                }
            };
            _chkRightMouseToggleMode.Checked += (s, e) => onRightToggleModeChanged(true);
            _chkRightMouseToggleMode.Unchecked += (s, e) => onRightToggleModeChanged(false);
            layerMouseStack.Children.Add(_chkRightMouseToggleMode);

            _chkLayerHideOnXButton1 = CreateThemedCheckBox("按住鼠标侧键 1 (XButton1) 隐蔽", false, 10.5);
            _chkLayerHideOnXButton1.Margin = new Thickness(0, 1, 0, 3);
            _chkLayerHideOnXButton1.ToolTip = "按住鼠标后退侧键 (XButton1) 时临时隐藏此图层";
            Action<bool> onX1HideToggle = isChecked =>
            {
                if (!_isUpdatingUi && _selectedLayer != null)
                {
                    _selectedLayer.HideOnXButton1 = isChecked;
                    _overlayWindow.SetLayers(_config.Layers);
                    RefreshLayerList();
                    UpdateOverlayDiagnosticUI();
                    FlushSave();
                }
            };
            _chkLayerHideOnXButton1.Checked += (s, e) => onX1HideToggle(true);
            _chkLayerHideOnXButton1.Unchecked += (s, e) => onX1HideToggle(false);
            layerMouseStack.Children.Add(_chkLayerHideOnXButton1);

            _chkLayerHideOnXButton2 = CreateThemedCheckBox("按住鼠标侧键 2 (XButton2) 隐蔽", false, 10.5);
            _chkLayerHideOnXButton2.Margin = new Thickness(0, 1, 0, 6);
            _chkLayerHideOnXButton2.ToolTip = "按住鼠标前进侧键 (XButton2) 时临时隐藏此图层";
            Action<bool> onX2HideToggle = isChecked =>
            {
                if (!_isUpdatingUi && _selectedLayer != null)
                {
                    _selectedLayer.HideOnXButton2 = isChecked;
                    _overlayWindow.SetLayers(_config.Layers);
                    RefreshLayerList();
                    UpdateOverlayDiagnosticUI();
                    FlushSave();
                }
            };
            _chkLayerHideOnXButton2.Checked += (s, e) => onX2HideToggle(true);
            _chkLayerHideOnXButton2.Unchecked += (s, e) => onX2HideToggle(false);
            layerMouseStack.Children.Add(_chkLayerHideOnXButton2);

            Button btnSyncMouseHideAll = CreateButton("同步显隐设定到全部图层", double.NaN, 24, false);
            btnSyncMouseHideAll.FontSize = 10.5;
            btnSyncMouseHideAll.HorizontalAlignment = HorizontalAlignment.Stretch;
            btnSyncMouseHideAll.Margin = new Thickness(0, 0, 0, 6);
            btnSyncMouseHideAll.ToolTip = "将当前图层的左键/右键/侧键隐蔽开关批量应用到全部准星图层";
            btnSyncMouseHideAll.Click += (s, e) =>
            {
                if (_selectedLayer != null && _config.Layers != null)
                {
                    bool hL = _selectedLayer.HideOnLeftMouse;
                    bool hR = _selectedLayer.HideOnRightMouse;
                    bool hX1 = _selectedLayer.HideOnXButton1;
                    bool hX2 = _selectedLayer.HideOnXButton2;
                    foreach (CrosshairLayer l in _config.Layers)
                    {
                        if (l != null)
                        {
                            l.HideOnLeftMouse = hL;
                            l.HideOnRightMouse = hR;
                            l.HideOnXButton1 = hX1;
                            l.HideOnXButton2 = hX2;
                        }
                    }
                    _overlayWindow.SetLayers(_config.Layers);
                    RefreshLayerList();
                    UpdateOverlayDiagnosticUI();
                    FlushSave();
                }
            };
            layerMouseStack.Children.Add(btnSyncMouseHideAll);

            Border liveDiagCard = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 5, 7, 5),
                Margin = new Thickness(0, 0, 0, 5)
            };
            liveDiagCard.SetResourceReference(Border.BackgroundProperty, "ThemeHeaderBrush");
            liveDiagCard.SetResourceReference(Border.BorderBrushProperty, "ThemeBorderBrush");
            Grid diagGrid = new Grid();
            diagGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            diagGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _txtMouseHideLiveDiag = CreateThemedSubText("", 9.5);
            _txtMouseHideLiveDiag.TextWrapping = TextWrapping.Wrap;
            _txtMouseHideLiveDiag.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(_txtMouseHideLiveDiag, 0);
            diagGrid.Children.Add(_txtMouseHideLiveDiag);
            Button btnRefreshLiveDiag = CreateMiniButton("刷新", "刷新按键监听与反作弊过滤诊断状态", false);
            btnRefreshLiveDiag.Width = 36;
            btnRefreshLiveDiag.Margin = new Thickness(6, 0, 0, 0);
            btnRefreshLiveDiag.Click += (s, e) => UpdateOverlayDiagnosticUI();
            Grid.SetColumn(btnRefreshLiveDiag, 1);
            diagGrid.Children.Add(btnRefreshLiveDiag);
            liveDiagCard.Child = diagGrid;
            layerMouseStack.Children.Add(liveDiagCard);

            _txtMouseHidePrivTip = CreateThemedSubText("", 10);
            _txtMouseHidePrivTip.TextWrapping = TextWrapping.Wrap;
            _txtMouseHidePrivTip.Margin = new Thickness(0, 0, 0, 4);
            layerMouseStack.Children.Add(_txtMouseHidePrivTip);

            _btnElevateRestart = CreateButton("⚡ 以管理员权限重启 (兼容高权限游戏)", double.NaN, 24, false);
            _btnElevateRestart.FontSize = 10.5;
            _btnElevateRestart.HorizontalAlignment = HorizontalAlignment.Stretch;
            _btnElevateRestart.Click += (s, e) => Program.RestartAsAdmin(this);
            layerMouseStack.Children.Add(_btnElevateRestart);
            UpdateMouseHidePrivilegeUI();
            UpdateOverlayDiagnosticUI();

            return layerMouseStack;
        }

        private void UpdateMouseHidePrivilegeUI()
        {
            bool isAdmin = Win32Helper.IsCurrentProcessElevated();
            if (_btnElevateRestart != null)
            {
                _btnElevateRestart.Visibility = isAdmin ? Visibility.Collapsed : Visibility.Visible;
            }
            if (_txtMouseHidePrivTip != null)
            {
                if (isAdmin)
                {
                    _txtMouseHidePrivTip.Text = "✓ 当前已以管理员运行，支持高权限游戏的按键隐蔽与置顶覆盖（未勾选隐蔽时不启动按键监听）。";
                }
                else
                {
                    _txtMouseHidePrivTip.Text = "提示：若《三角洲行动》等游戏以管理员权限运行，请点击下方提权重启；未勾选左右键隐蔽时保持零监听。";
                }
                _txtMouseHidePrivTip.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSubTextBrush");
            }
        }

        private void SyncImageDimensions(bool widthIsPrimary, double rawValue)
        {
            if (_selectedLayer == null) return;
            double primary = Math.Max(4.0, Math.Min(2000.0, Math.Round(rawValue, 3)));
            double secondary = Math.Max(4.0, Math.Min(2000.0, widthIsPrimary ? _selectedLayer.ImageHeight : _selectedLayer.ImageWidth));

            if (_selectedLayer.LockAspectRatio)
            {
                double ratio = GetImageAspectRatio(_selectedLayer.CustomImagePath);
                if (ratio > 0)
                {
                    double calc = widthIsPrimary ? (primary / ratio) : (primary * ratio);
                    if (calc < 4.0)
                    {
                        secondary = 4.0;
                        primary = Math.Max(4.0, Math.Min(2000.0, Math.Round(widthIsPrimary ? (4.0 * ratio) : (4.0 / ratio), 3)));
                    }
                    else if (calc > 2000.0)
                    {
                        secondary = 2000.0;
                        primary = Math.Max(4.0, Math.Min(2000.0, Math.Round(widthIsPrimary ? (2000.0 * ratio) : (2000.0 / ratio), 3)));
                    }
                    else
                    {
                        secondary = Math.Round(calc, 3);
                    }
                }
            }

            double newW = widthIsPrimary ? primary : secondary;
            double newH = widthIsPrimary ? secondary : primary;
            _selectedLayer.ImageWidth = newW;
            _selectedLayer.ImageHeight = newH;

            bool wasUpdating = _isUpdatingUi;
            _isUpdatingUi = true;
            try
            {
                SetSliderRangeAndValue(_sliderImageW, _txtImageWVal, 4, 500, newW);
                SetSliderRangeAndValue(_sliderImageH, _txtImageHVal, 4, 500, newH);
            }
            finally
            {
                _isUpdatingUi = wasUpdating;
            }
        }

        private WrapPanel CreateAxisOffsetRow(string labelText, out TextBox txtOffset, bool isX)
        {
            WrapPanel axisWrap = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 3, 0, 3) };

            StackPanel leftGroup = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 6, 1) };
            TextBlock lbl = CreateThemedText(labelText, 11, FontWeights.Normal);
            lbl.Width = 52;
            lbl.VerticalAlignment = VerticalAlignment.Center;

            TextBox tb = new TextBox
            {
                Text = "0.000",
                Width = 64,
                Height = 24,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                TextAlignment = TextAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            bool offsetEdited = false;
            tb.TextChanged += (s, e) =>
            {
                if (!_isUpdatingUi && _selectedLayer != null && !_config.IsPositionLocked)
                {
                    double val;
                    string raw = tb.Text.Trim().Replace(',', '.');
                    if (double.TryParse(raw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out val) &&
                        !double.IsNaN(val) && !double.IsInfinity(val))
                    {
                        val = CrosshairLayer.ClampOffset(val);
                        if (isX) _selectedLayer.OffsetX = val;
                        else _selectedLayer.OffsetY = val;
                        offsetEdited = true;
                        if (_overlayWindow != null) _overlayWindow.UpdateLayerOffsets();
                        ScheduleSave();
                    }
                }
            };
            tb.LostFocus += (s, e) =>
            {
                if (_selectedLayer != null)
                {
                    bool prevUi = _isUpdatingUi;
                    _isUpdatingUi = true;
                    tb.Text = Format3(isX ? _selectedLayer.OffsetX : _selectedLayer.OffsetY);
                    _isUpdatingUi = prevUi;
                    if (offsetEdited)
                    {
                        offsetEdited = false;
                        FlushSave();
                    }
                }
            };
            tb.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    if (!_config.IsPositionLocked && offsetEdited)
                    {
                        offsetEdited = false;
                        FlushSave();
                    }
                    Keyboard.ClearFocus();
                    e.Handled = true;
                }
            };
            txtOffset = tb;

            TextBlock lblUnit = CreateThemedSubText("px", 10);
            lblUnit.VerticalAlignment = VerticalAlignment.Center;
            lblUnit.Margin = new Thickness(3, 0, 0, 0);

            leftGroup.Children.Add(lbl);
            leftGroup.Children.Add(tb);
            leftGroup.Children.Add(lblUnit);

            WrapPanel nudgePanel = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 0, 1) };
            double[] deltas = { -5.0, -1.0, -0.1, 0.1, 1.0, 5.0 };
            string[] labels = { "-5", "-1", "-0.1", "+0.1", "+1", "+5" };
            for (int i = 0; i < deltas.Length; i++)
            {
                nudgePanel.Children.Add(CreateNudgeButton(labels[i], deltas[i], isX));
            }

            axisWrap.Children.Add(leftGroup);
            axisWrap.Children.Add(nudgePanel);
            return axisWrap;
        }

        private void SaveColumnRatios(bool saveImmediately = true)
        {
            if (_colLeft != null && _colCenter != null && _colRight != null)
            {
                if (_colLeft.Width.IsStar && _colCenter.Width.IsStar && _colRight.Width.IsStar)
                {
                    _config.ColumnLeftRatio = _colLeft.Width.Value;
                    _config.ColumnCenterRatio = _colCenter.Width.Value;
                    _config.ColumnRightRatio = _colRight.Width.Value;
                    if (saveImmediately) FlushSave();
                }
            }
        }

        private void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                if (_config.IsPositionLocked)
                {
                    _txtLockStatus.Text = "坐标已锁定，请先解锁。";
                    return;
                }

                if (_selectedLayer != null)
                {
                    _isDraggingInPreview = true;
                    _dragStartPoint = e.GetPosition(_previewCanvas);
                    _dragStartOffsetX = _selectedLayer.OffsetX;
                    _dragStartOffsetY = _selectedLayer.OffsetY;
                    _previewCanvas.CaptureMouse();
                }
            }
        }

        private void OnPreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (_isDraggingInPreview && _selectedLayer != null && !_config.IsPositionLocked)
            {
                Point current = e.GetPosition(_previewCanvas);
                double scale = _config.PreviewZoom > 0 ? _config.PreviewZoom : 10.0;
                double deltaX = (current.X - _dragStartPoint.X) / scale;
                double deltaY = (current.Y - _dragStartPoint.Y) / scale;

                _selectedLayer.OffsetX = CrosshairLayer.ClampOffset(_dragStartOffsetX + deltaX);
                _selectedLayer.OffsetY = CrosshairLayer.ClampOffset(_dragStartOffsetY + deltaY);

                UpdateInspectorOffsets();
                if (_overlayWindow != null) _overlayWindow.UpdateLayerOffsets();
            }
        }

        private void OnPreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDraggingInPreview)
            {
                _isDraggingInPreview = false;
                _previewCanvas.ReleaseMouseCapture();
                FlushSave();
            }
        }

        private void OnPreviewLostMouseCapture(object sender, MouseEventArgs e)
        {
            if (_isDraggingInPreview)
            {
                _isDraggingInPreview = false;
                FlushSave();
            }
        }

        private void TogglePositionLock()
        {
            _config.IsPositionLocked = !_config.IsPositionLocked;
            UpdateLockStatusUI();
            AnimatePulse(_btnLockPosition, 0.92, 170);
            FlushSave();
        }

        private void UpdateLockStatusUI()
        {
            if (_btnLockPosition != null)
            {
                _btnLockPosition.Content = _config.IsPositionLocked ? "🔒 坐标已锁定" : "🔓 坐标已解锁";
                ApplyButtonStyleType(_btnLockPosition, _config.IsPositionLocked ? ButtonKind.Danger : ButtonKind.Neutral);
            }
            if (_txtOffsetX != null) _txtOffsetX.IsReadOnly = _config.IsPositionLocked;
            if (_txtOffsetY != null) _txtOffsetY.IsReadOnly = _config.IsPositionLocked;
            if (_txtLockStatus != null)
            {
                _txtLockStatus.Text = _config.IsPositionLocked ? "坐标已锁定，点击右侧按钮解锁" : "坐标已解锁：可在上方预览框或屏幕上直接拖动";
                if (_config.IsPositionLocked)
                {
                    _txtLockStatus.SetResourceReference(TextBlock.ForegroundProperty, "ThemeDangerBrush");
                }
                else
                {
                    _txtLockStatus.SetResourceReference(TextBlock.ForegroundProperty, "ThemeSubTextBrush");
                }
            }
        }

        private Button CreateNudgeButton(string text, double delta, bool isX)
        {
            double btnW = text.Contains(".") ? 32 : 25;
            Button btn = CreateButton(text, btnW, 22, false);
            btn.FontSize = 10;
            btn.Padding = new Thickness(0);
            btn.Margin = new Thickness(1, 0, 1, 0);
            btn.Click += (s, e) =>
            {
                if (_config.IsPositionLocked)
                {
                    MessageBox.Show("当前坐标已锁定！如需微调请先点击上方【解锁】按钮。", "ScreenCrosshair", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (_selectedLayer != null)
                {
                    if (isX) _selectedLayer.OffsetX = CrosshairLayer.ClampOffset(_selectedLayer.OffsetX + delta);
                    else _selectedLayer.OffsetY = CrosshairLayer.ClampOffset(_selectedLayer.OffsetY + delta);
                    UpdateInspectorOffsets();
                    if (_overlayWindow != null) _overlayWindow.UpdateLayerOffsets();
                    ScheduleSave();
                }
            };
            return btn;
        }

        // ======================= Keyboard Listener & Hotkey Recording =======================
        private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
        {
            Key key = (e.Key == Key.System ? e.SystemKey : e.Key);

            // 1. Hotkey recording takes precedence
            if (_isRecordingOverlayKey || _isRecordingSettingsKey)
            {
                if (key == Key.Escape)
                {
                    e.Handled = true;
                    if (_isRecordingOverlayKey && _btnRecordOverlayKey != null)
                    {
                        _isRecordingOverlayKey = false;
                        _btnRecordOverlayKey.Content = string.Format("【{0}】点击修改", _config.ToggleHotKeyName);
                        ApplyButtonStyleType(_btnRecordOverlayKey, ButtonKind.Neutral);
                    }
                    if (_isRecordingSettingsKey && _btnRecordSettingsKey != null)
                    {
                        _isRecordingSettingsKey = false;
                        _btnRecordSettingsKey.Content = string.Format("【{0}】点击修改", _config.SettingsHotKeyName);
                        ApplyButtonStyleType(_btnRecordSettingsKey, ButtonKind.Neutral);
                    }
                    return;
                }

                // Wait for main key when user only holds modifiers
                if (key == Key.LeftCtrl || key == Key.RightCtrl ||
                    key == Key.LeftAlt || key == Key.RightAlt ||
                    key == Key.LeftShift || key == Key.RightShift ||
                    key == Key.LWin || key == Key.RWin)
                {
                    e.Handled = true;
                    return;
                }

                e.Handled = true;
                int mod = 0;
                string modStr = "";
                if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) { mod |= HotKeyManager.MOD_CONTROL; modStr += "Ctrl+"; }
                if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) { mod |= HotKeyManager.MOD_ALT; modStr += "Alt+"; }
                if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) { mod |= HotKeyManager.MOD_SHIFT; modStr += "Shift+"; }

                int vk = KeyInterop.VirtualKeyFromKey(key);
                string keyName = modStr + key.ToString();
                bool isOverlay = _isRecordingOverlayKey;
                TryCommitRecordedHotkey(isOverlay, vk, mod, keyName, true);
                return;
            }

            // 2. Allow arrow keys inside text editors and open dropdowns
            if (Keyboard.FocusedElement is TextBoxBase || e.OriginalSource is TextBoxBase || Keyboard.FocusedElement is ComboBoxItem)
            {
                return;
            }

            // 3. Crosshair arrow-key nudging when unlocked
            if (!_config.IsPositionLocked && _selectedLayer != null)
            {
                double step = 1.0;
                if (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift)) step = 5.0;
                else if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl)) step = 0.1;
                else if (Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt)) step = 0.001;

                bool moved = false;
                if (key == Key.Left) { _selectedLayer.OffsetX = CrosshairLayer.ClampOffset(_selectedLayer.OffsetX - step); moved = true; }
                else if (key == Key.Right) { _selectedLayer.OffsetX = CrosshairLayer.ClampOffset(_selectedLayer.OffsetX + step); moved = true; }
                else if (key == Key.Up) { _selectedLayer.OffsetY = CrosshairLayer.ClampOffset(_selectedLayer.OffsetY - step); moved = true; }
                else if (key == Key.Down) { _selectedLayer.OffsetY = CrosshairLayer.ClampOffset(_selectedLayer.OffsetY + step); moved = true; }

                if (moved)
                {
                    UpdateInspectorOffsets();
                    if (_overlayWindow != null) _overlayWindow.UpdateLayerOffsets();
                    ScheduleSave();
                    e.Handled = true;
                }
            }
        }
        internal bool TryCommitRecordedHotkey(bool isOverlayKey, int vk, int mod, string keyName, bool showDialog)
        {
            if (isOverlayKey)
            {
                _isRecordingOverlayKey = false;
                if (vk == _config.SettingsHotKeyVK && mod == _config.SettingsHotKeyMod)
                {
                    if (_btnRecordOverlayKey != null)
                    {
                        _btnRecordOverlayKey.Content = string.Format("【{0}】点击修改", _config.ToggleHotKeyName);
                        ApplyButtonStyleType(_btnRecordOverlayKey, ButtonKind.Neutral);
                    }
                    if (showDialog)
                    {
                        MessageBox.Show("“开关准星”与“呼出面板”不能绑定为同一个快捷键，请重新选择其他按键。",
                            "快捷键冲突", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    return false;
                }
                _config.ToggleHotKeyVK = vk;
                _config.ToggleHotKeyMod = mod;
                _config.ToggleHotKeyName = keyName;
                if (_btnRecordOverlayKey != null)
                {
                    _btnRecordOverlayKey.Content = string.Format("【{0}】点击修改", _config.ToggleHotKeyName);
                    ApplyButtonStyleType(_btnRecordOverlayKey, ButtonKind.Neutral);
                }
            }
            else
            {
                _isRecordingSettingsKey = false;
                if (vk == _config.ToggleHotKeyVK && mod == _config.ToggleHotKeyMod)
                {
                    if (_btnRecordSettingsKey != null)
                    {
                        _btnRecordSettingsKey.Content = string.Format("【{0}】点击修改", _config.SettingsHotKeyName);
                        ApplyButtonStyleType(_btnRecordSettingsKey, ButtonKind.Neutral);
                    }
                    if (showDialog)
                    {
                        MessageBox.Show("“呼出面板”与“开关准星”不能绑定为同一个快捷键，请重新选择其他按键。",
                            "快捷键冲突", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    return false;
                }
                _config.SettingsHotKeyVK = vk;
                _config.SettingsHotKeyMod = mod;
                _config.SettingsHotKeyName = keyName;
                if (_btnRecordSettingsKey != null)
                {
                    _btnRecordSettingsKey.Content = string.Format("【{0}】点击修改", _config.SettingsHotKeyName);
                    ApplyButtonStyleType(_btnRecordSettingsKey, ButtonKind.Neutral);
                }
            }

            RegisterHotKeysWithFeedback(showDialog);
            Program.UpdateTrayHotKeyText(_config.ToggleHotKeyName, _config.SettingsHotKeyName);
            UpdateStatusBadge();
            FlushSave();
            return true;
        }
    }
}
