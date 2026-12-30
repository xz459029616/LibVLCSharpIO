using ServiceStack.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockYard.common
{
    /// <summary>
    /// RedisBase类，是redis操作的基类，继承自IDisposable接口，主要用于释放内存
    /// </summary>
    public abstract class RedisBase : IDisposable
    {
        private static readonly object SyncRoot = new object();
        private static IRedisClient _core;

        /// <summary>
        /// 进程共享的 Redis 客户端；延迟创建，避免离线时静态构造失败导致永久 TypeInitializationException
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

        public static void ReleaseCore()
        {
            lock (SyncRoot)
            {
                if (_core != null)
                {
                    _core.Dispose();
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
            Core.Save();
        }
        /// <summary>
        /// 异步保存数据DB文件到硬盘
        /// </summary>
        public void SaveAsync()
        {
            Core.SaveAsync();
        }
    }
}
