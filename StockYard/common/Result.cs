using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockYard.entity
{
    /// <summary>
    /// 返回结果类
    /// </summary>
    public class Result
    {
        public int code { get; set; }
        public string msg { get; set; }
        public bool data { get; set; }
        public bool ok { get; set; }
    }
}
