using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

namespace NH.CTCF.Kingdee.K3Cloud.Tools
{
  public  class FileHelper
    {
        public static byte[] FileContent(string fileName)
        {
            using (FileStream fs = new FileStream(fileName, FileMode.Open, FileAccess.Read))
            {
                try
                {
                    byte[] buffur = new byte[fs.Length];
                    fs.Read(buffur, 0, (int)fs.Length);
                    return buffur;
                }
                catch (Exception ex)
                {
                    string msg = ex.Message;
                    return null;
                }
            }
        }

        /// <summary>
        /// 通过文件URL获取文件转为二进制
        /// </summary>
        /// <param name="SrcUrl"></param>
        /// <returns></returns>
        public static byte[] GetFileBytes(string SrcUrl)
        {
            try
            {
                WebClient client = new WebClient();
                byte[] buffer = client.DownloadData(SrcUrl);
                //string res = Encoding.GetEncoding("GB2312").GetString(buffer);
                return buffer;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

    }
}
