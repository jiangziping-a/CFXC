using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Contracts;
using Kingdee.BOS.Core;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;

using System;
using System.Collections.Generic;
using System.ComponentModel;


using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Factory;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.MaterielService;
using System.Security.Cryptography;

namespace RB.CTCF.Kingdee.K3Cloud.Task
{

    [HotUpdate, Description("物料定时任务")]
    public class MaterialTask : IScheduleService
    {
        public void Run(Context ctx, Schedule schedule)
        {

            List<string> sqlList = new List<string>();
            //获取同步状态不成功的信息（同步状态为失败或则未同步）
            DynamicObjectCollection Bills = selectNoSuccess(ctx);
            foreach (DynamicObject Bill in Bills)
            {
                ctx.CurrentOrganizationInfo = new OrganizationInfo();
                ctx.CurrentOrganizationInfo.ID = long.Parse(Bill["FUseOrgId"].ToString());

                LCCommonFactory service = new LCCommonFactory();
                //TODO
                string sql = service.reSingleSynSql(new MaterielSynService(), ctx, Bill, UrlConst.MATERIEL_SYN_URL, "FMATERIALID");
                if (!sql.IsNullOrEmptyOrWhiteSpace())
                {
                    LocalLog.WriteLog("物料定时任务：", "返回sql：" + sql, @"物料定时任务\");
                    sqlList.Add(sql);
                }
            }
            DBUtils.ExecuteBatch(ctx, sqlList, 1);
        }

        /// <summary>
        /// 获取未同步成功数据
        /// </summary>
        /// <param name="ctx"></param>
        /// <returns></returns>
        public DynamicObjectCollection selectNoSuccess(Context ctx) {
            string sql = String.Format(@"select * from T_BD_MATERIAL where FSYN_STATE != 'A'");
            return DBUtils.ExecuteDynamicObject(ctx, sql);
        }
    }
}
