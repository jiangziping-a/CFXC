using Kingdee.BOS;
using Kingdee.BOS.Contracts;
using Kingdee.BOS.Core;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Task
{
    /// <summary>
    /// 获取调用浪潮接口的token
    /// 并将token保存到配置文件中
    /// </summary>
    
    public class GetLcInterToken : IScheduleService
    {
        //配置文件中的Key
        private readonly static string FILENAME = "LCINTERTOKEN";
        //配置文件路径
        protected string filePath = AppDomain.CurrentDomain.BaseDirectory + "Config\\Config.config";
        public void Run(Context ctx, Schedule schedule)
        {
            BaseConfig baseConfig = new BaseConfig(filePath);
            string value =  baseConfig.GetAppSettings(FILENAME);
            string token = string.Empty;
            //如果文件中有此值则保存在文件中
            if (!string.IsNullOrWhiteSpace(value))
            {
                //调用第三方接口
                CTUtil util = new CTUtil();
                token = util.getHttpToken();
                //保存在文件中
                baseConfig.AppSettingsSave(FILENAME, token);
            }
            else {
                string ErrorStr = filePath+":   配置文件中不存在:["+FILENAME+"]配置项";
            }

            if (!string.IsNullOrWhiteSpace(token)) { }
        }
    }
}
