using NLog;
using ServiceStack.Redis;
using System;
using System.Threading;

namespace StockYard.common
{
    /// <summary>
    /// RedisBase类，是redis操作的基类，继承自IDisposable接口，主要用于释放内存
    /// </summary>
    public abstract class RedisBase : IDisposable
    {
        private static readonly object SyncRoot = new object();
        private static IRedisClient _core;
        private static DateTime _lastErrorLog = DateTime.MinValue;
        private static readonly Logger logger = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// 兼容旧代码的共享客户端；长稳运行建议改用 Execute，避免多线程共用同一连接
        /// </summary>
        public static IRedisClient Core
        {
            get
            {
                lock (SyncRoot)
                {
                    if (_core == null)
                    {
                        _core = RedisManager.GetClient();
                    }
                    return _core;
                }
            }
        }

        /// <summary>
        /// 线程安全执行 Redis 命令：每次从连接池取独立客户端并归还，
        /// 避免多线程共用连接导致协议错乱或单个损坏连接永久污染进程。
        /// </summary>
        public static T Execute<T>(Func<IRedisClient, T> command)
        {
            if (command == null) throw new ArgumentNullException("command");
            IRedisClient client = null;
            try
            {
                client = RedisManager.GetClient();
                return command(client);
            }
            catch (Exception ex)
            {
                // Redis 离线或网络抖动时节流告警，防止每 8 秒刷屏写满日志磁盘
                var now = DateTime.UtcNow;
                if ((now - _lastErrorLog).TotalSeconds >= 60)
                {
                    _lastErrorLog = now;
                    logger.Warn("Redis 访问失败（已降级，网络恢复后自动重试）: " + ex.Message);
                }
                throw;
            }
            finally
            {
                try { client?.Dispose(); } catch { }
            }
        }

        /// <summary>无返回值的线程安全命令</summary>
        public static void Execute(Action<IRedisClient> command)
        {
            if (command == null) throw new ArgumentNullException("command");
            Execute<object>(client =>
            {
                command(client);
                return null;
            });
        }

        public static void ReleaseCore()
        {
            lock (SyncRoot)
            {
                if (_core != null)
                {
                    try { _core.Dispose(); } catch { }
                    _core = null;
                }
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            // Core 为所有派生类共享，不能由单个实例释放；如需释放请调用 ReleaseCore()
        }
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        /// <summary>
        /// 保存数据DB文件到硬盘
        /// </summary>
        public void Save()
        {
            Execute(client => { client.Save(); return true; });
        }
        /// <summary>
        /// 异步保存数据DB文件到硬盘
        /// </summary>
        public void SaveAsync()
        {
            Execute(client => { client.SaveAsync(); return true; });
        }
    }
}
