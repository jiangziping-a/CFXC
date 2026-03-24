using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Helper
{
    public class JCLocalLog
    {
        /// <summary>
        /// 创建对象
        /// </summary>
        private static object objLock = new object();

        private const string DefaultLogPath = @"App_Data\Log\二开日志\";

        public static void WriteLog(string Title, string Msg, string Path = DefaultLogPath)
        {
            //锁定县城
            lock (objLock)
            {
                //创建写入流
                StreamWriter sw = null;
                //监控代码段
                try
                {
                    //组装路径
                    string Date = DateTime.Now.ToString("yyyy-MM-dd");
                    Path = AppDomain.CurrentDomain.BaseDirectory + DefaultLogPath + Path + @"\" + Date;
                    //判断文件是否存在
                    if (!Directory.Exists(Path))
                    {
                        //根据路径创建文件
                        Directory.CreateDirectory(Path);
                    }
                    //设置写入文件路径
                    sw = new StreamWriter(Path + "\\" + DateTime.Now.ToString("yyyy-MM-dd-HH") + "Log.txt", true, Encoding.GetEncoding("gb2312"));
                    //写入记录信息
                    sw.WriteLine(DateTime.Now.ToString("[yyyy-MM-dd HH:mm:ss]------") + "【" + Title + "】" + Msg);
                }
                catch (Exception ex)
                {
                    //抛出异常信息
                    throw new Exception("写日志失败" + ex.Message + ",安装地址为：" + AppDomain.CurrentDomain.BaseDirectory);
                }
                finally
                {
                    //判断写入流非空
                    if (sw != null)
                    {
                        //释放资源
                        sw.Close();
                    }
                }
            }
        }

        public static void WriteLog(string Title, string Msg)
        {
            WriteLog(Title, Msg, "");
        }
    }
}
