using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Configuration;
using System.Web.UI;

namespace StockYard.common
{
    internal class RedisHelper
    {
        public sealed class RedisConfig : ConfigurationSection
        {

            public static string WriteServerConStr
            {
                get
                {
                    return string.Format("{0}", "140.10.0.32:6379,password=Ctzk#90404");
                }
            }
            public static string ReadServerConStr
            {
                get
                {
                    return string.Format("{0}", "140.10.0.32:6379,password=Ctzk#90404");
                }
            }

            public static string RedisPassword
            {
                get
                {
                    return string.Format("{0}", "Ctzk#90404");
                }
            }

            public static int MaxWritePoolSize
            {
                get
                {
                    return 50;
                }
            }
            public static int MaxReadPoolSize
            {
                get
                {
                    return 200;
                }
            }
            public static bool AutoStart
            {
                get
                {
                    return true;
                }
            }

        }
    }
}
