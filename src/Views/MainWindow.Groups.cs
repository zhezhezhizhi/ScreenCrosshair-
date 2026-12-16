using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CrosshairMaster.Models;
using CrosshairMaster.Utils;

namespace CrosshairMaster.Views
{
    public partial class MainWindow : Window
    {
        private void RefreshGroupList()
        {
            if (_cboGroups == null) return;
            _isUpdatingUi = true;
            try
            {
                _cboGroups.Items.Clear();

                int selectedIndex = 0;
                for (int i = 0; i < _config.Groups.Count; i++)
                {
                    CrosshairGroup g = _config.Groups[i];
                    _cboGroups.Items.Add(string.Format("{0} ({1}个)", g.Name, g.Layers != null ? g.Layers.Count : 0));
                    if (_selectedGroup != null && g.Id == _selectedGroup.Id)
                    {
                        selectedIndex = i;
                    }
                }

                if (_cboGroups.Items.Count > 0)
                {
                    _cboGroups.SelectedIndex = selectedIndex;
                    if (_selectedGroup == null) _selectedGroup = _config.Groups[selectedIndex];
                }
            }
            finally
            {
                _isUpdatingUi = false;
            }

            RefreshGroupLayersDisplay();
        }

        private void OnGroupSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isUpdatingUi && _cboGroups.SelectedIndex >= 0 && _cboGroups.SelectedIndex < _config.Groups.Count)
            {
                _selectedGroup = _config.Groups[_cboGroups.SelectedIndex];
                _config.SelectedGroupId = _selectedGroup.Id;
                RefreshGroupLayersDisplay();
                ScheduleSave();
            }
        }

        private void RefreshGroupLayersDisplay()
        {
            if (_groupLayersPanel == null) return;
            _groupLayersPanel.Children.Clear();

            if (_selectedGroup == null)
            {
                TextBlock emptyTip = CreateThemedSubText("(暂无方案，点击上方新建)", 10.5);
                emptyTip.HorizontalAlignment = HorizontalAlignment.Center;
                emptyTip.Margin = new Thickness(0, 15, 0, 15);
                _groupLayersPanel.Children.Add(emptyTip);
                return;
            }

            for (int i = 0; i < _selectedGroup.Layers.Count; i++)
            {
                CrosshairLayer layer = _selectedGroup.Layers[i];
                Border b = new Border
                {
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(8, 6, 8, 6),
                    Margin = new Thickness(0, 0, 0, 5)
                };
                b.SetResourceReference(Border.BackgroundProperty, "ThemeHeaderBrush");
                b.SetResourceReference(Border.BorderBrushProperty, "ThemeBorderBrush");

                Grid g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                TextBlock name = new TextBlock
                {
                    Text = layer.Name,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Cursor = Cursors.Hand,
                    ToolTip = "双击重命名"
                };
                name.SetResourceReference(TextBlock.ForegroundProperty, "ThemeTextBrush");
                name.MouseLeftButtonDown += (s, e) =>
                {
                    if (e.ClickCount == 2) RenameGroupLayer(layer);
                };

                TextBlock mode = CreateThemedSubText(string.Format("[{0}]", GetModeDisplay(layer.LineMode)), 9.5);
                mode.TextTrimming = TextTrimming.CharacterEllipsis;
                info.Children.Add(name);
                info.Children.Add(mode);
                Grid.SetColumn(info, 0);

                StackPanel btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

                Button btnRenameInGroup = CreateMiniButton("改名", "重命名准星", false);
                btnRenameInGroup.Width = 46;
                btnRenameInGroup.Click += (s, e) => RenameGroupLayer(layer);

                Button btnImportToScreen = CreateMiniButton("添加", "添加到当前屏幕", false);
                btnImportToScreen.Width = 44;
                btnImportToScreen.Click += (s, e) =>
                {
                    CrosshairLayer imported = layer.Clone();
                    imported.Enabled = true;
                    _config.Layers.Add(imported);
                    _selectedLayer = imported;
                    _config.SelectedLayerId = imported.Id;
                    RefreshLayerList();
                    LoadSelectedLayerIntoInspector();
                    UpdateAllViews();
                    FlushSave();
                };

                Button btnDelFromGroup = CreateMiniButton("✕", "删除", true);
                btnDelFromGroup.Click += (s, e) =>
                {
                    _selectedGroup.Layers.Remove(layer);
                    RefreshGroupList();
                    FlushSave();
                };

                btns.Children.Add(btnRenameInGroup);
                btns.Children.Add(btnImportToScreen);
                btns.Children.Add(btnDelFromGroup);
                Grid.SetColumn(btns, 1);

                g.Children.Add(info);
                g.Children.Add(btns);
                b.Child = g;

                _groupLayersPanel.Children.Add(b);
            }
        }

        private void RenameGroupLayer(CrosshairLayer layer)
        {
            if (layer == null) return;
            string newName = PromptInputDialog("重命名准星", "请输入准星名称:", layer.Name);
            if (!string.IsNullOrEmpty(newName) && !string.IsNullOrEmpty(newName.Trim()))
            {
                layer.Name = newName.Trim();
                RefreshGroupLayersDisplay();
                FlushSave();
            }
        }

        private void CreateNewGroup()
        {
            string defName = string.Format("方案 {0}", _config.Groups.Count + 1);
            string input = PromptInputDialog("新建方案", "请输入方案名称:", defName);
            if (input == null) return;

            CrosshairGroup g = new CrosshairGroup();
            g.Name = string.IsNullOrEmpty(input.Trim()) ? defName : input.Trim();
            _config.Groups.Add(g);
            _selectedGroup = g;
            _config.SelectedGroupId = g.Id;
            RefreshGroupList();
            FlushSave();
        }

        private void RenameCurrentGroup()
        {
            if (_selectedGroup == null) return;
            string newName = PromptInputDialog("重命名方案", "请输入方案名称:", _selectedGroup.Name);
            if (!string.IsNullOrEmpty(newName) && !string.IsNullOrEmpty(newName.Trim()))
            {
                _selectedGroup.Name = newName.Trim();
                RefreshGroupList();
                FlushSave();
            }
        }

        private void DeleteCurrentGroup()
        {
            if (_selectedGroup != null)
            {
                _config.Groups.Remove(_selectedGroup);
                _selectedGroup = _config.Groups.Count > 0 ? _config.Groups[0] : null;
                _config.SelectedGroupId = _selectedGroup != null ? _selectedGroup.Id : "";
                RefreshGroupList();
                FlushSave();
            }
        }

        private void ApplyGroupToScreen()
        {
            if (_selectedGroup == null || _selectedGroup.Layers.Count == 0)
            {
                MessageBox.Show("当前方案中没有图层", "ScreenCrosshair", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _config.Layers.Clear();
            foreach (CrosshairLayer l in _selectedGroup.Layers)
            {
                _config.Layers.Add(l.Clone());
            }

            _selectedLayer = _config.Layers.Count > 0 ? _config.Layers[0] : null;
            _config.SelectedLayerId = _selectedLayer != null ? _selectedLayer.Id : "";
            RefreshLayerList();
            LoadSelectedLayerIntoInspector();
            UpdateAllViews();
            FlushSave();
        }

        private void SaveScreenLayersToCurrentGroup()
        {
            if (_config.Layers.Count == 0)
            {
                MessageBox.Show("当前画布没有图层可保存", "ScreenCrosshair", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (_selectedGroup == null) CreateNewGroup();
            if (_selectedGroup == null) return;

            _selectedGroup.Layers.Clear();
            foreach (CrosshairLayer l in _config.Layers)
            {
                _selectedGroup.Layers.Add(l.Clone());
            }
            _config.SelectedGroupId = _selectedGroup.Id;
            RefreshGroupList();
            FlushSave();
            MessageBox.Show(string.Format("已保存至方案「{0}」", _selectedGroup.Name), "ScreenCrosshair", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
