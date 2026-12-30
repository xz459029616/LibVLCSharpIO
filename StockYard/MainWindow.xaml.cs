using LibVLCSharp.Shared;
using LibVLCSharpLg.common;
using LibVLCSharpLg.entity;
using NLog;
using ServiceStack;
using ServiceStack.Redis;
using StockYard.common;
using StockYard.dto;
using StockYard.entity;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Linq;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using VerticalAlignment = System.Windows.VerticalAlignment;
using MessageBox = System.Windows.MessageBox;
using Label = System.Windows.Controls.Label;
using System.Text.RegularExpressions;

namespace LibVLCSharpLg
{
    /// <summary>
    /// 视频项类 - 管理单个视频
    /// </summary>
    public class VideoItem
    {
        public string Url { get; set; }
        public LibVLCSharp.Shared.MediaPlayer Player { get; set; }
        public LibVLCSharp.WinForms.VideoView WinFormsView { get; set; }
        public WindowsFormsHost Host { get; set; }
        public Border VideoBorder { get; set; }
        public bool IsMainVideo { get; set; }
        public int Position { get; set; }
        public string TabKey { get; set; }
        public bool IsPlaying { get; set; }
        public Media Media { get; set; }
        /// <summary>单路无信号遮罩标签，与 Host 共存于同一容器，隔离时不销毁 WinForms 控件</summary>
        public Label SignalLabel { get; set; }
        /// <summary>播放代次：Tab 切换或换流时递增，阻止过期 Play 任务操作已释放的播放器</summary>
        public int PlayGeneration;
        /// <summary>当前宫格实际宽高比（W:H），每路视频独立持有</summary>
        public string TargetAspectRatio { get; set; }
        /// <summary>首播是否已启动</summary>
        public bool PlaybackStarted { get; set; }
    }

    /// <summary>
    /// 视频Tab项类 - 管理整个Tab页面的视频
    /// </summary>
    public class VideoTabItem : TabItem
    {
        public List<VideoItem> VideoItems { get; } = new List<VideoItem>();
        public List<LibVLCSharp.Shared.MediaPlayer> Players { get; } = new List<LibVLCSharp.Shared.MediaPlayer>();
        public List<WindowsFormsHost> Hosts { get; } = new List<WindowsFormsHost>();
        public List<LibVLCSharp.WinForms.VideoView> WinFormsViews { get; } = new List<LibVLCSharp.WinForms.VideoView>();
        public Grid VideoGrid { get; set; }
        public bool VideosLoaded { get; set; }
        public string FailureKey { get; set; }
        public VideoItem MainVideoItem { get; set; }
        public string TabKey { get; set; }
    }

    /// <summary>
    /// Window1.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window
    {
        #region 接口数据相关
        private readonly object _statusLock = new object();
        private Dictionary<string, string> tagAddressReclaimerDqWzList = new Dictionary<string, string> { { "2", "dldqlj2DqZxWz" }, { "3", "dldqlj3DqZxWz" }, { "4", "dldqlj4DqZxWz" }, { "5", "dldqlj5DqZxWz" } }; //大机位置
        private Dictionary<string, string> tagAddressReclaimerDqJdList = new Dictionary<string, string> { { "2", "dldqlj2DqHzJd" }, { "3", "dldqlj3DqHzJd" }, { "4", "dldqlj4DqHzJd" }, { "5", "dldqlj5DqHzJd" } }; //大机回转角度

        // 添加视频状态监控相关字段
        private DispatcherTimer _videoHealthMonitorTimer;
        // VLC 解码线程与 WPF UI 线程会并发读写这些状态，必须使用线程安全集合，否则长期运行可能破坏 Dictionary 内部结构
        private readonly ConcurrentDictionary<string, DateTime> _lastVideoUpdateTime = new ConcurrentDictionary<string, DateTime>();
        private readonly ConcurrentDictionary<string, int> _consecutiveFailures = new ConcurrentDictionary<string, int>();
        private readonly ConcurrentDictionary<string, DateTime> _isolatedAt = new ConcurrentDictionary<string, DateTime>();
        private const int MAX_RETRY_COUNT = 3; // 单路视频连续失败达到阈值后仅隔离该路，不无限重启
        private const int HEALTH_CHECK_INTERVAL = 5000; // 5秒检查一次
        private const int HEALTH_CHECK_TICKS_PER_REPROBE = 12; // 每约 60 秒对已隔离视频做一次低开销重连探测
        private const int MAX_REPROBE_PER_TICK = 2; // 单轮最多重连 2 路，避免网络恢复瞬间并发风暴
        private int _healthCheckTicks;
        private int _healthCheckRunning;
        private readonly TimeSpan VIDEO_TIMEOUT = TimeSpan.FromSeconds(12);
        private readonly TimeSpan ISOLATED_REPROBE_INTERVAL = TimeSpan.FromSeconds(60);

        private List<CameraInfo> CameraInfoList;

        #endregion
        private bool _isShrunk = false;
        private CameraSchedulerService _cameraScheduler;

        // 动态流设置与当前 Tab
        private string _currentTabKey;
        private VideoSettings _videoSettings;
        private VideoLayoutSpec _layoutSpec;

        // 缓存头部面板引用
        private TabPanel _mainTabHeaderPanel;
        private TabPanel _runningTabHeaderPanel;

        private DispatcherTimer _memoryMonitorTimer;

        [DllImport("user32.dll")]
        private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        // 线程安全集合
        private readonly ConcurrentDictionary<string, VideoTabItem> _videoTabs = new ConcurrentDictionary<string, VideoTabItem>();
        // 资源管理
        private readonly CancellationTokenSource _globalCts = new CancellationTokenSource();
        private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);
        // 限制同时进入 libvlc_media_player_play 的线程数，避免 13/25 路同时握手打满线程池
        private readonly SemaphoreSlim _playGate = new SemaphoreSlim(4, 4);
        private RealPlayAndPTZD _realPlayForm;

        // 使用DispatcherTimer替代System.Timers.Timer
        private DispatcherTimer _mainTimer;

        private LibVLC _libVLC;
        private bool _isSwitching = false;

        private bool _isOnload = false;

        private string _lastRedisValue = null; // 添加类级别变量存储上次的值
        private string _NowRedisValue = null; // 添加类级别变量存储档期啊的值
        //定义日志
        private static Logger logger = LogManager.GetCurrentClassLogger();

        private static readonly string BaseServerHost = ConfigurationManager.AppSettings["BaseServerHost"].ToString(); //权限服务器请求地址
        private static readonly string BusinessServerHost = ConfigurationManager.AppSettings["BusinessServerHost"].ToString(); //业务服务器请求地址
        private static readonly string BusinessServerHost2 = ConfigurationManager.AppSettings["BusinessServerHost2"].ToString(); //业务服务器请求地址
        private static readonly string loginname = ConfigurationManager.AppSettings["loginname"].ToString(); //登录请求账号
        private static readonly string loginpassword = ConfigurationManager.AppSettings["loginpassword"].ToString(); //登录请求密码

        private static readonly string CurrentMachine = ConfigurationManager.AppSettings["CurrentMachineNo"].ToString(); //当前大机编号

        /// </summary>
        private Dictionary<string, string> dicCarmerZxPileModel = new Dictionary<string, string> { { "1", "SpJkIOT" } };

        public OpcClient opcClient;
        private OpcClient opcClientD2;//2号堆取料机
        private OpcClient opcClientD3;//3号堆取料机
        private OpcClient opcClientD4;//4号堆取料机
        private OpcClient opcClientD5;//5号堆取料机

        public string opcUrl;
        private string opcUrlD2;
        private string opcUrlD3;
        private string opcUrlD4;
        private string opcUrlD5;

        public MainWindow()
        {
            InitializeComponent();
            _cameraScheduler = new CameraSchedulerService();
            try
            {
                this.opcUrl = ConfigurationManager.AppSettings["Electric"] ?? "";
                this.opcUrlD2 = ConfigurationManager.AppSettings["MoveStacker2"].ToString();
                this.opcUrlD3 = ConfigurationManager.AppSettings["MoveStacker3"].ToString();
                this.opcUrlD4 = ConfigurationManager.AppSettings["MoveStacker4"].ToString();
                this.opcUrlD5 = ConfigurationManager.AppSettings["MoveStacker5"].ToString();
                this.opcClientD2 = new OpcClient(this.opcUrlD2);
                this.opcClientD3 = new OpcClient(this.opcUrlD3);
                this.opcClientD4 = new OpcClient(this.opcUrlD4);
                this.opcClientD5 = new OpcClient(this.opcUrlD5);

                // 加载持久化设置（默认启动 Tab / 流地址 / 宫格布局）
                _videoSettings = VideoSettings.Load();
                _layoutSpec = VideoLayoutEngine.Build(_videoSettings);

                // 初始化LibVLC核心
                Core.Initialize();
                _libVLC = CreateLibVLC();

                // 初始化视频配置
                InitializeRunningCameras();

                // 新增：初始化视频健康监控
                InitializeVideoHealthMonitor();

                // 新增：检测第二屏幕并设置窗口位置 
                // 在窗口加载完成后设置屏幕
                this.Loaded += (s, e) => DetectAndSetWindowDisplay();

            }
            catch (Exception ex)
            {
                logger.Error("Methond:MainWindow:" + ex.Message);
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // 启动 Tab 以持久化配置为准，避免定时器首次触发时强行切回旧配置
                _NowRedisValue = _currentTabKey != null && _currentTabKey.Length > 1
                    ? ExtractNumber(_currentTabKey).ToString()
                    : CurrentMachine;
                _lastRedisValue = _NowRedisValue;

                // 初始化定时器
                InitializeTimer();

                // 启动内存监控（等稳定之后可以注释）
                StartMemoryMonitor();

            }
            catch (Exception ex)
            {
                logger.Error("Methond:Window_Loaded:" + ex.Message);
            }
        }

        /// <summary>
        /// 根据播放设置创建 LibVLC 实例：限制每路解码线程，避免 13 路视频争抢 CPU 导致界面卡顿
        /// </summary>
        private LibVLC CreateLibVLC()
        {
            var primary = new List<string>
            {
                "--drop-late-frames",
                "--skip-frames",
                "--avcodec-hurry-up",
                "--avcodec-threads=2",
                "--no-xlib",
                "--network-caching=" + _videoSettings.NetworkCaching,
                "--rtsp-frame-buffer-size=500000",
                "--codec=avcodec",
                "--verbose=0",
                "--no-audio",
                "--no-video-title-show",
                "--no-osd",
                "--no-stats",
                "--no-snapshot-preview",
                "--no-sub-autodetect-file",
                "--no-spu",
                "--vout=direct3d11"
            };
            if (_videoSettings.RtspOverTcp) primary.Add("--rtsp-tcp");
            if (_videoSettings.HardwareDecoding) primary.Add("--avcodec-hw=dxva2");

            var safe = new List<string>
            {
                "--drop-late-frames", "--skip-frames", "--avcodec-hurry-up",
                "--avcodec-threads=2", "--no-xlib", "--no-audio",
                "--network-caching=" + _videoSettings.NetworkCaching,
                "--rtsp-frame-buffer-size=500000",
                "--verbose=0", "--no-video-title-show", "--no-osd", "--no-spu"
            };
            if (_videoSettings.RtspOverTcp) safe.Add("--rtsp-tcp");

            // 逐级降级：硬件解码 -> 软件解码 -> 最小参数，保证远程桌面/无独显环境也能稳定启动
            var candidates = new[]
            {
                primary.ToArray(),
                safe.ToArray(),
                new[] { "--no-xlib", "--no-audio", "--verbose=0", "--network-caching=" + _videoSettings.NetworkCaching }
            };

            foreach (var options in candidates)
            {
                LibVLC libVlc = null;
                try
                {
                    libVlc = new LibVLC(options);
                    if (CanCreatePlayer(libVlc))
                    {
                        logger.Info("LibVLC 实例初始化完成");
                        return libVlc;
                    }
                    logger.Warn("LibVLC 参数探测失败，自动降级到兼容参数");
                }
                catch (Exception ex)
                {
                    logger.Warn($"LibVLC 参数组合不可用，自动降级: {ex.Message}");
                }
                try { libVlc?.Dispose(); } catch { }
            }

            throw new InvalidOperationException("无法初始化 LibVLC，请确认 VideoLAN LC 运行库完整");
        }

        private static bool CanCreatePlayer(LibVLC libVlc)
        {
            try
            {
                using (var probe = new LibVLCSharp.Shared.MediaPlayer(libVlc))
                {
                    return probe != null;
                }
            }
            catch (Exception ex)
            {
                logger.Warn($"LibVLC 播放器探测失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 生成单路 Media 的统一参数（与全局设置保持一致）
        /// </summary>
        private Media CreateMedia(string url, string aspectRatio = null)
        {
            var options = new List<string>
            {
                ":network-caching=" + _videoSettings.NetworkCaching,
                ":no-audio",
                ":rtsp-frame-buffer-size=500000"
            };
            if (_videoSettings.RtspOverTcp) options.Add(":rtsp-tcp");
            // 每一路媒体携带所属宫格的实际宽高比，LibVLC 打开视频输出时即按该比例铺满，消除黑边
            if (!string.IsNullOrWhiteSpace(aspectRatio))
            {
                options.Add(":aspect-ratio=" + aspectRatio);
            }
            return new Media(_libVLC, new Uri(url), options.ToArray());
        }

        /// <summary>
        /// 统一启动播放：递增播放代次并在后台线程限流执行，防止过期任务操作已释放的播放器
        /// </summary>
        private void StartPlayback(VideoItem item, Media media)
        {
            if (item == null || media == null) return;
            Interlocked.Increment(ref item.PlayGeneration);
            PlayAsync(item.Player, media, item, item.PlayGeneration);
        }

        /// <summary>
        /// 在后台线程启动播放，避免连接握手阻塞 WPF UI 线程；并发上限 4 路，防止线程池被 RTSP 握手打满
        /// </summary>
        private async void PlayAsync(LibVLCSharp.Shared.MediaPlayer player, Media media, VideoItem item, int generation)
        {
            var token = _globalCts.Token;
            try
            {
                await _playGate.WaitAsync(token).ConfigureAwait(false);
                try
                {
                    if (token.IsCancellationRequested ||
                        generation != item.PlayGeneration ||
                        !ReferenceEquals(item.Media, media) ||
                        !ReferenceEquals(item.Player, player))
                    {
                        return;
                    }

                    player.Play(media);
                    item.IsPlaying = true;
                    // 输入线程此时已就绪，再以玩家变量方式兜底确认宽高比
                    ApplyAspectRatioToPlayer(item);
                }
                finally
                {
                    _playGate.Release();
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { item.IsPlaying = false; }
            catch (Exception ex)
            {
                logger.Warn($"播放启动失败 {item.Url}: {ex.Message}");
                item.IsPlaying = false;
            }
        }

        public void InitializeTimer()
        {
            try
            {
                // 清理现有定时器
                _mainTimer?.Stop();

                // 主定时器 (20s间隔)
                _mainTimer = new DispatcherTimer(
                    TimeSpan.FromSeconds(8),
                    DispatcherPriority.Background,
                    async (s, e) => await OnTimerElapsedAsync(),
                    this.Dispatcher);

                _mainTimer.Start();
                logger.Info("定时器初始化完成，间隔8秒");
            }
            catch (Exception ex)
            {
                logger.Error("Methond:InitializeTimer:" + ex.Message);
            }
        }

        #region 根据大机位置调取摄像头
        private async Task UpdateOptimalCamerasAsync(string redisValue)
        {
            try
            {
                // 强制更新，忽略业务判断
                var optimalCameras = await _cameraScheduler.GetOptimalCamerasAsync(redisValue, true); // forceUpdate = true

                if (optimalCameras != null && optimalCameras.Count > 0)
                {
                    await Dispatcher.InvokeAsync(async () =>
                    {
                        // 更新视频源（同时按大机米数位置解析分段动态流）
                        await UpdateVideoSources(optimalCameras, _cameraScheduler.LastPositionMeters);
                    });
                }
            }
            catch (Exception ex)
            {
                logger.Error($"更新最优摄像头失败: {ex.Message}");
            }
        }


        /// <summary>
        /// 更新视频源 - 只更新动态的2个摄像头
        /// </summary>
        private async Task UpdateVideoSources(List<CameraInfo> optimalCameras, double positionMeters = -1)
        {
            try
            {
                // 获取当前活动的Tab
                var currentTab = RunningTabControl.SelectedItem as VideoTabItem;
                if (currentTab != null && optimalCameras != null && optimalCameras.Count > 0)
                {
                    // 等待Tab加载完成
                    await WaitForTabLoadedAsync(currentTab);

                    // 获取当前Tab的视频项
                    var videoItems = currentTab.VideoItems;

                    // 检查视频项数量（主视频 + 副视频）
                    logger.Debug($"当前Tab视频项数量: {videoItems.Count}");

                    if (!currentTab.VideosLoaded || videoItems.Count < 2)
                    {
                        logger.Info("尝试重新加载视频项");
                        LoadTabVideo(currentTab.TabKey);
                        await WaitForTabLoadedAsync(currentTab);
                    }

                    // 最后 2 个视频槽位作为动态摄像头（位置由当前布局推导）
                    var dynamicVideoPositions = VideoLayoutEngine.GetDynamicItemIndexes(_videoSettings);
                    if (dynamicVideoPositions.Count < 2 || videoItems.Count <= dynamicVideoPositions[1])
                    {
                        logger.Warn("动态视频位置配置不足");
                        return;
                    }

                    //将2个摄像头添加进中控平台
                    CameraInfoList = new List<CameraInfo>();

                    // 逐路更新，单路异常不影响其他路与业务推送
                    for (int i = 0; i < Math.Min(optimalCameras.Count, 2); i++)
                    {
                        var camera = optimalCameras[i];
                        try
                        {
                            await UpdateSingleVideoSourceAsync(videoItems[dynamicVideoPositions[i]], camera, i, positionMeters);
                            CameraInfoList.Add(camera);
                        }
                        catch (Exception ex)
                        {
                            logger.Warn($"动态摄像头 {camera.DrawingNumber} 更新失败: {ex.Message}");
                        }
                    }

                    logger.Debug($"动态摄像头更新完成: {string.Join(", ", optimalCameras.Select(c => c.DrawingNumber))}");
                }
            }
            catch (Exception ex)
            {
                logger.Error($"UpdateVideoSources: {ex.Message}");
            }
        }

        /// <summary>
        /// 等待Tab加载完成
        /// </summary>
        private async Task WaitForTabLoadedAsync(VideoTabItem tabItem)
        {
            int maxWaitTime = 10000;
            int elapsed = 0;
            int interval = 200;

            while (elapsed < maxWaitTime)
            {
                if (tabItem.VideosLoaded && tabItem.VideoItems.Count >= 2)
                {
                    logger.Info($"Tab加载完成: {tabItem.TabKey}, 视频项数量: {tabItem.VideoItems.Count}");
                    return;
                }

                await Task.Delay(interval);
                elapsed += interval;

                if (elapsed >= maxWaitTime)
                {
                    logger.Warn($"等待Tab加载超时: {tabItem.TabKey}");
                    break;
                }
            }
        }

        /// <summary>
        /// 检测第二屏幕并设置窗口显示方式
        /// </summary>
        private void DetectAndSetWindowDisplay()
        {
            try
            {
                Dispatcher.Invoke(() =>
                {
                    var screens = Screen.AllScreens;
                    logger.Info($"检测到 {screens.Length} 个屏幕");

                    // 查找可用的第二屏幕
                    var secondScreen = screens.Length > 1 ? screens[1] : null;

                    if (secondScreen != null && IsScreenValid(secondScreen))
                    {
                        // 设置到第二屏幕
                        this.WindowStartupLocation = WindowStartupLocation.Manual;
                        this.Left = secondScreen.WorkingArea.Left;
                        this.Top = secondScreen.WorkingArea.Top;
                        this.Width = secondScreen.WorkingArea.Width;
                        this.Height = secondScreen.WorkingArea.Height;
                        this.WindowState = WindowState.Maximized;

                        logger.Info($"成功设置到第二屏幕: {secondScreen.DeviceName}");
                    }
                    else
                    {
                        // 使用主屏幕
                        var primaryScreen = Screen.PrimaryScreen ?? screens[0];
                        this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                        this.WindowState = WindowState.Maximized;

                        logger.Info($"使用主屏幕: {primaryScreen.DeviceName}");
                    }
                });
            }
            catch (Exception ex)
            {
                logger.Error($"屏幕检测失败: {ex.Message}");
                // 安全回退
                Dispatcher.Invoke(() =>
                {
                    this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                    this.WindowState = WindowState.Maximized;
                });
            }
        }

        // 检查屏幕是否有效
        private bool IsScreenValid(Screen screen)
        {
            return screen != null &&
                   screen.Bounds.Width > 640 &&
                   screen.Bounds.Height > 480 &&
                   screen.BitsPerPixel >= 16;
        }


        /// <summary>
        /// 更新最后 2 路动态视频源（启用分段时按米数区间取 2 条固定 RTSP，否则回退兼容动态流）
        /// </summary>
        private async Task UpdateSingleVideoSourceAsync(VideoItem videoItem, CameraInfo camera, int slotIndex, double positionMeters = -1)
        {
            await Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    if (videoItem == null || videoItem.Player == null) return;

                    var tab = _videoSettings.FindTab(videoItem.TabKey);
                    var rtspUrl = _videoSettings.EnableSegmentDynamicStreams && positionMeters >= 0
                        ? _videoSettings.ResolveSegmentUrls(positionMeters).ElementAtOrDefault(slotIndex)
                        : _videoSettings.ResolveDynamicUrl(slotIndex, tab, camera);
                    if (string.IsNullOrWhiteSpace(rtspUrl)) return;
                    if (string.Equals(videoItem.Url, rtspUrl, StringComparison.Ordinal) && videoItem.IsPlaying)
                    {
                        ResetVideoFailure(videoItem);
                        return;
                    }

                    if (videoItem.Player.IsPlaying)
                    {
                        videoItem.Player.Stop();
                    }

                    var oldMedia = videoItem.Media;
                    var media = CreateMedia(rtspUrl, videoItem.TargetAspectRatio);
                    videoItem.Url = rtspUrl;
                    videoItem.Media = media;
                    ResetVideoFailure(videoItem);
                    StartPlayback(videoItem, media);
                    oldMedia?.Dispose();

                    logger.Debug($"更新动态摄像头: {camera.DrawingNumber} -> {rtspUrl}");
                }
                catch (Exception innerEx)
                {
                    logger.Error($"更新单个摄像头失败 {camera.DrawingNumber}: {innerEx.Message}");
                }
            }, DispatcherPriority.Background);
        }

        #endregion

        /// <summary>
        /// 缩小窗口按钮点击事件
        /// </summary>
        /// <summary>
        /// 缩小窗口按钮点击事件
        /// </summary>
        private void ShrinkWindowButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 您的现有缩小窗口代码
                if (_isShrunk)
                {
                    // 恢复到正常大小
                    this.WindowState = WindowState.Normal;
                    this.Width = 1600;
                    this.Height = 900;
                    _isShrunk = false;
                    ShrinkWindowButton.Content = "缩小窗口";
                }
                else
                {
                    // 缩小窗口到较小尺寸
                    this.WindowState = WindowState.Normal;
                    this.Width = 1200;
                    this.Height = 700;
                    _isShrunk = true;
                    ShrinkWindowButton.Content = "恢复窗口";
                }

                // 确保窗口在屏幕中央
                this.Left = (SystemParameters.PrimaryScreenWidth - this.Width) / 2;
                this.Top = (SystemParameters.PrimaryScreenHeight - this.Height) / 2;
            }
            catch (Exception ex)
            {
                logger.Error($"ShrinkWindowButton_Click: {ex.Message}");
            }
        }

        /// <summary>
        /// 异步方法 调取视频联动和故障联动
        /// </summary>
        /// <returns></returns>
        private async Task OnTimerElapsedAsync()
        {
            try
            {
                if (_globalCts.IsCancellationRequested) return;

                if (!await _semaphore.WaitAsync(0, _globalCts.Token))
                {
                    logger.Debug("跳过: 前一个任务仍在运行");
                    return;
                }
                try
                {
                    await Task.Run(async () =>
                    {
                        await ReadVideoLinkageDateAsync().ConfigureAwait(false);
                    }, _globalCts.Token);

                    ///检查当前大机的状态
                    //await CheckAndUpdateCamerasAsync(_NowRedisValue);
                }
                catch (Exception ex)
                {
                    logger.Error($"定时器错误: {ex}");
                }
                finally
                {
                    _semaphore.Release();
                }
            }
            catch (Exception ex)
            {

                logger.Error("Methond:OnTimerElapsedAsync:" + ex.Message);
            }
        }

        /// <summary>
        /// 检查并更新摄像头
        /// </summary>
        private async Task CheckAndUpdateCamerasAsync(string machineId)
        {
            try
            {
                // 获取最优摄像头（带业务判断）
                var optimalCameras = await _cameraScheduler.GetOptimalCamerasAsync(machineId);

                // 如果返回null，表示仍在相同区间，不需要更新
                if (optimalCameras == null)
                {
                    logger.Debug($"大机{machineId}位置未发生显著变化，跳过更新");
                    return;
                }

                if (optimalCameras != null && optimalCameras.Count > 0)
                {
                    await Dispatcher.InvokeAsync(async () =>
                    {
                        // 更新视频源（同时按大机米数位置解析分段动态流）
                        await UpdateVideoSources(optimalCameras, _cameraScheduler.LastPositionMeters);
                    });
                }
            }
            catch (Exception ex)
            {
                logger.Error($"检查摄像头失败 {machineId}: {ex.Message}");
            }
        }

        // 修改现有的定时器方法
        private async Task ReadVideoLinkageDateAsync()
        {
            try
            {
                // 原有的Redis值获取逻辑 从配置文件中获取
                var redisTasks = dicCarmerZxPileModel.Select(item =>
                {
                    var val = CurrentMachine; // RedisString.Get(this.opcUrl + item.Value);
                    return Task.FromResult((item.Key, val));
                }).ToList();

                var results = await Task.WhenAll(redisTasks);

                // 找到第一个有效值
                var firstValidResult = results.FirstOrDefault(result => !string.IsNullOrEmpty(result.val));

                if (firstValidResult.val != null)
                {
                    if (!_isOnload)
                    {
                        _NowRedisValue = firstValidResult.val;
                        _isOnload = true;
                    }

                    if (_NowRedisValue != null && _lastRedisValue != _NowRedisValue)
                    {
                        _lastRedisValue = _NowRedisValue;

                        await Dispatcher.InvokeAsync(async () =>
                        {
                            // 首先切换到对应的Tab
                            SwitchToTab(_NowRedisValue);

                            // 添加延迟，确保Tab切换完成
                            await Task.Delay(3000);

                            // 强制更新摄像头（因为大机编号发生了变化）
                            await UpdateOptimalCamerasAsync(_NowRedisValue);
                        });
                    }
                    else
                    {
                        // Redis值没有变化，但可能需要根据位置变化更新摄像头
                        if (_NowRedisValue != null)
                        {
                            await CheckAndUpdateCamerasAsync(_NowRedisValue);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                logger.Error($"ReadVideoLinkageDateAsync: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// WPF 异步加载 加载视频联动的数值 
        /// </summary>
        private void ReadVideoLinkageDate()
        {
            try
            {
                this.Dispatcher.BeginInvoke(new Action(() =>
                {
                    //读取视频联动信息的代码
                    _ = ReadVideoLinkageDateAsync();
                }));
            }
            catch (Exception ex)
            {
                logger.Error("Methond:ReadVideoLinkageDate:" + ex.Message);
            }
        }

        /// <summary>
        /// 按当前布局设置创建宫格
        /// </summary>
        private Grid CreateLayoutGrid(VideoLayoutSpec spec)
        {
            var grid = new Grid { Background = Brushes.Black, SnapsToDevicePixels = true };
            for (int r = 0; r < spec.Rows; r++)
                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            for (int c = 0; c < spec.Columns; c++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            return grid;
        }

        private static Border CreateCellBorder(VideoLayoutSpec spec, int cell)
        {
            var border = new Border
            {
                Background = Brushes.Black,
                BorderThickness = new Thickness(1),
                BorderBrush = Brushes.Gray
            };
            Grid.SetRow(border, cell / spec.Columns);
            Grid.SetColumn(border, cell % spec.Columns);
            return border;
        }

        private static Label CreateSignalLabel()
        {
            return new Label
            {
                Content = "无视频信号",
                Foreground = Brushes.White,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center
            };
        }

        private void AddPlaceholderControl(Grid grid, VideoLayoutSpec spec, int cell)
        {
            var border = CreateCellBorder(spec, cell);
            border.Background = Brushes.DarkGray;
            border.Child = CreateSignalLabel();
            grid.Children.Add(border);
        }

        /// <summary>
        /// 将视频 Host 与无信号遮罩放在同一容器内；隔离/恢复只切换可见性，不销毁 WinForms 控件
        /// </summary>
        private static FrameworkElement CreateVideoHostContainer(VideoItem item)
        {
            var container = new Grid { Background = Brushes.Black };
            container.Children.Add(item.Host);
            var label = CreateSignalLabel();
            label.Visibility = Visibility.Collapsed;
            container.Children.Add(label);
            item.SignalLabel = label;
            return container;
        }

        /// <summary>
        /// 在 UI 线程计算并缓存本路所属宫格的实际像素宽高比；随后应用到播放器。
        /// 外框仅保留 BorderThickness（副画面 1px、主画面 2px）的缝隙。
        /// </summary>
        private static void UpdateTargetAspectRatio(VideoItem item)
        {
            try
            {
                if (item?.VideoBorder == null) return;
                var border = item.VideoBorder;
                double width = border.ActualWidth - border.BorderThickness.Left - border.BorderThickness.Right;
                double height = border.ActualHeight - border.BorderThickness.Top - border.BorderThickness.Bottom;
                if (width < 16 || height < 16) return;

                var ratio = string.Format(CultureInfo.InvariantCulture, "{0:0}:{1:0}",
                    Math.Round(width), Math.Round(height));
                item.TargetAspectRatio = ratio;
                ApplyAspectRatioToPlayer(item);
            }
            catch (Exception ex)
            {
                logger.Warn($"计算宫格宽高比失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 仅读取缓存的宽高比字符串，不触及 WPF 对象，可在 VLC 后台线程安全调用
        /// </summary>
        private static void ApplyAspectRatioToPlayer(VideoItem item)
        {
            try
            {
                var ratio = item?.TargetAspectRatio;
                if (string.IsNullOrWhiteSpace(ratio) || item.Player == null || !item.PlaybackStarted) return;
                if (item.Player.AspectRatio != ratio)
                {
                    item.Player.AspectRatio = ratio;
                }
            }
            catch (Exception ex)
            {
                logger.Warn($"设置视频铺满宽高比失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 附加视频容器并在拿到有效宫格尺寸后启动首播（每路各自携带自己的宽高比）
        /// </summary>
        private void AttachVideoToBorder(VideoItem item, Border border)
        {
            border.Child = CreateVideoHostContainer(item);
            item.VideoBorder = border;
            border.SizeChanged += (s, e) =>
            {
                UpdateTargetAspectRatio(item);
                TryStartVideoItemPlayback(item);
            };
            // WPF 布局完成后补一次，保证即使 SizeChanged 早于有效尺寸也能启动
            border.Dispatcher?.BeginInvoke(new Action(() =>
            {
                UpdateTargetAspectRatio(item);
                TryStartVideoItemPlayback(item);
            }), DispatcherPriority.Loaded);
        }

        private void TryStartVideoItemPlayback(VideoItem item)
        {
            try
            {
                if (item == null || item.PlaybackStarted || item.Player == null) return;
                if (string.IsNullOrWhiteSpace(item.Url) ||
                    !Uri.IsWellFormedUriString(item.Url, UriKind.Absolute)) return;
                if (string.IsNullOrWhiteSpace(item.TargetAspectRatio)) return;

                item.PlaybackStarted = true;
                var media = CreateMedia(item.Url, item.TargetAspectRatio);
                item.Media = media;
                logger.Debug($"{item.TabKey}#{item.Position} 按宫格比例 {item.TargetAspectRatio} 起播");
                StartPlayback(item, media);
            }
            catch (Exception ex)
            {
                logger.Error($"启动视频播放失败 {item?.Url}: {ex}");
            }
        }

        /// <summary>
        /// 切换单路“无视频信号”遮罩，不触及同 Tab 其他路
        /// </summary>
        private static void SetVideoSignalState(VideoItem item, bool showSignal)
        {
            if (item == null) return;
            if (item.Host != null)
            {
                item.Host.Visibility = showSignal ? Visibility.Collapsed : Visibility.Visible;
            }
            if (item.SignalLabel != null)
            {
                item.SignalLabel.Visibility = showSignal ? Visibility.Visible : Visibility.Collapsed;
            }
            if (item.VideoBorder != null)
            {
                item.VideoBorder.Background = showSignal ? Brushes.DarkGray : Brushes.Black;
            }
        }

        /// <summary>
        /// 按持久化设置初始化各 Tab，并默认打开配置中的启动 Tab
        /// </summary>
        private void InitializeRunningCameras()
        {
            Dispatcher.Invoke(() =>
            {
                RunningTabControl.SelectionChanged -= OnTabSelectionChanged;
                UnloadAllTabs();
                RunningTabControl.Items.Clear();
                _videoTabs.Clear();
                _layoutSpec = VideoLayoutEngine.Build(_videoSettings);

                foreach (var tabSetting in _videoSettings.Tabs)
                {
                    var tabItem = new VideoTabItem
                    {
                        Header = tabSetting.Header,
                        VideoGrid = CreateLayoutGrid(_layoutSpec),
                        TabKey = tabSetting.Key
                    };
                    tabItem.Content = tabItem.VideoGrid;
                    _videoTabs[tabSetting.Key] = tabItem;
                    RunningTabControl.Items.Add(tabItem);
                }

                RunningTabControl.SelectionChanged += OnTabSelectionChanged;
                var defaultTab = _videoTabs.ContainsKey(_videoSettings.DefaultTab)
                    ? _videoTabs[_videoSettings.DefaultTab]
                    : _videoTabs.Values.FirstOrDefault();
                if (defaultTab != null)
                {
                    RunningTabControl.SelectedItem = defaultTab;
                    _currentTabKey = defaultTab.TabKey;
                }
            });
        }

        private List<string> GetUrlsByTabKey(string tabKey)
        {
            var positionMeters = _cameraScheduler != null ? _cameraScheduler.LastPositionMeters : -1;
            return VideoLayoutEngine.ResolveTabUrls(_videoSettings, tabKey, positionMeters);
        }

        /// <summary>
        /// Tab 切换：先后台释放非活动 Tab 解码资源，再加载当前 Tab
        /// </summary>
        private async void OnTabSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.AddedItems.Count == 0 || _isSwitching) return;
            _isSwitching = true;
            try
            {
                var selectedTab = e.AddedItems[0] as VideoTabItem;
                if (selectedTab == null || string.IsNullOrEmpty(selectedTab.TabKey)) return;
                _currentTabKey = selectedTab.TabKey;

                await Task.Run(() =>
                {
                    foreach (var tab in _videoTabs.Values)
                    {
                        if (tab.TabKey != _currentTabKey)
                        {
                            UnloadTabVideo(tab.TabKey);
                        }
                    }
                });

                LoadTabVideo(_currentTabKey);
                _NowRedisValue = ExtractNumber(_currentTabKey).ToString();
            }
            catch (Exception ex)
            {
                logger.Error($"Tab切换错误: {ex}");
            }
            finally
            {
                _isSwitching = false;
            }
        }

        /// <summary>
        /// 统一释放一个 Tab 的全部视频资源（含 Media），避免内存与解码句柄泄漏
        /// </summary>
        private void UnloadTabVideo(string tabKey)
        {
            if (!_videoTabs.TryGetValue(tabKey, out var tabItem)) return;
            try
            {
                Dispatcher.Invoke(() =>
                {
                    try
                    {
                        foreach (var videoItem in tabItem.VideoItems)
                        {
                            // 先递增播放代次，使排队中的 PlayAsync 自动放弃，避免操作已释放的播放器
                            Interlocked.Increment(ref videoItem.PlayGeneration);
                            var key = VideoKey(videoItem);
                            _lastVideoUpdateTime.TryRemove(key, out _);
                            _consecutiveFailures.TryRemove(key, out _);
                            _isolatedAt.TryRemove(key, out _);
                        }

                        foreach (var player in tabItem.Players)
                        {
                            try
                            {
                                if (player.IsPlaying) player.Stop();
                            }
                            catch (Exception ex) { logger.Warn($"播放器停止失败: {ex}"); }
                        }
                        foreach (var videoItem in tabItem.VideoItems)
                        {
                            try { videoItem.Media?.Dispose(); } catch { }
                        }
                        foreach (var player in tabItem.Players)
                        {
                            try { player.Dispose(); } catch { }
                        }
                        foreach (var view in tabItem.WinFormsViews)
                        {
                            try { view.MediaPlayer = null; view.Dispose(); } catch { }
                        }
                        foreach (var host in tabItem.Hosts)
                        {
                            try { host.Child = null; host.Dispose(); } catch { }
                        }

                        tabItem.Players.Clear();
                        tabItem.WinFormsViews.Clear();
                        tabItem.Hosts.Clear();
                        tabItem.VideoItems.Clear();
                        if (tabItem.VideoGrid != null) tabItem.VideoGrid.Children.Clear();
                        if (tabItem.Content is Grid)
                        {
                            tabItem.Content = new Grid { Background = Brushes.Black };
                        }
                        tabItem.MainVideoItem = null;
                        tabItem.VideosLoaded = false;
                    }
                    catch (Exception ex)
                    {
                        logger.Error($"资源释放异常: {ex}");
                    }
                }, DispatcherPriority.Background);
            }
            catch (Exception ex)
            {
                logger.Error($"UnloadTabVideo调度异常: {ex}");
            }
        }

        private void UnloadAllTabs()
        {
            foreach (var key in _videoTabs.Keys.ToList())
            {
                UnloadTabVideo(key);
            }
        }

        /// <summary>
        /// 按当前布局与设置加载某个 Tab 的全部视频槽位，单路失败仅占位不影响其他视频
        /// </summary>
        private void LoadTabVideo(string tabKey)
        {
            if (!_videoTabs.TryGetValue(tabKey, out var tabItem)) return;
            try
            {
                Dispatcher.Invoke(() =>
                {
                    try
                    {
                        UnloadTabVideo(tabKey);
                        var spec = _layoutSpec;
                        var grid = CreateLayoutGrid(spec);
                        var urls = GetUrlsByTabKey(tabKey);
                        tabItem.VideoGrid = grid;
                        tabItem.Content = grid;

                        // 主视频大画面
                        var mainBorder = CreateCellBorder(spec, 0);
                        Grid.SetRow(mainBorder, spec.MainRow);
                        Grid.SetColumn(mainBorder, spec.MainColumn);
                        Grid.SetRowSpan(mainBorder, spec.MainRowSpan);
                        Grid.SetColumnSpan(mainBorder, spec.MainColumnSpan);
                        mainBorder.BorderBrush = Brushes.Red;
                        mainBorder.BorderThickness = new Thickness(2);
                        grid.Children.Add(mainBorder);

                        var mainUrl = urls.Count > 0 ? urls[0] : string.Empty;
                        var mainItem = CreateVideoItem(mainUrl, -1, tabKey, true, tabItem);
                        if (mainItem != null)
                        {
                            AttachVideoToBorder(mainItem, mainBorder);
                            tabItem.MainVideoItem = mainItem;
                            tabItem.VideoItems.Add(mainItem);
                        }
                        else
                        {
                            mainBorder.Background = Brushes.DarkGray;
                            mainBorder.Child = CreateSignalLabel();
                        }

                        // 副视频按布局空余单元格依次填充
                        for (int i = 1; i < urls.Count && i - 1 < spec.SubCells.Count; i++)
                        {
                            var cell = spec.SubCells[i - 1];
                            var subBorder = CreateCellBorder(spec, cell);
                            grid.Children.Add(subBorder);
                            var item = CreateVideoItem(urls[i], i - 1, tabKey, false, tabItem);
                            if (item != null)
                            {
                                AttachVideoToBorder(item, subBorder);
                                tabItem.VideoItems.Add(item);
                            }
                            else
                            {
                                subBorder.Background = Brushes.DarkGray;
                                subBorder.Child = CreateSignalLabel();
                            }
                        }

                        for (int j = urls.Count - 1; j < spec.SubCells.Count; j++)
                        {
                            AddPlaceholderControl(grid, spec, spec.SubCells[j]);
                        }

                        tabItem.VideosLoaded = true;
                        var loadedItem = tabItem;
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            if (!loadedItem.VideosLoaded) return;
                            logger.Info($"宫格铺满比例 [{tabKey}]: " +
                                string.Join(", ", loadedItem.VideoItems.Select(i => i.TargetAspectRatio ?? "未获取")));
                        }), DispatcherPriority.Loaded);
                    }
                    catch (Exception ex)
                    {
                        logger.Error($"LoadTabVideo内部错误: {ex}");
                    }
                }, DispatcherPriority.Send);
            }
            catch (Exception ex)
            {
                logger.Error($"Load failed: {ex}");
                UnloadTabVideo(tabKey);
            }
        }

        /// <summary>
        /// 创建单个视频项并异步启动播放；创建与播放分离，避免阻塞 UI 线程
        /// </summary>
        private VideoItem CreateVideoItem(string url, int index, string tabKey, bool isMainVideo, VideoTabItem tabItem)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(url) || !Uri.IsWellFormedUriString(url, UriKind.Absolute))
                {
                    logger.Warn($"无效的URL: {url}");
                    return null;
                }

                var player = new LibVLCSharp.Shared.MediaPlayer(_libVLC)
                {
                    EnableHardwareDecoding = _videoSettings.HardwareDecoding,
                    EnableMouseInput = false,
                    EnableKeyInput = false
                };
                var winFormsView = new LibVLCSharp.WinForms.VideoView
                {
                    BackColor = System.Drawing.Color.Black,
                    Dock = System.Windows.Forms.DockStyle.Fill,
                    Margin = System.Windows.Forms.Padding.Empty,
                    Padding = System.Windows.Forms.Padding.Empty
                };
                var host = new WindowsFormsHost
                {
                    Child = winFormsView,
                    Margin = new Thickness(0),
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch
                };
                winFormsView.MediaPlayer = player;

                var videoItem = new VideoItem
                {
                    Url = url,
                    Position = index,
                    TabKey = tabKey,
                    IsMainVideo = isMainVideo,
                    Player = player,
                    WinFormsView = winFormsView,
                    Host = host
                };
                if (!isMainVideo)
                {
                    winFormsView.Click += (s, ev) => OnVideoClicked(videoItem);
                }

                InitializeVideoHealthMonitoring(videoItem);
                tabItem.Players.Add(player);
                tabItem.Hosts.Add(host);
                tabItem.WinFormsViews.Add(winFormsView);
                RegisterVideoForHealthMonitoring(videoItem);
                // 播放延后到 AttachVideoToBorder 取得所属宫格宽高比后启动
                return videoItem;
            }
            catch (Exception ex)
            {
                logger.Error($"创建视频项失败 {url}: {ex}");
                return null;
            }
        }

        // 防止重复交换的信号量
        private readonly SemaphoreSlim _swapSemaphore = new SemaphoreSlim(1, 1);

        private static string VideoKey(VideoItem item)
        {
            return item == null ? string.Empty : (item.TabKey ?? string.Empty) + "_" + item.Position;
        }

        private void ResetVideoFailure(VideoItem item)
        {
            var key = VideoKey(item);
            _consecutiveFailures.TryRemove(key, out _);
            _isolatedAt.TryRemove(key, out _);
            _lastVideoUpdateTime[key] = DateTime.Now;
            SetVideoSignalState(item, false);
        }

        /// <summary>
        /// 点击副视频与主视频互换：仅影响同 Tab 的两路视频
        /// </summary>
        private async void OnVideoClicked(VideoItem clickedVideoItem)
        {
            try
            {
                if (clickedVideoItem == null || clickedVideoItem.IsMainVideo) return;
                if (!_videoTabs.TryGetValue(clickedVideoItem.TabKey, out var tabItem)) return;
                var mainVideo = tabItem.MainVideoItem;
                if (mainVideo == null) return;
                if (!await _swapSemaphore.WaitAsync(0)) return;

                try
                {
                    await Dispatcher.InvokeAsync(async () =>
                    {
                        await SafeSwapVideoContent(mainVideo, clickedVideoItem);
                    }, DispatcherPriority.Normal);
                }
                finally
                {
                    _swapSemaphore.Release();
                }
            }
            catch (Exception ex)
            {
                logger.Error($"视频切换失败: {ex}");
            }
        }

        private async Task SafeSwapVideoContent(VideoItem mainVideo, VideoItem subVideo)
        {
            try
            {
                bool wasMainPlaying = mainVideo.IsPlaying;
                bool wasSubPlaying = subVideo.IsPlaying;
                await StopVideoPlayers(mainVideo, subVideo);

                string tempUrl = mainVideo.Url;
                mainVideo.Url = subVideo.Url;
                subVideo.Url = tempUrl;

                await Task.WhenAll(
                    RestartVideoPlayer(mainVideo, wasSubPlaying),
                    RestartVideoPlayer(subVideo, wasMainPlaying));
                UpdateVideoDisplayState(mainVideo, subVideo);
                logger.Info($"视频交换成功: 主视频={mainVideo.Url}, 副视频={subVideo.Url}");
            }
            catch (Exception ex)
            {
                logger.Error($"安全交换失败: {ex}");
            }
        }

        private void UpdateVideoDisplayState(VideoItem mainVideo, VideoItem subVideo)
        {
            try
            {
                if (mainVideo.VideoBorder != null)
                {
                    mainVideo.VideoBorder.BorderBrush = Brushes.Red;
                    mainVideo.VideoBorder.BorderThickness = new Thickness(2);
                }
                if (subVideo.VideoBorder != null)
                {
                    subVideo.VideoBorder.BorderBrush = Brushes.Gray;
                    subVideo.VideoBorder.BorderThickness = new Thickness(1);
                }
            }
            catch (Exception ex)
            {
                logger.Warn($"更新显示状态失败: {ex}");
            }
        }

        private async Task StopVideoPlayers(VideoItem mainVideo, VideoItem subVideo)
        {
            await Task.Run(() =>
            {
                foreach (var item in new[] { mainVideo, subVideo })
                {
                    try
                    {
                        if (item?.Player != null && item.Player.IsPlaying)
                        {
                            item.Player.Stop();
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.Warn($"停止视频失败 {item?.Url}: {ex.Message}");
                    }
                }
            });
        }

        private async Task RestartVideoPlayer(VideoItem videoItem, bool shouldPlay)
        {
            await Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    // 必须先停止播放器再释放 Media，否则 libvlc 后台解码线程仍可能引用旧 Media 导致原生崩溃
                    try
                    {
                        if (videoItem.Player != null && videoItem.Player.IsPlaying)
                        {
                            videoItem.Player.Stop();
                        }
                    }
                    catch (Exception ex) { logger.Warn($"重启前停止播放器失败: {ex.Message}"); }
                    videoItem.IsPlaying = false;

                    var oldMedia = videoItem.Media;
                    videoItem.Media = null;
                    try { oldMedia?.Dispose(); } catch { }

                    if (shouldPlay && !string.IsNullOrWhiteSpace(videoItem.Url) &&
                        Uri.IsWellFormedUriString(videoItem.Url, UriKind.Absolute))
                    {
                        var media = CreateMedia(videoItem.Url, videoItem.TargetAspectRatio);
                        videoItem.Media = media;
                        ResetVideoFailure(videoItem);
                        StartPlayback(videoItem, media);
                    }
                    else
                    {
                        Interlocked.Increment(ref videoItem.PlayGeneration);
                        videoItem.IsPlaying = false;
                    }
                }
                catch (Exception ex)
                {
                    logger.Error($"重启视频播放器失败: {ex}");
                    videoItem.IsPlaying = false;
                }
            }, DispatcherPriority.Normal);
        }

        // 修复内存监控方法
        private void StartMemoryMonitor()
        {
            _memoryMonitorTimer = new DispatcherTimer(
                TimeSpan.FromSeconds(30),
                DispatcherPriority.Background,
                (sender, args) =>
                {
                    try
                    {
                        long workingSetMB;
                        long privateMB;
                        using (var proc = Process.GetCurrentProcess())
                        {
                            workingSetMB = proc.WorkingSet64 / 1024 / 1024;
                            privateMB = proc.PrivateMemorySize64 / 1024 / 1024;
                        }

                        int totalPlayers = _videoTabs.Sum(t => t.Value.Players.Count);
                        int totalVideoItems = _videoTabs.Sum(t => t.Value.VideoItems.Count);

                        logger.Info($"内存监控: 物理内存WS={workingSetMB}MB, 进程内存PM={privateMB}MB, " +
                                   $"Players={totalPlayers}, VideoItems={totalVideoItems}");

                        // 内存警告机制
                        if (workingSetMB > 1200)
                        {
                            logger.Warn($"内存使用超过1200MB警告！当前: {workingSetMB}MB");
                            DumpResourceUsage();
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.Error($"内存监控异常: {ex.Message}");
                    }
                },
                Dispatcher);

            _memoryMonitorTimer.Start();
        }
        private void DumpResourceUsage()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("===== 资源使用详情 =====");

                foreach (var tab in _videoTabs)
                {
                    sb.AppendLine($"[视频Tab {tab.Key}] Players: {tab.Value.Players.Count}, VideoItems: {tab.Value.VideoItems.Count}, IsLoaded: {tab.Value.VideosLoaded}");
                }

                logger.Debug(sb.ToString());
            }
            catch (Exception ex)
            {
                logger.Error($"Unload DumpResourceUsage: {ex}");
            }
        }

        /// <summary>
        /// 转换为对应的tabname 根据key
        /// </summary>
        /// <param name="v"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        private object ConvertFomartTabName(int v)
        {
            var name = string.Empty;
            try
            {
                switch (v)
                {
                    case 2:
                        name = "2#堆取料机";
                        break;
                    case 3:
                        name = "3#堆取料机";
                        break;
                    case 4:
                        name = "4#堆取料机";
                        break;
                    case 5:
                        name = "5#堆取料机";
                        break;
                    default:
                        break;
                }
            }
            catch (Exception ex)
            {
                logger.Error($"ConvertFomartTabName: {ex}");
            }
            return name;
        }

        /// <summary>
        /// 中控操作视频
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void ToggleTabsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 复用同一个中控平台实例：大华 SDK 的 Init/Cleanup 为进程级，多实例互关会导致另一实例崩溃
                if (_realPlayForm == null || _realPlayForm.IsDisposed)
                {
                    _realPlayForm = new RealPlayAndPTZD();
                    _realPlayForm.FormClosed += (s, args) => _realPlayForm = null;
                }
                _realPlayForm.RedisValue = _NowRedisValue;
                _realPlayForm.SchedulerService = _cameraScheduler;
                // 中控平台摄像头完全按当前大机 Tab 从设置中的流媒体信息动态读取
                _realPlayForm.RefreshFromSettings(
                    _videoSettings,
                    PtzPlatformSettings.Load(),
                    _currentTabKey,
                    _cameraScheduler != null ? _cameraScheduler.LastPositionMeters : -1);
                if (!_realPlayForm.Visible)
                {
                    _realPlayForm.Show();
                }
                else
                {
                    _realPlayForm.BringToFront();
                }
                logger.Info($"打开RealPlayAndPTZD窗体，当前Tab: {_currentTabKey}，Redis值: {_NowRedisValue}");
            }
            catch (Exception ex)
            {
                logger.Error($"ToggleTabsButton_Click: {ex.Message}");
                MessageBox.Show($"打开控制窗体失败: {ex.Message}");
            }
        }

        // 窗口关闭时释放资源
        protected override void OnClosed(EventArgs e)
        {
            try
            {
                // 取消所有操作
                _globalCts.Cancel();

                // 停止定时器
                _mainTimer?.Stop();
                _memoryMonitorTimer?.Stop();
                _videoHealthMonitorTimer?.Stop();

                // 关闭中控平台窗体，避免其 SDK 回调在程序退出后继续运行
                try
                {
                    if (_realPlayForm != null && !_realPlayForm.IsDisposed)
                    {
                        _realPlayForm.Close();
                        _realPlayForm.Dispose();
                    }
                }
                catch (Exception ex) { logger.Warn($"关闭中控平台窗体失败: {ex.Message}"); }
                try { PtzControllerFactory.CleanupAll(); } catch { }

                // 释放所有视频资源
                foreach (var tabKey in _videoTabs.Keys.ToList())
                {
                    UnloadTabVideo(tabKey);
                }

                // 释放LibVLC资源
                _libVLC?.Dispose();

                // 释放其他资源
                _semaphore?.Dispose();
                _swapSemaphore?.Dispose();
                _playGate?.Dispose();
                _globalCts?.Dispose();
            }
            catch (Exception ex)
            {
                logger.Error($"关闭错误: {ex}");
            }
            finally
            {
                base.OnClosed(e);
            }
        }

        private T Retry<T>(Func<T> func, int maxRetries, int delayMs)
        {
            try
            {
                for (int i = 0; i < maxRetries; i++)
                {
                    try
                    {
                        return func();
                    }
                    catch (RedisException) when (i < maxRetries - 1)
                    {
                        Thread.Sleep(delayMs);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.Error($"获取故障索引失败: {ex.Message}");
            }

            return default(T);
        }

        #region  tab 显示和隐藏
        // 切换标签显示状态的按钮事件处理
        // 初始化头部面板引用
        private void InitializeHeaderPanels()
        {
            try
            {
                // 确保模板已应用
                MainTabControl.ApplyTemplate();

                // 获取主TabControl的头部面板
                _mainTabHeaderPanel = FindTabPanel(MainTabControl);

                // 获取走行联动TabControl的头部面板
                if (RunningTabControl != null)
                {
                    RunningTabControl.ApplyTemplate();
                    _runningTabHeaderPanel = FindTabPanel(RunningTabControl);
                }

                logger.Info("头部面板初始化完成");
            }
            catch (Exception ex)
            {
                logger.Error($"InitializeHeaderPanels: {ex}");
            }
        }

        // 查找TabPanel的辅助方法
        private TabPanel FindTabPanel(System.Windows.Controls.TabControl tabControl)
        {
            if (tabControl == null) return null;

            // 使用VisualTreeHelper查找TabPanel
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(tabControl); i++)
            {
                var child = VisualTreeHelper.GetChild(tabControl, i);
                if (child is TabPanel panel)
                {
                    return panel;
                }

                // 递归查找子元素
                var result = FindTabPanelRecursive(child);
                if (result != null) return result;
            }
            return null;
        }

        private TabPanel FindTabPanelRecursive(DependencyObject parent)
        {
            if (parent == null) return null;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is TabPanel panel)
                {
                    return panel;
                }

                var result = FindTabPanelRecursive(child);
                if (result != null) return result;
            }
            return null;
        }
        #endregion

        #region 视频检测卡死 网络问题 
        /// <summary>
        /// 初始化视频健康监控
        /// </summary>
        private void InitializeVideoHealthMonitor()
        {
            try
            {
                _videoHealthMonitorTimer = new DispatcherTimer(
                    TimeSpan.FromMilliseconds(HEALTH_CHECK_INTERVAL),
                    DispatcherPriority.Background,
                    (s, e) => _ = CheckVideoHealthAsync(),
                    this.Dispatcher);

                _videoHealthMonitorTimer.Start();
                logger.Info("视频健康监控已启动");
            }
            catch (Exception ex)
            {
                logger.Error($"初始化视频健康监控失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 检查视频健康状况：逐路隔离异常，单路断网不会影响同 Tab 其他视频；
        /// 已隔离的视频按固定周期低频率重连探测，网络恢复后自动恢复显示
        /// </summary>
        private async Task CheckVideoHealthAsync()
        {
            if (Interlocked.Exchange(ref _healthCheckRunning, 1) != 0) return;
            try
            {
                if (_globalCts.IsCancellationRequested) return;
                var currentTab = RunningTabControl.SelectedItem as VideoTabItem;
                if (currentTab == null || !currentTab.VideosLoaded) return;

                // 在 UI 线程取快照，避免遍历期间 Tab 切换导致集合变更
                var items = currentTab.VideoItems.ToArray();
                var reprobeEnabled = (++_healthCheckTicks % HEALTH_CHECK_TICKS_PER_REPROBE) == 0;
                int reprobed = 0;

                foreach (var videoItem in items)
                {
                    try
                    {
                        var key = VideoKey(videoItem);
                        if (videoItem.IsPlaying)
                        {
                            await CheckSingleVideoHealthAsync(videoItem);
                        }
                        else if (reprobeEnabled && reprobed < MAX_REPROBE_PER_TICK &&
                                 !string.IsNullOrWhiteSpace(videoItem.Url) && IsVideoIsolated(key))
                        {
                            DateTime isolatedAt;
                            if (!_isolatedAt.TryGetValue(key, out isolatedAt) ||
                                DateTime.Now - isolatedAt >= ISOLATED_REPROBE_INTERVAL)
                            {
                                reprobed++;
                                logger.Info($"尝试重连已隔离视频: {key}");
                                await RestartVideoPlayer(videoItem, true);
                                // RestartVideoPlayer 会清隔离记录，这里重新写入节流时间戳
                                _isolatedAt[key] = DateTime.Now;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.Warn($"单路视频健康检查异常 {VideoKey(videoItem)}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                logger.Error($"视频健康检查失败: {ex.Message}");
            }
            finally
            {
                Interlocked.Exchange(ref _healthCheckRunning, 0);
            }
        }

        private bool IsVideoIsolated(string key)
        {
            int failures;
            return _consecutiveFailures.TryGetValue(key, out failures) && failures > MAX_RETRY_COUNT;
        }

        private async Task CheckSingleVideoHealthAsync(VideoItem videoItem)
        {
            try
            {
                if (await IsVideoStuck(videoItem))
                {
                    await RecoverStuckVideoAsync(videoItem);
                }
                else
                {
                    _consecutiveFailures[VideoKey(videoItem)] = 0;
                }
            }
            catch (Exception ex)
            {
                logger.Warn($"检查单个视频健康状态失败 {VideoKey(videoItem)}: {ex.Message}");
            }
        }

        /// <summary>
        /// 仅在播放器错误/停止或长时间缓冲时判定异常，避免对正常直播频繁 Ping 造成 CPU 与网络开销
        /// </summary>
        private Task<bool> IsVideoStuck(VideoItem videoItem)
        {
            try
            {
                var player = videoItem.Player;
                if (player == null) return Task.FromResult(false);
                var state = player.State;
                if (state == VLCState.Error || state == VLCState.Stopped)
                {
                    logger.Debug($"视频状态异常 {VideoKey(videoItem)}: {state}");
                    return Task.FromResult(true);
                }
                if (state == VLCState.Opening || state == VLCState.Buffering)
                {
                    var key = VideoKey(videoItem);
                    DateTime last;
                    if (_lastVideoUpdateTime.TryGetValue(key, out last) &&
                        DateTime.Now - last > VIDEO_TIMEOUT)
                    {
                        logger.Warn($"视频长时间无响应: {key}");
                        return Task.FromResult(true);
                    }
                }
                return Task.FromResult(false);
            }
            catch (Exception ex)
            {
                logger.Warn($"判断视频卡死失败: {ex.Message}");
                return Task.FromResult(false);
            }
        }

        /// <summary>
        /// 恢复单路异常视频；连续失败达到阈值后仅隔离该路并显示“无视频信号”
        /// </summary>
        private async Task RecoverStuckVideoAsync(VideoItem videoItem)
        {
            try
            {
                var key = VideoKey(videoItem);
                DateTime isolatedAt;
                if (IsVideoIsolated(key) &&
                    _isolatedAt.TryGetValue(key, out isolatedAt) &&
                    DateTime.Now - isolatedAt < ISOLATED_REPROBE_INTERVAL)
                {
                    return;
                }

                int failures;
                _consecutiveFailures.TryGetValue(key, out failures);
                failures++;
                _consecutiveFailures[key] = failures;

                if (failures > MAX_RETRY_COUNT)
                {
                    // 仅隔离该路并停止解码，释放 CPU/内存；保留 Host 控件以便网络恢复后自动重连
                    Interlocked.Increment(ref videoItem.PlayGeneration);
                    videoItem.IsPlaying = false;
                    try
                    {
                        if (videoItem.Player != null && videoItem.Player.IsPlaying)
                        {
                            videoItem.Player.Stop();
                        }
                    }
                    catch (Exception stopEx) { logger.Warn($"隔离停止播放器失败: {stopEx.Message}"); }
                    _isolatedAt[key] = DateTime.Now;
                    SetVideoSignalState(videoItem, true);
                    logger.Warn($"视频持续不可用，已隔离该路: {key} ({videoItem.Url})");
                    return;
                }

                logger.Info($"尝试恢复视频: {key}, 第 {failures} 次");
                await RestartVideoPlayer(videoItem, true);
                _lastVideoUpdateTime[key] = DateTime.Now;
            }
            catch (Exception ex)
            {
                logger.Error($"恢复卡死视频失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 初始化视频健康监控
        /// </summary>
        private void InitializeVideoHealthMonitoring(VideoItem videoItem)
        {
            var key = VideoKey(videoItem);
            _lastVideoUpdateTime[key] = DateTime.Now;
            _consecutiveFailures[key] = 0;
            _isolatedAt.TryRemove(key, out _);
        }

        /// <summary>
        /// 注册播放器事件，更新视频活动时间戳
        /// </summary>
        private void RegisterVideoForHealthMonitoring(VideoItem videoItem)
        {
            try
            {
                var player = videoItem.Player;
                if (player == null) return;
                Action refresh = () =>
                {
                    var key = VideoKey(videoItem);
                    _lastVideoUpdateTime[key] = DateTime.Now;
                    _consecutiveFailures[key] = 0;
                };
                player.TimeChanged += (s, e) => refresh();
                player.Buffering += (s, e) => refresh();
                player.Playing += (s, e) =>
                {
                    refresh();
                    ApplyAspectRatioToPlayer(videoItem);
                };
                // 流媒体错误立即标记活动时间为过期，让健康检查在数秒内响应而不是等待 12 秒超时
                player.EncounteredError += (s, e) =>
                {
                    var key = VideoKey(videoItem);
                    _lastVideoUpdateTime[key] = DateTime.MinValue;
                    logger.Warn($"视频流错误事件: {key} ({videoItem.Url})");
                };
            }
            catch (Exception ex)
            {
                logger.Error($"注册视频健康监控失败: {ex.Message}");
            }
        }
        #endregion

        /// <summary>
        /// 从 TabKey 中提取机号数字
        /// </summary>
        private static int ExtractNumber(string input)
        {
            var match = Regex.Match(input ?? string.Empty, @"\d+");
            if (match.Success)
            {
                return int.Parse(match.Value);
            }
            throw new ArgumentException("输入字符串中未找到数字部分");
        }

        /// <summary>
        /// 按大机编号切换 Tab（与配置中的 Tab Key 一一对应）
        /// </summary>
        private void SwitchToTab(string deviceKey)
        {
            if (string.IsNullOrEmpty(deviceKey)) return;
            try
            {
                int machineNo;
                if (!int.TryParse(deviceKey, out machineNo)) return;
                var targetKey = "DjSpZxDQ" + machineNo;
                Dispatcher.Invoke(() =>
                {
                    VideoTabItem target;
                    if (!_videoTabs.TryGetValue(targetKey, out target)) return;
                    if (!target.IsSelected)
                    {
                        RunningTabControl.SelectedItem = target;
                    }
                }, DispatcherPriority.Normal);
            }
            catch (Exception ex)
            {
                logger.Error($"Switch to tab {deviceKey} failed: {ex}");
            }
        }

        /// <summary>
        /// 打开设置窗口；应用后立即重建当前画面并持久化
        /// </summary>
        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var window = new SettingsWindow(_videoSettings, _currentTabKey)
                {
                    Owner = this
                };
                if (window.ShowDialog() == true && window.Applied && window.ResultSettings != null)
                {
                    ApplySettings(window.ResultSettings);
                    MessageBox.Show("设置已应用并保存，重启后将默认打开设置的 Tab 页面。",
                        "设置", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                logger.Error($"SettingsButton_Click: {ex}");
                MessageBox.Show($"打开设置失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 应用新配置：必要时重建 LibVLC、按新宫格和流地址重建 Tab，并保持当前画面
        /// </summary>
        private void ApplySettings(VideoSettings settings)
        {
            try
            {
                var oldKey = _currentTabKey;
                var needRecreateLibVlc = _libVLC == null ||
                    _videoSettings.NetworkCaching != settings.NetworkCaching ||
                    _videoSettings.RtspOverTcp != settings.RtspOverTcp ||
                    _videoSettings.HardwareDecoding != settings.HardwareDecoding;

                UnloadAllTabs();
                RunningTabControl.SelectionChanged -= OnTabSelectionChanged;
                _videoSettings = settings;
                _videoSettings.Save();
                _layoutSpec = VideoLayoutEngine.Build(_videoSettings);
                _consecutiveFailures.Clear();
                _isolatedAt.Clear();
                _lastVideoUpdateTime.Clear();

                if (needRecreateLibVlc)
                {
                    try { _libVLC?.Dispose(); } catch { }
                    _libVLC = CreateLibVLC();
                }

                RunningTabControl.Items.Clear();
                _videoTabs.Clear();
                foreach (var tabSetting in _videoSettings.Tabs)
                {
                    var tabItem = new VideoTabItem
                    {
                        Header = tabSetting.Header,
                        VideoGrid = CreateLayoutGrid(_layoutSpec),
                        TabKey = tabSetting.Key
                    };
                    tabItem.Content = tabItem.VideoGrid;
                    _videoTabs[tabSetting.Key] = tabItem;
                    RunningTabControl.Items.Add(tabItem);
                }

                RunningTabControl.SelectionChanged += OnTabSelectionChanged;
                var activeKey = _videoTabs.ContainsKey(oldKey) ? oldKey : _videoSettings.DefaultTab;
                var activeTab = _videoTabs.ContainsKey(activeKey)
                    ? _videoTabs[activeKey] : _videoTabs.Values.FirstOrDefault();
                if (activeTab != null)
                {
                    RunningTabControl.SelectedItem = activeTab;
                    _currentTabKey = activeTab.TabKey;
                    LoadTabVideo(activeTab.TabKey);
                }
                logger.Info($"设置已应用: 默认Tab={_videoSettings.DefaultTab}, 布局={_videoSettings.LayoutMode}");
            }
            catch (Exception ex)
            {
                logger.Error($"应用设置失败: {ex}");
            }
        }

        /// <summary>
        /// 阻止vlc外部弹窗
        /// </summary>
        /// <param name="hwnd"></param>
        /// <param name="msg"></param>
        /// <param name="wParam"></param>
        /// <param name="lParam"></param>
        /// <param name="handled"></param>
        /// <returns></returns>
        private IntPtr ChildHwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_SHOWWINDOW = 0x0018;
            if (msg == WM_SHOWWINDOW)
            {
                // 阻止视频窗口独立显示
                handled = true;
            }
            return IntPtr.Zero;
        }

        /// <summary>
        /// 阻止vlc外部弹窗
        /// </summary>
        /// <param name="e"></param>
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            var hwndSource = PresentationSource.FromVisual(this) as HwndSource;
            if (hwndSource != null)
            {
                hwndSource.AddHook(new HwndSourceHook((IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
                {
                    const int WM_WINDOWPOSCHANGING = 0x0046;
                    if (msg == WM_WINDOWPOSCHANGING)
                    {
                        // 阻止视频窗口改变位置
                        handled = true;
                    }
                    return IntPtr.Zero;
                }));
            }
        }
    }
}
