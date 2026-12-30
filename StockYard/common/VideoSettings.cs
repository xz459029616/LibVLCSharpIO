using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace LibVLCSharpLg.common
{
    /// <summary>
    /// 宫格布局模式（Default 为原版默认 13 宫格，其余均为传统等分宫格）
    /// </summary>
    public enum VideoLayoutMode
    {
        /// <summary>默认 13 宫格：4x4 网格，主画面跨 2x2 居中，共 1 + 12 = 13 路视频</summary>
        Default = 0,
        /// <summary>传统 4 宫格：2x2</summary>
        Grid4 = 1,
        /// <summary>传统 6 宫格：2x3</summary>
        Grid6 = 2,
        /// <summary>传统 8 宫格：2x4</summary>
        Grid8 = 3,
        /// <summary>传统 9 宫格：3x3</summary>
        Grid9 = 4,
        /// <summary>传统 12 宫格：3x4</summary>
        Grid12 = 5,
        /// <summary>传统 16 宫格：4x4</summary>
        Grid16 = 6,
        /// <summary>传统 25 宫格：5x5</summary>
        Grid25 = 7,
        /// <summary>自定义宫格：自定义行列与主画面跨度</summary>
        Custom = 8
    }

    /// <summary>
    /// 单个 Tab 页的流地址配置：每个宫格一条独立地址（按 row-major 顺序）
    /// </summary>
    public class VideoTabSettings
    {
        [XmlAttribute("Key")]
        public string Key { get; set; }

        [XmlAttribute("Header")]
        public string Header { get; set; }

        /// <summary>逐条宫格地址，索引 0 为首个（主）画面</summary>
        [XmlArray("CellUrls")]
        [XmlArrayItem("Url")]
        public List<string> CellUrls { get; set; } = new List<string>();

        /// <summary>与 CellUrls 一一对应的设备名称（索引相同），供中控平台等模块通用引用</summary>
        [XmlArray("CellNames")]
        [XmlArrayItem("Name")]
        public List<string> CellNames { get; set; } = new List<string>();

        /// <summary>兼容旧版配置：主画面地址，迁移到 CellUrls 后清空</summary>
        public string MainUrl { get; set; }

        /// <summary>兼容旧版配置：副画面地址列表，迁移到 CellUrls 后清空</summary>
        [XmlArray("FixedUrls")]
        [XmlArrayItem("Url")]
        public List<string> FixedUrls { get; set; }

        /// <summary>兼容旧版：单 Tab 动态开始地址覆盖（可选）</summary>
        public string DynamicStartAddress { get; set; }

        /// <summary>兼容旧版：单 Tab 动态结束地址覆盖（可选）</summary>
        public string DynamicEndAddress { get; set; }
    }

    /// <summary>
    /// 一段米数区间对应的最后 2 路固定动态 RTSP 地址
    /// 例如：2-1 / 0-100米 / Url[0]、Url[1]
    /// </summary>
    public class VideoDynamicSegment
    {
        [XmlAttribute("Name")]
        public string Name { get; set; }

        [XmlAttribute("StartMeters")]
        public double StartMeters { get; set; }

        [XmlAttribute("EndMeters")]
        public double EndMeters { get; set; }

        [XmlArray("Urls")]
        [XmlArrayItem("Url")]
        public List<string> Urls { get; set; } = new List<string>();

        /// <summary>与 Urls 一一对应的设备名称（每段 2 条）</summary>
        [XmlArray("Names")]
        [XmlArrayItem("Name")]
        public List<string> Names { get; set; } = new List<string>();

        [XmlIgnore]
        public string RangeText
        {
            get { return string.Format("{0}-{1}米", StartMeters, EndMeters); }
        }
    }

    /// <summary>设置中「设备名称 ↔ 流媒体地址」一一对应的摄像头条目（按当前大机 Tab 动态解析）</summary>
    public class VideoCameraEntry
    {
        public string TabKey { get; set; }
        public int CellIndex { get; set; }
        public string DeviceName { get; set; }
        public string StreamUrl { get; set; }
        public string Source { get; set; }
    }

    /// <summary>
    /// 视频联动持久化配置。应用后立即生效，重启后自动加载，无需重新配置。
    /// </summary>
    [XmlRoot("VideoSettings")]
    public class VideoSettings
    {
        public const string FileName = "VideoSettings.xml";
        /// <summary>随程序部署的下一项目默认模板；存在时优先于内置的现场地址</summary>
        public const string TemplateFileName = "VideoSettings.default.xml";
        /// <summary>主窗口默认项目名称，可在设置中修改并持久化</summary>
        public const string DefaultProjectName = "涟钢料场视频监控";
        /// <summary>动态 Tab 数量上限</summary>
        public const int MaxTabCount = 32;

        /// <summary>主窗口显示的项目名称（设置中可修改，确认后长期沿用）</summary>
        public string ProjectName { get; set; } = DefaultProjectName;
        public const string DefaultDynamicTemplate =
            "rtsp://system:Admin%40123@10.30.31.13:9090/dss/monitor/param?cameraid=1000004%24{0}&substream=1";

        /// <summary>默认启动 Tab 的 Key，例如 DjSpZxDQ2</summary>
        public string DefaultTab { get; set; } = "DjSpZxDQ2";

        public VideoLayoutMode LayoutMode { get; set; } = VideoLayoutMode.Default;

        public int CustomRows { get; set; } = 4;
        public int CustomColumns { get; set; } = 4;
        public int MainVideoRow { get; set; } = 1;
        public int MainVideoColumn { get; set; } = 1;
        public int MainVideoRowSpan { get; set; } = 2;
        public int MainVideoColumnSpan { get; set; } = 2;

        /// <summary>最后 2 路启用分段动态流（按米数区间配置 2 条固定 RTSP 地址）</summary>
        public bool EnableSegmentDynamicStreams { get; set; } = true;

        /// <summary>料场总长度（米），例如 500</summary>
        public double TotalLengthMeters { get; set; } = 500;

        /// <summary>每段长度（米），例如 100，自动生成 2-1: 0-100、2-2: 100-200 ...</summary>
        public double SegmentLengthMeters { get; set; } = 100;

        /// <summary>按米数区间配置的最后 2 路动态流</summary>
        [XmlArray("DynamicSegments")]
        [XmlArrayItem("Segment")]
        public List<VideoDynamicSegment> DynamicSegments { get; set; } = new List<VideoDynamicSegment>();

        /// <summary>兼容旧版：最后 2 个动态流的开始地址（通道号或完整地址）</summary>
        public string DynamicStartAddress { get; set; } = "8";

        /// <summary>兼容旧版：最后 2 个动态流的结束地址（通道号或完整地址）</summary>
        public string DynamicEndAddress { get; set; } = "38";

        /// <summary>通道号动态流模板，{0} 为通道号</summary>
        public string DynamicUrlTemplate { get; set; } = DefaultDynamicTemplate;

        /// <summary>兼容旧版：业务联动产生摄像头通道号时是否钳制到开始~结束范围</summary>
        public bool EnableBusinessDynamicLinkage { get; set; } = true;

        public int NetworkCaching { get; set; } = 150;
        public bool RtspOverTcp { get; set; } = true;
        public bool HardwareDecoding { get; set; } = true;

        [XmlArray("Tabs")]
        [XmlArrayItem("Tab")]
        public List<VideoTabSettings> Tabs { get; set; } = new List<VideoTabSettings>();

        [XmlArray("TestStreams")]
        [XmlArrayItem("Url")]
        public List<string> TestStreamUrls { get; set; } = new List<string>();

        /// <summary>
        /// 获取配置文件路径：优先程序目录，只读时回退到本地应用数据目录
        /// </summary>
        public static string ResolveWritablePath()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var localPath = Path.Combine(baseDir, FileName);
            try
            {
                var probe = Path.Combine(baseDir, ".video_settings_probe");
                File.WriteAllText(probe, string.Empty);
                File.Delete(probe);
                return localPath;
            }
            catch (UnauthorizedAccessException)
            {
                return ResolveAppDataPath();
            }
            catch (IOException)
            {
                return ResolveAppDataPath();
            }
        }

        /// <summary>
        /// 用户数据目录配置：不随程序目录替换而丢失，保证下一项目修改的 RTSP 地址持久保留
        /// </summary>
        public static string ResolveAppDataPath()
        {
            var appData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LibVLCSharpIOT");
            Directory.CreateDirectory(appData);
            return Path.Combine(appData, FileName);
        }

        /// <summary>
        /// 加载配置：同时检查用户数据目录与程序目录，以较新的配置文件为准；
        /// 两者均不存在时按模板或内置现场地址创建并双份写盘
        /// </summary>
        public static VideoSettings Load()
        {
            var appDataPath = ResolveAppDataPath();
            var programPath = ResolveWritablePath();
            string chosen = null;
            DateTime chosenTime = DateTime.MinValue;

            foreach (var candidate in new[] { appDataPath, programPath })
            {
                try
                {
                    if (!File.Exists(candidate)) continue;
                    var stamp = File.GetLastWriteTimeUtc(candidate);
                    if (stamp > chosenTime)
                    {
                        chosenTime = stamp;
                        chosen = candidate;
                    }
                }
                catch { }
            }

            if (chosen == null)
            {
                var settings = CreateDefault();
                try { settings.Save(appDataPath); } catch { }
                try { settings.Save(programPath); } catch { }
                return settings;
            }

            var loaded = Load(chosen);
            // 用户数据目录尚无副本时补写一份，后续即使整体替换程序目录也不会丢失已配置的 RTSP 地址
            try
            {
                if (!File.Exists(appDataPath))
                {
                    loaded.Save(appDataPath);
                }
            }
            catch { }
            return loaded;
        }

        public static VideoSettings Load(string path)
        {
            var settings = CreateDefault();
            try
            {
                if (!File.Exists(path))
                {
                    settings.Save(path);
                    return settings;
                }

                var serializer = new XmlSerializer(typeof(VideoSettings));
                using (var reader = new StreamReader(path))
                {
                    var loaded = serializer.Deserialize(reader) as VideoSettings;
                    if (loaded != null)
                    {
                        settings = loaded;
                    }
                }
            }
            catch (Exception)
            {
                // 配置损坏时不阻塞启动，回退默认配置并重新写盘
                settings = CreateDefault();
                try { settings.Save(path); } catch { }
            }

            settings.Normalize();
            return settings;
        }

        /// <summary>
        /// 双份持久化：用户数据目录（跨程序目录替换保留）+ 程序目录（便于现场拷贝与查看）
        /// </summary>
        public void Save()
        {
            Exception lastError = null;
            foreach (var path in new[] { ResolveAppDataPath(), ResolveWritablePath() })
            {
                try
                {
                    Save(path);
                }
                catch (Exception ex)
                {
                    lastError = ex;
                }
            }
            // 只要用户数据目录写入成功就不影响使用；两处均失败才向上抛
            if (lastError != null && !File.Exists(ResolveAppDataPath()))
            {
                throw lastError;
            }
        }

        public void Save(string path)
        {
            Normalize();
            var serializer = new XmlSerializer(typeof(VideoSettings));
            var temp = path + ".tmp";
            using (var writer = new StreamWriter(temp, false, new System.Text.UTF8Encoding(false)))
            {
                serializer.Serialize(writer, this);
            }
            File.Copy(temp, path, true);
            File.Delete(temp);
        }

        public VideoSettings Clone()
        {
            var path = Path.Combine(Path.GetTempPath(), "vlc_settings_clone_" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                Save(path);
                return Load(path);
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch { }
            }
        }

        /// <summary>
        /// 校正异常配置，保证默认 Tab、布局、宫格地址数与分段区间始终合法
        /// </summary>
        public void Normalize()
        {
            if (string.IsNullOrWhiteSpace(ProjectName)) ProjectName = DefaultProjectName;
            else ProjectName = ProjectName.Trim();

            if (Tabs == null || Tabs.Count == 0)
            {
                Tabs = CreateDefault().Tabs;
            }
            if (Tabs.Count > MaxTabCount) Tabs.RemoveRange(MaxTabCount, Tabs.Count - MaxTabCount);
            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var tab in Tabs)
            {
                if (tab == null) continue;
                if (string.IsNullOrWhiteSpace(tab.Key) || !seenKeys.Add(tab.Key))
                {
                    tab.Key = "DjSpZxDQ" + GetNextAvailableMachineNo(Tabs, seenKeys);
                    seenKeys.Add(tab.Key);
                }
            }
            if (string.IsNullOrWhiteSpace(DefaultTab) || !Tabs.Any(t => t.Key == DefaultTab))
            {
                DefaultTab = Tabs[0].Key;
            }
            if (string.IsNullOrWhiteSpace(DynamicUrlTemplate) || !DynamicUrlTemplate.Contains("{0}"))
            {
                DynamicUrlTemplate = DefaultDynamicTemplate;
            }
            if (string.IsNullOrWhiteSpace(DynamicStartAddress)) DynamicStartAddress = "8";
            if (string.IsNullOrWhiteSpace(DynamicEndAddress)) DynamicEndAddress = "38";
            NetworkCaching = Math.Max(0, Math.Min(3000, NetworkCaching));
            LayoutMode = Enum.IsDefined(typeof(VideoLayoutMode), LayoutMode) ? LayoutMode : VideoLayoutMode.Default;
            CustomRows = Math.Max(1, Math.Min(8, CustomRows));
            CustomColumns = Math.Max(1, Math.Min(8, CustomColumns));
            MainVideoRow = Math.Max(0, Math.Min(CustomRows - 1, MainVideoRow));
            MainVideoColumn = Math.Max(0, Math.Min(CustomColumns - 1, MainVideoColumn));
            MainVideoRowSpan = Math.Max(1, Math.Min(CustomRows - MainVideoRow, MainVideoRowSpan));
            MainVideoColumnSpan = Math.Max(1, Math.Min(CustomColumns - MainVideoColumn, MainVideoColumnSpan));

            TotalLengthMeters = Math.Max(1, Math.Min(10000, TotalLengthMeters));
            SegmentLengthMeters = Math.Max(1, Math.Min(TotalLengthMeters, SegmentLengthMeters));

            var videoCount = VideoLayoutEngine.Build(this, false).VideoCount;
            foreach (var tab in Tabs)
            {
                // 旧版 MainUrl/FixedUrls 配置迁移到逐条 CellUrls
                if ((tab.CellUrls == null || tab.CellUrls.Count == 0) &&
                    (!string.IsNullOrWhiteSpace(tab.MainUrl) || (tab.FixedUrls != null && tab.FixedUrls.Count > 0)))
                {
                    var migrated = new List<string>();
                    if (!string.IsNullOrWhiteSpace(tab.MainUrl)) migrated.Add(tab.MainUrl);
                    if (tab.FixedUrls != null) migrated.AddRange(tab.FixedUrls);
                    tab.CellUrls = migrated;
                }
                if (tab.CellUrls == null) tab.CellUrls = new List<string>();
                // 只补齐不足，不裁剪多出的地址：切换较小宫格再切回时保留已配置地址
                while (tab.CellUrls.Count < videoCount) tab.CellUrls.Add(string.Empty);
                for (int i = 0; i < tab.CellUrls.Count; i++) tab.CellUrls[i] = (tab.CellUrls[i] ?? string.Empty).Trim();
                if (tab.CellNames == null) tab.CellNames = new List<string>();
                while (tab.CellNames.Count < tab.CellUrls.Count)
                {
                    int idx = tab.CellNames.Count;
                    tab.CellNames.Add(DeriveCameraName(tab.Key, idx, tab.CellUrls.ElementAtOrDefault(idx)));
                }
                for (int i = 0; i < tab.CellNames.Count; i++)
                {
                    tab.CellNames[i] = (tab.CellNames[i] ?? string.Empty).Trim();
                    if (string.IsNullOrWhiteSpace(tab.CellNames[i]))
                    {
                        tab.CellNames[i] = DeriveCameraName(tab.Key, i, tab.CellUrls.ElementAtOrDefault(i));
                    }
                }

                // 清理已迁移的旧字段，保证 XML 简洁
                tab.MainUrl = null;
                tab.FixedUrls = null;
                if (string.IsNullOrWhiteSpace(tab.Header)) tab.Header = tab.Key;
            }

            if (DynamicSegments == null || DynamicSegments.Count == 0)
            {
                GenerateSegments(false);
            }
            else
            {
                foreach (var seg in DynamicSegments)
                {
                    if (seg.Urls == null) seg.Urls = new List<string>();
                    while (seg.Urls.Count < 2) seg.Urls.Add(string.Empty);
                    if (seg.Urls.Count > 2) seg.Urls.RemoveRange(2, seg.Urls.Count - 2);
                    for (int i = 0; i < 2; i++) seg.Urls[i] = (seg.Urls[i] ?? string.Empty).Trim();
                    if (seg.Names == null) seg.Names = new List<string>();
                    while (seg.Names.Count < 2)
                    {
                        int idx = seg.Names.Count;
                        seg.Names.Add(string.IsNullOrWhiteSpace(seg.Name)
                            ? "动态" + (idx + 1)
                            : seg.Name + "-" + (idx + 1));
                    }
                    if (seg.Names.Count > 2) seg.Names.RemoveRange(2, seg.Names.Count - 2);
                    for (int i = 0; i < 2; i++)
                    {
                        seg.Names[i] = (seg.Names[i] ?? string.Empty).Trim();
                        if (string.IsNullOrWhiteSpace(seg.Names[i]))
                        {
                            seg.Names[i] = string.IsNullOrWhiteSpace(seg.Name)
                                ? "动态" + (i + 1)
                                : seg.Name + "-" + (i + 1);
                        }
                    }
                    if (string.IsNullOrWhiteSpace(seg.Name)) seg.Name = "2-" + (DynamicSegments.IndexOf(seg) + 1);
                    if (seg.EndMeters <= seg.StartMeters) seg.EndMeters = seg.StartMeters + SegmentLengthMeters;
                }
                DynamicSegments = DynamicSegments.OrderBy(s => s.StartMeters).ToList();
            }
            if (TestStreamUrls == null) TestStreamUrls = new List<string>();
        }

        /// <summary>
        /// 按总长度与每段长度自动生成分段（2-1: 0-100米、2-2: 100-200米 ...）
        /// </summary>
        public void GenerateSegments(bool preserveExisting = true)
        {
            TotalLengthMeters = Math.Max(1, Math.Min(10000, TotalLengthMeters));
            SegmentLengthMeters = Math.Max(1, Math.Min(TotalLengthMeters, SegmentLengthMeters));
            var count = Math.Max(1, (int)Math.Ceiling(TotalLengthMeters / SegmentLengthMeters));
            var old = DynamicSegments ?? new List<VideoDynamicSegment>();
            var list = new List<VideoDynamicSegment>();
            for (int i = 0; i < count; i++)
            {
                double start = i * SegmentLengthMeters;
                double end = Math.Min(TotalLengthMeters, (i + 1) * SegmentLengthMeters);
                var seg = new VideoDynamicSegment
                {
                    Name = "2-" + (i + 1),
                    StartMeters = start,
                    EndMeters = end,
                    Urls = new List<string> { string.Empty, string.Empty }
                };
                if (preserveExisting)
                {
                    var match = old.FirstOrDefault(s =>
                        Math.Abs(s.StartMeters - start) < 0.001 && Math.Abs(s.EndMeters - end) < 0.001);
                    if (match != null && match.Urls != null)
                    {
                        seg.Urls[0] = match.Urls.ElementAtOrDefault(0) ?? string.Empty;
                        seg.Urls[1] = match.Urls.ElementAtOrDefault(1) ?? string.Empty;
                    }
                }
                list.Add(seg);
            }
            DynamicSegments = list;
        }

        public VideoTabSettings FindTab(string key)
        {
            return Tabs.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>找出下一个未占用的大机编号（Tab Key 采用 DjSpZxDQ{编号}）</summary>
        public static int GetNextAvailableMachineNo(
            IEnumerable<VideoTabSettings> tabs = null, HashSet<string> extraUsedKeys = null)
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (tabs != null)
            {
                foreach (var tab in tabs)
                {
                    if (tab != null && !string.IsNullOrWhiteSpace(tab.Key)) used.Add(tab.Key);
                }
            }
            if (extraUsedKeys != null)
            {
                foreach (var key in extraUsedKeys) used.Add(key);
            }
            for (int n = 2; n < 1000; n++)
            {
                if (!used.Contains("DjSpZxDQ" + n)) return n;
            }
            return 1000;
        }

        /// <summary>按当前宫格数量创建一个新 Tab（默认名称 {编号}#堆取料机）</summary>
        public static VideoTabSettings CreateNewTab(int machineNo, int cellCount)
        {
            var tab = new VideoTabSettings
            {
                Key = "DjSpZxDQ" + machineNo,
                Header = machineNo + "#堆取料机",
                CellUrls = new List<string>(),
                CellNames = new List<string>()
            };
            for (int i = 0; i < Math.Max(1, cellCount); i++)
            {
                tab.CellUrls.Add(string.Empty);
                tab.CellNames.Add(DeriveCameraName(tab.Key, i, string.Empty));
            }
            return tab;
        }

        /// <summary>
        /// 按指定数量生成/裁剪 Tab 页面：保留已有 Tab 的名称与流地址，
        /// 新增页面自动使用未占用的大机编号并初始化对应数量的空地址，确认后一直沿用
        /// </summary>
        public void SetTabCount(int count)
        {
            count = Math.Max(1, Math.Min(MaxTabCount, count));
            if (Tabs == null) Tabs = new List<VideoTabSettings>();
            var videoCount = VideoLayoutEngine.Build(this, false).VideoCount;
            while (Tabs.Count < count)
            {
                var machineNo = GetNextAvailableMachineNo(Tabs);
                Tabs.Add(CreateNewTab(machineNo, videoCount));
            }
            if (Tabs.Count > count) Tabs.RemoveRange(count, Tabs.Count - count);
            if (!Tabs.Any(t => string.Equals(t.Key, DefaultTab, StringComparison.OrdinalIgnoreCase)))
            {
                DefaultTab = Tabs[0].Key;
            }
            Normalize();
        }

        /// <summary>从 RTSP 地址推导默认设备名称；现场可在设置中修改为任意易识别名称</summary>
        public static string DeriveCameraName(string tabKey, int cellIndex, string url)
        {
            var text = url ?? string.Empty;
            var match = Regex.Match(text, @"cameraid=[^&]*%24(\d+)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return "摄像头" + match.Groups[1].Value;
            }
            match = Regex.Match(text, @"(?:ch|channel)=(\d+)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                return "摄像头" + match.Groups[1].Value;
            }
            try
            {
                var uri = new Uri(text);
                var segment = uri.AbsolutePath.TrimEnd('/').Split('/').LastOrDefault();
                if (!string.IsNullOrWhiteSpace(segment) && segment.Length <= 32)
                {
                    return segment;
                }
            }
            catch { }
            return (string.IsNullOrWhiteSpace(tabKey) ? "画面" : tabKey) + (cellIndex + 1);
        }

        /// <summary>按当前米数获取启用的分段（供设备名称解析使用）</summary>
        public VideoDynamicSegment ResolveActiveSegment(double positionMeters)
        {
            if (DynamicSegments == null || DynamicSegments.Count == 0) return null;
            var sorted = DynamicSegments.OrderBy(s => s.StartMeters).ToList();
            var segment = sorted.FirstOrDefault(s => positionMeters >= s.StartMeters && positionMeters < s.EndMeters);
            if (segment != null) return segment;
            return positionMeters < sorted[0].StartMeters
                ? sorted[0]
                : sorted.LastOrDefault(s => positionMeters >= s.StartMeters) ?? sorted[sorted.Count - 1];
        }

        /// <summary>
        /// 按当前大机 Tab 动态提取「设备名称 ↔ 流媒体地址」一一对应清单，
        /// 中控平台等模块只使用该清单，不再依赖任何硬编码摄像头数据。
        /// </summary>
        public List<VideoCameraEntry> GetTabCameraEntries(string tabKey, double positionMeters = -1)
        {
            var tab = FindTab(tabKey);
            if (tab == null) return new List<VideoCameraEntry>();

            var urls = VideoLayoutEngine.ResolveTabUrls(this, tab.Key, positionMeters);
            var count = urls.Count;
            var activeSegment = EnableSegmentDynamicStreams ? ResolveActiveSegment(positionMeters) : null;
            var result = new List<VideoCameraEntry>();
            var seenName = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < count; i++)
            {
                var url = (urls.ElementAtOrDefault(i) ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(url)) continue;

                var isDynamic = EnableSegmentDynamicStreams && i >= count - 2;
                string name;
                string source;
                if (isDynamic && activeSegment != null)
                {
                    var offset = i - (count - 2);
                    name = activeSegment.Names.ElementAtOrDefault(offset);
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        name = string.IsNullOrWhiteSpace(activeSegment.Name)
                            ? "动态" + (offset + 1)
                            : activeSegment.Name + "-" + (offset + 1);
                    }
                    source = "分段动态";
                }
                else
                {
                    name = tab.CellNames.ElementAtOrDefault(i);
                    if (string.IsNullOrWhiteSpace(name)) name = DeriveCameraName(tab.Key, i, url);
                    source = i == 0 ? "主画面" : "设置流媒体";
                }

                name = name.Trim();
                if (string.IsNullOrWhiteSpace(name) || !seenName.Add(name)) continue;
                result.Add(new VideoCameraEntry
                {
                    TabKey = tab.Key,
                    CellIndex = i,
                    DeviceName = name,
                    StreamUrl = url,
                    Source = source
                });
            }
            return result;
        }

        /// <summary>
        /// 解析指定地址文本：整数返回按模板生成的 RTSP 地址，完整地址直接返回
        /// </summary>
        public string ResolveAddress(string addressOrUrl)
        {
            var text = (addressOrUrl ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(text)) return string.Empty;
            int channel;
            if (int.TryParse(text, out channel))
            {
                return string.Format(DynamicUrlTemplate, channel);
            }
            return text;
        }

        /// <summary>
        /// 根据大机当前米数位置解析所属分段的最后 2 路动态流地址
        /// </summary>
        public List<string> ResolveSegmentUrls(double positionMeters)
        {
            var result = new List<string> { string.Empty, string.Empty };
            if (DynamicSegments == null || DynamicSegments.Count == 0) return result;
            var sorted = DynamicSegments.OrderBy(s => s.StartMeters).ToList();
            var segment = sorted.FirstOrDefault(s => positionMeters >= s.StartMeters && positionMeters < s.EndMeters);
            if (segment == null)
            {
                segment = positionMeters < sorted[0].StartMeters
                    ? sorted[0]
                    : sorted.LastOrDefault(s => positionMeters >= s.StartMeters) ?? sorted[sorted.Count - 1];
            }
            result[0] = ResolveAddress(segment.Urls.ElementAtOrDefault(0));
            result[1] = ResolveAddress(segment.Urls.ElementAtOrDefault(1));
            return result;
        }

        /// <summary>
        /// 兼容旧版：解析最后 2 个动态流地址（slotIndex 为 0 或 1）
        /// </summary>
        public string ResolveDynamicUrl(int slotIndex, VideoTabSettings tab = null, CameraInfo camera = null)
        {
            var start = tab != null && !string.IsNullOrWhiteSpace(tab.DynamicStartAddress)
                ? tab.DynamicStartAddress : DynamicStartAddress;
            var end = tab != null && !string.IsNullOrWhiteSpace(tab.DynamicEndAddress)
                ? tab.DynamicEndAddress : DynamicEndAddress;

            var configured = ResolveAddress(slotIndex == 0 ? start : end);
            if (!EnableBusinessDynamicLinkage || camera == null || camera.ChannelVCRNumber <= 0)
            {
                return configured;
            }

            int startChannel, endChannel;
            if (!int.TryParse((start ?? string.Empty).Trim(), out startChannel) ||
                !int.TryParse((end ?? string.Empty).Trim(), out endChannel))
            {
                return configured;
            }
            if (startChannel > endChannel)
            {
                var tmp = startChannel;
                startChannel = endChannel;
                endChannel = tmp;
            }
            var channel = Math.Max(startChannel, Math.Min(endChannel, camera.ChannelVCRNumber));
            return string.Format(DynamicUrlTemplate, channel);
        }

        public bool IsDynamicAddress(string addressOrUrl)
        {
            var text = (addressOrUrl ?? string.Empty).Trim();
            return !string.IsNullOrEmpty(text) &&
                   (text == "DYNAMIC_0" || text == "DYNAMIC_1");
        }

        /// <summary>
        /// 创建默认配置：优先读取随程序部署的 VideoSettings.default.xml（新项目模板），
        /// 否则回退内置现场地址。用户通过“设置”修改的地址会持久化到 VideoSettings.xml，重启后自动加载。
        /// </summary>
        public static VideoSettings CreateDefault()
        {
            var templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, TemplateFileName);
            if (File.Exists(templatePath))
            {
                try
                {
                    var serializer = new XmlSerializer(typeof(VideoSettings));
                    using (var reader = new StreamReader(templatePath))
                    {
                        var template = serializer.Deserialize(reader) as VideoSettings;
                        if (template != null && template.Tabs != null && template.Tabs.Count > 0)
                        {
                            template.Normalize();
                            return template;
                        }
                    }
                }
                catch { /* 模板损坏时回退内置配置 */ }
            }

            const string prefix = "rtsp://system:Admin%40123@10.30.31.13:9090/dss/monitor/param?cameraid=";
            const string suffix = "&substream=1";
            Func<string, string> url = id => prefix + id + suffix;

            var settings = new VideoSettings();
            settings.Tabs.Add(new VideoTabSettings
            {
                Key = "DjSpZxDQ2",
                Header = "2#堆取料机",
                CellUrls = new List<string>
                {
                    url("1000004%2448"),
                    url("1000013%240"), url("1000013%243"), url("1000013%244"), url("1000013%245"),
                    url("1000013%249"), url("1000013%2415"), url("1000013%2410"), url("1000013%246"),
                    url("1000004%2449"), url("1000004%2450"), "DYNAMIC_0", "DYNAMIC_1"
                }
            });
            settings.Tabs.Add(new VideoTabSettings
            {
                Key = "DjSpZxDQ3",
                Header = "3#堆取料机",
                CellUrls = new List<string>
                {
                    url("1000004%2451"),
                    url("1000014%243"), url("1000014%244"), url("1000014%245"), url("1000014%2415"),
                    url("1000014%248"), url("1000014%2410"), url("1000014%2411"), url("1000014%2413"),
                    url("1000014%240"), url("1000004%2452"), "DYNAMIC_0", "DYNAMIC_1"
                }
            });
            settings.Tabs.Add(new VideoTabSettings
            {
                Key = "DjSpZxDQ4",
                Header = "4#堆取料机",
                CellUrls = new List<string>
                {
                    url("1000004%2445"),
                    url("1000015%241"), url("1000015%242"), url("1000015%244"), url("1000015%245"),
                    url("1000015%246"), url("1000015%247"), url("1000004%2447"), url("1000015%2410"),
                    url("1000015%243"), url("1000004%2446"), "DYNAMIC_0", "DYNAMIC_1"
                }
            });
            settings.Tabs.Add(new VideoTabSettings
            {
                Key = "DjSpZxDQ5",
                Header = "5#堆取料机",
                CellUrls = new List<string>
                {
                    url("1000031%242"),
                    url("1000031%246"), url("1000031%243"), url("1000031%241"), url("1000031%240"),
                    url("1000004%2440"), url("1000004%2430"), url("1000004%240"), url("1000004%2442"),
                    url("1000004%2443"), url("1000004%243"), "DYNAMIC_0", "DYNAMIC_1"
                }
            });

            // 默认分段：总长 500 米，每 100 米一段，每段 2 条动态 RTSP（对应现场摄像头通道）
            settings.TotalLengthMeters = 500;
            settings.SegmentLengthMeters = 100;
            settings.EnableSegmentDynamicStreams = true;
            var channels = new[]
            {
                new[] { "1000004%2422", "1000004%2423" }, // 2-1: 0-100米
                new[] { "1000004%2417", "1000004%2421" }, // 2-2: 100-200米
                new[] { "1000004%2410", "1000004%2415" }, // 2-3: 200-300米
                new[] { "1000004%2409", "1000004%2425" }, // 2-4: 300-400米
                new[] { "1000004%2438", "1000004%2436" }  // 2-5: 400-500米
            };
            settings.GenerateSegments(false);
            for (int i = 0; i < settings.DynamicSegments.Count && i < channels.Length; i++)
            {
                settings.DynamicSegments[i].Urls = new List<string> { url(channels[i][0]), url(channels[i][1]) };
            }

            // 内置可实际播放的本地测试视频 + 公共 RTSP 流地址
            settings.TestStreamUrls = TestMediaGenerator.EnsureTestUrls();
            settings.TestStreamUrls.Add("rtsp://wowzaec2demo.streamlock.net/vod/mp4:BigBuckBunny_115k.mp4");
            settings.TestStreamUrls.Add("rtsp://rtsp.stream/pattern");
            return settings;
        }
    }
}
