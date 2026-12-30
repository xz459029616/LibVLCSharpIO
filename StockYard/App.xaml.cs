using NLog;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace LibVLCSharpIOT
{
    public partial class App : Application
    {
        private const string AppMutex = "Global\\VideoLinkApp_InstanceMutex";
        private const string HeartbeatMutex = "Global\\VideoLinkApp_Heartbeat";
        private Mutex _appMutex;
        private static Mutex _heartbeatMutex;
        private Timer _heartbeatTimer;
        private static readonly int _safeProcessId = GetCurrentProcessId();

        private static int GetCurrentProcessId()
        {
            using (var proc = Process.GetCurrentProcess()) return proc.Id;
        }
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        protected override void OnStartup(StartupEventArgs e)
        {
            // 1. 单实例检查
            bool createdNew;
            _appMutex = new Mutex(true, AppMutex, out createdNew);
            if (!createdNew)
            {
                MessageBox.Show("程序已在运行中", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                Current.Shutdown();
                return;
            }

            // 2. 全链路异常兜底：UI 线程异常不退出程序，保证 365 天连续显示
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

            // 3. 清理历史心跳文件并初始化心跳
            CleanupStaleHeartbeatFiles();
            StartHeartbeat();

            // 4. 显式创建主窗口（App.xaml 已移除 StartupUri，避免重复实例仍弹出窗口）
            var main = new LibVLCSharpLg.MainWindow();
            main.Show();
        }

        private static string SafeLogDirectory()
        {
            try
            {
                var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
                Directory.CreateDirectory(dir);
                return dir;
            }
            catch
            {
                return Path.GetTempPath();
            }
        }

        private static void WriteCrashLog(string category, object exception)
        {
            try
            {
                logger.Error($"{category}: {exception}");
                var dir = SafeLogDirectory();
                var file = Path.Combine(dir, $"crash_{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.log");
                File.AppendAllText(file, $"{category}: {exception}\nPID: {_safeProcessId}\n");
                // 限制崩溃日志数量，避免长期异常时写满磁盘
                var crashFiles = Directory.EnumerateFiles(dir, "crash_*.log")
                    .OrderByDescending(File.GetLastWriteTimeUtc).Skip(20).ToList();
                foreach (var old in crashFiles)
                {
                    try { File.Delete(old); } catch { }
                }
            }
            catch
            {
                // 异常日志本身绝不能成为新的崩溃源
            }
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            WriteCrashLog("UI线程未处理异常", e.Exception);
            e.Handled = true;
        }

        private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            WriteCrashLog("进程未处理异常", e.ExceptionObject);
        }

        private void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            WriteCrashLog("后台任务未观察异常", e.Exception);
            e.SetObserved();
        }

        private void CleanupStaleHeartbeatFiles()
        {
            try
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "VideoLinkMonitor");
                if (!Directory.Exists(dir)) return;
                var cutoff = DateTime.UtcNow.AddDays(-1);
                foreach (var file in Directory.EnumerateFiles(dir, "heartbeat_*.txt"))
                {
                    try
                    {
                        if (File.GetLastWriteTimeUtc(file) < cutoff)
                        {
                            File.Delete(file);
                        }
                    }
                    catch { /* 单个文件清理失败不影响启动 */ }
                }
            }
            catch { }
        }

        private void StartHeartbeat()
        {
            // 复用一个命名互斥体，避免每 10 秒反复创建/销毁内核句柄
            try { _heartbeatMutex = new Mutex(false, HeartbeatMutex); } catch { _heartbeatMutex = null; }
            _heartbeatTimer = new Timer(_ =>
            {
                try
                {
                    if (_heartbeatMutex == null || !_heartbeatMutex.WaitOne(1000)) return;
                    try
                    {
                        string heartbeatFile = Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                            "VideoLinkMonitor",
                            $"heartbeat_{_safeProcessId}.txt");

                        Directory.CreateDirectory(Path.GetDirectoryName(heartbeatFile));
                        File.WriteAllText(heartbeatFile, DateTime.UtcNow.ToString("O"));
                    }
                    finally
                    {
                        try { _heartbeatMutex.ReleaseMutex(); } catch { }
                    }
                }
                catch { /* 静默失败 */ }
            }, null, 0, 10000); // 每10秒一次
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _heartbeatTimer?.Dispose();
            try { _heartbeatMutex?.Dispose(); } catch { }
            try
            {
                if (_appMutex != null)
                {
                    _appMutex.ReleaseMutex();
                    _appMutex.Dispose();
                }
            }
            catch (ApplicationException) { /* 未持有互斥体时退出，忽略 */ }
            catch { }
            base.OnExit(e);
        }
    }
}
