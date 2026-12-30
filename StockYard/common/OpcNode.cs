using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockYard.entity
{
    /// <summary>
    /// Opc节点数据
    /// </summary>
    public class OpcNode
    {
        public int index { get; set; }
        public string address { get; set; }
        public string writeType { get; set; }
        public string delayType { get; set; }
        public int delayTime { get; set; }
        public string writeValue { get; set; }
    }
}
