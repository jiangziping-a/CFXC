using Kingdee.BOS.App.Data;
using Kingdee.BOS.Contracts;
using Kingdee.BOS.Core;
using Kingdee.BOS.JSON;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using Kingdee.BOS;

namespace RB.CTCF.Kingdee.K3Cloud.Task
{
    [HotUpdate, Description("供应商同步信息")]
    public class SupplierSynTask : IScheduleService
    {
        public void Run(Context ctx, Schedule schedule)
        {
            //获取同步失败,同步为空
            string sql = String.Format(@"select * from T_BD_SUPPLIER where F_RHDN_SYN_STATE != 'A'");
            string msg = "", number = "";
            List<string> sqlList = new List<string>();
            bool reb;
            DynamicObjectCollection existsDatas = DBUtils.ExecuteDynamicObject(ctx, sql);

            if (existsDatas != null && existsDatas.Count > 0)
            {
                foreach (DynamicObject entity in existsDatas)
                {
                    try
                    {
                        //同步失败数据,判断必填字段是否填写。主键是否冲突
                        JObject Obj = new JObject();
                        //数据判断
                        number = entity["FNumber"] == null ? "" : entity["FNumber"].ToString();
                        Obj.Add("NUMBER", number);
                        //序列化
                        JsonSerializerSettings Settings = new JsonSerializerSettings()
                        {
                            NullValueHandling = NullValueHandling.Ignore,
                        };
                        JSONArray Jarray = new JSONArray();
                        Jarray.Add(Obj);

                        //TODO 封装待接口提供后完善



                        msg = JsonConvert.SerializeObject(Jarray, Formatting.Indented, Settings);
                        //调用接口

                        Dictionary<string, string> resultMap = WebServicesHelper.PostRequest("url", "data");
                        string code = resultMap["code"];
                        if (code.Equals("0"))
                        {
                            reb = true;
                        }
                        else
                        {
                            msg = resultMap["meassge"];
                            reb = false;
                        }
                        //更新数据库
                        sql = String.Format(@"update T_BD_SUPPLIER set F_RHDN_SYN_STATE='{0}', FFAILURE_REASON='{1}', F_RHDN_SYN_TIME ='{2}' where FNUMBER = '{3}'",
                        "成功", "", DateTime.Now.ToString(), number);
                    }
                    catch (Exception ex)
                    {
                        if (number != "")
                        {
                            //WriteLog.WriteErpLog("定时任务","数据","供应商");
                            sql = String.Format(@"update T_BD_SUPPLIER set F_RHDN_SYN_STATE='{0}', FFAILURE_REASON='{1}', F_RHDN_SYN_TIME ='{2}' where FNUMBER = '{3}'",
                            "失败", ex.Message, DateTime.Now.ToString(), number);
                        }
                    }
                    sqlList.Add(sql);
                    sql = "";
                }
            }
            DBUtils.ExecuteBatch(ctx, sqlList, sqlList.Count);

        }
    }
}
