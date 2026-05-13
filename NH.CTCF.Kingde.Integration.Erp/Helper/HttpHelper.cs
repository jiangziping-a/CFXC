using Kingdee.BOS;
using Newtonsoft.Json;
using NH.CTCF.Kingde.Integration.Erp.AccessToken;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace NH.CTCF.Kingde.Integration.Erp.Helper
{
    /// <summary>
    /// 接口调用公共类
    /// </summary>
    public class HttpHelper
    {
        /// <summary>
        /// 获取token
        /// </summary>
        /// <returns>token</returns>
        public static string GetAccessToken(Context ctx, string appKey, string appSecret)
        {
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();//获取当前时间戳
            string message = $"appKey{appKey}timestamp{timestamp}";//拼接请求参数

            byte[] keyBytes = Encoding.UTF8.GetBytes(appSecret);
            byte[] messageBytes = Encoding.UTF8.GetBytes(message);

            byte[] hashBytes;
            //加签
            using (var hmac = new HMACSHA256(keyBytes))
            {
                hashBytes = hmac.ComputeHash(messageBytes);
            }
            string base64String = Convert.ToBase64String(hashBytes);
            string urlEncoded = Uri.EscapeDataString(base64String);
            string tokenUrl = KDTypeUtil.GetConfigKey(ctx, "ErpTokenUrl").ToString();

            Dictionary<string, object> tokkenParams = new Dictionary<string, object>();
            string url = tokenUrl + "?appKey=" + appKey + "&timestamp=" + timestamp + "&signature=" + urlEncoded;
            string tokenResult = string.Empty;
            string accessToken = string.Empty;
            bool isSccuess = DoGetApi(url, tokkenParams, ref tokenResult);
            if (isSccuess)
            {
                try
                {
                    AccessTokenDto atDto = JsonConvert.DeserializeObject<AccessTokenDto>(tokenResult);
                    if (atDto.code.Equals("00000"))
                    {
                        accessToken = atDto.data?.access_token;
                    }
                }
                catch (Exception ex)
                {
                }
            }
            return accessToken;
        }

        public static bool DoPostApi(string url, Dictionary<string, string> header, string data, ref string msg, string contentType)
        {
            bool result = true;
            msg = "";
            byte[] dataArray = new byte[0];
            if (!string.IsNullOrEmpty(data))
                dataArray = Encoding.UTF8.GetBytes(data);
            //创建请求
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            if (header != null)
            {
                foreach (KeyValuePair<string, string> item in header)
                {
                    request.Headers.Add(item.Key, item.Value);
                }
            }
            request.Method = "POST";
            request.ContentLength = dataArray.Length;
            request.ContentType = contentType;
            request.Timeout = 300000;
            try
            {
                if (dataArray.Length > 0)
                {
                    //创建输入流
                    Stream dataStream = request.GetRequestStream();
                    //发送请求
                    dataStream.Write(dataArray, 0, dataArray.Length);
                    dataStream.Close();
                }
            }
            catch (Exception ex)
            {
                msg = ex.ToString();
                result = false;
            }
            //读取返回消息
            try
            {
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                StreamReader stream = new StreamReader(response.GetResponseStream());
                msg = HttpUtility.HtmlDecode(stream.ReadToEnd());
                stream.Close();
            }
            catch (WebException ex)
            {
                // 非2xx状态时，接口错误详情通常在 ex.Response 的响应体中
                msg = ReadResponseBody(ex.Response);
                if (string.IsNullOrWhiteSpace(msg))
                {
                    msg = ex.ToString();
                }
                result = false;
            }
            catch (Exception ex)
            {
                msg = ex.ToString();
                result = false;
            }
            return result;
        }
        /// <summary>
        /// 读取HTTP错误响应体，便于返回接口实际报错信息
        /// </summary>
        private static string ReadResponseBody(WebResponse response)
        {
            if (response == null)
            {
                return string.Empty;
            }
            try
            {
                using (response)
                using (Stream stream = response.GetResponseStream())
                {
                    if (stream == null)
                    {
                        return string.Empty;
                    }
                    using (StreamReader reader = new StreamReader(stream))
                    {
                        return HttpUtility.HtmlDecode(reader.ReadToEnd());
                    }
                }
            }
            catch
            {
                return string.Empty;
            }
        }
        public static bool DoGetApi(string url, Dictionary<string, object> header, ref string msg)
        {
            bool result = true;
            msg = "";
            //创建请求
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            if (header != null)
            {
                foreach (KeyValuePair<string, object> item in header)
                {
                    request.Headers.Add(item.Key, item.Value.ToString());
                }
            }
            request.Method = "GET";
            request.Timeout = 300000;
            //读取返回消息
            try
            {
                HttpWebResponse response = (HttpWebResponse)request.GetResponse();
                //StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8);
                StreamReader stream = new StreamReader(response.GetResponseStream());
                //reader.MoveToContent();
                msg = HttpUtility.HtmlDecode(stream.ReadToEnd());
                stream.Close();
            }
            catch (Exception ex)
            {
                msg = ex.ToString();
                result = false;
            }
            return result;
        }
    }
}
