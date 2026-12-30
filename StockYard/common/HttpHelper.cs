using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;

namespace StockYard.common
{
    public class HttpHelper
    {
        private static NLog.Logger logger = NLog.LogManager.GetCurrentClassLogger();
        #region GET请求
        public static T HttpGet<T>(string url)
        {
            ServicePointManager.DefaultConnectionLimit = 10;
            HttpWebRequest request = null;
            try
            {
                string retString = "";
                //创建Request对象
                request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "GET";
                request.UserAgent = "Mozilla/4.0 (compatible; MSIE 6.0; Windows NT 5.2; SV1; .NET CLR 1.1.4322; .NET CLR 2.0.50727)";
                request.Timeout = 30000;
                request.ReadWriteTimeout = 30000;
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    //输出响应流
                    Stream stream = response.GetResponseStream();
                    using (StreamReader streamReader = new StreamReader(stream, Encoding.UTF8))
                    {
                        retString = streamReader.ReadToEnd().ToString();
                    }
                }
                //JSON序列化
                JsonSerializerSettings jsSetting = new JsonSerializerSettings();
                jsSetting.NullValueHandling = NullValueHandling.Ignore;
                return JsonConvert.DeserializeObject<T>(retString, jsSetting);
            }
            catch (Exception e)
            {
                logger.Error(e.Message);
                return default(T);
            }
            finally
            {
                if (request != null) request.Abort();
            }
        }
        #endregion
        #region GET请求
        public static T HttpGet<T>(string url, string bearerAuthorization)
        {
            ServicePointManager.DefaultConnectionLimit = 50;
            HttpWebRequest request = null;
            try
            {
                string retString = "";
                //创建Request对象
                request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "GET";
                request.UserAgent = "Mozilla/4.0 (compatible; MSIE 6.0; Windows NT 5.2; SV1; .NET CLR 1.1.4322; .NET CLR 2.0.50727)";
                request.Timeout = 30000;
                request.ReadWriteTimeout = 30000;
                // 设置HTTP头Http Bearer Token
                if (bearerAuthorization != null)
                {
                    request.Headers.Add("Authorization", "Bearer " + bearerAuthorization);
                }
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    //输出响应流
                    Stream stream = response.GetResponseStream();
                    using (StreamReader streamReader = new StreamReader(stream, Encoding.UTF8))
                    {
                        retString = streamReader.ReadToEnd().ToString();
                    }
                }
                //JSON序列化
                JsonSerializerSettings jsSetting = new JsonSerializerSettings();
                jsSetting.NullValueHandling = NullValueHandling.Ignore;
                return JsonConvert.DeserializeObject<T>(retString, jsSetting);
            }
            catch (Exception e)
            {
                logger.Error(e.Message);
                string mse = e.Message;
                return default(T);
            }
            finally
            {
                if (request != null) request.Abort();
            }
        }


        /// <summary>
        /// GET请求 
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="url">url参数</param>
        /// <param name="param">json参数</param>
        /// <param name="bearerAuthorization">授权</param>
        /// <returns></returns>
        public static T HttpGet<T>(string url, string param,string bearerAuthorization)
        {
            try
            {
                ///URL接口地址
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Proxy = null;
                request.KeepAlive = false;
                request.Method = "GET";
                request.ContentType = "application/json; charset=UTF-8";
                request.AutomaticDecompression = DecompressionMethods.GZip;
                request.Headers.Add("Authorization", "Bearer " + bearerAuthorization);
                //string Data = param;///Json参数  {\"startMachineName\": \"1号翻车机\", \"endMachineName\": \"1号环保堆料机\" }
                //string Data = "{\"startMachineName\": \"1号翻车机\", \"endMachineName\": \"1号环保堆料机\" }";
                string Data = param;
                var type = request.GetType();
                var currentMethod = type.GetProperty("CurrentMethod", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(request);
                var methodType = currentMethod.GetType();
                methodType.GetField("ContentBodyNotAllowed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(currentMethod, false);

                using (var streamWriter = new StreamWriter(request.GetRequestStream()))
                {
                    streamWriter.Write(Data);
                }

                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                Stream myResponseStream = response.GetResponseStream();
                StreamReader myStreamReader = new StreamReader(myResponseStream, Encoding.UTF8);
                string retString = myStreamReader.ReadToEnd();

                myStreamReader.Close();
                myResponseStream.Close();

                if (response != null)
                {
                    response.Close();
                }
                if (request != null)
                {
                    request.Abort();
                }

                //JSON序列化
                JsonSerializerSettings jsSetting = new JsonSerializerSettings();
                jsSetting.NullValueHandling = NullValueHandling.Ignore;
                return JsonConvert.DeserializeObject<T>(retString, jsSetting);
            }
            catch (Exception e)
            {
                logger.Error(e.Message);
                string mse = e.Message;
                return default(T);
            }
        }
        #endregion

        /// <summary>
        /// 发送get请求 参数拼接在url后面
        /// </summary>
        /// <param name="url">请求接口地址</param>
        /// <returns></returns>
        public static string HttpGet(string url, string bearerAuthorization,string param = "", int timeOut = 60000)
        {
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);

                // 设置HTTP头Http Bearer Token
                if (bearerAuthorization != null)
                {
                    request.Headers.Add("Authorization", "Bearer " + bearerAuthorization);
                }

                request.Proxy = null;
                request.KeepAlive = false;
                request.Method = "GET";
                request.ContentType = "application/json; charset=UTF-8";
                request.AutomaticDecompression = DecompressionMethods.GZip;

               

                if (!string.IsNullOrEmpty(param))
                {
                    byte[] data = Encoding.UTF8.GetBytes(param);
                    request.ContentLength = data.Length;
                    var type = request.GetType();
                    var currentMethod = type.GetProperty("CurrentMethod", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(request);
                    var methodType = currentMethod.GetType();
                    methodType.GetField("ContentBodyNotAllowed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(currentMethod, false);
                    using (Stream reqStream = request.GetRequestStream())
                    {
                        reqStream.Write(data, 0, data.Length);
                        reqStream.Close();
                    }
                }

                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                Stream myResponseStream = response.GetResponseStream();
                StreamReader myStreamReader = new StreamReader(myResponseStream, Encoding.UTF8);
                string retString = myStreamReader.ReadToEnd();

                myStreamReader.Close();
                myResponseStream.Close();

                if (response != null)
                {
                    response.Close();
                }
                if (request != null)
                {
                    request.Abort();
                }

                return retString;
            }
            catch (Exception)
            {
                return "-1";
            }
        }

        //url为请求的网址，param参数为需要查询的条件（服务端接收的参数，没有则为null）
        //返回该次请求的响应
        public static string HttpGet(string url, string bearerAuthorization, Dictionary<String, String> param)
        {
            if (param != null) //有参数的情况下，拼接url
            {
                url = url + "?";
                foreach (var item in param)
                {
                    url = url + item.Key + "=" + item.Value + "&";
                }
                url = url.Substring(0, url.Length - 1);
            }
            HttpWebRequest request = WebRequest.Create(url) as HttpWebRequest;//创建请求
            request.Method = "GET"; //请求方法为GET
            // 设置HTTP头Http Bearer Token
            if (bearerAuthorization != null)
            {
                request.Headers.Add("Authorization", "Bearer " + bearerAuthorization);
            }
            HttpWebResponse res; //定义返回的response
            try
            {
                res = (HttpWebResponse)request.GetResponse(); //此处发送了请求并获得响应
            }
            catch (WebException ex)
            {
                res = (HttpWebResponse)ex.Response;
            }
            StreamReader sr = new StreamReader(res.GetResponseStream(), Encoding.UTF8);
            string content = sr.ReadToEnd(); //响应转化为String字符串
            return content;
        }

        /// <summary>
        /// 发送Get请求
        /// </summary>
        /// <param name="url">地址</param>
        /// <param name="dic">请求参数定义</param>
        /// <returns></returns>
        public static T HttpGet<T>(string url, Dictionary<string, string> dic)
        {
            try
            {
                StringBuilder builder = new StringBuilder();
                builder.Append(url);
                if (dic.Count > 0)
                {
                    builder.Append("?");
                    int i = 0;
                    foreach (var item in dic)
                    {
                        if (i > 0) builder.Append("&");
                        builder.AppendFormat("{0}={1}", item.Key, item.Value);
                        i++;
                    }
                }
                string retString = "";
                //创建Request对象
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(builder.ToString());
                request.Method = "GET";
                request.UserAgent = "Mozilla/4.0 (compatible; MSIE 6.0; Windows NT 5.2; SV1; .NET CLR 1.1.4322; .NET CLR 2.0.50727)";
                request.Timeout = 30000;
                request.ReadWriteTimeout = 30000;
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    //输出响应流
                    Stream stream = response.GetResponseStream();
                    using (StreamReader streamReader = new StreamReader(stream, Encoding.UTF8))
                    {
                        retString = streamReader.ReadToEnd().ToString();
                    }
                }
                //JSON序列化
                JsonSerializerSettings jsSetting = new JsonSerializerSettings();
                jsSetting.NullValueHandling = NullValueHandling.Ignore;
                return JsonConvert.DeserializeObject<T>(retString, jsSetting);
            }
            catch (Exception e)
            {
                logger.Error(e.Message);
                return default(T);
            }

        }

        #region POST请求
        /// <summary>
        /// POST请求
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="url">请求Url地址</param>
        /// <param name="postParameters">post提交参数</param>
        /// <returns></returns>
        public static T HttpPostDic<T>(string url, Dictionary<string, string> postParameters, string basicAuthorization)
        {
            ServicePointManager.DefaultConnectionLimit = 10;
            HttpWebRequest request = null;
            try
            {
                string retString = "";
                request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "POST";
                request.ContentType = "application/x-www-form-urlencoded;charset:utf-8";
                // 设置HTTP头Http Basic认证
                if (basicAuthorization != null)
                {
                    request.Headers.Add("Authorization", "Basic " + basicAuthorization);
                }
                //POST参数
                StringBuilder paraStrBuilder = new StringBuilder();
                foreach (string key in postParameters.Keys)
                {
                    paraStrBuilder.AppendFormat("{0}={1}&", key, postParameters[key]);
                }
                string para = paraStrBuilder.ToString();
                if (para.EndsWith("&"))
                    para = para.Remove(para.Length - 1, 1);
                //编码要跟服务器编码统一
                byte[] bt = Encoding.UTF8.GetBytes(para);
                string responseData = String.Empty;
                request.ContentLength = bt.Length;
                //GetRequestStream输入流数据
                using (Stream reqStream = request.GetRequestStream())
                {
                    reqStream.Write(bt, 0, bt.Length);
                    reqStream.Close();
                }
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    Stream stream = response.GetResponseStream();
                    using (StreamReader streamReader = new StreamReader(stream, Encoding.UTF8))
                    {
                        retString = streamReader.ReadToEnd().ToString();
                    }
                }
                //反序列化
                JsonSerializerSettings jsSetting = new JsonSerializerSettings();
                jsSetting.NullValueHandling = NullValueHandling.Ignore;
                return JsonConvert.DeserializeObject<T>(retString, jsSetting);
            }
            catch(Exception ex)
            {
                logger.Error(ex.Message);
                return default(T);
            }
            finally
            {
                if (request != null) request.Abort();
            }
        }
        #endregion

        #region POST请求
        /// <summary>
        /// POST请求
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="url">请求Url地址</param>
        /// <param name="postParameters">post提交参数</param>
        /// <returns></returns>
        public static T HttpPostStr<T>(string url, string js)
        {
            try
            {
                string retString = "";
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "POST";
                //注意：输入特定格式的时候头文件上下文需说明，如JSON字符串声明 
                //为："application/json;"
                request.ContentType = "application/x-www-form-urlencoded;charset:utf-8";
                //POST参数
                //编码要跟服务器编码统一
                byte[] bt = Encoding.UTF8.GetBytes(js);
                string responseData = String.Empty;
                request.ContentLength = bt.Length;
                using (Stream reqStream = request.GetRequestStream())
                {
                    reqStream.Write(bt, 0, bt.Length);
                    reqStream.Close();
                }
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    Stream stream = response.GetResponseStream();
                    using (StreamReader streamReader = new StreamReader(stream, Encoding.UTF8))
                    {
                        retString = streamReader.ReadToEnd().ToString();
                    }
                }
                JsonSerializerSettings jsSetting = new JsonSerializerSettings();
                jsSetting.NullValueHandling = NullValueHandling.Ignore;
                return JsonConvert.DeserializeObject<T>(retString, jsSetting);
            }
            catch (Exception e)
            {
                logger.Error(e.Message);
                return default(T);
            }
        }
        #endregion

        #region POST请求
        /// <summary>
        /// POST请求
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="url">请求Url地址</param>
        /// <param name="postParameters">post提交参数</param>
        /// <returns></returns>
        public static string HttpPostStr(string url, string js, string authorization)
        {
            string retString = "";
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            try
            {
                //注意：输入特定格式的时候头文件上下文需说明，如JSON字符串声明 
                //为："application/json;"
                request.ContentType = "application/x-www-form-urlencoded;charset:utf-8";
                //request.ContentType = "application/json;charset:utf-8";
                // 设置HTTP头Http Basic认证
                if (authorization != null)
                {
                    request.Headers.Add("Authorization", "Basic " + authorization);
                }

                //POST参数
                //编码要跟服务器编码统一
                byte[] bt = Encoding.UTF8.GetBytes(js);
                string responseData = String.Empty;
                request.ContentLength = bt.Length;
                using (Stream reqStream = request.GetRequestStream())
                {
                    reqStream.Write(bt, 0, bt.Length);
                    reqStream.Close();
                }
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    Stream stream = response.GetResponseStream();
                    using (StreamReader streamReader = new StreamReader(stream, Encoding.UTF8))
                    {
                        retString = streamReader.ReadToEnd().ToString();
                    }
                }
            }
            catch (Exception e)
            {
                logger.Error(e.Message);
                throw;
            }
           
            return retString;
        }
        #endregion
        /************************************************************************/
        /* Http Get请求
         * url为请求的网址
         * data为GET请求参数（格式为：key1=value1&key2=value2）
         */
        /************************************************************************/
        public static string HttpGet(string url, string data)
        {
            string result = string.Empty;
            try
            {
                url = url + "?" + data;
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "GET";
                request.ContentType = "text/hmtl;charset=UTF-8";
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                Stream responseStream = response.GetResponseStream();
                StreamReader streamReader = new StreamReader(responseStream);
                 result = streamReader.ReadToEnd();
                streamReader.Close();
                responseStream.Close();
            }
            catch (Exception ex)
            {
                logger.Error(ex.Message);
                throw;
            }
           
            return result;
        }

        /************************************************************************/
        /* Http Post 请求
         * url为请求的网址
         * data为POST请求参数（格式为：key1=value1&key2=value2）
         * cookie为存储Cookie的容器CookieContainer
         */
        /************************************************************************/
        public static string HttpPost(string url, string data, CookieContainer cookies)
        {
            string result = string.Empty;
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "POST";
                //FORM元素的enctype属性指定了表单数据向服务器提交时所采用的编码类型，默认的缺省值是“application/x-www-form-urlencoded”
                //request.ContentType = "application/x-www-form-urlencoded";
                request.ContentType = "application/json;charset=UTF-8";
                request.ContentLength = Encoding.UTF8.GetByteCount(data);
                request.CookieContainer = cookies;
                Stream requetStream = request.GetRequestStream();
                StreamWriter streamWriter = new StreamWriter(requetStream);
                streamWriter.Write(data);
                streamWriter.Close();

                request.CookieContainer = cookies;

                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                response.Cookies = cookies.GetCookies(response.ResponseUri);
                cookies.Add(response.Cookies);
                Stream responseStream = response.GetResponseStream();
                StreamReader streamReader = new StreamReader(responseStream, Encoding.GetEncoding("utf-8"));
                 result = streamReader.ReadToEnd();
                streamReader.Close();
                responseStream.Close();
            }
            catch (Exception ex)
            {
                logger.Error(ex.Message);
                throw;
            }
            
            return result;
        }


        /// <summary>
        /// 指定Post地址使用Get 方式获取全部字符串
        /// </summary>
        /// <param name="url">请求后台地址</param>
        /// <returns></returns>
        public static string Post(string url, Dictionary<string, string> dic, string bearerAuthorization)
        {
            
            string result = "";
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json;charset:utf-8";
                // 设置HTTP头Http Basic认证
                // 设置HTTP头Http Bearer Token
                if (bearerAuthorization != null)
                {
                    req.Headers.Add("Authorization", "Bearer " + bearerAuthorization);
                }
                #region 添加Post 参数
                StringBuilder builder = new StringBuilder();
                int i = 0;
                foreach (var item in dic)
                {
                    if (i > 0)
                        builder.Append("&");
                    builder.AppendFormat("{0}={1}", item.Key, item.Value);
                    i++;
                }
                byte[] data = Encoding.UTF8.GetBytes(builder.ToString());
                req.ContentLength = data.Length;
                using (Stream reqStream = req.GetRequestStream())
                {
                    reqStream.Write(data, 0, data.Length);
                    reqStream.Close();
                }
                #endregion
                HttpWebResponse resp = (HttpWebResponse)req.GetResponse();
                Stream stream = resp.GetResponseStream();
                //获取响应内容
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    result = reader.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                logger.Error(ex.Message);
                throw;
            }
           
            return result;
        }

        /// <summary>
        /// 指定Post地址使用Get 方式获取全部字符串
        /// </summary>
        /// <param name="url">请求后台地址</param>
        /// <param name="content">Post提交数据内容(utf-8编码的)</param>
        /// <returns></returns>
        public static string Post(string url, string content, string bearerAuthorization)
        {
            string result = null;
            HttpWebRequest req = null;
            HttpWebResponse resp = null;
            try
            {
                req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.ContentType = "application/json;charset:utf-8";
                if (bearerAuthorization != null)
                {
                    req.Headers.Add("Authorization", "Bearer " + bearerAuthorization);
                }
                #region 添加Post 参数
                byte[] data = Encoding.UTF8.GetBytes(content);
                req.ContentLength = data.Length;
                using (Stream reqStream = req.GetRequestStream())
                {
                    reqStream.Write(data, 0, data.Length);
                    reqStream.Close();
                }
                #endregion
                resp = (HttpWebResponse)req.GetResponse();
                Stream stream = resp.GetResponseStream();
                //获取响应内容
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    result = reader.ReadToEnd();
                    //logger.Error("下发点位 记录时间 :"+DateTime.Now.ToString() +" 返回结果 "+ result +" 请求url " + url  + " 请求参数 " + content +  "  请求token  " + bearerAuthorization);

                }
            }
            catch (Exception ex)
            {
                logger.Error(ex.Message);
                throw;
            }
            finally
            {
                if (resp != null)
                {
                    resp.Close();
                }
                if (req != null)
                {
                    req.Abort();
                }
            }
            return result;
        }


        public static string Put(string data, string uri,string bearerAuthorization)
        {
            string ReturnXml = string.Empty;
            try
            {
                //Web访问对象，构造请求的url地址
                string serviceUrl = uri;

                //构造http请求的对象
                HttpWebRequest myRequest = (HttpWebRequest)WebRequest.Create(serviceUrl);
                //转成网络流
                byte[] buf = new byte[1024];
                if (!string.IsNullOrEmpty(data))
                {
                    buf = System.Text.Encoding.GetEncoding("UTF-8").GetBytes(data);
                }
                //设置
                myRequest.Method = "PUT";
                if (!string.IsNullOrEmpty(data))
                {
                    myRequest.ContentLength = buf.Length;
                }
                myRequest.ContentType = "application/json";
                myRequest.MaximumAutomaticRedirections = 1;
                myRequest.AllowAutoRedirect = true;

                if (bearerAuthorization != null)
                {
                    myRequest.Headers.Add("Authorization", "Bearer " + bearerAuthorization);
                }
                // 发送请求
                Stream newStream = myRequest.GetRequestStream();
                newStream.Write(buf, 0, buf.Length);
                newStream.Close();
                // 获得接口返回值
                HttpWebResponse myResponse = (HttpWebResponse)myRequest.GetResponse();
                StreamReader reader = new StreamReader(myResponse.GetResponseStream(), Encoding.UTF8);
                ReturnXml = reader.ReadToEnd();
                reader.Close();
                myResponse.Close();
            }
            catch (Exception ex)
            {
                logger.Error(ex.Message);
                throw;
            }
            
            return ReturnXml;
        }

    }
}
