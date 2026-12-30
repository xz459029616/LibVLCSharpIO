using LibVLCSharpLg.common;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LibVLCSharpLg
{
    /// <summary>操作说明弹窗：集中展示主界面、设置与中控平台的新增功能使用方法</summary>
    public partial class HelpWindow : Window
    {
        public HelpWindow(string sectionKey = null)
        {
            InitializeComponent();
            BuildSections();
            SelectSection(sectionKey);
        }

        public void SelectSection(string sectionKey)
        {
            if (string.IsNullOrWhiteSpace(sectionKey))
            {
                HelpTabs.SelectedIndex = 0;
                return;
            }
            foreach (TabItem item in HelpTabs.Items)
            {
                if (string.Equals(item.Tag as string, sectionKey, System.StringComparison.OrdinalIgnoreCase))
                {
                    HelpTabs.SelectedItem = item;
                    return;
                }
            }
            HelpTabs.SelectedIndex = 0;
        }

        private void BuildSections()
        {
            HelpTabs.Items.Clear();
            foreach (var section in OperationHelp.Sections)
            {
                var panel = new StackPanel { Margin = new Thickness(14, 12, 14, 16) };
                foreach (var block in section.Blocks)
                {
                    if (!string.IsNullOrWhiteSpace(block.Heading))
                    {
                        panel.Children.Add(new TextBlock
                        {
                            Text = block.Heading,
                            FontSize = 14,
                            FontWeight = FontWeights.Bold,
                            Foreground = new SolidColorBrush(Color.FromRgb(156, 196, 255)),
                            Margin = new Thickness(0, 10, 0, 6)
                        });
                    }
                    foreach (var line in block.Lines)
                    {
                        panel.Children.Add(new TextBlock
                        {
                            Text = line,
                            Foreground = new SolidColorBrush(Color.FromRgb(238, 238, 242)),
                            TextWrapping = TextWrapping.Wrap,
                            LineHeight = 21,
                            Margin = new Thickness(4, 0, 4, 5)
                        });
                    }
                }

                var tab = new TabItem
                {
                    Header = section.Title,
                    Tag = section.Key,
                    Content = new ScrollViewer
                    {
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                        Content = panel
                    }
                };
                HelpTabs.Items.Add(tab);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
