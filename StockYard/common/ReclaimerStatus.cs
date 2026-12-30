using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibVLCSharpLg.common
{
    public class ReclaimerStatus
    {
        public string MachineId { get; set; }          // 大机编号
        public double CurrentPosition { get; set; }    // 当前位置
        public double CurrentAngle { get; set; }        // 当前角度
        public DateTime UpdateTime { get; set; }

        public bool IsValid()
        {
            return !string.IsNullOrEmpty(MachineId) && CurrentPosition >= 0 && CurrentPosition <= 500;
        }
    }
}