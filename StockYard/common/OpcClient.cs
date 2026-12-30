using Newtonsoft.Json;
using StockYard.entity;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockYard.common
{
    public class OpcClient
    {
        private static readonly string distributeUrl = ConfigurationManager.AppSettings["OpcServerHost"].ToString() + "/distribute/distribute"; //权限服务器请求地址
        private static readonly NLog.Logger logger = NLog.LogManager.GetCurrentClassLogger();

        private string url;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="url">Opc服务地址</param>
        public OpcClient(string url)
        {
            this.url = url;
        }
        /// <summary>
        /// 节点写入
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="tagName">点位名</param>
        /// <param name="value">写入值</param>
        /// <param name="delayTime">延时时间</param>
        /// <returns></returns>
        public bool WriteNode(string tagName, object value, string token, int delayTime = 0)
        {
            string data = string.Empty;
            try
            {
                if (!string.IsNullOrEmpty(tagName))
                {
                    OpcNode opcNode = new OpcNode();
                    opcNode.index = 1;
                    opcNode.address = this.url + tagName;
                    opcNode.writeType = this.ConvertType(value);
                    opcNode.delayTime = delayTime;
                    if (delayTime > 0)
                    {
                        opcNode.delayTime = delayTime;
                        opcNode.delayType = "all";
                    }
                    else
                    {
                        opcNode.delayType = "none";
                    }
                    opcNode.writeValue = value.ToString().ToLower();
                    data = JsonConvert.SerializeObject(opcNode);
                    string re = HttpHelper.Post(distributeUrl, "[" + data + "]", token);
                    Result result = JsonConvert.DeserializeObject<Result>(re);
                    if (result.ok)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                logger.Error("Methond:35 WriteNodes:data：" + data + ex.Message);
            }
            return false;
        }

        /// <summary>
        /// 节点批量写入
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="tagNames">点位名</param>
        /// <param name="values">写入值</param>
        /// <param name="delayTime">延时时间</param>
        /// <returns></returns>
        public bool WriteNodes(string[] tagNames, object[] values, string token, int delayTime = 0)
        {
            string data = string.Empty;
            try
            {
                if (tagNames != null)
                {
                    List<OpcNode> list = new List<OpcNode>();
                    for (int i = 0; i < tagNames.Length; i++)
                    {
                        OpcNode opcNode = new OpcNode();
                        opcNode.index = i + 1;

                        if (this.url.EndsWith("."))
                        {
                            opcNode.address = this.url + tagNames[i];
                        }
                        else
                        {
                            opcNode.address = this.url + "." + tagNames[i];
                        }
                        opcNode.writeType = this.ConvertType(values[i]);
                        opcNode.delayTime = delayTime;
                        if (delayTime > 0)
                        {
                            opcNode.delayTime = delayTime;
                            opcNode.delayType = "all";
                        }
                        else
                        {
                            opcNode.delayType = "none";
                        }
                        opcNode.writeValue = values[i].ToString().ToLower();
                        list.Add(opcNode);
                    }
                    data = JsonConvert.SerializeObject(list);
                    string result = HttpHelper.Post(distributeUrl, data, token);
                    return true;
                }
            }
            catch (Exception ex)
            {
                logger.Error("Methond:83 WriteNodes:data" + data + ex.Message);
            }
            return false;
        }

        /// <summary>
        /// 节点批量写入 转为大写
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="tagNames">点位名</param>
        /// <param name="values">写入值</param>
        /// <param name="delayTime">延时时间</param>
        /// <returns></returns>
        public bool WriteNodes2(string[] tagNames, object[] values, string token, int delayTime = 0)
        {
            string data = string.Empty;
            try
            {
                if (tagNames != null)
                {
                    List<OpcNode> list = new List<OpcNode>();
                    for (int i = 0; i < tagNames.Length; i++)
                    {
                        OpcNode opcNode = new OpcNode();
                        opcNode.index = i + 1;

                        if (this.url.EndsWith("."))
                        {
                            opcNode.address = this.url + tagNames[i];
                        }
                        else
                        {
                            opcNode.address = this.url + "." + tagNames[i];
                        }
                        opcNode.writeType = this.ConvertType(values[i]);
                        opcNode.delayTime = delayTime;
                        if (delayTime > 0)
                        {
                            opcNode.delayTime = delayTime;
                            opcNode.delayType = "all";
                        }
                        else
                        {
                            opcNode.delayType = "none";
                        }
                        opcNode.writeValue = values[i].ToString().ToUpper();
                        list.Add(opcNode);
                    }
                    data = JsonConvert.SerializeObject(list);
                    string result = HttpHelper.Post(distributeUrl, data, token);
                    return true;
                }
            }
            catch (Exception ex)
            {
                logger.Error("Methond:83 WriteNodes:data" + data + ex.Message);
            }
            return false;
        }

        /// <summary>
        /// 转换类型
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        private string ConvertType(object value)
        {
            if (value is int)
            {
                return "Short";
            }
            else if (value is bool)
            {
                return "Boolean";
            }
            else if (value is float)
            {
                return "Float";
            }
            else if (value is Array)
            {
                return "StringArray";
            }
            else if (value is Double)
            {
                return "Double";
            }
            else
            {
                return "String";
            }
        }
    }
}
