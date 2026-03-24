using Kingdee.BOS;
using Kingdee.BOS.JSON;
using Kingdee.BOS.Util;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Security.Policy;
using System.Text;

namespace RB.CTCF.Kingdee.K3Cloud.Tool
{
    [Description("浪潮接口公共类")]
    public static class WebServicesHelper
    {

        /// <summary>
        /// 数据推送
        /// </summary>
        /// <param name="url"></param>
        /// <param name="data"></param>
        /// <param name="responseType"></param>
        /// <returns></returns>
        public static Dictionary<string, object> PostRequestBacth(string url, string data, Context ctx)
        {
            Dictionary<string, object> result = new Dictionary<string, object>();
            string msg = string.Empty;
            string bizNumber = string.Empty;
            IList reData = null;
            //判断请求报文是否为空，为空则不发起传输请求
            if (!string.IsNullOrEmpty(data) && !string.IsNullOrEmpty(url))
            {

                try
                {
                    string returnJson = PostHttpRequest(url, data, ctx);
                    //解析报文
                    JSONObject Array = JsonConvert.DeserializeObject<JSONObject>(returnJson);

                    //判断是否请求成功
                    if (Array.Count > 0)
                    {
                        JObject obj = (JsonConvert.DeserializeObject(Array["Service"].ToString())) as JObject;

                        //请求接口是否失败
                        if (!RequestIsSuccess(Array))
                        {
                            //获取请求头返回结果
                            JObject routeHead = obj["Route"] as JObject;
                            JObject serHead = routeHead["ServiceResponse"] as JObject;
                            msg = serHead["Desc"].ToString();
                        }
                        else
                        {
                            // JObject response = obj["Response"] as JObject;
                            JObject Data = obj["Data"] as JObject;
                            JObject response = Data["Response"] as JObject;
                            string state = string.Empty;
                            if (response.Property("state") != null)
                            {
                                state = response["state"].ToString();
                            }
                            else if (response.Property("success") != null)
                            {
                                state = response["success"].ToString();
                            }
                            if (state.Equals("false"))
                            {
                                if (response.Property("message") != null)
                                {
                                    msg = response["message"].ToString();
                                }
                                else if (response.Property("data") != null)
                                {
                                   // msg = response["data"].ToString();
                                    reData = response["data"] as IList;
                                    if (reData.IsNullOrEmptyOrWhiteSpace()) {
                                        msg = response["data"].ToString();
                                    }
                                    msg = "失败";
                                }
                            }
                        }
                    }
                    else
                    {
                        msg = "请求结果解析错误,请确认返回报文格式是否为约定格式!";
                    }
                }
                catch (Exception e)
                {
                    msg = "接口请求失败,失败原因：" + e.Message;
                }
            }
            else
            {
                msg = "接口请求失败,请检查请求参数是否正确!";
            }
            if (string.IsNullOrEmpty(msg))
            {
                result.Add("code", "0");
            }
            else
            {
                result.Add("code", "1");
            }
            result.Add("returnNumer", bizNumber);
            result.Add("meassge", msg);
            if (!reData.IsNullOrEmptyOrWhiteSpace()) {
                result.Add("data", reData);
            }
            //返回同步结果
            return result;
        }


        /// <summary>
        /// 数据推送
        /// </summary>
        /// <param name="url"></param>
        /// <param name="data"></param>
        /// <param name="responseType"></param>
        /// <returns></returns>
        public static Dictionary<string, string> PostRequest(string url, string data, Context ctx)
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            string msg = string.Empty;
            string bizNumber = string.Empty;
            //判断请求报文是否为空，为空则不发起传输请求
            if (!string.IsNullOrEmpty(data) && !string.IsNullOrEmpty(url))
            {

                try
                {
                    string returnJson = PostHttpRequest(url, data,ctx);
                    //解析报文
                    JSONObject Array = JsonConvert.DeserializeObject<JSONObject>(returnJson);

                    //判断是否请求成功
                    if (Array.Count > 0)
                    {
                        JObject obj = (JsonConvert.DeserializeObject(Array["Service"].ToString())) as JObject;
                        
                        //请求接口是否失败
                        if (!RequestIsSuccess(Array))
                        {
                            //获取请求头返回结果
                            JObject routeHead = obj["Route"] as JObject;
                            JObject serHead = routeHead["ServiceResponse"] as JObject;
                            msg = serHead["Desc"].ToString();
                        }
                        else
                        {
                            // JObject response = obj["Response"] as JObject;
                            JObject Data = obj["Data"] as JObject;
                            JObject response = Data["Response"] as JObject;
                            string state = string.Empty;
                            if (response.Property("state") != null)
                            {
                                state = response["state"].ToString();
                            }
                            else if (response.Property("success") != null)
                            {
                                state = response["success"].ToString();
                            }
                            if (state.Equals("false"))
                            {
                                if (response.Property("message") != null) {
                                    msg = response["message"].ToString();
                                }else if (response.Property("data") != null)
                                {
                                    msg = response["data"].ToString();
                                }
                            }
                        }
                    }
                    else
                    {
                        msg = "请求结果解析错误,请确认返回报文格式是否为约定格式!";
                    }
                }
                catch (Exception e)
                {
                    msg = "接口请求失败,失败原因：" + e.Message;
                }
            }
            else
            {
                msg = "接口请求失败,请检查请求参数是否正确!";
            }
            if (string.IsNullOrEmpty(msg))
            {
                result.Add("code", "0");
            }
            else
            {
                result.Add("code", "1");
            }
            result.Add("returnNumer", bizNumber);
            result.Add("meassge", msg);
            //返回同步结果
            return result;
        }

        public static string PostHttpRequest(string url, string data,Context ctx)
        {

            // 创建请求对象
            HttpWebRequest myRequest = (HttpWebRequest)WebRequest.Create(url);
            //数据转成“UTF-8”的字节流
            byte[] buf = System.Text.Encoding.GetEncoding("UTF-8").GetBytes(data);
            //调用方式
            myRequest.Method = "POST";
            myRequest.ContentLength = buf.Length;
            //设置请求报文类型
            myRequest.ContentType = "application/json";
            myRequest.MaximumAutomaticRedirections = 1;
            myRequest.AllowAutoRedirect = true;
            string Authorization = "Bearer "
                + CTUtil.GetAccessToken(ctx);
            myRequest.PreAuthenticate = true;
            myRequest.Headers.Set("Authorization", Authorization);

            //发送请求
            Stream stream = myRequest.GetRequestStream();
            stream.Write(buf, 0, buf.Length);
            //关闭流
            stream.Close();
            HttpWebResponse myResponse = (HttpWebResponse)myRequest.GetResponse();
            //通过响应内容流创建StreamReader对象，因为StreamReader更高级更快
            StreamReader reader = new StreamReader(myResponse.GetResponseStream(), Encoding.UTF8);

            string returnJson = reader.ReadToEnd();//利用StreamReader就可以从响应内容从头读到尾
            reader.Close();
            myResponse.Close();
            return returnJson;
        }

        public static string Post(string url, string postData, Dictionary<string, string> Headers)
        {
            return Post(url, postData, "application/json", Headers);
        }
        //判断请求是否成功
        public static bool RequestIsSuccess(JSONObject Array)
        {
            JObject obj = (JsonConvert.DeserializeObject(Array["Service"].ToString())) as JObject;
            //获取请求头返回结果
            JObject routeHead = obj["Route"] as JObject;
            JObject serHead = routeHead["ServiceResponse"] as JObject;
            if (serHead["Status"].ToString().ToUpper() == "FAIL")
            {
                return false;
            }
            return true;

        }

        public static string Post(string url, string postData)
        {
            return Post(url, postData, "application/json");
        }
        private static bool CheckValidationResult(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
        {
            return true;
        }
        public static string Post(string url, string postData, string contentType, Dictionary<string, string> Headers = null)
        {
            HttpWebRequest request;
            try
            {
                if (url.ToLower().StartsWith("https", StringComparison.OrdinalIgnoreCase))
                {
                    ServicePointManager.ServerCertificateValidationCallback = new RemoteCertificateValidationCallback(CheckValidationResult);
                    request = WebRequest.Create(url) as HttpWebRequest;
                    request.ProtocolVersion = HttpVersion.Version10;
                }
                else
                {
                    request = WebRequest.Create(url) as HttpWebRequest;
                }
                request.ContentType = contentType;
                request.Method = "POST";
                request.Timeout = 300000;
                if (Headers != null)
                {
                    foreach (var header in Headers)
                    {
                        request.Headers.Add(header.Key, header.Value);
                    }
                }
                byte[] bytes = Encoding.UTF8.GetBytes(postData);
                request.ContentLength = bytes.Length;
                Stream writer = request.GetRequestStream();
                writer.Write(bytes, 0, bytes.Length);
                writer.Close();

                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8);
                string result = reader.ReadToEnd();
                response.Close();
                return result;
            }
            catch (WebException ex)//如果是https 请求，会出现协议错误，所以此处需要增加异常处理
            {
                string htmlResponse = string.Empty;
                if (ex.Status == WebExceptionStatus.ProtocolError)
                {
                    HttpWebResponse errorSr = ex.Response as HttpWebResponse;
                    if (errorSr != null)
                    {
                        htmlResponse = new StreamReader(errorSr.GetResponseStream()).ReadToEnd();
                        //string p = errorSr.StatusDescription;
                    }
                }
                return htmlResponse;
            }
            catch (Exception ex)
            {
                return string.Empty;
            }
        }
    }
}