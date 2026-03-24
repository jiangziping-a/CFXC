using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Form.payables
{
    [Description("测试财务应付单"), HotUpdate]
    public class FinancialPayableOperationPlugin : AbstractOperationServicePlugIn
    {
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            e.FieldKeys.Add("FIncomingNumber"); // 入库编号
            e.FieldKeys.Add("FIncomingTime"); // 入库时间
            e.FieldKeys.Add("FSetAccountType"); // 立账类型
            e.FieldKeys.Add("FSourceBillNo"); // 源单单号
            e.FieldKeys.Add("FIncomingQuantity"); // 入库数量
        }

        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);

        }

        public override void AfterExecuteOperationTransaction(AfterExecuteOperationTransaction e)
        {
            base.AfterExecuteOperationTransaction(e);
            List<string> sqls = new List<string>();
            foreach (DynamicObject Bill in e.DataEntitys)
            {
                //判断是否为财务应付单
                int type = Convert.ToInt16(Bill["FSetAccountType"]);
                //财务应付单
                if (type == 3)
                {
                    ////明细信息
                    IList<string> targetEntryIds = new List<string>();
                   // Bill["F_PAEZ_fph"] = "2023/12/18 12";

                    DynamicObjectCollection payableentrys = Bill["AP_PAYABLEENTRY"] as DynamicObjectCollection;
                    if (payableentrys.IsNullOrEmptyOrWhiteSpace())
                    {
                        continue;
                    }
                    //获取所有分录id
                    string sqlParmasTargetEntryIds = string.Empty;
                    foreach (DynamicObject payableentry in payableentrys)
                    {
                        //获取子单据体
                        DynamicObjectCollection dy = payableentry["FIncomingentry"] as DynamicObjectCollection;
                        if (dy.Count>0)
                        {
                            continue;
                        }
                        targetEntryIds.Add(Convert.ToString(payableentry.GetPrimaryKeyValue()));

                    }
                    //将分录id已逗号隔开
                    if (targetEntryIds.Count > 0)
                    {
                        sqlParmasTargetEntryIds = targetEntryIds.Aggregate((x, y) => x + "," + y);
                    }
                    if (sqlParmasTargetEntryIds.IsNullOrEmptyOrWhiteSpace()) {
                        continue;
                    }

                    string sql = string.Format(@"select FBASICUNITQTY,FSID from T_AP_PAYABLE_LK where FENTRYID in({0})", sqlParmasTargetEntryIds);
                    LocalLog.WriteLog("", "查询数据sql：" + sql, @"应付单保存时\");
                    DynamicObjectCollection updateDyns = DBUtils.ExecuteDynamicObject(this.Context, sql);
                    if (updateDyns.Count > 0)
                    {
                        foreach (DynamicObject updateDyn in updateDyns)
                        {
                            string sql_1 = string.Format(@"/*dialect*/update T_AP_Incomingentry set FIncomingQuantity='{0}' 
from T_AP_Incomingentry a
left join T_AP_PAYABLEENTRY b on b.FENTRYID=a.FEntryID
left join T_AP_PAYABLE c on c.FID=b.FID
where a.FSourceEntryId='{1}' and c.FSETACCOUNTTYPE='3' and c.FID={2}"
                                 , Convert.ToString(updateDyn["FBASICUNITQTY"] == null ? "" : updateDyn["FBASICUNITQTY"]), Convert.ToString(updateDyn["FSID"] == null ? "" : updateDyn["FSID"])
                                 , Convert.ToString(Bill.GetPrimaryKeyValue())
                                 );
                            LocalLog.WriteLog("", "更新数据sql：" + sql_1, @"应付单保存时\");
                            //DBUtils.Execute(this.Context, sql_1);
                            sqls.Add(sql_1);

                        }
                    }
                }
            }
            if (sqls.Count > 0)
            {

                DBUtils.ExecuteBatch(this.Context, sqls, 1);
            }

        }
    }
}
