using NLog;
using ServiceStack.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockYard.common
{

    public class RedisString : RedisBase
    {

        //定义日志
        private static Logger logger = LogManager.GetCurrentClassLogger();
        #region 赋值
        /// <summary>
        /// 设置key的value
        /// </summary>
        public static bool Set(string key, string value)
        {
            return RedisBase.Execute(c => c.Set<string>(key, value));
        }
        /// <summary>
        /// 设置key的value并设置过期时间
        /// </summary>
        public static bool Set(string key, string value, DateTime dt)
        {
            return RedisBase.Execute(c => c.Set<string>(key, value, dt));
        }
        /// <summary>
        /// 设置key的value并设置过期时间
        /// </summary>
        public static bool Set(string key, string value, TimeSpan sp)
        {
            return RedisBase.Execute(c => c.Set<string>(key, value, sp));
        }
        /// <summary>
        /// 设置多个key/value
        /// </summary>
        public static void Set(Dictionary<string, string> dic)
        {
            RedisBase.Execute(c => c.SetAll(dic));
        }

        #endregion
        #region 追加
        /// <summary>
        /// 在原有key的value值之后追加value
        /// </summary>
        public static long Append(string key, string value)
        {
            return RedisBase.Execute(c => c.AppendTo(key, value));
        }
        #endregion
        #region 获取值
        /// <summary>
        /// 获取key的value值
        /// </summary>
        public static string Get(string key)
        {
            string RedisVal = string.Empty;
            try
            {
                RedisVal = RedisBase.Execute(c => c.GetValue(key));
            }
            catch (Exception)
            {
                // RedisBase.Execute 已按 60 秒节流记录告警，此处不重复刷屏
            }
            return RedisVal;
        }

        /// <summary>
        /// 获取多个key的value值
        /// </summary>
        public static List<string> Get(List<string> keys)
        {
            List<string> RedisList = new List<string>();
            try
            {
                RedisList = RedisBase.Execute(c => c.GetValues(keys));
            }
            catch (Exception)
            {
                // RedisBase.Execute 已按 60 秒节流记录告警，此处不重复刷屏
            }
            return RedisList;
        }
        /// <summary>
        /// 获取多个key的value值
        /// </summary>
        public static List<T> Get<T>(List<string> keys)
        {
            List<T> RedisList = new List<T>();
            try
            {
                RedisList = RedisBase.Execute(c => c.GetValues<T>(keys));
            }
            catch (Exception ex)
            {
                logger.Error(ex);
            }
            return RedisList;
        }
        #endregion
        #region 获取旧值赋上新值
        /// <summary>
        /// 获取旧值赋上新值
        /// </summary>
        public string GetAndSetValue(string key, string value)
        {
            string RedisVal = string.Empty;
            try
            {
                RedisVal = RedisBase.Execute(c => c.GetAndSetValue(key, value));
            }
            catch (Exception ex)
            {
                logger.Error(ex);
            }
            return RedisVal;
        }
        #endregion
        #region 辅助方法
        /// <summary>
        /// 获取值的长度
        /// </summary>
        public static long GetCount(string key)
        {
            long RedisVal = 0;
            try
            {
                RedisVal = RedisBase.Execute(c => c.GetStringCount(key));
            }
            catch (Exception ex)
            {
                logger.Error(ex);
            }
            return RedisVal;
        }
        /// <summary>
        /// 自增1，返回自增后的值
        /// </summary>
        public static long Incr(string key)
        {
            long RedisVal = 0;
            try
            {
                RedisVal = RedisBase.Execute(c => c.IncrementValue(key));
            }
            catch (Exception ex)
            {
                logger.Error(ex);
            }
            return RedisVal;
        }
        /// <summary>
        /// 自增count，返回自增后的值
        /// </summary>
        public static double IncrBy(string key, double count)
        {
            double RedisVal = 0;
            try
            {
                RedisVal = RedisBase.Execute(c => c.IncrementValueBy(key, count));
            }
            catch (Exception ex)
            {
                logger.Error(ex);
            }
            return RedisVal;
        }
        /// <summary>
        /// 自减1，返回自减后的值
        /// </summary>
        public static long Decr(string key)
        {
            long RedisVal = 0;
            try
            {
                RedisVal = RedisBase.Execute(c => c.DecrementValue(key));
            }
            catch (Exception ex)
            {
                logger.Error(ex);
            }
            return RedisVal;
        }
        /// <summary>
        /// 自减count ，返回自减后的值
        /// </summary>
        /// <param name="key"></param>
        /// <param name="count"></param>
        /// <returns></returns>
        public static long DecrBy(string key, int count)
        {
            long RedisVal = 0;
            try
            {
                RedisVal = RedisBase.Execute(c => c.DecrementValueBy(key, count));
            }
            catch (Exception ex)
            {
                logger.Error(ex);
            }
            return RedisVal;
        }
        #endregion
    }
}
