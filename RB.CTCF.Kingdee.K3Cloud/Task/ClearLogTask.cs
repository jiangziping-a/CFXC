using Kingdee.BOS;
using Kingdee.BOS.Contracts;
using Kingdee.BOS.Core;
using Kingdee.BOS.Util;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace RB.CTCF.Kingdee.K3Cloud.Task
{
    public class ClearLogTask : IScheduleService
    {
        DateTime time = DateTime.Now;

        /// <summary>
        /// 保留前几天的日志
        /// </summary>
        int day = 7;

        public void Run(Context ctx, Schedule schedule)
        {
            try
            {
                if (!string.IsNullOrEmpty(schedule.Parameters))
                    day = Convert.ToInt32(schedule.Parameters);

                time = DateTime.Now;
                var clearResult = ClearLog(AppDomain.CurrentDomain.BaseDirectory + @"App_Data\Log\二开日志\");
            }
            catch (Exception e)
            {
                throw new Exception($"删除日志失败:{e.Message}");
            }
        }

        /// <summary>
        /// 删除当前目录下七天前的文件
        /// </summary>
        /// <param name="path"></param>
        public bool clearFiles(string path)
        {
            var fileCount = 0;
            DirectoryInfo folder = new DirectoryInfo(path);
            var files = folder.GetFiles("*", SearchOption.TopDirectoryOnly);

            foreach (FileInfo file in files)
            {
                // 最后一次写入时间在7天前则删除文件
                if (file.LastWriteTime > time.AddDays(-day))
                    continue;

                file.Delete();
                fileCount++;
            }

            if (files.Count() == fileCount)
                return true;

            return false;
        }

        /// <summary>
        /// 获取当前目录下的所有文件夹
        /// </summary>
        /// <returns></returns>
        public string[] GetDirectories(string path)
        {
            return Directory.GetDirectories(path, "*", SearchOption.TopDirectoryOnly);
        }

        /// <summary>
        /// 清除当前目录下(符合条件)的日志
        /// </summary>
        /// <param name="path"></param>
        public bool ClearLog(string path)
        {
            // 清除文件(文件未清除完则不删除文件夹)
            var isDeleteDirectory = clearFiles(path);
            var directories = GetDirectories(path);

            // 查询文件夹
            foreach (var directory in directories)
            {
                var clearResult = ClearLog(directory);

                // 子目录未清除干净则不删除当前文件夹
                if (clearResult == false)
                    isDeleteDirectory = false;

                if (clearResult)
                    Directory.Delete(directory, true);
            }

            return isDeleteDirectory;
        }
    }
}
