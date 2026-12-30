using LibVLCSharpLg.common;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LibVLCSharpLg
{
    /// <summary>
    /// 视频联动设置窗口：逐条配置每个宫格地址、传统宫格模式与最后 2 路分段动态流
    /// </summary>
    public partial class SettingsWindow : Window
    {
        private class SegmentRow
        {
            public TextBox NameBox;
            public TextBox StartBox;
            public TextBox EndBox;
            public TextBox Url0Box;
            public TextBox Url1Box;
            public TextBox DeviceName0Box;
            public TextBox DeviceName1Box;
        }

        private VideoSettings _working;
        private readonly string _currentTabKey;
        private string _selectedTabKey;
        private bool _loading = true;
        private readonly List<TextBox> _cellBoxes = new List<TextBox>();
        private readonly List<TextBox> _cellNameBoxes = new List<TextBox>();
        private readonly List<SegmentRow> _segmentRows = new List<SegmentRow>();

        public VideoSettings ResultSettings { get; private set; }
        public bool Applied { get; private set; }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            OperationHelp.Show("settings", this);
        }

        public SettingsWindow(VideoSettings currentSettings, string currentTabKey)
        {
            InitializeComponent();
            _working = (currentSettings ?? VideoSettings.CreateDefault()).Clone();
            _currentTabKey = currentTabKey ?? _working.DefaultTab;
            LoadUi();
            _loading = false;
        }

        private void LoadUi()
        {
            _loading = true;
            try
            {
                ProjectNameBox.Text = _working.ProjectName;
                TabCountBox.Text = _working.Tabs.Count.ToString(CultureInfo.InvariantCulture);
                var current = _working.FindTab(_currentTabKey) ?? _working.Tabs[0];
                _selectedTabKey = current.Key;
                RefreshTabSelectors(current.Key);
                LayoutModeCombo.ItemsSource = VideoLayoutEngine.GetLayoutOptions().Select(o => o.Value).ToList();

                LayoutModeCombo.SelectedItem = VideoLayoutEngine.GetLayoutDisplayName(_working.LayoutMode);

                CustomRowsBox.Text = _working.CustomRows.ToString(CultureInfo.InvariantCulture);
                CustomColsBox.Text = _working.CustomColumns.ToString(CultureInfo.InvariantCulture);
                MainRowBox.Text = _working.MainVideoRow.ToString(CultureInfo.InvariantCulture);
                MainColBox.Text = _working.MainVideoColumn.ToString(CultureInfo.InvariantCulture);
                MainRowSpanBox.Text = _working.MainVideoRowSpan.ToString(CultureInfo.InvariantCulture);
                MainColSpanBox.Text = _working.MainVideoColumnSpan.ToString(CultureInfo.InvariantCulture);

                EnableSegmentCheck.IsChecked = _working.EnableSegmentDynamicStreams;
                TotalLengthBox.Text = _working.TotalLengthMeters.ToString(CultureInfo.InvariantCulture);
                SegmentLengthBox.Text = _working.SegmentLengthMeters.ToString(CultureInfo.InvariantCulture);

                DynamicStartBox.Text = _working.DynamicStartAddress;
                DynamicEndBox.Text = _working.DynamicEndAddress;
                DynamicTemplateBox.Text = _working.DynamicUrlTemplate;
                BusinessLinkageCheck.IsChecked = _working.EnableBusinessDynamicLinkage;

                NetworkCachingBox.Text = _working.NetworkCaching.ToString(CultureInfo.InvariantCulture);
                RtspTcpCheck.IsChecked = _working.RtspOverTcp;
                HardwareDecodeCheck.IsChecked = _working.HardwareDecoding;

                TabHeaderBox.Text = current.Header;
                UpdateCustomEnabled();
                RebuildCellRows();
                RebuildSegmentRows();
            }
            finally
            {
                _loading = false;
            }
        }

        /// <summary>按当前 Tab 列表刷新下拉框，按 Key 定位选中项（避免名称重复或改名后丢失选择）</summary>
        private void RefreshTabSelectors(string keepTabKey)
        {
            var headers = _working.Tabs.Select(t => t.Header).ToList();
            TabSelector.ItemsSource = headers;
            DefaultTabCombo.ItemsSource = headers;

            var selectedIndex = _working.Tabs.FindIndex(t => t.Key == keepTabKey);
            if (selectedIndex < 0) selectedIndex = 0;
            _selectedTabKey = _working.Tabs[selectedIndex].Key;
            TabSelector.SelectedIndex = selectedIndex;
            TabHeaderBox.Text = _working.Tabs[selectedIndex].Header;

            var defaultIndex = _working.Tabs.FindIndex(t => t.Key == _working.DefaultTab);
            DefaultTabCombo.SelectedIndex = defaultIndex >= 0 ? defaultIndex : 0;
            TabCountBox.Text = _working.Tabs.Count.ToString(CultureInfo.InvariantCulture);
        }

        private VideoLayoutMode SelectedLayoutMode()
        {
            var options = VideoLayoutEngine.GetLayoutOptions();
            int index = LayoutModeCombo.SelectedIndex;
            return index >= 0 && index < options.Count ? options[index].Key : VideoLayoutMode.Default;
        }

        private void UpdateCustomEnabled()
        {
            bool isCustom = SelectedLayoutMode() == VideoLayoutMode.Custom;
            CustomRowsBox.IsEnabled = isCustom;
            CustomColsBox.IsEnabled = isCustom;
            MainRowBox.IsEnabled = isCustom;
            MainColBox.IsEnabled = isCustom;
            MainRowSpanBox.IsEnabled = isCustom;
            MainColSpanBox.IsEnabled = isCustom;
        }

        private static TextBlock MakeLabel(string text, bool muted = false)
        {
            return new TextBlock
            {
                Text = text,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 2, 2, 2),
                Foreground = muted ? new SolidColorBrush(Color.FromRgb(0xA0, 0xA0, 0xB0)) : Brushes.White
            };
        }

        private static TextBox MakeBox(string text, bool enabled = true)
        {
            return new TextBox
            {
                Text = text ?? string.Empty,
                IsEnabled = enabled,
                VerticalAlignment = VerticalAlignment.Center,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12
            };
        }

        private void RebuildCellRows()
        {
            if (!_loading) CommitCellRows();
            var spec = VideoLayoutEngine.Build(_working);
            var tab = _working.FindTab(SelectedTabKey());
            CellCountTitle.Text = string.Format("共 {0} 条", spec.VideoCount);
            CellRowsPanel.Children.Clear();
            _cellBoxes.Clear();
            _cellNameBoxes.Clear();

            bool segmentMode = EnableSegmentCheck.IsChecked == true;
            for (int i = 0; i < spec.VideoCount; i++)
            {
                var row = new Grid { Margin = new Thickness(2, 2, 2, 2) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });

                var indexLabel = MakeLabel((i + 1).ToString(CultureInfo.InvariantCulture));
                Grid.SetColumn(indexLabel, 0);
                row.Children.Add(indexLabel);

                bool isDynamicCell = segmentMode && i >= spec.VideoCount - 2;
                var nameBox = MakeBox(
                    isDynamicCell ? "由下方分段配置决定" : tab?.CellNames.ElementAtOrDefault(i),
                    !isDynamicCell);
                if (isDynamicCell)
                {
                    nameBox.Foreground = new SolidColorBrush(Color.FromRgb(0x80, 0x90, 0xA8));
                }
                Grid.SetColumn(nameBox, 1);
                row.Children.Add(nameBox);
                _cellNameBoxes.Add(nameBox);

                var textBox = MakeBox(
                    isDynamicCell ? "由下方分段动态流配置决定" : tab?.CellUrls.ElementAtOrDefault(i),
                    !isDynamicCell);
                if (isDynamicCell)
                {
                    textBox.Foreground = new SolidColorBrush(Color.FromRgb(0x80, 0x90, 0xA8));
                    ToolTipService.SetToolTip(textBox, "已启用分段动态流，最后 2 个宫格按米数区间自动切换地址");
                }
                Grid.SetColumn(textBox, 2);
                row.Children.Add(textBox);
                _cellBoxes.Add(textBox);

                var tag = i == 0 ? "主画面" : (isDynamicCell ? "分段动态" : string.Empty);
                var tagLabel = MakeLabel(tag, true);
                Grid.SetColumn(tagLabel, 3);
                row.Children.Add(tagLabel);

                CellRowsPanel.Children.Add(row);
            }
        }

        private void CommitCellRows()
        {
            if (_loading || _cellBoxes.Count == 0) return;
            var tab = _working.FindTab(SelectedTabKey());
            if (tab == null) return;
            var spec = VideoLayoutEngine.Build(_working);
            while (tab.CellUrls.Count < spec.VideoCount) tab.CellUrls.Add(string.Empty);
            if (tab.CellNames == null) tab.CellNames = new List<string>();
            while (tab.CellNames.Count < spec.VideoCount) tab.CellNames.Add(string.Empty);
            for (int i = 0; i < _cellBoxes.Count && i < tab.CellUrls.Count; i++)
            {
                if (!_cellBoxes[i].IsEnabled) continue;
                tab.CellUrls[i] = (_cellBoxes[i].Text ?? string.Empty).Trim();
                var name = (_cellNameBoxes.ElementAtOrDefault(i)?.Text ?? string.Empty).Trim();
                tab.CellNames[i] = string.IsNullOrWhiteSpace(name)
                    ? VideoSettings.DeriveCameraName(tab.Key, i, tab.CellUrls[i])
                    : name;
            }
        }

        private void RebuildSegmentRows()
        {
            if (!_loading) CommitSegmentRows();
            SegmentRowsPanel.Children.Clear();
            _segmentRows.Clear();

            for (int i = 0; i < _working.DynamicSegments.Count; i++)
            {
                var seg = _working.DynamicSegments[i];
                var row = new Grid { Margin = new Thickness(2, 4, 2, 4) };
                row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(42) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });

                var nameBox = MakeBox(seg.Name);
                Grid.SetColumn(nameBox, 1);
                row.Children.Add(nameBox);

                var startBox = MakeBox(seg.StartMeters.ToString(CultureInfo.InvariantCulture));
                Grid.SetColumn(startBox, 2);
                row.Children.Add(startBox);

                var tilde = MakeLabel("~", true);
                Grid.SetColumn(tilde, 3);
                row.Children.Add(tilde);

                var endBox = MakeBox(seg.EndMeters.ToString(CultureInfo.InvariantCulture));
                Grid.SetColumn(endBox, 4);
                row.Children.Add(endBox);

                var meter = MakeLabel("米", true);
                Grid.SetColumn(meter, 5);
                row.Children.Add(meter);

                var deleteButton = new Button
                {
                    Content = "删除",
                    Tag = i,
                    FontSize = 11,
                    Padding = new Thickness(4, 2, 4, 2)
                };
                deleteButton.Click += DeleteSegmentButton_Click;
                Grid.SetColumn(deleteButton, 8);
                row.Children.Add(deleteButton);

                var url0Label = MakeLabel("1:", true);
                Grid.SetColumn(url0Label, 0);
                Grid.SetRow(url0Label, 1);
                row.Children.Add(url0Label);
                var deviceName0Box = MakeBox(seg.Names.ElementAtOrDefault(0));
                Grid.SetColumn(deviceName0Box, 6);
                Grid.SetRow(deviceName0Box, 1);
                row.Children.Add(deviceName0Box);
                var url0Box = MakeBox(seg.Urls.ElementAtOrDefault(0));
                Grid.SetColumn(url0Box, 7);
                Grid.SetRow(url0Box, 1);
                row.Children.Add(url0Box);

                var url1Label = MakeLabel("2:", true);
                Grid.SetColumn(url1Label, 0);
                Grid.SetRow(url1Label, 2);
                row.Children.Add(url1Label);
                var deviceName1Box = MakeBox(seg.Names.ElementAtOrDefault(1));
                Grid.SetColumn(deviceName1Box, 6);
                Grid.SetRow(deviceName1Box, 2);
                row.Children.Add(deviceName1Box);
                var url1Box = MakeBox(seg.Urls.ElementAtOrDefault(1));
                Grid.SetColumn(url1Box, 7);
                Grid.SetRow(url1Box, 2);
                row.Children.Add(url1Box);

                SegmentRowsPanel.Children.Add(row);
                _segmentRows.Add(new SegmentRow
                {
                    NameBox = nameBox,
                    StartBox = startBox,
                    EndBox = endBox,
                    Url0Box = url0Box,
                    Url1Box = url1Box,
                    DeviceName0Box = deviceName0Box,
                    DeviceName1Box = deviceName1Box
                });
            }
        }

        private void CommitSegmentRows()
        {
            if (_loading) return;
            for (int i = 0; i < _segmentRows.Count && i < _working.DynamicSegments.Count; i++)
            {
                var row = _segmentRows[i];
                var seg = _working.DynamicSegments[i];
                seg.Name = (row.NameBox.Text ?? string.Empty).Trim();
                double start, end;
                if (double.TryParse(row.StartBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out start))
                    seg.StartMeters = start;
                if (double.TryParse(row.EndBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out end))
                    seg.EndMeters = end;
                seg.Urls = new List<string>
                {
                    (row.Url0Box.Text ?? string.Empty).Trim(),
                    (row.Url1Box.Text ?? string.Empty).Trim()
                };
                seg.Names = new List<string>
                {
                    (row.DeviceName0Box.Text ?? string.Empty).Trim(),
                    (row.DeviceName1Box.Text ?? string.Empty).Trim()
                };
            }
        }

        private string SelectedTabKey()
        {
            var index = TabSelector.SelectedIndex;
            if (index >= 0 && index < _working.Tabs.Count)
            {
                _selectedTabKey = _working.Tabs[index].Key;
            }
            return _selectedTabKey ?? _working.Tabs[0].Key;
        }

        private void TabSelector_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (_loading) return;
            var key = SelectedTabKey();
            var tab = _working.FindTab(key);
            if (tab != null) TabHeaderBox.Text = tab.Header;
            RebuildCellRows();
        }

        private void RenameTabButton_Click(object sender, RoutedEventArgs e)
        {
            var key = SelectedTabKey();
            var tab = _working.FindTab(key);
            if (tab == null) return;
            CommitCellRows();
            var header = (TabHeaderBox.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(header))
            {
                MessageBox.Show("Tab 名称不能为空。", "配置校验", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            tab.Header = header;
            RefreshTabSelectors(key);
            RebuildCellRows();
        }

        private void ApplyTabCountButton_Click(object sender, RoutedEventArgs e)
        {
            int count;
            if (!int.TryParse(TabCountBox.Text, out count) || count < 1 || count > VideoSettings.MaxTabCount)
            {
                MessageBox.Show("Tab 页面数量需为 1 ~ " + VideoSettings.MaxTabCount + " 之间的整数。",
                    "配置校验", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            CommitCellRows();
            var currentKey = SelectedTabKey();
            var currentTab = _working.FindTab(currentKey);
            if (currentTab != null)
            {
                var header = (TabHeaderBox.Text ?? string.Empty).Trim();
                if (!string.IsNullOrWhiteSpace(header)) currentTab.Header = header;
            }

            _working.SetTabCount(count);
            var keepKey = _working.FindTab(currentKey) != null ? currentKey : _working.DefaultTab;
            RefreshTabSelectors(keepKey);
            RebuildCellRows();
        }

        private void LayoutModeCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            UpdateCustomEnabled();
            if (_loading) return;
            CommitCellRows();
            _working.LayoutMode = SelectedLayoutMode();
            ParseCustomFields();
            RebuildCellRows();
        }

        private void EnableSegmentCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            CommitCellRows();
            _working.EnableSegmentDynamicStreams = EnableSegmentCheck.IsChecked == true;
            RebuildCellRows();
        }

        private void UseCurrentTabButton_Click(object sender, RoutedEventArgs e)
        {
            var index = _working.Tabs.FindIndex(t => t.Key == _currentTabKey);
            if (index >= 0) DefaultTabCombo.SelectedIndex = index;
        }

        private void ParseCustomFields()
        {
            int rows, cols, mainRow, mainCol, rowSpan, colSpan;
            if (!int.TryParse(CustomRowsBox.Text, out rows) || !int.TryParse(CustomColsBox.Text, out cols) ||
                !int.TryParse(MainRowBox.Text, out mainRow) || !int.TryParse(MainColBox.Text, out mainCol) ||
                !int.TryParse(MainRowSpanBox.Text, out rowSpan) || !int.TryParse(MainColSpanBox.Text, out colSpan))
            {
                return;
            }
            _working.CustomRows = Math.Max(1, Math.Min(8, rows));
            _working.CustomColumns = Math.Max(1, Math.Min(8, cols));
            _working.MainVideoRow = Math.Max(0, Math.Min(_working.CustomRows - 1, mainRow));
            _working.MainVideoColumn = Math.Max(0, Math.Min(_working.CustomColumns - 1, mainCol));
            _working.MainVideoRowSpan = Math.Max(1, Math.Min(_working.CustomRows - _working.MainVideoRow, rowSpan));
            _working.MainVideoColumnSpan = Math.Max(1, Math.Min(_working.CustomColumns - _working.MainVideoColumn, colSpan));
        }

        private bool ParseSegmentLengths()
        {
            double total, segment;
            if (!double.TryParse(TotalLengthBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out total) ||
                !double.TryParse(SegmentLengthBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out segment) ||
                total <= 0 || segment <= 0)
            {
                MessageBox.Show("总长度与每段长度必须为大于 0 的数字（米）。", "配置校验", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            _working.TotalLengthMeters = Math.Max(1, Math.Min(10000, total));
            _working.SegmentLengthMeters = Math.Max(1, Math.Min(_working.TotalLengthMeters, segment));
            return true;
        }

        private void GenerateSegmentsButton_Click(object sender, RoutedEventArgs e)
        {
            CommitSegmentRows();
            if (!ParseSegmentLengths()) return;
            _working.GenerateSegments(true);
            RebuildSegmentRows();
        }

        private void AddSegmentButton_Click(object sender, RoutedEventArgs e)
        {
            CommitSegmentRows();
            if (!ParseSegmentLengths()) return;
            var lastEnd = _working.DynamicSegments.Count > 0
                ? _working.DynamicSegments.Max(s => s.EndMeters)
                : 0;
            var newEnd = lastEnd + _working.SegmentLengthMeters;
            if (newEnd > _working.TotalLengthMeters)
            {
                _working.TotalLengthMeters = newEnd;
                TotalLengthBox.Text = _working.TotalLengthMeters.ToString(CultureInfo.InvariantCulture);
            }
            _working.DynamicSegments.Add(new VideoDynamicSegment
            {
                Name = "2-" + (_working.DynamicSegments.Count + 1),
                StartMeters = lastEnd,
                EndMeters = newEnd,
                Urls = new List<string> { string.Empty, string.Empty }
            });
            RebuildSegmentRows();
        }

        private void DeleteSegmentButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null || !(button.Tag is int)) return;
            int index = (int)button.Tag;
            CommitSegmentRows();
            if (index < 0 || index >= _working.DynamicSegments.Count) return;
            _working.DynamicSegments.RemoveAt(index);
            for (int i = 0; i < _working.DynamicSegments.Count; i++)
            {
                _working.DynamicSegments[i].Name = "2-" + (i + 1);
            }
            RebuildSegmentRows();
        }

        private bool CommitGeneralFields()
        {
            CommitCellRows();
            CommitSegmentRows();

            var projectName = (ProjectNameBox.Text ?? string.Empty).Trim();
            _working.ProjectName = string.IsNullOrWhiteSpace(projectName)
                ? VideoSettings.DefaultProjectName : projectName;

            var currentTab = _working.FindTab(SelectedTabKey());
            var tabHeader = (TabHeaderBox.Text ?? string.Empty).Trim();
            if (currentTab != null && !string.IsNullOrWhiteSpace(tabHeader)) currentTab.Header = tabHeader;

            var defaultIndex = DefaultTabCombo.SelectedIndex;
            var defaultKey = defaultIndex >= 0 && defaultIndex < _working.Tabs.Count
                ? _working.Tabs[defaultIndex].Key
                : _working.DefaultTab;

            // 直接在数量框修改并点「应用」时同样生效，无需先点「生成 Tab 页面」
            int requestedTabCount;
            if (int.TryParse(TabCountBox.Text, out requestedTabCount) &&
                requestedTabCount >= 1 && requestedTabCount <= VideoSettings.MaxTabCount &&
                requestedTabCount != _working.Tabs.Count)
            {
                _working.SetTabCount(requestedTabCount);
                var keptIndex = _working.Tabs.FindIndex(t => t.Key == defaultKey);
                DefaultTabCombo.SelectedIndex = keptIndex >= 0 ? keptIndex : 0;
            }

            _working.DefaultTab = defaultKey != null && _working.Tabs.Any(t => t.Key == defaultKey)
                ? defaultKey
                : _working.Tabs[0].Key;

            _working.LayoutMode = SelectedLayoutMode();
            ParseCustomFields();
            if (!ParseSegmentLengths()) return false;

            _working.EnableSegmentDynamicStreams = EnableSegmentCheck.IsChecked == true;
            _working.DynamicStartAddress = (DynamicStartBox.Text ?? string.Empty).Trim();
            _working.DynamicEndAddress = (DynamicEndBox.Text ?? string.Empty).Trim();
            _working.DynamicUrlTemplate = (DynamicTemplateBox.Text ?? string.Empty).Trim();
            _working.EnableBusinessDynamicLinkage = BusinessLinkageCheck.IsChecked == true;

            int caching;
            if (!int.TryParse(NetworkCachingBox.Text, out caching) || caching < 0 || caching > 3000)
            {
                MessageBox.Show("网络缓存需为 0 ~ 3000 之间的整数（毫秒）。", "配置校验", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            _working.NetworkCaching = caching;
            _working.RtspOverTcp = RtspTcpCheck.IsChecked == true;
            _working.HardwareDecoding = HardwareDecodeCheck.IsChecked == true;
            return true;
        }

        private void FillLocalTest(bool allTabs)
        {
            CommitGeneralFields();
            FillWithTestUrls(_working, allTabs ? null : SelectedTabKey(), false);
            LoadUi();
        }

        /// <summary>
        /// 将本地测试视频或公共 RTSP 测试地址写入每个宫格与全部分段（不依赖现场摄像头服务器）
        /// </summary>
        public static void FillWithTestUrls(VideoSettings settings, string tabKeyOrNull, bool useRtsp)
        {
            var urls = useRtsp
                ? settings.TestStreamUrls.Where(u => !string.IsNullOrWhiteSpace(u) &&
                    u.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase)).ToList()
                : TestMediaGenerator.EnsureTestUrls();
            if (urls.Count == 0) return;

            var spec = VideoLayoutEngine.Build(settings);
            Func<int, string> pick = i => urls[((i % urls.Count) + urls.Count) % urls.Count];

            var targets = string.IsNullOrEmpty(tabKeyOrNull)
                ? settings.Tabs
                : settings.Tabs.Where(t => t.Key == tabKeyOrNull).ToList();
            foreach (var tab in targets)
            {
                tab.CellUrls = new List<string>();
                tab.CellNames = new List<string>();
                for (int i = 0; i < spec.VideoCount; i++)
                {
                    tab.CellUrls.Add(pick(i));
                    tab.CellNames.Add("测试画面" + (i + 1));
                }
                tab.DynamicStartAddress = string.Empty;
                tab.DynamicEndAddress = string.Empty;
            }

            // 分段动态流每段 2 条地址，逐段轮换测试流
            if (settings.DynamicSegments != null)
            {
                for (int i = 0; i < settings.DynamicSegments.Count; i++)
                {
                    settings.DynamicSegments[i].Urls = new List<string>
                    {
                        pick(i * 2),
                        pick(i * 2 + 1)
                    };
                }
            }
            settings.EnableSegmentDynamicStreams = true;
            settings.DynamicStartAddress = pick(0);
            settings.DynamicEndAddress = pick(1);
            settings.EnableBusinessDynamicLinkage = false;
        }

        private void FillLocalTestCurrentButton_Click(object sender, RoutedEventArgs e)
        {
            FillLocalTest(false);
        }

        private void FillLocalTestAllButton_Click(object sender, RoutedEventArgs e)
        {
            FillLocalTest(true);
        }

        private void FillRtspTestButton_Click(object sender, RoutedEventArgs e)
        {
            CommitGeneralFields();
            FillWithTestUrls(_working, SelectedTabKey(), true);
            LoadUi();
        }

        private void RestoreDefaultsButton_Click(object sender, RoutedEventArgs e)
        {
            _working = VideoSettings.CreateDefault();
            LoadUi();
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            if (!CommitGeneralFields()) return;
            _working.Normalize();
            _working.Save();
            ResultSettings = _working;
            Applied = true;
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
