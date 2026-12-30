using System;

namespace LibVLCSharpLg.common
{
    /// <summary>统一云台动作（大华与海康共用同一套业务按钮语义）</summary>
    public enum PtzAction
    {
        Up,
        Down,
        Left,
        Right,
        UpLeft,
        UpRight,
        DownLeft,
        DownRight,
        ZoomIn,
        ZoomOut,
        FocusNear,
        FocusFar,
        IrisOpen,
        IrisClose
    }

    /// <summary>
    /// 大华与海康威视云台命令码映射。
    /// 大华使用 NETClient.PTZControl(command, param1, param2, 0, isStop, 0)，
    /// 海康使用 NET_DVR_PTZControl_Other(userId, channel, command, stop)。
    /// </summary>
    public static class PtzCommandMapper
    {
        // 大华 EM_A_PTZ_ControlType
        private const uint DahuaUp = 0;
        private const uint DahuaDown = 1;
        private const uint DahuaLeft = 2;
        private const uint DahuaRight = 3;
        private const uint DahuaZoomAdd = 4;
        private const uint DahuaZoomDec = 5;
        private const uint DahuaFocusAdd = 6;
        private const uint DahuaFocusDec = 7;
        private const uint DahuaApertureAdd = 8;
        private const uint DahuaApertureDec = 9;

        // 大华 EM_A_EXTPTZ_ControlType
        private const uint DahuaExtLeftTop = 32;
        private const uint DahuaExtRightTop = 33;
        private const uint DahuaExtLeftDown = 34;
        private const uint DahuaExtRightDown = 35;

        // 海康 HCNetSDK 云台命令码
        private const uint HikZoomIn = 11;
        private const uint HikZoomOut = 12;
        private const uint HikFocusNear = 13;
        private const uint HikFocusFar = 14;
        private const uint HikIrisOpen = 15;
        private const uint HikIrisClose = 16;
        private const uint HikTiltUp = 21;
        private const uint HikTiltDown = 22;
        private const uint HikPanLeft = 23;
        private const uint HikPanRight = 24;
        private const uint HikUpLeft = 25;
        private const uint HikUpRight = 26;
        private const uint HikDownLeft = 27;
        private const uint HikDownRight = 28;

        public static int NormalizeSpeed(int speed)
        {
            return Math.Max(1, Math.Min(8, speed));
        }

        /// <summary>大华 SDK 通道号为 0 基；资料中的 1 基通道需减 1</summary>
        public static int ToDahuaChannel(int oneBasedChannel)
        {
            return Math.Max(0, oneBasedChannel - 1);
        }

        /// <summary>海康 SDK 通道号为 1 基</summary>
        public static int ToHikvisionChannel(int oneBasedChannel)
        {
            return Math.Max(1, oneBasedChannel);
        }

        public static uint GetDahuaCommand(PtzAction action)
        {
            switch (action)
            {
                case PtzAction.Up: return DahuaUp;
                case PtzAction.Down: return DahuaDown;
                case PtzAction.Left: return DahuaLeft;
                case PtzAction.Right: return DahuaRight;
                case PtzAction.UpLeft: return DahuaExtLeftTop;
                case PtzAction.UpRight: return DahuaExtRightTop;
                case PtzAction.DownLeft: return DahuaExtLeftDown;
                case PtzAction.DownRight: return DahuaExtRightDown;
                case PtzAction.ZoomIn: return DahuaZoomAdd;
                case PtzAction.ZoomOut: return DahuaZoomDec;
                case PtzAction.FocusNear: return DahuaFocusAdd;
                case PtzAction.FocusFar: return DahuaFocusDec;
                case PtzAction.IrisOpen: return DahuaApertureAdd;
                case PtzAction.IrisClose: return DahuaApertureDec;
                default: return DahuaUp;
            }
        }

        public static uint GetHikvisionCommand(PtzAction action)
        {
            switch (action)
            {
                case PtzAction.Up: return HikTiltUp;
                case PtzAction.Down: return HikTiltDown;
                case PtzAction.Left: return HikPanLeft;
                case PtzAction.Right: return HikPanRight;
                case PtzAction.UpLeft: return HikUpLeft;
                case PtzAction.UpRight: return HikUpRight;
                case PtzAction.DownLeft: return HikDownLeft;
                case PtzAction.DownRight: return HikDownRight;
                case PtzAction.ZoomIn: return HikZoomIn;
                case PtzAction.ZoomOut: return HikZoomOut;
                case PtzAction.FocusNear: return HikFocusNear;
                case PtzAction.FocusFar: return HikFocusFar;
                case PtzAction.IrisOpen: return HikIrisOpen;
                case PtzAction.IrisClose: return HikIrisClose;
                default: return HikTiltUp;
            }
        }

        /// <summary>大华命令参数：方向/斜向使用 param1/param2 速度，变倍/调焦/光圈使用 param2 速度</summary>
        public static void GetDahuaParameters(PtzAction action, int speed, out int param1, out int param2)
        {
            var s = NormalizeSpeed(speed);
            switch (action)
            {
                case PtzAction.UpLeft:
                case PtzAction.UpRight:
                case PtzAction.DownLeft:
                case PtzAction.DownRight:
                    param1 = s;
                    param2 = s;
                    break;
                default:
                    param1 = 0;
                    param2 = s;
                    break;
            }
        }

        public static uint GetCommand(PtzVendor vendor, PtzAction action)
        {
            return vendor == PtzVendor.Hikvision
                ? GetHikvisionCommand(action)
                : GetDahuaCommand(action);
        }
    }
}
