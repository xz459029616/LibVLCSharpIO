using System;
using System.Collections.Generic;
using System.Linq;

namespace LibVLCSharpLg.common
{
    /// <summary>
    /// 宫格布局计算结果（纯计算，便于自测）
    /// </summary>
    public class VideoLayoutSpec
    {
        public int Rows { get; set; }
        public int Columns { get; set; }
        public int MainRow { get; set; }
        public int MainColumn { get; set; }
        public int MainRowSpan { get; set; }
        public int MainColumnSpan { get; set; }

        /// <summary>主视频占用的单元格序号集合</summary>
        public List<int> MainCells { get; set; } = new List<int>();

        /// <summary>副视频按 row-major 填入的单元格序号集合</summary>
        public List<int> SubCells { get; set; } = new List<int>();

        /// <summary>没有视频源的单元格序号集合（显示占位符）</summary>
        public List<int> PlaceholderCells { get; set; } = new List<int>();

        public int TotalCells { get { return Rows * Columns; } }
        public int VideoCount { get { return 1 + SubCells.Count; } }
    }

    /// <summary>
    /// 根据设置解析宫格布局与每个槽位的流地址
    /// </summary>
    public static class VideoLayoutEngine
    {
        /// <summary>所有可选择的宫格模式及显示名称</summary>
        public static List<KeyValuePair<VideoLayoutMode, string>> GetLayoutOptions()
        {
            return new List<KeyValuePair<VideoLayoutMode, string>>
            {
                new KeyValuePair<VideoLayoutMode, string>(VideoLayoutMode.Default, "默认 13 宫格（4×4，主画面 2×2）"),
                new KeyValuePair<VideoLayoutMode, string>(VideoLayoutMode.Grid4, "传统 4 宫格（2×2）"),
                new KeyValuePair<VideoLayoutMode, string>(VideoLayoutMode.Grid6, "传统 6 宫格（2×3）"),
                new KeyValuePair<VideoLayoutMode, string>(VideoLayoutMode.Grid8, "传统 8 宫格（2×4）"),
                new KeyValuePair<VideoLayoutMode, string>(VideoLayoutMode.Grid9, "传统 9 宫格（3×3）"),
                new KeyValuePair<VideoLayoutMode, string>(VideoLayoutMode.Grid12, "传统 12 宫格（3×4）"),
                new KeyValuePair<VideoLayoutMode, string>(VideoLayoutMode.Grid16, "传统 16 宫格（4×4）"),
                new KeyValuePair<VideoLayoutMode, string>(VideoLayoutMode.Grid25, "传统 25 宫格（5×5）"),
                new KeyValuePair<VideoLayoutMode, string>(VideoLayoutMode.Custom, "自定义宫格")
            };
        }

        public static string GetLayoutDisplayName(VideoLayoutMode mode)
        {
            var option = GetLayoutOptions().FirstOrDefault(o => o.Key == mode);
            return option.Value ?? "默认 13 宫格";
        }

        public static VideoLayoutSpec Build(VideoSettings settings, bool normalize = true)
        {
            if (normalize) settings.Normalize();
            int rows, cols, mainRow, mainCol, rowSpan, colSpan;
            switch (settings.LayoutMode)
            {
                case VideoLayoutMode.Grid4:
                    rows = 2; cols = 2; mainRow = 0; mainCol = 0; rowSpan = 1; colSpan = 1;
                    break;
                case VideoLayoutMode.Grid6:
                    rows = 2; cols = 3; mainRow = 0; mainCol = 0; rowSpan = 1; colSpan = 1;
                    break;
                case VideoLayoutMode.Grid8:
                    rows = 2; cols = 4; mainRow = 0; mainCol = 0; rowSpan = 1; colSpan = 1;
                    break;
                case VideoLayoutMode.Grid9:
                    rows = 3; cols = 3; mainRow = 0; mainCol = 0; rowSpan = 1; colSpan = 1;
                    break;
                case VideoLayoutMode.Grid12:
                    rows = 3; cols = 4; mainRow = 0; mainCol = 0; rowSpan = 1; colSpan = 1;
                    break;
                case VideoLayoutMode.Grid16:
                    rows = 4; cols = 4; mainRow = 0; mainCol = 0; rowSpan = 1; colSpan = 1;
                    break;
                case VideoLayoutMode.Grid25:
                    rows = 5; cols = 5; mainRow = 0; mainCol = 0; rowSpan = 1; colSpan = 1;
                    break;
                case VideoLayoutMode.Custom:
                    rows = settings.CustomRows;
                    cols = settings.CustomColumns;
                    mainRow = settings.MainVideoRow;
                    mainCol = settings.MainVideoColumn;
                    rowSpan = settings.MainVideoRowSpan;
                    colSpan = settings.MainVideoColumnSpan;
                    break;
                default:
                    // 默认 13 宫格：4x4 网格，主画面跨 2x2 并位于中部
                    rows = 4; cols = 4;
                    mainRow = 1; mainCol = 1; rowSpan = 2; colSpan = 2;
                    break;
            }

            mainRow = Clamp(mainRow, 0, rows - 1);
            mainCol = Clamp(mainCol, 0, cols - 1);
            rowSpan = Clamp(rowSpan, 1, rows - mainRow);
            colSpan = Clamp(colSpan, 1, cols - mainCol);

            var spec = new VideoLayoutSpec
            {
                Rows = rows,
                Columns = cols,
                MainRow = mainRow,
                MainColumn = mainCol,
                MainRowSpan = rowSpan,
                MainColumnSpan = colSpan
            };

            for (int r = mainRow; r < mainRow + rowSpan; r++)
            {
                for (int c = mainCol; c < mainCol + colSpan; c++)
                {
                    spec.MainCells.Add(r * cols + c);
                }
            }

            var occupied = new HashSet<int>(spec.MainCells);
            for (int cell = 0; cell < rows * cols; cell++)
            {
                if (!occupied.Contains(cell))
                {
                    spec.SubCells.Add(cell);
                }
            }

            return spec;
        }

        /// <summary>
        /// 解析某一 Tab 的全部视频地址（逐条对应每个宫格）。
        /// 启用分段动态流时，最后 2 个宫格自动替换为当前米数区间对应的 2 条动态 RTSP 地址；
        /// positionMeters &lt; 0 时回退到兼容的动态开始/结束地址。
        /// </summary>
        public static List<string> ResolveTabUrls(VideoSettings settings, string tabKey, double positionMeters = -1)
        {
            var tab = settings.FindTab(tabKey);
            var spec = Build(settings);
            var result = new List<string>();
            if (tab == null) return result;

            var cellUrls = tab.CellUrls ?? new List<string>();
            for (int i = 0; i < spec.VideoCount; i++)
            {
                result.Add(settings.ResolveAddress(cellUrls.ElementAtOrDefault(i)));
            }

            if (settings.EnableSegmentDynamicStreams && result.Count >= 2)
            {
                var dynamicUrls = positionMeters >= 0
                    ? settings.ResolveSegmentUrls(positionMeters)
                    : new List<string>
                    {
                        settings.ResolveDynamicUrl(0, tab),
                        settings.ResolveDynamicUrl(1, tab)
                    };
                result[result.Count - 2] = dynamicUrls[0];
                result[result.Count - 1] = dynamicUrls[1];
            }
            return result;
        }

        /// <summary>最后 2 路动态视频在 VideoItems 中的索引（0 号为主视频）</summary>
        public static List<int> GetDynamicItemIndexes(VideoSettings settings)
        {
            var spec = Build(settings);
            if (spec.SubCells.Count < 2) return new List<int>();
            return new List<int> { spec.SubCells.Count - 1, spec.SubCells.Count };
        }

        private static int Clamp(int value, int min, int max)
        {
            if (max < min) return min;
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
