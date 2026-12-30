using ServiceStack.Redis;
using System.Configuration;
using System.Linq;
using static StockYard.common.RedisHelper;

namespace StockYard.common
{
    public class RedisManager
    {
        private static readonly string RedisServerHost = ConfigurationManager.AppSettings["RedisServerHost"].ToString(); //Redis host地址
        private static readonly string RedisServerPort = ConfigurationManager.AppSettings["RedisServerPort"].ToString(); //Redis host端口
        private static readonly string RedisServerDb = ConfigurationManager.AppSettings["RedisServerDb"].ToString(); //Redis host数据库
        private static readonly string RedisServerPassword = ConfigurationManager.AppSettings["RedisServerPassword"].ToString(); //Redis 密码

        private static PooledRedisClientManager prcm;

        /// <summary>
        /// 静态构造方法，初始化链接池管理对象
        /// </summary>
        static RedisManager()
        {
            CreateManager();
        }

        /// <summary>
        /// 创建链接池管理对象
        /// </summary>
        private static void CreateManager()
        {
            //string[] WriteServerConStr = SplitString(RedisHelper.RedisConfig.WriteServerConStr, ",");
            //string[] ReadServerConStr = SplitString(RedisHelper.RedisConfig.ReadServerConStr, ",");
            //prcm = new PooledRedisClientManager(ReadServerConStr, WriteServerConStr,
            //                 new RedisClientManagerConfig
            //                 {
            //                     MaxWritePoolSize = RedisHelper.RedisConfig.MaxWritePoolSize,
            //                     MaxReadPoolSize = RedisHelper.RedisConfig.MaxReadPoolSize,
            //                     AutoStart = RedisHelper.RedisConfig.AutoStart,
            //});

            // Redis 连接字符串信息
            var redisHost = RedisServerHost;
            var redisPort = RedisServerPort;
            var redisPassword = RedisServerPassword;
            var redisDb = RedisServerDb; 

            // 创建连接字符串
            var redisConnectionString = $"{redisHost}:{redisPort}?password={redisPassword}&db={redisDb}";

            // 实例化 PooledRedisClientManager
            prcm = new PooledRedisClientManager(new string[] { redisConnectionString }, new string[] { redisConnectionString }, new RedisClientManagerConfig
                          {
                              MaxWritePoolSize = RedisHelper.RedisConfig.MaxWritePoolSize,
                              MaxReadPoolSize = RedisHelper.RedisConfig.MaxReadPoolSize,
                              AutoStart = RedisHelper.RedisConfig.AutoStart,
            });
        }

        private static string[] SplitString(string strSource, string split)
        {
            return strSource.Split(split.ToArray());
        }
        /// <summary>
        /// 客户端缓存操作对象
        /// </summary>
        public static IRedisClient GetClient()
        {
            if (prcm == null)
                CreateManager();
            return prcm.GetClient();
        }
    }
}
