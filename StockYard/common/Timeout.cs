using System;

namespace StockYard.common
{
    //超时类
    public class Timeout
    {
        // 设定超时间隔为1000ms
        private readonly int TimeoutInterval = 80;

        // lastTicks 用于存储新建操作开始时的时间
        public long lastTicks;

        // 用于存储操作消耗的时间
        public long elapsedTicks;

        /// <summary>
        /// 构造函数
        /// </summary>
        public Timeout()
        {

            lastTicks = DateTime.Now.Ticks;

        }
        /// <summary>
        /// 验证是否超时
        /// </summary>
        /// <returns></returns>
        public bool IsTimeout()
        {

            elapsedTicks = DateTime.Now.Ticks - lastTicks;
            TimeSpan span = new TimeSpan(elapsedTicks);
            double diff = span.TotalSeconds;
            if (diff > TimeoutInterval)
                return true;
            else
                return false;
        }
    }

}
