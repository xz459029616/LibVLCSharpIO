using LibVLCSharp.Shared;
using StockYard.common;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace LibVLCSharpLg.common
{
    /// <summary>
    /// 无界面完整自测入口：验证配置持久化、全部宫格、逐条地址、分段动态流、
    /// 测试流填充与 LibVLC 多路实际播放/单路故障隔离
    /// 运行方式：LibVLCSharpIOT.exe --selftest
    /// </summary>
    public static class VideoSelfTest
    {
        private static int _passed;
        private static int _failed;
        private static readonly List<string> _report = new List<string>();

        private static void Log(string line)
        {
            _report.Add(line);
            try { Console.WriteLine(line); } catch { }
        }

        public static int Run()
        {
            _passed = 0;
            _failed = 0;
            _report.Clear();
            Log("=== 视频联动自测开始 ===");

            Check("配置持久化、旧版迁移与损坏回退", TestSettingsPersistence);
            Check("默认13宫格与全部传统宫格（4/6/8/9/12/16/25/自定义）", TestLayoutModes);
            Check("逐条宫格地址配置与顺序解析", TestPerCellUrls);
            Check("分段动态流（500米 / 2-1~2-5 / 每段2条）", TestSegmentDynamicStreams);
            Check("兼容模式动态开始/结束地址与业务通道钳制", TestDynamicAddressResolution);
            Check("测试流一键填充（本地 + RTSP）与测试地址清单", TestTestStreamPresets);
            Check("本地测试视频文件生成与 AVI 结构", TestTestMediaFiles);
            Check("GUI LibVLC 参数组合可用性", TestGuiLibVlcOptions);
            Check("按默认13宫格逐条地址与分段动态流实际播放", TestThirteenGridPlayback);
            Check("LibVLC 多路本地测试视频实际播放与单路故障隔离", TestVlcPlaybackAndIsolation);
            Check("长周期配置反复读写稳定性（100 次 Load/Save）", TestLongRunConfigPersistence);
            Check("长周期日志轮转与归档配置检查", TestLongRunLogConfig);
            Check("反复重建 13 路播放器的资源释放稳定性（3 轮）", TestRepeatedPlaybackCycles);
            Check("视频铺满宫格宽高比 API 可用性", TestFillCellAspectRatio);
            Check("下一项目 RTSP 默认模板持久化", TestNextProjectDefaultTemplate);
            Check("设置中设备名称与流媒体地址一一对应（含分段动态）", TestSettingsDeviceNameAndUrlMapping);
            Check("中控平台候选严格按当前大机设置流媒体动态生成", TestPtzCameraCatalog);
            Check("中控平台球机确认/过滤/反悔恢复与持久化", TestPtzSelectionAndUndo);
            Check("中控平台授权确认锁定/反悔重填与持久化", TestPtzAuthAndUndo);
            Check("中控平台新增海康球机与持久化", TestPtzCustomHikvisionCamera);
            Check("中控平台逐台自由指定厂商（全大华/全海康/混合）与撤回保留", TestPtzPerCameraVendorFlexible);
            Check("大华/海康云台命令映射与缺 SDK 故障隔离", TestPtzCommandMappingAndIsolation);
            Check("中控平台窗体暗色风格、多选厂商表与无 SDK 加载", TestPtzFormInitialization);
            Check("操作说明内容与设置/中控平台问号入口", TestOperationHelp);
            Check("长稳加固：并发状态集合/Redis连接池/播放器释放/云台停止保护", TestLongRunHardening);
            Check("项目名称与 Tab 名称可修改并持久化（默认名称与标题同步）", TestProjectAndTabNameEditing);
            Check("动态 Tab 页面数量（4→6→8→3）生成、地址初始化与持久化", TestDynamicTabCount);
            Check("设置登录密码验证：默认 Stock@2026 与 App.config 实时同步", TestSettingsPasswordGate);
            Check("动态衔接：直接应用 Tab 数量、动态大机点位与自定义 Tab 编号兜底", TestDynamicIntegration);

            Log(string.Format("=== 自测完成：通过 {0}，失败 {1} ===", _passed, _failed));
            var reportPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest_result.txt");
            try { File.WriteAllLines(reportPath, _report, new System.Text.UTF8Encoding(false)); } catch { }
            return _failed == 0 ? 0 : 1;
        }

        private static void Check(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Log("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Log("[FAIL] " + name + " -> " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void TestSettingsPersistence()
        {
            var path = Path.Combine(Path.GetTempPath(), "vlc_selftest_" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                var settings = VideoSettings.CreateDefault();
                settings.DefaultTab = "DjSpZxDQ4";
                settings.LayoutMode = VideoLayoutMode.Grid9;
                settings.NetworkCaching = 220;
                settings.TotalLengthMeters = 600;
                settings.SegmentLengthMeters = 120;
                settings.GenerateSegments(false);
                settings.DynamicSegments[0].Urls[0] = "rtsp://test.local/seg1_a";
                settings.FindTab("DjSpZxDQ2").CellUrls[0] = "rtsp://test.local/main";
                settings.Save(path);
                Assert(File.Exists(path), "配置文件未写入");

                var reloaded = VideoSettings.Load(path);
                Assert(reloaded.DefaultTab == "DjSpZxDQ4", "默认Tab未持久化");
                Assert(reloaded.LayoutMode == VideoLayoutMode.Grid9, "宫格模式未持久化");
                Assert(reloaded.NetworkCaching == 220, "网络缓存未持久化");
                Assert(reloaded.TotalLengthMeters == 600 && reloaded.SegmentLengthMeters == 120, "分段长度未持久化");
                Assert(reloaded.DynamicSegments.Count == 5, "分段清单未持久化");
                Assert(reloaded.DynamicSegments[0].Urls[0] == "rtsp://test.local/seg1_a", "分段动态地址未持久化");
                Assert(reloaded.FindTab("DjSpZxDQ2").CellUrls[0] == "rtsp://test.local/main", "逐条宫格地址未持久化");
                Assert(reloaded.FindTab("DjSpZxDQ2").CellUrls.Count >= 9 &&
                       VideoLayoutEngine.ResolveTabUrls(reloaded, "DjSpZxDQ2").Count == 9,
                    "切换9宫格后应按9条地址解析");

                // 旧版 MainUrl/FixedUrls 配置迁移
                File.WriteAllText(path,
                    "<VideoSettings><LayoutMode>Default</LayoutMode><Tabs><Tab Key=\"DjSpZxDQ2\" Header=\"2#堆取料机\">" +
                    "<MainUrl>rtsp://legacy/main</MainUrl><FixedUrls><Url>rtsp://legacy/1</Url><Url>DYNAMIC_0</Url><Url>DYNAMIC_1</Url></FixedUrls>" +
                    "</Tab></Tabs></VideoSettings>");
                var migrated = VideoSettings.Load(path);
                Assert(migrated.FindTab("DjSpZxDQ2").CellUrls[0] == "rtsp://legacy/main", "旧版主画面地址迁移失败");
                Assert(migrated.FindTab("DjSpZxDQ2").CellUrls[1] == "rtsp://legacy/1", "旧版副画面地址迁移失败");
                Assert(migrated.FindTab("DjSpZxDQ2").CellUrls.Count == 13, "旧版配置未补齐至13条");

                File.WriteAllText(path, "<VideoSettings><DefaultTab>INVALID</DefaultTab></VideoSettings>");
                var recovered = VideoSettings.Load(path);
                Assert(recovered.Tabs.Count == 4, "配置损坏后未恢复默认Tab清单");
                Assert(recovered.DefaultTab == "DjSpZxDQ2", "无效默认Tab未校正");
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch { }
            }
        }

        private static void TestLayoutModes()
        {
            var expected = new[]
            {
                new { Mode = VideoLayoutMode.Default, Cells = 13 },
                new { Mode = VideoLayoutMode.Grid4, Cells = 4 },
                new { Mode = VideoLayoutMode.Grid6, Cells = 6 },
                new { Mode = VideoLayoutMode.Grid8, Cells = 8 },
                new { Mode = VideoLayoutMode.Grid9, Cells = 9 },
                new { Mode = VideoLayoutMode.Grid12, Cells = 12 },
                new { Mode = VideoLayoutMode.Grid16, Cells = 16 },
                new { Mode = VideoLayoutMode.Grid25, Cells = 25 }
            };
            foreach (var item in expected)
            {
                var settings = VideoSettings.CreateDefault();
                settings.LayoutMode = item.Mode;
                var spec = VideoLayoutEngine.Build(settings);
                Assert(spec.VideoCount == item.Cells,
                    string.Format("{0} 应为 {1} 路，实际 {2}", item.Mode, item.Cells, spec.VideoCount));
                Assert(!spec.MainCells.Intersect(spec.SubCells).Any(), item.Mode + " 主副画面单元格重叠");
                Assert(VideoLayoutEngine.ResolveTabUrls(settings, "DjSpZxDQ2").Count == item.Cells,
                    item.Mode + " 解析地址数与宫格数不一致");
                Assert(VideoLayoutEngine.GetDynamicItemIndexes(settings).SequenceEqual(new[] { item.Cells - 2, item.Cells - 1 }),
                    item.Mode + " 动态槽位索引错误");
            }

            var def = VideoLayoutEngine.Build(VideoSettings.CreateDefault());
            Assert(def.Rows == 4 && def.Columns == 4 && def.MainCells.Count == 4 && def.SubCells.Count == 12,
                "默认13宫格应为4x4、主画面跨2x2、12路副画面");
            Assert(VideoLayoutEngine.GetLayoutOptions().Count == 9, "宫格选项数量应为9种");

            var settings2 = VideoSettings.CreateDefault();
            settings2.LayoutMode = VideoLayoutMode.Custom;
            settings2.CustomRows = 3;
            settings2.CustomColumns = 5;
            settings2.MainVideoRow = 1;
            settings2.MainVideoColumn = 1;
            settings2.MainVideoRowSpan = 2;
            settings2.MainVideoColumnSpan = 2;
            var custom = VideoLayoutEngine.Build(settings2);
            Assert(custom.MainCells.Count == 4 && custom.SubCells.Count == 11 && custom.VideoCount == 12,
                "自定义宫格计算错误");
            Assert(!custom.MainCells.Intersect(custom.SubCells).Any(), "自定义宫格单元格重叠");
        }

        private static void TestPerCellUrls()
        {
            var settings = VideoSettings.CreateDefault();
            settings.LayoutMode = VideoLayoutMode.Grid9;
            settings.EnableSegmentDynamicStreams = false;
            var tab = settings.FindTab("DjSpZxDQ2");
            for (int i = 0; i < 9; i++)
            {
                tab.CellUrls[i] = "rtsp://test.local/cell_" + (i + 1);
            }
            var urls = VideoLayoutEngine.ResolveTabUrls(settings, "DjSpZxDQ2");
            Assert(urls.Count == 9, "9宫格应有9条地址");
            for (int i = 0; i < 9; i++)
            {
                Assert(urls[i] == "rtsp://test.local/cell_" + (i + 1),
                    "第 " + (i + 1) + " 个宫格地址顺序错误: " + urls[i]);
            }

            settings.LayoutMode = VideoLayoutMode.Grid12;
            settings.Normalize();
            Assert(settings.FindTab("DjSpZxDQ2").CellUrls.Count >= 12 &&
                   VideoLayoutEngine.ResolveTabUrls(settings, "DjSpZxDQ2").Count == 12, "切换12宫格后应按12条地址解析");
            Assert(settings.FindTab("DjSpZxDQ2").CellUrls[8] == "rtsp://test.local/cell_9", "切换宫格后已有地址丢失");

            settings.LayoutMode = VideoLayoutMode.Grid16;
            settings.Normalize();
            Assert(settings.FindTab("DjSpZxDQ2").CellUrls.Count >= 16 &&
                   VideoLayoutEngine.ResolveTabUrls(settings, "DjSpZxDQ2").Count == 16, "切换16宫格后应按16条地址解析");

            // 切换到更小宫格再切回时，已配置地址池不应被裁剪丢失
            settings.LayoutMode = VideoLayoutMode.Grid4;
            settings.Normalize();
            Assert(VideoLayoutEngine.ResolveTabUrls(settings, "DjSpZxDQ2").Count == 4, "切换4宫格后地址解析数应为4");
            settings.LayoutMode = VideoLayoutMode.Grid9;
            settings.Normalize();
            Assert(settings.FindTab("DjSpZxDQ2").CellUrls[8] == "rtsp://test.local/cell_9",
                "切换较小宫格再切回时已配置地址被裁剪丢失");
        }

        private static void TestSegmentDynamicStreams()
        {
            var settings = VideoSettings.CreateDefault();
            Assert(settings.TotalLengthMeters == 500 && settings.SegmentLengthMeters == 100, "默认总长/段长错误");
            Assert(settings.DynamicSegments.Count == 5, "500米/100米应生成5段");
            Assert(settings.DynamicSegments.Select(s => s.Name).SequenceEqual(new[] { "2-1", "2-2", "2-3", "2-4", "2-5" }),
                "分段名称应按 2-1 ~ 2-5 编号");
            Assert(settings.DynamicSegments[0].StartMeters == 0 && settings.DynamicSegments[0].EndMeters == 100 &&
                   settings.DynamicSegments[1].StartMeters == 100 && settings.DynamicSegments[1].EndMeters == 200,
                "分段米数区间错误");

            for (int i = 0; i < 5; i++)
            {
                var urls = settings.ResolveSegmentUrls(i * 100 + 50);
                Assert(urls.Count == 2 &&
                       urls[0] == settings.ResolveAddress(settings.DynamicSegments[i].Urls[0]) &&
                       urls[1] == settings.ResolveAddress(settings.DynamicSegments[i].Urls[1]),
                    "米数 " + (i * 100 + 50) + " 未匹配到分段 2-" + (i + 1));
            }
            Assert(settings.ResolveSegmentUrls(499)[0] == settings.ResolveAddress(settings.DynamicSegments[4].Urls[0]),
                "末端 499 米未匹配最后一段");
            Assert(settings.ResolveSegmentUrls(-10)[0] == settings.ResolveAddress(settings.DynamicSegments[0].Urls[0]),
                "负位置未钳制到首段");
            Assert(settings.ResolveSegmentUrls(9999)[0] == settings.ResolveAddress(settings.DynamicSegments[4].Urls[0]),
                "超长位置未钳制到末段");

            // ResolveTabUrls 最后 2 个槽位应随位置切换
            var pos50 = VideoLayoutEngine.ResolveTabUrls(settings, "DjSpZxDQ2", 50);
            var pos150 = VideoLayoutEngine.ResolveTabUrls(settings, "DjSpZxDQ2", 150);
            Assert(pos50.Count == 13 && pos150.Count == 13, "默认13宫格地址数量错误");
            Assert(pos50[11] == settings.ResolveAddress(settings.DynamicSegments[0].Urls[0]) &&
                   pos50[12] == settings.ResolveAddress(settings.DynamicSegments[0].Urls[1]),
                "0-100米分段未作用于最后2个宫格");
            Assert(pos150[11] == settings.ResolveAddress(settings.DynamicSegments[1].Urls[0]) &&
                   pos150[12] == settings.ResolveAddress(settings.DynamicSegments[1].Urls[1]),
                "100-200米分段未作用于最后2个宫格");

            // 关闭分段开关后，最后2个宫格使用逐条配置的地址
            settings.EnableSegmentDynamicStreams = false;
            var plain = VideoLayoutEngine.ResolveTabUrls(settings, "DjSpZxDQ2", 50);
            Assert(plain[11] == settings.ResolveAddress("DYNAMIC_0") &&
                   plain[12] == settings.ResolveAddress("DYNAMIC_1"),
                "关闭分段动态流后未回退到兼容动态流");

            // 按长度重新生成分段并保留已填地址
            settings.EnableSegmentDynamicStreams = true;
            settings.DynamicSegments[0].Urls[0] = "rtsp://test.local/keep";
            settings.TotalLengthMeters = 300;
            settings.SegmentLengthMeters = 100;
            settings.GenerateSegments(true);
            Assert(settings.DynamicSegments.Count == 3, "重新生成分段数量错误");
            Assert(settings.DynamicSegments[0].Urls[0] == "rtsp://test.local/keep", "重新生成分段未保留已有地址");
        }

        private static void TestDynamicAddressResolution()
        {
            var settings = VideoSettings.CreateDefault();
            settings.EnableSegmentDynamicStreams = false;
            settings.EnableBusinessDynamicLinkage = false;

            var first = settings.ResolveDynamicUrl(0);
            var second = settings.ResolveDynamicUrl(1);
            Assert(first.Contains("cameraid=1000004%248") && second.Contains("cameraid=1000004%2438"),
                "按通道号生成兼容动态流失败");

            var camera = new CameraInfo { DrawingNumber = "CAM12", ChannelVCRNumber = 99 };
            settings.EnableBusinessDynamicLinkage = true;
            var clamped = settings.ResolveDynamicUrl(0, null, camera);
            Assert(clamped.Contains("cameraid=1000004%2438"), "业务通道号未钳制到结束地址");
            camera.ChannelVCRNumber = 1;
            Assert(settings.ResolveDynamicUrl(1, null, camera).Contains("cameraid=1000004%248"),
                "业务通道号未钳制到开始地址");

            settings.DynamicStartAddress = "rtsp://test.local/start";
            settings.DynamicEndAddress = "rtsp://test.local/end";
            Assert(settings.ResolveDynamicUrl(0) == "rtsp://test.local/start", "完整开始地址未生效");
            Assert(settings.ResolveDynamicUrl(1, null, camera) == "rtsp://test.local/end", "完整结束地址被业务联动覆盖");

            var perTab = settings.FindTab("DjSpZxDQ3");
            perTab.DynamicStartAddress = "rtsp://test.local/tab3";
            Assert(settings.ResolveDynamicUrl(0, perTab) == "rtsp://test.local/tab3", "单Tab动态地址覆盖未生效");
        }

        private static void TestTestStreamPresets()
        {
            var settings = VideoSettings.CreateDefault();
            Assert(settings.TestStreamUrls.Any(u => u.StartsWith("file:///")), "测试地址清单缺少本地可播放测试视频");
            Assert(settings.TestStreamUrls.Any(u => u.StartsWith("rtsp://")), "测试地址清单缺少 RTSP 测试流");

            SettingsWindow.FillWithTestUrls(settings, "DjSpZxDQ2", false);
            var tab2 = settings.FindTab("DjSpZxDQ2");
            Assert(tab2.CellUrls.Count == 13 && tab2.CellUrls.All(u => u.StartsWith("file:///")),
                "本地测试视频未逐条填入当前Tab全部13个宫格");
            Assert(settings.DynamicSegments.All(s => s.Urls.Count == 2 && s.Urls.All(u => u.StartsWith("file:///"))),
                "本地测试视频未填入全部分段动态地址");
            Assert(settings.FindTab("DjSpZxDQ3").CellUrls[0].StartsWith("rtsp://"), "不应修改其他Tab");

            var urls = VideoLayoutEngine.ResolveTabUrls(settings, "DjSpZxDQ2", 50);
            Assert(urls.Count == 13 && urls.All(u => u.StartsWith("file:///")), "解析后的13路地址应全部可本地播放");

            SettingsWindow.FillWithTestUrls(settings, null, true);
            Assert(settings.Tabs.All(t => t.CellUrls.All(u => u.StartsWith("rtsp://"))), "全部Tab RTSP测试流填充失败");
            Assert(settings.DynamicSegments.All(s => s.Urls.All(u => u.StartsWith("rtsp://"))), "分段RTSP测试流填充失败");
        }

        private static void TestTestMediaFiles()
        {
            var urls = TestMediaGenerator.EnsureTestUrls();
            Assert(urls.Count == TestMediaGenerator.FileCount, "测试视频数量不足");
            foreach (var url in urls)
            {
                var path = new Uri(url).LocalPath;
                Assert(File.Exists(path) && new FileInfo(path).Length > 10000, "测试视频文件无效: " + path);
                var header = File.ReadAllBytes(path).Take(12).ToArray();
                var riff = System.Text.Encoding.ASCII.GetString(header, 0, 4);
                var avi = System.Text.Encoding.ASCII.GetString(header, 8, 4);
                Assert(riff == "RIFF" && avi == "AVI ", "测试视频不是合法AVI: " + path);
            }
        }

        private static void TestGuiLibVlcOptions()
        {
            Core.Initialize();
            var all = new[]
            {
                "--drop-late-frames", "--skip-frames", "--avcodec-hurry-up", "--avcodec-threads=2",
                "--no-xlib", "--network-caching=150", "--rtsp-frame-buffer-size=500000",
                "--codec=avcodec", "--verbose=0", "--no-audio", "--no-video-title-show",
                "--no-osd", "--no-stats", "--no-snapshot-preview", "--no-sub-autodetect-file",
                "--no-spu", "--vout=direct3d11", "--rtsp-tcp", "--avcodec-hw=dxva2"
            };
            using (var vlc = new LibVLC(all))
            using (var player = new MediaPlayer(vlc))
            {
                Assert(player != null, "GUI 参数导致播放器创建失败");
            }
        }

        private static void AssertAllPlaying(List<MediaPlayer> players, int[] timeChanged, int count, string label)
        {
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed < TimeSpan.FromSeconds(12))
            {
                bool allPlaying = true;
                for (int i = 0; i < count; i++)
                {
                    if (players[i].State != VLCState.Playing || timeChanged[i] == 0)
                    {
                        allPlaying = false;
                        break;
                    }
                }
                if (allPlaying) return;
                Thread.Sleep(100);
            }
            for (int i = 0; i < count; i++)
            {
                Assert(players[i].State == VLCState.Playing,
                    string.Format("{0} 第 {1} 路未正常播放，状态={2}", label, i + 1, players[i].State));
                Assert(timeChanged[i] > 0, string.Format("{0} 第 {1} 路无画面帧推进", label, i + 1));
            }
        }

        private static void TestThirteenGridPlayback()
        {
            Core.Initialize();
            var settings = VideoSettings.CreateDefault();
            SettingsWindow.FillWithTestUrls(settings, "DjSpZxDQ2", false);
            var urls = VideoLayoutEngine.ResolveTabUrls(settings, "DjSpZxDQ2", 50);
            Assert(urls.Count == 13, "默认13宫格测试地址数量错误");

            using (var vlc = new LibVLC("--vout=dummy", "--aout=dummy", "--no-audio",
                "--no-video-title-show", "--no-osd", "--drop-late-frames", "--skip-frames", "--avcodec-threads=2"))
            {
                var players = new List<MediaPlayer>();
                var medias = new List<Media>();
                var timeChanged = new int[urls.Count];
                try
                {
                    for (int i = 0; i < urls.Count; i++)
                    {
                        var media = new Media(vlc, new Uri(urls[i]), ":no-audio", ":vout=dummy");
                        var player = new MediaPlayer(vlc) { EnableHardwareDecoding = false };
                        int index = i;
                        player.TimeChanged += (s, e) => Interlocked.Increment(ref timeChanged[index]);
                        medias.Add(media);
                        players.Add(player);
                        player.Play(media);
                    }
                    AssertAllPlaying(players, timeChanged, urls.Count, "13宫格逐条地址+分段动态流");
                }
                finally
                {
                    foreach (var p in players)
                    {
                        try { if (p.IsPlaying) p.Stop(); } catch { }
                        try { p.Dispose(); } catch { }
                    }
                    foreach (var m in medias)
                    {
                        try { m.Dispose(); } catch { }
                    }
                }
            }
        }

        private static void TestVlcPlaybackAndIsolation()
        {
            Core.Initialize();
            using (var vlc = new LibVLC(
                "--vout=dummy", "--aout=dummy", "--no-audio", "--no-video-title-show",
                "--no-osd", "--drop-late-frames", "--skip-frames", "--avcodec-threads=2"))
            {
                var urls = TestMediaGenerator.EnsureTestUrls();
                var players = new List<MediaPlayer>();
                var medias = new List<Media>();
                var timeChanged = new int[urls.Count];

                try
                {
                    for (int i = 0; i < urls.Count; i++)
                    {
                        var media = new Media(vlc, new Uri(urls[i]), ":no-audio", ":vout=dummy");
                        var player = new MediaPlayer(vlc) { EnableHardwareDecoding = false };
                        int index = i;
                        player.TimeChanged += (s, e) => Interlocked.Increment(ref timeChanged[index]);
                        medias.Add(media);
                        players.Add(player);
                        player.Play(media);
                    }

                    // 同时注入一路必然失败的流，验证不影响其他视频
                    var deadMedia = new Media(vlc, new Uri("rtsp://127.0.0.1:1/dead_stream"), ":rtsp-tcp", ":no-audio");
                    var deadPlayer = new MediaPlayer(vlc);
                    medias.Add(deadMedia);
                    players.Add(deadPlayer);
                    deadPlayer.Play(deadMedia);

                    AssertAllPlaying(players, timeChanged, urls.Count, "多路测试视频");
                }
                finally
                {
                    foreach (var p in players)
                    {
                        try { if (p.IsPlaying) p.Stop(); } catch { }
                        try { p.Dispose(); } catch { }
                    }
                    foreach (var m in medias)
                    {
                        try { m.Dispose(); } catch { }
                    }
                }
            }
        }

        private static void TestLongRunConfigPersistence()
        {
            var path = Path.Combine(Path.GetTempPath(), "vlc_longrun_" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                var settings = VideoSettings.CreateDefault();
                long firstSize = 0;
                for (int i = 0; i < 100; i++)
                {
                    var mode = (VideoLayoutMode)(i % 9);
                    settings.LayoutMode = mode;
                    settings.DefaultTab = i % 2 == 0 ? "DjSpZxDQ2" : "DjSpZxDQ5";
                    settings.Save(path);
                    var loaded = VideoSettings.Load(path);
                    Assert(loaded.LayoutMode == mode, "第 " + i + " 轮布局未持久化");
                    Assert(loaded.DefaultTab == settings.DefaultTab, "第 " + i + " 轮默认Tab未持久化");
                    Assert(loaded.Tabs.Count == settings.Tabs.Count, "第 " + i + " 轮Tab数量漂移");
                    Assert(VideoLayoutEngine.ResolveTabUrls(loaded, "DjSpZxDQ2").Count ==
                           VideoLayoutEngine.Build(loaded).VideoCount, "第 " + i + " 轮逐条地址数量与宫格不一致");
                    if (i == 0) firstSize = new FileInfo(path).Length;
                }
                var finalSize = new FileInfo(path).Length;
                Assert(finalSize <= firstSize * 2, "配置文件反复读写后异常膨胀");
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch { }
            }
        }

        private static void TestLongRunLogConfig()
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "NLog.config");
            Assert(File.Exists(path), "缺少 NLog.config");
            var doc = System.Xml.Linq.XDocument.Load(path);
            var targets = doc.Descendants().Where(e => e.Name.LocalName == "target").ToList();
            var targetNames = new HashSet<string>(targets.Select(t => (string)t.Attribute("name")));
            var rules = doc.Descendants().Where(e => e.Name.LocalName == "logger").ToList();
            Assert(targets.Count >= 2, "日志目标数量不足");
            foreach (var rule in rules)
            {
                var writeTo = (string)rule.Attribute("writeTo");
                if (string.IsNullOrWhiteSpace(writeTo)) continue;
                foreach (var name in writeTo.Split(','))
                {
                    Assert(targetNames.Contains(name.Trim()), "日志规则引用了未定义的目标: " + name);
                }
            }
            foreach (var target in targets)
            {
                Assert(target.Attribute("archiveAboveSize") != null, "日志目标缺少大小轮转配置: " + target.Attribute("name"));
                Assert(target.Attribute("maxArchiveFiles") != null, "日志目标缺少归档数量上限: " + target.Attribute("name"));
            }
        }

        private static void TestRepeatedPlaybackCycles()
        {
            Core.Initialize();
            using (var vlc = new LibVLC("--vout=dummy", "--aout=dummy", "--no-audio", "--drop-late-frames", "--skip-frames"))
            {
                var urls = TestMediaGenerator.EnsureTestUrls();
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    var players = new List<MediaPlayer>();
                    var medias = new List<Media>();
                    var timeChanged = new int[urls.Count];
                    try
                    {
                        for (int i = 0; i < urls.Count; i++)
                        {
                            var media = new Media(vlc, new Uri(urls[i]), ":no-audio", ":vout=dummy");
                            var player = new MediaPlayer(vlc) { EnableHardwareDecoding = false };
                            int index = i;
                            player.TimeChanged += (s, e) => Interlocked.Increment(ref timeChanged[index]);
                            medias.Add(media);
                            players.Add(player);
                            player.Play(media);
                        }
                        AssertAllPlaying(players, timeChanged, urls.Count, "第 " + (cycle + 1) + " 轮重建播放");
                    }
                    finally
                    {
                        foreach (var p in players)
                        {
                            try { if (p.IsPlaying) p.Stop(); } catch { }
                            try { p.Dispose(); } catch { }
                        }
                        foreach (var m in medias)
                        {
                            try { m.Dispose(); } catch { }
                        }
                    }
                }
            }
        }

        private static void TestFillCellAspectRatio()
        {
            Core.Initialize();
            using (var vlc = new LibVLC("--vout=dummy", "--no-audio", "--verbose=0"))
            using (var player = new MediaPlayer(vlc))
            {
                player.AspectRatio = "474:232";
                Assert(player.AspectRatio == "474:232", "LibVLC 铺满宽高比设置未生效");
                player.AspectRatio = null;
            }
        }

        private static void TestNextProjectDefaultTemplate()
        {
            var templatePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, VideoSettings.TemplateFileName);
            var existed = File.Exists(templatePath);
            string backup = null;
            try
            {
                if (existed) backup = File.ReadAllText(templatePath);
                var custom = VideoSettings.CreateDefault();
                custom.FindTab("DjSpZxDQ2").CellUrls[0] = "rtsp://next-project.local/live/cam0";
                custom.Save(templatePath);

                var loaded = VideoSettings.CreateDefault();
                Assert(loaded.FindTab("DjSpZxDQ2").CellUrls[0] == "rtsp://next-project.local/live/cam0",
                    "下一项目默认模板未被加载");
            }
            finally
            {
                try
                {
                    if (existed && backup != null) File.WriteAllText(templatePath, backup);
                    else if (File.Exists(templatePath)) File.Delete(templatePath);
                }
                catch { }
            }
        }

        private static string CreateTempPtzPath()
        {
            return Path.Combine(Path.GetTempPath(), "ptz_selftest_" + Guid.NewGuid().ToString("N") + ".xml");
        }

        private static VideoSettings CreateTestVideoSettings()
        {
            var settings = new VideoSettings();
            settings.DefaultTab = "DjSpZxDQ2";
            settings.LayoutMode = VideoLayoutMode.Grid6;
            settings.EnableSegmentDynamicStreams = true;
            settings.TotalLengthMeters = 500;
            settings.SegmentLengthMeters = 100;
            settings.Tabs.Add(new VideoTabSettings
            {
                Key = "DjSpZxDQ2",
                Header = "2#堆取料机",
                CellUrls = new List<string>
                {
                    "rtsp://cam.local/live/2-main",
                    "rtsp://cam.local/live/2-cab",
                    "rtsp://cam.local/live/2-wheel",
                    "rtsp://cam.local/live/2-belt",
                    string.Empty,
                    string.Empty
                },
                CellNames = new List<string>
                {
                    "2号主机球机", "2号司机室", "2号斗轮上", "2号皮带", "2号动态A", "2号动态B"
                }
            });
            settings.Tabs.Add(new VideoTabSettings
            {
                Key = "DjSpZxDQ3",
                Header = "3#堆取料机",
                CellUrls = new List<string>
                {
                    "rtsp://cam.local/live/3-main",
                    "rtsp://cam.local/live/3-cab",
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    string.Empty
                },
                CellNames = new List<string>
                {
                    "3号主机球机", "3号司机室", string.Empty, string.Empty, string.Empty, string.Empty
                }
            });
            settings.GenerateSegments(false);
            settings.DynamicSegments[0].Urls = new List<string>
            {
                "rtsp://cam.local/live/seg1-a", "rtsp://cam.local/live/seg1-b"
            };
            settings.DynamicSegments[0].Names = new List<string> { "0-100米左球机", "0-100米右球机" };
            settings.Normalize();
            return settings;
        }

        private static List<PtzCameraProfile> CreatePtzSampleCandidates(string tabKey = "DjSpZxDQ2")
        {
            var list = new List<PtzCameraProfile>
            {
                new PtzCameraProfile { TabKey = tabKey, Name = "大华球机A", IPAddress = "10.30.31.1", Port = "37777", UserName = "admin", PassWord = "123", Channel = 1, Vendor = PtzVendor.Dahua, Source = "设置流媒体" },
                new PtzCameraProfile { TabKey = tabKey, Name = "大华球机B", IPAddress = "10.30.31.2", Port = "37777", UserName = "admin", PassWord = "123", Channel = 2, Vendor = PtzVendor.Dahua, Source = "设置流媒体" },
                new PtzCameraProfile { TabKey = tabKey, Name = "大华球机C", IPAddress = "10.30.31.3", Port = "37777", UserName = "admin", PassWord = "123", Channel = 3, Vendor = PtzVendor.Dahua, Source = "设置流媒体" },
                new PtzCameraProfile { TabKey = tabKey, Name = "海康球机D", IPAddress = "10.30.31.4", Port = "8000", UserName = "admin", PassWord = "12345", Channel = 1, Vendor = PtzVendor.Hikvision, Source = "设置流媒体" }
            };
            foreach (var item in list)
            {
                item.Key = PtzCameraProfile.BuildKey(item.TabKey, item.Name);
            }
            return list;
        }

        private static void TestSettingsDeviceNameAndUrlMapping()
        {
            var path = CreateTempPtzPath();
            try
            {
                var settings = CreateTestVideoSettings();
                settings.Save(path);
                var reloaded = VideoSettings.Load(path);
                Assert(reloaded != null, "设置加载失败");
                var tab2 = reloaded.FindTab("DjSpZxDQ2");
                Assert(tab2.CellNames.Count == tab2.CellUrls.Count, "设备名称与流媒体地址数量不一致");
                Assert(tab2.CellNames[1] == "2号司机室" && tab2.CellUrls[1] == "rtsp://cam.local/live/2-cab",
                    "设备名称与流媒体地址对应关系未持久化");
                Assert(reloaded.DynamicSegments[0].Names[0] == "0-100米左球机",
                    "分段动态流设备名称未持久化");

                var tab2Entries = reloaded.GetTabCameraEntries("DjSpZxDQ2", 50);
                Assert(tab2Entries.All(e => e.DeviceName.StartsWith("2") || e.DeviceName.Contains("0-100")),
                    "按大机提取设备时混入了其他大机数据");
                Assert(tab2Entries.Count == 6 &&
                       tab2Entries[4].DeviceName == "0-100米左球机" &&
                       tab2Entries[4].StreamUrl == "rtsp://cam.local/live/seg1-a",
                    "动态分段设备名称与流地址映射错误");

                var tab3Entries = reloaded.GetTabCameraEntries("DjSpZxDQ3", 50);
                Assert(tab3Entries.Count == 4 &&
                       tab3Entries.Count(e => e.StreamUrl.Contains("/live/3-")) == 2 &&
                       tab3Entries.Count(e => e.StreamUrl.Contains("/live/seg1-")) == 2,
                    "切换大机未动态提取对应 Tab 的设置流媒体");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch { } }
        }

        private static void TestPtzCameraCatalog()
        {
            var videoSettings = CreateTestVideoSettings();
            var ptzSettings = new PtzPlatformSettings();

            var tab2 = PtzCameraCatalog.BuildFromSettings(videoSettings, ptzSettings, "DjSpZxDQ2", 50);
            Assert(tab2.Count == 6, "中控平台候选未严格按当前大机设置流媒体生成：" + tab2.Count);
            Assert(tab2.Select(c => c.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count() == tab2.Count,
                "候选摄像头存在重复 Key");
            Assert(tab2.Any(c => c.Name == "0-100米左球机" && c.StreamUrl == "rtsp://cam.local/live/seg1-a"),
                "分段动态流摄像头未进入当前大机候选");
            Assert(tab2.All(c => c.TabKey == "DjSpZxDQ2" && !string.IsNullOrWhiteSpace(c.StreamUrl)),
                "候选摄像头缺少大机归属或流媒体地址");

            // 切换大机：只返回 3# 设置中的 4 台，不串入 2# 的任何设备
            var tab3 = PtzCameraCatalog.BuildFromSettings(videoSettings, ptzSettings, "DjSpZxDQ3", 50);
            Assert(tab3.Count == 4 && tab3.All(c => c.TabKey == "DjSpZxDQ3" &&
                   (c.StreamUrl.Contains("/live/3-") || c.StreamUrl.Contains("/live/seg1-"))),
                "切换大机后中控平台带出了无关摄像头");
        }

        private static void TestPtzSelectionAndUndo()
        {
            var path = CreateTempPtzPath();
            try
            {
                var settings = new PtzPlatformSettings();
                var candidates = CreatePtzSampleCandidates("DjSpZxDQ2");
                var otherTab = CreatePtzSampleCandidates("DjSpZxDQ3");
                Assert(settings.SelectVisibleCameras(candidates, "DjSpZxDQ2").Count == 4,
                    "首次应显示全部 4 个候选");

                var selected = candidates.Take(2).ToList();
                settings.ConfirmPtzSelection(selected, "DjSpZxDQ2");
                settings.Save(path);

                var reloaded = PtzPlatformSettings.Load(path);
                Assert(reloaded.IsSelectionConfirmed("DjSpZxDQ2"), "球机确认状态未持久化");
                var visible = reloaded.SelectVisibleCameras(candidates, "DjSpZxDQ2");
                Assert(visible.Count == 2 && visible.All(v => selected.Any(s => s.Key == v.Key)),
                    "确认后未过滤掉其余摄像头");
                Assert(reloaded.SelectVisibleCameras(otherTab, "DjSpZxDQ3").Count == 4,
                    "2# 的确认操作误影响了 3# 的可选设备");

                reloaded.UndoPtzSelection("DjSpZxDQ2");
                reloaded.Save(path);
                var restored = PtzPlatformSettings.Load(path);
                Assert(!restored.IsSelectionConfirmed("DjSpZxDQ2"), "撤回球机状态未持久化");
                Assert(restored.SelectVisibleCameras(candidates, "DjSpZxDQ2").Count == 4,
                    "撤回后未恢复全部可选项");
                Assert(restored.GetConfirmedKeys("DjSpZxDQ2").Count == 2, "撤回后丢失上次勾选记录");

                restored.ConfirmPtzSelection(candidates.Skip(2).Take(2), "DjSpZxDQ2");
                restored.Save(path);
                var final = PtzPlatformSettings.Load(path);
                Assert(final.SelectVisibleCameras(candidates, "DjSpZxDQ2").Count == 2 &&
                       final.GetConfirmedKeys("DjSpZxDQ2").All(k => candidates.Skip(2).Any(c => c.Key == k)),
                    "重新选择球机后过滤结果错误");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch { } }
        }

        private static void TestPtzAuthAndUndo()
        {
            var path = CreateTempPtzPath();
            try
            {
                var camera = CreatePtzSampleCandidates()[0];
                var settings = new PtzPlatformSettings();
                var auth = settings.EnsureAuth(camera);
                Assert(auth != null && !auth.Confirmed, "首次授权信息应为待确认状态");

                settings.ConfirmAuth(camera, "10.30.31.200", "37777", "operator", "first-pwd", 7);
                settings.Save(path);

                var reloaded = PtzPlatformSettings.Load(path);
                Assert(reloaded.IsAuthConfirmed(camera.Key), "授权确认状态未持久化");
                var savedAuth = reloaded.FindAuth(camera.Key);
                Assert(savedAuth.IPAddress == "10.30.31.200" && savedAuth.UserName == "operator" &&
                       savedAuth.PassWord == "first-pwd" && savedAuth.Channel == 7,
                    "授权登录参数未持久化");

                Assert(reloaded.UndoAuth(camera.Key), "撤回授权失败");
                reloaded.Save(path);
                var unlocked = PtzPlatformSettings.Load(path);
                Assert(!unlocked.IsAuthConfirmed(camera.Key), "撤回授权后仍被锁定");

                unlocked.ConfirmAuth(camera, "10.30.31.201", "8000", "admin2", "second-pwd", 3);
                unlocked.Save(path);
                var finalAuth = PtzPlatformSettings.Load(path).FindAuth(camera.Key);
                Assert(finalAuth.Confirmed && finalAuth.IPAddress == "10.30.31.201" &&
                       finalAuth.PassWord == "second-pwd" && finalAuth.Channel == 3,
                    "撤回后重新填写的授权信息未持久化");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch { } }
        }

        private static void TestPtzCustomHikvisionCamera()
        {
            var path = CreateTempPtzPath();
            try
            {
                var settings = new PtzPlatformSettings();
                var created = settings.AddCustomCamera(PtzVendor.Hikvision, "海康斗轮球机",
                    "10.30.31.88", "8000", "admin", "hk-pwd", 2, "DjSpZxDQ2", "rtsp://cam.local/live/hk-wheel");
                Assert(created.Key.StartsWith("TAB-DjSpZxDQ2|"), "摄像头 Key 应归属当前大机且厂商无关");
                Assert(created.Vendor == PtzVendor.Hikvision && created.VendorName == "海康威视",
                    "海康球机厂商字段错误");
                Assert(settings.IsSelectionConfirmed("DjSpZxDQ2") && settings.IsAuthConfirmed(created.Key),
                    "新增球机未自动确认并锁定授权");
                settings.Save(path);

                var reloaded = PtzPlatformSettings.Load(path);
                Assert(reloaded.CustomCameras.Count == 1, "新增海康球机未持久化");
                var videoSettings = CreateTestVideoSettings();
                var catalog = PtzCameraCatalog.BuildFromSettings(videoSettings, reloaded, "DjSpZxDQ2", 50);
                Assert(catalog.Any(c => c.Key == created.Key && c.Vendor == PtzVendor.Hikvision),
                    "新增海康球机未并入当前大机候选目录");
                var other = PtzCameraCatalog.BuildFromSettings(videoSettings, reloaded, "DjSpZxDQ3", 50);
                Assert(!other.Any(c => c.Key == created.Key), "自定义球机泄露到其他大机");

                reloaded.RemoveCustomCamera(created.Key);
                reloaded.Save(path);
                Assert(PtzPlatformSettings.Load(path).CustomCameras.Count == 0, "删除自定义球机未持久化");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch { } }
        }

        private static void TestPtzPerCameraVendorFlexible()
        {
            var path = CreateTempPtzPath();
            try
            {
                const string tab = "DjSpZxDQ2";
                var candidates = CreatePtzSampleCandidates(tab);
                var settings = new PtzPlatformSettings();

                // 场景 1：现场全是大华
                settings.SetVendorChoice(candidates[3].Key, PtzVendor.Dahua);
                settings.ConfirmPtzSelection(candidates, tab);
                settings.Save(path);
                var allDahua = PtzPlatformSettings.Load(path);
                Assert(allDahua.SelectVisibleCameras(candidates, tab).All(c => c.Vendor == PtzVendor.Dahua),
                    "全大华场景厂商配置未持久化");
                Assert(allDahua.AuthProfiles.Count == 4 &&
                       allDahua.AuthProfiles.All(a => a.Vendor == PtzVendor.Dahua),
                    "全大华场景授权厂商未同步");

                // 场景 2：撤回后改为全海康
                allDahua.UndoPtzSelection(tab);
                allDahua.Save(path);
                var restored = PtzPlatformSettings.Load(path);
                Assert(restored.SelectVisibleCameras(candidates, tab).Count == 4, "撤回后未恢复全部候选");
                foreach (var c in candidates) restored.SetVendorChoice(c.Key, PtzVendor.Hikvision);
                restored.ConfirmPtzSelection(candidates, tab);
                restored.Save(path);
                var allHik = PtzPlatformSettings.Load(path);
                Assert(allHik.SelectVisibleCameras(candidates, tab).All(c => c.Vendor == PtzVendor.Hikvision),
                    "全海康场景厂商配置未持久化");

                // 场景 3：混合环境仅多选 2 台，一台大华一台海康，其余不再出现
                allHik.UndoPtzSelection(tab);
                allHik.SetVendorChoice(candidates[0].Key, PtzVendor.Dahua);
                allHik.SetVendorChoice(candidates[1].Key, PtzVendor.Hikvision);
                allHik.ConfirmPtzSelection(new[] { candidates[0], candidates[1] }, tab);
                allHik.Save(path);
                var mixed = PtzPlatformSettings.Load(path);
                var visible = mixed.SelectVisibleCameras(candidates, tab);
                Assert(visible.Count == 2, "混合场景未过滤未选摄像头");
                Assert(visible.Any(c => c.Key == candidates[0].Key && c.Vendor == PtzVendor.Dahua) &&
                       visible.Any(c => c.Key == candidates[1].Key && c.Vendor == PtzVendor.Hikvision),
                    "混合场景逐台厂商未保持");
                Assert(mixed.FindAuth(candidates[0].Key).Vendor == PtzVendor.Dahua &&
                       mixed.FindAuth(candidates[1].Key).Vendor == PtzVendor.Hikvision,
                    "混合场景授权厂商与所选厂商不一致");

                // 撤回后厂商选择不丢失，可再次自由调整
                mixed.UndoPtzSelection(tab);
                mixed.Save(path);
                var again = PtzPlatformSettings.Load(path);
                Assert(again.SelectVisibleCameras(candidates, tab).Count == 4 &&
                       again.GetVendorChoice(candidates[0].Key) == PtzVendor.Dahua &&
                       again.GetVendorChoice(candidates[1].Key) == PtzVendor.Hikvision,
                    "撤回后逐台厂商配置丢失");
            }
            finally { try { if (File.Exists(path)) File.Delete(path); } catch { } }
        }

        private static void TestPtzCommandMappingAndIsolation()
        {
            var actions = Enum.GetValues(typeof(PtzAction)).Cast<PtzAction>().ToArray();
            Assert(actions.Length == 14, "云台动作数量不符");
            Assert(actions.Select(PtzCommandMapper.GetDahuaCommand).Distinct().Count() == actions.Length,
                "大华云台命令映射存在重复");
            Assert(actions.Select(PtzCommandMapper.GetHikvisionCommand).Distinct().Count() == actions.Length,
                "海康云台命令映射存在重复");
            Assert(PtzCommandMapper.GetDahuaCommand(PtzAction.FocusNear) == 6,
                "大华焦距增加命令错误（原版曾误用变倍命令）");
            Assert(PtzCommandMapper.GetHikvisionCommand(PtzAction.Up) == 21 &&
                   PtzCommandMapper.GetHikvisionCommand(PtzAction.ZoomIn) == 11,
                "海康云台命令码错误");
            Assert(PtzCommandMapper.ToDahuaChannel(8) == 7 && PtzCommandMapper.ToHikvisionChannel(8) == 8,
                "大华/海康通道号基准转换错误");
            Assert(PtzCommandMapper.NormalizeSpeed(99) == 8 && PtzCommandMapper.NormalizeSpeed(-1) == 1,
                "云台速度限幅错误");
            int p1, p2;
            PtzCommandMapper.GetDahuaParameters(PtzAction.UpLeft, 5, out p1, out p2);
            Assert(p1 == 5 && p2 == 5, "大华斜向移动速度参数错误");
            PtzCommandMapper.GetDahuaParameters(PtzAction.ZoomIn, 5, out p1, out p2);
            Assert(p1 == 0 && p2 == 5, "大华变倍速度参数错误");

            using (var dahua = PtzControllerFactory.Create(PtzVendor.Dahua))
            using (var hik = PtzControllerFactory.Create(PtzVendor.Hikvision))
            {
                Assert(dahua.Vendor == PtzVendor.Dahua && hik.Vendor == PtzVendor.Hikvision,
                    "球机控制器工厂厂商错误");
                var auth = new PtzAuthProfile { IPAddress = "127.0.0.1", Port = "8000",
                    UserName = "admin", PassWord = "12345", Channel = 1, Vendor = PtzVendor.Hikvision };
                var ok = hik.Login(auth);
                if (!ok)
                {
                    Assert(!string.IsNullOrWhiteSpace(hik.LastError) && hik.LastError.Contains("HCNetSDK.dll"),
                        "缺少海康 SDK 时应给出明确提示而非崩溃");
                }
            }
        }

        private sealed class PtzFormProbe : RealPlayAndPTZD
        {
            public void RaiseLoad()
            {
                OnLoad(EventArgs.Empty);
            }
        }

        private static void TestPtzFormInitialization()
        {
            using (var form = new PtzFormProbe())
            {
                var videoSettings = CreateTestVideoSettings();
                form.VideoSettings = videoSettings;
                form.PtzSettings = new PtzPlatformSettings();
                form.CurrentTabKey = "DjSpZxDQ2";
                form.RedisValue = "2";
                form.RaiseLoad();

                var cameraCombo = form.Controls.Find("camera_comboBox", true).OfType<ComboBox>().FirstOrDefault();
                var grid = form.Controls.Find("dgvPtzCameras", true).OfType<DataGridView>().FirstOrDefault();
                var undoPtz = form.Controls.Find("undoPtz_button", true).OfType<Button>().FirstOrDefault();
                var ipBox = form.Controls.Find("ip_textBox", true).OfType<TextBox>().FirstOrDefault();
                var loginButton = form.Controls.Find("login_button", true).OfType<Button>().FirstOrDefault();
                var confirmAuth = form.Controls.Find("confirmAuth_button", true).OfType<Button>().FirstOrDefault();
                var undoAuth = form.Controls.Find("undoAuth_button", true).OfType<Button>().FirstOrDefault();
                var vendorCol = grid != null ? grid.Columns["colVendor"] as DataGridViewComboBoxColumn : null;

                Assert(cameraCombo != null && cameraCombo.Items.Count == 6,
                    "中控平台未按 2# 设置流媒体带出 6 台候选");
                Assert(grid != null && grid.Rows.Count == 6 && grid.Columns.Contains("colSelect") &&
                       grid.Columns.Contains("colUrl"),
                    "中控平台多选表未显示设置中的设备名称与流媒体地址");
                Assert(grid.Rows.Cast<DataGridViewRow>().Any(r =>
                       (r.Cells["colName"].Value ?? "").ToString() == "2号司机室" &&
                       (r.Cells["colUrl"].Value ?? "").ToString() == "rtsp://cam.local/live/2-cab"),
                    "中控平台未带出设置中的设备名称与流地址对应关系");
                Assert(vendorCol != null && vendorCol.Items.Count == 2 &&
                       vendorCol.Items.Contains("大华") && vendorCol.Items.Contains("海康威视"),
                    "中控平台缺少逐台大华/海康厂商选择列");
                Assert(grid.ScrollBars == ScrollBars.Vertical &&
                       grid.Columns.GetColumnsWidth(DataGridViewElementStates.Visible) <= grid.Width - 20,
                    "中控平台设备表存在左右滚动条或列宽超出视野");
                Assert(form.ClientSize.Width == 860 && form.ClientSize.Height >= 660 &&
                       form.ClientSize.Height <= 690 && grid.Height >= 156 && grid.Height <= 170 &&
                       grid.Height - Math.Max(24, grid.ColumnHeadersHeight) >= Math.Max(grid.RowTemplate.Height, 25) * 5,
                    "中控平台设备表未达到可完整显示 5 条数据的高度");
                Assert(form.BackColor == System.Drawing.Color.FromArgb(30, 30, 36),
                    "中控平台未采用与项目一致的深色风格");
                Assert(undoPtz != null && undoAuth != null && confirmAuth != null && loginButton != null,
                    "中控平台撤回与授权控件缺失");
                var helpBtn = form.Controls.Find("help_button", true).FirstOrDefault() as Button;
                Assert(helpBtn != null && helpBtn.Text.Trim() == "?", "中控平台缺少操作说明问号按钮");
                Assert(!undoAuth.Enabled, "未确认授权时不应允许撤回");
                Assert(confirmAuth.Enabled == ipBox.Enabled,
                    "授权文本框可编辑状态与确认按钮状态不一致");
                Assert(form.Text.Contains("2#堆取料机"), "中控平台标题未带出当前大机名称");

                // 切换大机后点击中控平台：只显示 3# 的 4 台设备
                form.RefreshFromSettings(videoSettings, new PtzPlatformSettings(), "DjSpZxDQ3", 50);
                Assert(cameraCombo.Items.Count == 4 && grid.Rows.Count == 4 &&
                       grid.Rows.Cast<DataGridViewRow>().All(r =>
                           (r.Cells["colUrl"].Value ?? "").ToString().Contains("/live/3-") ||
                           (r.Cells["colUrl"].Value ?? "").ToString().Contains("/live/seg1-")),
                    "切换大机后中控平台未动态切换为对应流媒体设备");
                Assert(form.Text.Contains("3#堆取料机"), "切换大机后标题未更新");
            }
        }

        private static void TestOperationHelp()
        {
            Assert(OperationHelp.ValidateContent(), "操作说明内容缺失或未覆盖设置与中控平台新增功能");
            const System.Reflection.BindingFlags fieldFlags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic;
            Assert(typeof(MainWindow).GetField("HelpButton", fieldFlags) == null, "主界面不应保留多余的操作说明按钮");
            Assert(typeof(SettingsWindow).GetField("HelpButton", fieldFlags) != null, "设置窗口缺少右上角问号入口");
            Assert(typeof(HelpWindow).GetMethod("SelectSection") != null, "操作说明弹窗缺少页签定位方法");
        }

        private static void TestLongRunHardening()
        {
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;

            // 1) 播放健康状态必须由并发集合承载，防止 UI 线程与 VLC 回调并发写坏 Dictionary
            Assert(typeof(MainWindow).GetField("_lastVideoUpdateTime", flags)?.FieldType ==
                   typeof(System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>),
                "视频活动时间戳集合不是并发安全集合");
            Assert(typeof(MainWindow).GetField("_consecutiveFailures", flags)?.FieldType ==
                   typeof(System.Collections.Concurrent.ConcurrentDictionary<string, int>),
                "视频连续失败计数集合不是并发安全集合");
            Assert(typeof(MainWindow).GetField("_isolatedAt", flags)?.FieldType ==
                   typeof(System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>),
                "视频隔离时间戳集合不是并发安全集合");

            // 2) Redis 必须每次从连接池取独立客户端，避免多线程共用连接与离线连接永久污染
            var executeMethods = typeof(RedisBase).GetMethods(flags).Where(m => m.Name == "Execute").ToList();
            Assert(executeMethods.Any(m => m.IsGenericMethodDefinition) &&
                   executeMethods.Any(m => !m.IsGenericMethodDefinition),
                "RedisBase 缺少连接池线程安全执行入口");
            Assert(typeof(RedisString).GetMethod("Get", new[] { typeof(string) }) != null &&
                   typeof(RedisString).GetMethod("Set", new[] { typeof(string), typeof(string) }) != null,
                "RedisString 读写入口缺失");
            // 3) 球机按住方向键切换/关闭时必须主动发送停止命令
            Assert(typeof(RealPlayAndPTZD).GetField("_activePtzAction", flags) != null &&
                   typeof(RealPlayAndPTZD).GetMethod("StopActivePtz", flags) != null,
                "中控平台缺少云台持续动作停止保护");

            // 4) 全局异常兜底 App 真正参与启动（命名空间一致），心跳互斥体复用与日志节流
            Assert(typeof(LibVLCSharpIOT.App).GetField("_heartbeatMutex", flags) != null, "心跳互斥体未复用");
            Assert(Assembly.GetExecutingAssembly().GetType("LibVLCSharpLg.App") == null,
                "App.xaml 与 App.xaml.cs 命名空间不一致，导致异常兜底代码未生效");
            Assert(typeof(CameraSchedulerService).GetMethod("WarnStatusThrottled", flags) != null,
                "大机状态告警未做节流");
        }

        private static void TestProjectAndTabNameEditing()
        {
            Assert(VideoSettings.DefaultProjectName == "涟钢料场视频监控", "默认项目名称不符");
            var defaults = VideoSettings.CreateDefault();
            Assert(defaults.ProjectName == "涟钢料场视频监控", "默认配置未带出项目名称");
            Assert(defaults.Tabs.Count == 4 &&
                   defaults.Tabs.Select(t => t.Header).SequenceEqual(new[]
                   {
                       "2#堆取料机", "3#堆取料机", "4#堆取料机", "5#堆取料机"
                   }),
                "默认 Tab 名称不符");

            var path = Path.Combine(Path.GetTempPath(), "vlc_names_" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                defaults.ProjectName = "涟钢新料场监控";
                defaults.Tabs[0].Header = "1号大机主画面";
                defaults.Tabs[1].Header = "7#堆取料机";
                defaults.Save(path);
                var reloaded = VideoSettings.Load(path);
                Assert(reloaded.ProjectName == "涟钢新料场监控", "项目名称未持久化");
                Assert(reloaded.Tabs[0].Header == "1号大机主画面" &&
                       reloaded.Tabs[1].Header == "7#堆取料机",
                    "Tab 名称未持久化");

                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                var window = new SettingsWindow(reloaded, reloaded.Tabs[0].Key);
                var projectBox = typeof(SettingsWindow).GetField("ProjectNameBox", flags)
                    ?.GetValue(window) as System.Windows.Controls.TextBox;
                var headerBox = typeof(SettingsWindow).GetField("TabHeaderBox", flags)
                    ?.GetValue(window) as System.Windows.Controls.TextBox;
                var countBox = typeof(SettingsWindow).GetField("TabCountBox", flags)
                    ?.GetValue(window) as System.Windows.Controls.TextBox;
                Assert(projectBox != null && projectBox.Text == "涟钢新料场监控", "设置窗口未带出项目名称");
                Assert(headerBox != null && headerBox.Text == "1号大机主画面", "设置窗口未带出当前 Tab 名称");
                Assert(countBox != null && countBox.Text == "4", "设置窗口未带出 Tab 页面数量");
                window.Close();
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch { }
            }
        }

        private static void TestDynamicTabCount()
        {
            var settings = VideoSettings.CreateDefault();
            Assert(settings.Tabs.Count == 4, "默认应为 4 个 Tab");
            var cellCount = VideoLayoutEngine.Build(settings).VideoCount;
            var firstHeader = settings.Tabs[0].Header;
            var firstUrl = settings.Tabs[0].CellUrls[0];

            settings.SetTabCount(6);
            Assert(settings.Tabs.Count == 6, "动态扩展 6 个 Tab 失败");
            Assert(settings.Tabs[0].Header == firstHeader && settings.Tabs[0].CellUrls[0] == firstUrl,
                "扩展时丢失已有 Tab 配置");
            Assert(settings.Tabs.Select(t => t.Key).Distinct().Count() == 6, "新增 Tab Key 重复");
            Assert(settings.Tabs.All(t => t.CellUrls.Count >= cellCount), "新增 Tab 未初始化逐条宫格地址");
            Assert(settings.Tabs[4].Key == "DjSpZxDQ6" && settings.Tabs[5].Key == "DjSpZxDQ7",
                "新增 Tab 大机编号不匹配");

            settings.SetTabCount(8);
            Assert(settings.Tabs.Count == 8, "动态扩展 8 个 Tab 失败");
            settings.SetTabCount(3);
            Assert(settings.Tabs.Count == 3 && settings.Tabs.Any(t => t.Key == settings.DefaultTab),
                "裁剪 Tab 后默认启动 Tab 无效");

            var path = Path.Combine(Path.GetTempPath(), "vlc_tabs_" + Guid.NewGuid().ToString("N") + ".xml");
            try
            {
                settings.Tabs[0].Header = "自定义1#大机";
                settings.Save(path);
                var reloaded = VideoSettings.Load(path);
                Assert(reloaded.Tabs.Count == 3 && reloaded.Tabs[0].Header == "自定义1#大机",
                    "动态 Tab 数量与名称未持久化");
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); } catch { }
            }

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var fresh = VideoSettings.CreateDefault();
            var window = new SettingsWindow(fresh, fresh.DefaultTab);
            var countBox = typeof(SettingsWindow).GetField("TabCountBox", flags)
                ?.GetValue(window) as System.Windows.Controls.TextBox;
            Assert(countBox != null, "设置窗口缺少 Tab 数量输入框");
            countBox.Text = "6";
            var handler = typeof(SettingsWindow).GetMethod("ApplyTabCountButton_Click", flags);
            Assert(handler != null, "设置窗口缺少生成 Tab 页面按钮");
            handler.Invoke(window, new object[] { handler, new System.Windows.RoutedEventArgs() });
            var working = typeof(SettingsWindow).GetField("_working", flags)?.GetValue(window) as VideoSettings;
            Assert(working != null && working.Tabs.Count == 6, "设置窗口生成 Tab 页面未生效");
            window.Close();
        }

        private static void TestSettingsPasswordGate()
        {
            Assert(AppPassword.DefaultPassword == "Stock@2026", "默认设置密码不符");
            Assert(AppPassword.GetSettingsPassword() == "Stock@2026", "App.config 未配置默认登录密码");
            Assert(AppPassword.Validate("Stock@2026") && !AppPassword.Validate("wrong"),
                "默认密码校验结果不正确");

            var configPath = AppDomain.CurrentDomain.SetupInformation.ConfigurationFile;
            var original = File.ReadAllText(configPath);
            Assert(original.Contains("VideoSettingsPassword"), "运行配置缺少 VideoSettingsPassword");
            try
            {
                var changed = original.Replace(
                    "key=\"VideoSettingsPassword\" value=\"Stock@2026\"",
                    "key=\"VideoSettingsPassword\" value=\"Selftest@9999\"");
                Assert(changed != original, "未能在 App.config 中找到默认密码项");
                File.WriteAllText(configPath, changed);
                Assert(AppPassword.GetSettingsPassword() == "Selftest@9999",
                    "修改 App.config 后登录密码未同步");
                Assert(AppPassword.Validate("Selftest@9999") && !AppPassword.Validate("Stock@2026"),
                    "修改 App.config 后旧密码仍可登录");
            }
            finally
            {
                try { File.WriteAllText(configPath, original); } catch { }
            }
            Assert(AppPassword.GetSettingsPassword() == "Stock@2026", "恢复 App.config 后密码未还原");
            Assert(typeof(AppPassword).GetMethod("TryShowLogin") != null &&
                   typeof(PasswordDialog).GetProperty("IsAuthenticated") != null,
                "设置登录弹窗入口缺失");
        }

        private static void TestDynamicIntegration()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            // 1) 设置窗口仅改数量与名称、直接点「应用」也必须生效
            var settings = VideoSettings.CreateDefault();
            var window = new SettingsWindow(settings, settings.DefaultTab);
            var countBox = (System.Windows.Controls.TextBox)typeof(SettingsWindow)
                .GetField("TabCountBox", flags).GetValue(window);
            var projectBox = (System.Windows.Controls.TextBox)typeof(SettingsWindow)
                .GetField("ProjectNameBox", flags).GetValue(window);
            var headerBox = (System.Windows.Controls.TextBox)typeof(SettingsWindow)
                .GetField("TabHeaderBox", flags).GetValue(window);
            countBox.Text = "6";
            projectBox.Text = "动态衔接测试项目";
            headerBox.Text = "自定义1号大机";
            var commit = typeof(SettingsWindow).GetMethod("CommitGeneralFields", flags);
            Assert(commit != null && (bool)commit.Invoke(window, null), "设置窗口提交失败");
            var working = (VideoSettings)typeof(SettingsWindow).GetField("_working", flags).GetValue(window);
            Assert(working.Tabs.Count == 6, "直接点应用未采用修改后的 Tab 数量");
            Assert(working.ProjectName == "动态衔接测试项目", "直接点应用未采用修改后的项目名称");
            Assert(working.Tabs[0].Header == "自定义1号大机", "直接点应用未采用修改后的 Tab 名称");
            window.Close();

            // 2) 调度器按 App.config 中 MoveStacker{n} 动态扩展大机点位（支持 6/8 台等）
            System.Configuration.ConfigurationManager.AppSettings.Set("MoveStacker6", "KeyDynamicTest");
            try
            {
                var scheduler = new CameraSchedulerService();
                var urls = (Dictionary<string, string>)typeof(CameraSchedulerService)
                    .GetField("_machineOpcUrls", flags).GetValue(scheduler);
                var wzTags = (Dictionary<string, string>)typeof(CameraSchedulerService)
                    .GetField("_tagAddressReclaimerDqWzList", flags).GetValue(scheduler);
                Assert(urls.ContainsKey("6") && urls["6"] == "KeyDynamicTest" &&
                       wzTags.ContainsKey("6") && wzTags["6"] == "dldqlj6DqZxWz",
                    "调度器未动态识别新增大机 MoveStacker6");
            }
            finally
            {
                System.Configuration.ConfigurationManager.AppSettings.Set("MoveStacker6", null);
            }

            // 3) 自定义 TabKey 不含数字时不应在切换 Tab 时抛异常
            var extract = typeof(MainWindow).GetMethod("ExtractNumber",
                flags | BindingFlags.Static);
            Assert(extract != null && (int)extract.Invoke(null, new object[] { "CustomKey" }) == 0 &&
                   (int)extract.Invoke(null, new object[] { "DjSpZxDQ8" }) == 8,
                "Tab 编号解析未做兼容兜底");
        }
    }
}
