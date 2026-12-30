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
            return RedisBase.Core.Set<string>(key, value);
        }
        /// <summary>
        /// 设置key的value并设置过期时间
        /// </summary>
        public static bool Set(string key, string value, DateTime dt)
        {
            return RedisBase.Core.Set<string>(key, value, dt);
        }
        /// <summary>
        /// 设置key的value并设置过期时间
        /// </summary>
        public static bool Set(string key, string value, TimeSpan sp)
        {
            return RedisBase.Core.Set<string>(key, value, sp);
        }
        /// <summary>
        /// 设置多个key/value
        /// </summary>
        public static void Set(Dictionary<string, string> dic)
        {
            RedisBase.Core.SetAll(dic);
        }

        #endregion
        #region 追加
        /// <summary>
        /// 在原有key的value值之后追加value
        /// </summary>
        public static long Append(string key, string value)
        {
            return RedisBase.Core.AppendTo(key, value);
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
                RedisVal = RedisBase.Core.GetValue(key);
            }
            catch (Exception ex)
            {
                logger.Error("行数:61:Methond:Get:Key" + key + ex.Message);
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
                RedisList = RedisBase.Core.GetValues(keys);
            }
            catch (Exception ex)
            {
                logger.Error("行数:78:Methond:Get:Keys" + keys + ex.Message);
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
                RedisList = RedisBase.Core.GetValues<T>(keys);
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
                RedisVal = RedisBase.Core.GetAndSetValue(key, value);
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
                RedisVal = RedisBase.Core.GetStringCount(key);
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
                RedisVal = RedisBase.Core.IncrementValue(key);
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
                RedisVal = RedisBase.Core.IncrementValueBy(key, count);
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
                RedisVal = RedisBase.Core.DecrementValue(key);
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
                RedisVal = RedisBase.Core.DecrementValueBy(key, count);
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
