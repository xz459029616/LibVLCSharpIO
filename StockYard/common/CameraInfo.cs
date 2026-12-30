using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Text;
using System.Threading.Tasks;

namespace LibVLCSharpLg.common
{
    public class CameraInfo
    {
        public string DrawingNumber { get; set; }        // 图纸编号
        public int ChannelSelfNumber { get; set; } //自身通道号
        public int ChannelVCRNumber { get; set; } //硬盘录像机通道号
        public string CameraName { get; set; }           // 摄像头名称
        public string ChangedName { get; set; }          // 更改后名称
        public string CoveredMachines { get; set; }     // 所在区域涵盖大机
        public string DistanceRange { get; set; }        // 所在区域涵盖距离范围
        public string CoveredPileRange { get; set; } // 所在区域涵盖料堆
        public string IPAddress { get; set; }           // IP地址
        public string UserName { get; set; }
        public string PassWord { get;set; }
        public string Port { get; set; }

        // 解析距离范围
        public (double Start, double End) ParseDistanceRange()
        {
            if (string.IsNullOrEmpty(DistanceRange))
                return (0, 0);

            var parts = DistanceRange.Split('-');
            if (parts.Length == 2 && double.TryParse(parts[0], out double start) && double.TryParse(parts[1], out double end))
            {
                return (start, end);
            }
            return (0, 0);
        }

        // 判断是否覆盖指定位置
        public bool CoversPosition(double position)
        {
            var range = ParseDistanceRange();
            return position >= range.Start && position <= range.End;
        }
    }

}
