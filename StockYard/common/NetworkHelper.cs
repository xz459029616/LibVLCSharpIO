using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace StockYard.common
{
    public class NetworkHelper
    {
        private static NLog.Logger logger = NLog.LogManager.GetCurrentClassLogger();
        /// <summary>
        /// 是否在线
        /// </summary>
        /// <param name="key">ip</param>
        /// <returns></returns>
        public static bool IsOnline(string ip)
        {
            Ping ping = new Ping();
            PingReply pingReply = ping.Send(ip);
            if (pingReply.Status == IPStatus.Success)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// 是否Rtsp在线
        /// </summary>
        /// <param name="key">ip</param>
        /// <returns></returns>
        public static bool IsRtspOnline(string rtsp)
        {
            try
            {
                string[] s = rtsp.Split('@');
                s = s[1].Split(':');
                return IsOnline(s[0]);
            }
            catch
            {
                return false;
            }
        }


        public static string GetIp(string ipaddress)
        {
            string IpAddress = string.Empty;
            if (!string.IsNullOrEmpty(ipaddress))
            {
                 IpAddress = ipaddress.Split('/')[2].ToString().Split(':')[0];

            }
            return IpAddress;

        }


        public static int GetPort(string ipaddress)
        {
            int PortAddress = 0;
            if (!string.IsNullOrEmpty(ipaddress))
            {
                PortAddress = Convert.ToInt32(ipaddress.Split('/')[2].ToString().Split(':')[1]);
            }
            return PortAddress;
        }

        public bool isConnected(Socket socket)
        {
            try
            {
                if (socket.Connected && socket.Poll(0, SelectMode.SelectRead))
                {
                    byte[] msg = new byte[1];
                    if (socket.Receive(msg, 0, 1, SocketFlags.Peek) != 0)
                        return true;
                    else
                        return false;
                }
            }
            catch (Exception e)
            {
                logger.Error(e.Message);
            }
            return socket.Connected;
        }


        /// <summary>
        /// 检查服务器和端口是否可以连接
        /// </summary>
        /// <param name="ipString">服务器ip</param>
        /// <param name="port">端口</param>
        /// <returns></returns>
        public static bool CheckConnect(string ipString, int port)
        {
            System.Net.Sockets.TcpClient tcpClient = new System.Net.Sockets.TcpClient()
            { SendTimeout = 1000 };
            IPAddress ip = IPAddress.Parse(ipString);
            try
            {
                tcpClient.Connect(ip, port);
            }
            catch (Exception ex)
            {
                logger.Error(ex.Message);
                return false;
            }
            bool right = tcpClient.Connected;
            tcpClient.Close();
            tcpClient.Dispose();
            return right;
        }
    }
}
