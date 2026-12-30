using LibVLCSharpLg.common;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace LibVLCSharpLg
{
    // 适用于 WPF
    public class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);
        private const int ATTACH_PARENT_PROCESS = -1;

        [STAThread]
        public static void Main(string[] args)
        {
            var hasArg = new Func<string, bool>(name =>
                args != null && Array.Exists(args, a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase)));

            if (hasArg("--selftest"))
            {
                // WinExe 无默认控制台，附加父控制台保证 IDE 终端能看到自测输出
                AttachConsole(ATTACH_PARENT_PROCESS);
                Environment.ExitCode = VideoSelfTest.Run();
                return;
            }

            if (hasArg("--wait-for-debugger"))
            {
                AttachConsole(ATTACH_PARENT_PROCESS);
                Console.WriteLine("等待外部调试器附加... PID=" + Process.GetCurrentProcess().Id);
                while (!Debugger.IsAttached)
                {
                    Thread.Sleep(500);
                }
                Debugger.Break();
            }

            var app = new LibVLCSharpIOT.App(); // WPF 的 Application 实例（含单实例、心跳与全局异常兜底）
            app.InitializeComponent();
            app.Run();
        }
    }
}
