using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.AccessToken
{
    /// <summary>
    /// 加密帮助类
    /// </summary>
    public class SecurityHelper
    {
        /// <summary>
        /// 计算签名值
        /// </summary>
        /// <param name="appKey"></param>
        /// <param name="appSecret"></param>
        /// <returns></returns>
        public static string CalcSignature(string appKey, string appSecret)
        {
            string signature = string.Empty;
            try
            {
                long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();//当前系统日期时间戳(毫秒级)
                string message = $"appKey{appKey}timestamp{timestamp}";
                byte[] keyBytes = Encoding.UTF8.GetBytes(appSecret);//密钥字节流转换
                byte[] messageBytes = Encoding.UTF8.GetBytes(message);//加密内容二进制转换
                byte[] hashBytes;
                using (var hmac = new HMACSHA256(keyBytes))
                {
                    hashBytes = hmac.ComputeHash(messageBytes);
                }
                string base64String = Convert.ToBase64String(hashBytes);//Base64 编码

                signature = Uri.EscapeDataString(base64String);//URL 编码
            }
            catch (Exception ex)
            {
                //记录日志
            }
            return signature;
        }
    }
}
