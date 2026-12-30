using System;
using System.Runtime.InteropServices;
using NetSDKCS;

namespace LibVLCSharpLg.common
{
    /// <summary>统一球机控制接口：大华与海康威视业务完全一致</summary>
    public interface IPtzCameraController : IDisposable
    {
        PtzVendor Vendor { get; }
        bool IsLoggedIn { get; }
        bool Login(PtzAuthProfile auth);
        void Logout();
        bool StartPreview(IntPtr playHandle, PtzAuthProfile auth, int streamType);
        void StopPreview();
        bool SendPtz(PtzAction action, PtzAuthProfile auth, int speed, bool stop);
        string LastError { get; }
    }

    /// <summary>大华球机控制器（封装 NetSDKCS.NETClient，按厂商懒初始化）</summary>
    public sealed class DahuaPtzController : IPtzCameraController
    {
        private static readonly object _sdkLock = new object();
        private static bool _sdkInitialized;
        private static string _sdkInitError;
        private static fDisConnectCallBack _disConnectCallback;
        private static fHaveReConnectCallBack _reconnectCallback;

        private IntPtr _loginId = IntPtr.Zero;
        private IntPtr _realPlayId = IntPtr.Zero;

        public PtzVendor Vendor { get { return PtzVendor.Dahua; } }
        public bool IsLoggedIn { get { return _loginId != IntPtr.Zero; } }
        public string LastError { get; private set; }

        private static bool EnsureSdk()
        {
            lock (_sdkLock)
            {
                if (_sdkInitialized) return true;
                try
                {
                    _disConnectCallback = new fDisConnectCallBack((lLoginID, pchDVRIP, nDVRPort, dwUser) => { });
                    _reconnectCallback = new fHaveReConnectCallBack((lLoginID, pchDVRIP, nDVRPort, dwUser) => { });
                    NETClient.Init(_disConnectCallback, IntPtr.Zero, null);
                    NETClient.SetAutoReconnect(_reconnectCallback, IntPtr.Zero);
                    _sdkInitialized = true;
                    _sdkInitError = null;
                    return true;
                }
                catch (Exception ex)
                {
                    _sdkInitError = ex.Message;
                    return false;
                }
            }
        }

        public bool Login(PtzAuthProfile auth)
        {
            Logout();
            LastError = null;
            if (auth == null)
            {
                LastError = "缺少授权信息";
                return false;
            }
            if (!EnsureSdk())
            {
                LastError = "大华 SDK 初始化失败：" + _sdkInitError +
                            "（请确认 dhnetsdk.dll、dhconfigsdk.dll、play.dll 等已随程序部署）";
                return false;
            }

            ushort port;
            if (!ushort.TryParse((auth.Port ?? string.Empty).Trim(), out port))
            {
                LastError = "端口无效：" + auth.Port;
                return false;
            }

            try
            {
                var deviceInfo = new NET_DEVICEINFO_Ex();
                _loginId = NETClient.LoginWithHighLevelSecurity(
                    (auth.IPAddress ?? string.Empty).Trim(), port,
                    (auth.UserName ?? string.Empty).Trim(), auth.PassWord ?? string.Empty,
                    EM_LOGIN_SPAC_CAP_TYPE.TCP, IntPtr.Zero, ref deviceInfo);
                if (_loginId == IntPtr.Zero)
                {
                    LastError = NETClient.GetLastError();
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        public void Logout()
        {
            StopPreview();
            if (_loginId != IntPtr.Zero)
            {
                try { NETClient.Logout(_loginId); } catch { }
                _loginId = IntPtr.Zero;
            }
        }

        public bool StartPreview(IntPtr playHandle, PtzAuthProfile auth, int streamType)
        {
            LastError = null;
            if (_loginId == IntPtr.Zero)
            {
                LastError = "请先授权登录";
                return false;
            }
            if (playHandle == IntPtr.Zero || auth == null)
            {
                LastError = "预览句柄或通道信息无效";
                return false;
            }

            try
            {
                var type = streamType == 0
                    ? EM_RealPlayType.EM_A_RType_Realplay
                    : EM_RealPlayType.EM_A_RType_Realplay_1;
                var channel = PtzCommandMapper.ToDahuaChannel(auth.Channel);
                _realPlayId = NETClient.RealPlay(_loginId, channel, playHandle, type);
                if (_realPlayId == IntPtr.Zero)
                {
                    LastError = NETClient.GetLastError();
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        public void StopPreview()
        {
            if (_realPlayId != IntPtr.Zero)
            {
                try { NETClient.StopRealPlay(_realPlayId); } catch { }
                _realPlayId = IntPtr.Zero;
            }
        }

        public bool SendPtz(PtzAction action, PtzAuthProfile auth, int speed, bool stop)
        {
            LastError = null;
            if (_loginId == IntPtr.Zero)
            {
                LastError = "请先授权登录";
                return false;
            }
            if (auth == null)
            {
                LastError = "缺少授权信息";
                return false;
            }

            try
            {
                var cmd = PtzCommandMapper.GetDahuaCommand(action);
                int param1, param2;
                PtzCommandMapper.GetDahuaParameters(action, speed, out param1, out param2);
                var channel = PtzCommandMapper.ToDahuaChannel(auth.Channel);
                var ok = NETClient.PTZControl(_loginId, channel, cmd, param1, param2, 0, stop, IntPtr.Zero);
                if (!ok) LastError = NETClient.GetLastError();
                return ok;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        public void Dispose()
        {
            Logout();
        }

        /// <summary>仅在主程序退出时释放大华 SDK；运行期间保持初始化避免反复 Init/Cleanup</summary>
        public static void CleanupSdk()
        {
            lock (_sdkLock)
            {
                if (!_sdkInitialized) return;
                try { NETClient.Cleanup(); } catch { }
                _sdkInitialized = false;
                _disConnectCallback = null;
                _reconnectCallback = null;
            }
        }
    }

    /// <summary>
    /// 海康威视球机控制器（P/Invoke HCNetSDK.dll，按厂商懒初始化；
    /// 未部署海康 SDK 时只返回可读错误，绝不影响大华球机与 WPF 主程序运行）
    /// </summary>
    public sealed class HikvisionPtzController : IPtzCameraController
    {
        private const string SdkName = "HCNetSDK.dll";
        private static readonly object _sdkLock = new object();
        private static bool _sdkInitialized;

        private int _userId = -1;
        private int _realPlayHandle = -1;

        public PtzVendor Vendor { get { return PtzVendor.Hikvision; } }
        public bool IsLoggedIn { get { return _userId >= 0; } }
        public string LastError { get; private set; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct NET_DVR_USER_LOGIN_INFO
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 129)] public string sDeviceAddress;
            public byte byUseTransport;
            public ushort wPort;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string sUserName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string sPassword;
            public IntPtr cbLoginResult;
            public IntPtr pUser;
            public byte bUseAsynLogin;
            public byte byProxyType;
            public byte byUseUTCTime;
            public byte byLoginMode;
            public byte byHttps;
            public int iProxyID;
            public byte byVerifyMode;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 119)] public byte[] byRes3;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NET_DVR_PREVIEWINFO
        {
            public int lChannel;
            public uint dwStreamType;
            public uint dwLinkMode;
            public IntPtr hPlayWnd;
            public int bBlocked;
            public int bPassbackRecord;
            public byte byPreviewMode;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)] public byte[] byStreamID;
            public byte byProtoType;
            public byte byRes1;
            public byte byVideoCodingType;
            public uint dwDisplayBufNum;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 216)] public byte[] byRes;
        }

        [DllImport(SdkName)]
        private static extern bool NET_DVR_Init();

        [DllImport(SdkName)]
        private static extern bool NET_DVR_Cleanup();

        [DllImport(SdkName)]
        private static extern uint NET_DVR_GetLastError();

        [DllImport(SdkName, CharSet = CharSet.Ansi)]
        private static extern int NET_DVR_Login_V40(ref NET_DVR_USER_LOGIN_INFO pLoginInfo, IntPtr lpDeviceInfo);

        [DllImport(SdkName, CharSet = CharSet.Ansi)]
        private static extern int NET_DVR_Login_V30(string sDVRIP, ushort wDVRPort, string sUserName,
            string sPassword, IntPtr lpDeviceInfo);

        [DllImport(SdkName)]
        private static extern bool NET_DVR_Logout(int lUserID);

        [DllImport(SdkName)]
        private static extern int NET_DVR_RealPlay_V40(int lUserID, ref NET_DVR_PREVIEWINFO lpPreviewInfo,
            IntPtr cbRealData, IntPtr pUser);

        [DllImport(SdkName)]
        private static extern bool NET_DVR_StopRealPlay(int lRealHandle);

        [DllImport(SdkName)]
        private static extern bool NET_DVR_PTZControl_Other(int lUserID, uint lChannel, uint dwPTZCommand, uint dwStop);

        [DllImport(SdkName)]
        private static extern bool NET_DVR_PTZControlWithSpeed_Other(int lUserID, uint lChannel,
            uint dwPTZCommand, uint dwStop, uint dwSpeed);

        private static bool EnsureSdk(out string error)
        {
            error = null;
            lock (_sdkLock)
            {
                if (_sdkInitialized) return true;
                try
                {
                    if (!NET_DVR_Init())
                    {
                        error = "NET_DVR_Init 失败，错误码 " + NET_DVR_GetLastError();
                        return false;
                    }
                    _sdkInitialized = true;
                    return true;
                }
                catch (Exception ex)
                {
                    error = "未加载海康威视 SDK（" + SdkName + "）：" + ex.Message +
                            "。请将 HCNetSDK.dll 及配套依赖库放入程序运行目录后重试。";
                    return false;
                }
            }
        }

        public bool Login(PtzAuthProfile auth)
        {
            Logout();
            LastError = null;
            if (auth == null)
            {
                LastError = "缺少授权信息";
                return false;
            }
            string initError;
            if (!EnsureSdk(out initError))
            {
                LastError = initError;
                return false;
            }

            ushort port;
            if (!ushort.TryParse((auth.Port ?? string.Empty).Trim(), out port))
            {
                LastError = "端口无效：" + auth.Port;
                return false;
            }

            var deviceInfoBuffer = Marshal.AllocHGlobal(1024);
            try
            {
                for (int i = 0; i < 1024; i++) Marshal.WriteByte(deviceInfoBuffer, i, 0);
                var loginInfo = new NET_DVR_USER_LOGIN_INFO
                {
                    sDeviceAddress = (auth.IPAddress ?? string.Empty).Trim(),
                    byUseTransport = 0,
                    wPort = port,
                    sUserName = (auth.UserName ?? string.Empty).Trim(),
                    sPassword = auth.PassWord ?? string.Empty,
                    cbLoginResult = IntPtr.Zero,
                    pUser = IntPtr.Zero,
                    bUseAsynLogin = 0,
                    byRes3 = new byte[119]
                };

                try
                {
                    _userId = NET_DVR_Login_V40(ref loginInfo, deviceInfoBuffer);
                }
                catch (EntryPointNotFoundException)
                {
                    // 老版本 SDK 未导出 V40 时回退 V30
                    _userId = NET_DVR_Login_V30(loginInfo.sDeviceAddress, port,
                        loginInfo.sUserName, loginInfo.sPassword, deviceInfoBuffer);
                }

                if (_userId < 0)
                {
                    LastError = "海康登录失败，错误码 " + NET_DVR_GetLastError();
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
            finally
            {
                Marshal.FreeHGlobal(deviceInfoBuffer);
            }
        }

        public void Logout()
        {
            StopPreview();
            if (_userId >= 0)
            {
                try { NET_DVR_Logout(_userId); } catch { }
                _userId = -1;
            }
        }

        public bool StartPreview(IntPtr playHandle, PtzAuthProfile auth, int streamType)
        {
            LastError = null;
            if (_userId < 0)
            {
                LastError = "请先授权登录";
                return false;
            }
            if (playHandle == IntPtr.Zero || auth == null)
            {
                LastError = "预览句柄或通道信息无效";
                return false;
            }

            try
            {
                var info = new NET_DVR_PREVIEWINFO
                {
                    lChannel = PtzCommandMapper.ToHikvisionChannel(auth.Channel),
                    dwStreamType = (uint)(streamType == 0 ? 0 : 1),
                    dwLinkMode = 0, // TCP
                    hPlayWnd = playHandle,
                    bBlocked = 0,
                    bPassbackRecord = 0,
                    byPreviewMode = 0,
                    byStreamID = new byte[2],
                    byProtoType = 0,
                    byVideoCodingType = 0,
                    dwDisplayBufNum = 1,
                    byRes = new byte[216]
                };
                _realPlayHandle = NET_DVR_RealPlay_V40(_userId, ref info, IntPtr.Zero, IntPtr.Zero);
                if (_realPlayHandle < 0)
                {
                    LastError = "海康预览失败，错误码 " + NET_DVR_GetLastError();
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        public void StopPreview()
        {
            if (_realPlayHandle >= 0)
            {
                try { NET_DVR_StopRealPlay(_realPlayHandle); } catch { }
                _realPlayHandle = -1;
            }
        }

        public bool SendPtz(PtzAction action, PtzAuthProfile auth, int speed, bool stop)
        {
            LastError = null;
            if (_userId < 0)
            {
                LastError = "请先授权登录";
                return false;
            }
            if (auth == null)
            {
                LastError = "缺少授权信息";
                return false;
            }

            try
            {
                var cmd = PtzCommandMapper.GetHikvisionCommand(action);
                var channel = (uint)PtzCommandMapper.ToHikvisionChannel(auth.Channel);
                var speedValue = (uint)PtzCommandMapper.NormalizeSpeed(speed);
                bool ok;
                try
                {
                    ok = NET_DVR_PTZControlWithSpeed_Other(_userId, channel, cmd, stop ? 1u : 0u, speedValue);
                }
                catch (EntryPointNotFoundException)
                {
                    ok = NET_DVR_PTZControl_Other(_userId, channel, cmd, stop ? 1u : 0u);
                }
                if (!ok) LastError = "海康云台控制失败，错误码 " + NET_DVR_GetLastError();
                return ok;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        public void Dispose()
        {
            Logout();
        }

        public static void CleanupSdk()
        {
            lock (_sdkLock)
            {
                if (!_sdkInitialized) return;
                try { NET_DVR_Cleanup(); } catch { }
                _sdkInitialized = false;
            }
        }
    }

    public static class PtzControllerFactory
    {
        public static IPtzCameraController Create(PtzVendor vendor)
        {
            return vendor == PtzVendor.Hikvision
                ? (IPtzCameraController)new HikvisionPtzController()
                : new DahuaPtzController();
        }

        public static void CleanupAll()
        {
            DahuaPtzController.CleanupSdk();
            HikvisionPtzController.CleanupSdk();
        }
    }
}
