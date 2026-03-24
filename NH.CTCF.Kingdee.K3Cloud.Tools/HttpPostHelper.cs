using NH.CTCF.Kingdee.K3Cloud.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
//using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;

namespace NH.CTCF.Kingdee.K3Cloud.Tools
{
    public class HttpPostHelper
    {
        public static string Post(string url, string postData)
        {
            return Post(url, postData, "application/x-www-form-urlencoded");
        }
        //public static string PostJson(string url, string postData)
        //{
        //    return Post(url, postData, "multipart/form-data");
        //}


        //public static string OAPost(string url, IDictionary<string, string> parameters)
        //{
        //    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
        //    request.ContentType = "multipart/form-data";
        //    //request.ContentType = "application/x-www-form-urlencoded";
        //    //request.ContentType = "application/json";
        //    request.Method = "POST";
        //    request.Timeout = 300000;
           
        //    StringBuilder buffer = new StringBuilder();
        //    if (!(parameters == null || parameters.Count == 0))
        //    { 
        //        int i = 0;
        //        foreach (string key in parameters.Keys)
        //        {
        //            if (i > 0)
        //            {
        //                buffer.AppendFormat("&{0}={1}", key, parameters[key]);
        //            }
        //            else
        //            {
        //                buffer.AppendFormat("{0}={1}", key, parameters[key]);
        //            }
        //            i++;
        //        }
        //    }
        //    byte[] bytes = Encoding.UTF8.GetBytes(buffer.ToString());
        //    request.ContentLength = bytes.Length;
        //    Stream writer = request.GetRequestStream();
        //    writer.Write(bytes, 0, bytes.Length);
        //    writer.Close();

        //    var content = new MultipartFormDataContent();
        //    content.Add(new StringContent("金蝶付款申请测试4444"), "docSubject");
        //    content.Add(new StringContent("177dd3eee7e5624bed0ff81419ea5007"), "fdTemplateId");
        //    content.Add(new StringContent("{\"LoginName\": \"oaadmin\" }"), "docCreator");
        //    content.Add(new StringContent("{\"fd_erp_id\": \"177dcb7c30033dde02222725133c4783b4c9f\", 	\"fd_erp_no\": \"fksq202102260001\", 	\"fd_purchaser\": \"采购员姓名\", 	\"fd_type\": \"1\", 	\"fd_purpose\": \"这个是付款用途，是个多行文本框，可以多写几行进行测试\", 	\"fd_org\": \"重庆中元汇吉\", 	\"fd_payment\": \"重庆中元汇吉\", 	\"fd_amount\": \"12345678.89\", 	\"fd_currency\": \"人民币\", 	\"fd_remaks\": \"这个可以很长\", 	\"fd_contractno\": \"12345678\", 	\"fd_accountname\": \"金蝶中国重庆软件公司\" }"), "formValues");
        //    //content.Add(new ByteArrayContent(System.IO.File.ReadAllBytes("")), "attachmentForms[0].fdAttachment", "attachmentForms[0].fdAttachment");

        //    HttpWebResponse response = (HttpWebResponse)request.GetResponse();
        //    StreamReader reader = new StreamReader(response.GetResponseStream() ?? throw new InvalidOperationException(), Encoding.UTF8);
        //    //StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8);
        //    string result = reader.ReadToEnd();
        //    response.Close();
        //    return result;
        //}


        //public static string OAPost2(string url)
        //{
        //    string result;
        //    using (HttpClient client = new HttpClient())
        //    {
        //        var content = new MultipartFormDataContent();
        //        content.Add(new StringContent("金蝶付款申请测试54"), "docSubject");
        //        content.Add(new StringContent("177dd3eee7e5624bed0ff81419ea5007"), "fdTemplateId");
        //        content.Add(new StringContent("{\"LoginName\": \"oaadmin\" }"), "docCreator");
        //        content.Add(new StringContent("{\"fd_erp_id\": \"177dcb7c30033dde02222725133c4783b4c9f\", 	\"fd_erp_no\": \"fksq202102260001\", 	\"fd_purchaser\": \"采购员姓名\", 	\"fd_type\": \"1\", 	\"fd_purpose\": \"这个是付款用途，是个多行文本框，可以多写几行进行测试\", 	\"fd_org\": \"重庆中元汇吉\", 	\"fd_payment\": \"重庆中元汇吉\", 	\"fd_amount\": \"12345678.89\", 	\"fd_currency\": \"人民币\", 	\"fd_remaks\": \"这个可以很长\", 	\"fd_contractno\": \"12345678\", 	\"fd_accountname\": \"金蝶中国重庆软件公司\" }"), "formValues");
        //        content.Add(new StringContent("fd_OtherAtt"), "attachmentForms[0].fdKey");
        //        content.Add(new StringContent("新建文本文档.txt"), "attachmentForms[0].fdFileName");
        //        content.Add(new ByteArrayContent(System.IO.File.ReadAllBytes(@"C:\Users\Patton\Desktop\新建文本文档.txt")), "attachmentForms[0].fdAttachment", "新建文本文档.txt");
        //        result = client.PostAsync(url, content).Result.Content.ReadAsStringAsync().Result;
        //    }
        //    return result;
        //}



        public static string Post(string url, string postData, string contentType)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.ContentType = contentType;
            request.Method = "POST";
            request.Timeout = 300000;
            

            byte[] bytes = Encoding.UTF8.GetBytes(postData);
            request.ContentLength = bytes.Length;
            Stream writer = request.GetRequestStream();
            writer.Write(bytes, 0, bytes.Length);
            writer.Close();

            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            //StreamReader reader = new StreamReader(response.GetResponseStream() ?? throw new InvalidOperationException(), Encoding.UTF8);
            StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8);
            string result = reader.ReadToEnd();
            response.Close();
            return result;
        }

        public static string Post(string url, string postData, string userName, string password)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.ContentType = "text/html; charset=UTF-8";
            request.Method = "POST";

            string usernamePassword = userName + ":" + password;
            CredentialCache credentialCache =
                new CredentialCache { { new Uri(url), "Basic", new NetworkCredential(userName, password) } };
            request.Credentials = credentialCache;
            request.Headers.Add("Authorization",
                "Basic " + Convert.ToBase64String(new ASCIIEncoding().GetBytes(usernamePassword)));

            byte[] bytes = Encoding.UTF8.GetBytes(postData);
            request.ContentLength = bytes.Length;
            Stream writer = request.GetRequestStream();
            writer.Write(bytes, 0, bytes.Length);
            writer.Close();

            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            //StreamReader reader = new StreamReader(response.GetResponseStream() ?? throw new InvalidOperationException(), Encoding.ASCII);
            StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.ASCII);
            string result = reader.ReadToEnd();
            response.Close();
            return result;
        }

      

        /// <summary>
        /// 
        /// </summary>
        /// <param name="url"></param>
        /// <param name="postData"></param>
        /// <param name="Headers">单据头设置</param>
        /// <returns></returns>
        public static string doHttpPost(string url, string postData, Dictionary<string, string> Headers = null)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.ContentType = "application/json";
            request.Method = "POST";
            request.Timeout = 30000;
            if (Headers != null)
            {
                foreach (var key in Headers)
                {
                    request.Headers.Add(key.Key, key.Value);
                }
            }
            request.Method = "POST";
            request.Timeout = 300000;

            byte[] bytes = Encoding.UTF8.GetBytes(postData);
            request.ContentLength = bytes.Length;
            Stream writer = request.GetRequestStream();
            writer.Write(bytes, 0, bytes.Length);
            writer.Close();

            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            //StreamReader reader = new StreamReader(response.GetResponseStream() ?? throw new InvalidOperationException(), Encoding.UTF8);
            StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8);
            string result = reader.ReadToEnd();
            response.Close();
            return result;
        }/// <summary>
         /// 上传执行 方法
         /// </summary>
         /// <param name="parameter">上传文件请求参数</param>
        public static string HttpUploadFile(UploadParameterType parameter, Dictionary<string, string> Headers = null)
        {
            using (MemoryStream memoryStream = new MemoryStream())
            {
                // 1.分界线
                string boundary = string.Format("----{0}", DateTime.Now.Ticks.ToString("x")),       // 分界线可以自定义参数
                    beginBoundary = string.Format("--{0}\r\n", boundary),
                    endBoundary = string.Format("\r\n--{0}--\r\n", boundary);
                byte[] beginBoundaryBytes = parameter.Encoding.GetBytes(beginBoundary),
                    endBoundaryBytes = parameter.Encoding.GetBytes(endBoundary);
                // 2.组装开始分界线数据体 到内存流中
                memoryStream.Write(beginBoundaryBytes, 0, beginBoundaryBytes.Length);
                // 3.组装 上传文件附加携带的参数 到内存流中
                if (parameter.PostParameters != null && parameter.PostParameters.Count > 0)
                {
                    foreach (KeyValuePair<string, string> keyValuePair in parameter.PostParameters)
                    {
                        string parameterHeaderTemplate = string.Format("Content-Disposition: form-data; name=\"{0}\"\r\n\r\n{1}\r\n{2}", keyValuePair.Key, keyValuePair.Value, beginBoundary);
                        byte[] parameterHeaderBytes = parameter.Encoding.GetBytes(parameterHeaderTemplate);

                        memoryStream.Write(parameterHeaderBytes, 0, parameterHeaderBytes.Length);
                    }
                }
                // 4.组装文件头数据体 到内存流中
                string fileHeaderTemplate = string.Format("Content-Disposition: form-data; name=\"{0}\"; filename=\"{1}\"\r\nContent-Type: application/octet-stream\r\n\r\n", parameter.FileNameKey, parameter.FileNameValue);
                byte[] fileHeaderBytes = parameter.Encoding.GetBytes(fileHeaderTemplate);
                memoryStream.Write(fileHeaderBytes, 0, fileHeaderBytes.Length);
                // 5.组装文件流 到内存流中
                byte[] buffer = new byte[1024 * 1024 * 1];
                int size = parameter.UploadStream.Read(buffer, 0, buffer.Length);
                while (size > 0)
                {
                    memoryStream.Write(buffer, 0, size);
                    size = parameter.UploadStream.Read(buffer, 0, buffer.Length);
                }
                // 6.组装结束分界线数据体 到内存流中
                memoryStream.Write(endBoundaryBytes, 0, endBoundaryBytes.Length);
                // 7.获取二进制数据
                byte[] postBytes = memoryStream.ToArray();
                // 8.HttpWebRequest 组装
                HttpWebRequest webRequest = (HttpWebRequest)WebRequest.Create(new Uri(parameter.Url, UriKind.RelativeOrAbsolute));
                if (Headers != null)
                {
                    foreach (var key in Headers)
                    {
                        webRequest.Headers.Add(key.Key, key.Value);
                    }
                }
                webRequest.Method = "POST";
                webRequest.Timeout = 10000;
                webRequest.ContentType = string.Format("multipart/form-data; boundary={0}", boundary);
                webRequest.ContentLength = postBytes.Length;
                if (Regex.IsMatch(parameter.Url, "^https://"))
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls;
                    ServicePointManager.ServerCertificateValidationCallback = CheckValidationResult;
                }
                // 9.写入上传请求数据
                using (Stream requestStream = webRequest.GetRequestStream())
                {
                    requestStream.Write(postBytes, 0, postBytes.Length);
                    requestStream.Close();
                }
                // 10.获取响应
                using (HttpWebResponse webResponse = (HttpWebResponse)webRequest.GetResponse())
                {
                    using (StreamReader reader = new StreamReader(webResponse.GetResponseStream(), parameter.Encoding))
                    {
                        string body = reader.ReadToEnd();
                        reader.Close();
                        return body;
                    }
                }
            }
        }/// <summary>
         /// 文件转换成文件流
         /// </summary>
         /// <param name="filePath">文件名</param>
         /// <returns>文件流</returns>
        public static Stream FileToStream(string filePath)
        {
            FileStream fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read); //打开文件

            // 读取文件Byte[]
            //
            byte[] bytes = new byte[fileStream.Length];
            fileStream.Read(bytes, 0, bytes.Length);
            fileStream.Close();

            Stream stream = new MemoryStream(bytes); //byte[]转换为Stream
            return stream;
        }
        static bool CheckValidationResult(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors errors)
        {
            return true;
        }
        /// <summary>
        /// 偶发性超时时试看看
        /// </summary>
        /// <param name="url"></param>
        /// <param name="postData"></param>
        /// <returns></returns>
        public static string HttpPostForTimeOut(string url, string postData)
        {
            //System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
            //watch.Start();
            GC.Collect();
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            request.ContentType = "application/json";
            //request.ContentLength = Encoding.UTF8.GetByteCount(postDataStr);
            //int a = Encoding.UTF8.GetByteCount(postData);
            request.Timeout = 20 * 600 * 1000;


            ServicePointManager.Expect100Continue = false;
            ServicePointManager.DefaultConnectionLimit = 200;

            request.KeepAlive = false;
            request.ProtocolVersion = HttpVersion.Version10;

            Stream myRequestStream = request.GetRequestStream();
            StreamWriter myStreamWriter = new StreamWriter(myRequestStream, Encoding.GetEncoding("utf-8")); //如果JSON有中文则是UTF-8
            myStreamWriter.Write(postData);
            myStreamWriter.Close(); //请求中止,是因为长度不够,还没写完就关闭了.

            HttpWebResponse response = (HttpWebResponse)request.GetResponse();
            //watch.Stop();  //停止监视
            //TimeSpan timespan = watch.Elapsed;  //获取当前实例测量得出的总时间
            //System.Diagnostics.Debug.WriteLine("打开窗口代码执行时间：{0}(毫秒)", timespan.TotalMinutes);  //总毫秒数

            Stream myResponseStream = response.GetResponseStream();
            //StreamReader myStreamReader = new StreamReader(myResponseStream ?? throw new InvalidOperationException(), Encoding.GetEncoding("utf-8"));
            StreamReader myStreamReader = new StreamReader(myResponseStream, Encoding.GetEncoding("utf-8"));
            string registerResult = myStreamReader.ReadToEnd();
            myStreamReader.Close();
            myResponseStream.Close();
            return registerResult;
        }
    }
}
