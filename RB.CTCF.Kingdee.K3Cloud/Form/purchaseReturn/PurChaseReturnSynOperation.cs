using Kingdee.BOS.App.Core;
using Kingdee.BOS.Contracts;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Factory;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.PurchaseOrderService;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.PurchaseReturnService;
using System.Collections.Generic;
using System.ComponentModel;

namespace RB.CTCF.Kingdee.K3Cloud.Form.purchaseReturn
{
    [Description("采购退料同步按钮"), HotUpdate]
    public class PurChaseReturnSynOperation : AbstractOperationServicePlugIn
    {
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            e.FieldKeys.Add("FORDERNO");

        }

        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            DBService dbService = new DBService();
            IList<string> sqlArrary;
            sqlArrary = new LCCommonFactory().reSynSql(
                new PurchaseReturnSynService(), this.Context,
                e.DataEntitys, UrlConst.PURCHASERECEIPT_SYN_URL,
                "PUR_MRB",
                ServiceIdConst.PURCHASERECEIPT_DATA_IMPORT
                );

            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);
            //    DBService dbService = new DBService();
            //    List<string> sqlArrary = new List<string>();
            //    foreach (DynamicObject Bill in e.DataEntitys)
            //    {
            //        string sql = new LCCommonFactory().reSingleSynSql(new PurchaseReturnSynService(), this.Context, Bill, UrlConst.PURCHASERECEIPT_SYN_URL);
            //        if (!sql.IsNullOrEmptyOrWhiteSpace())
            //        {
            //            sqlArrary.Add(sql);
            //        }
            //    }
            //    //执行sql语句
            //    dbService.ExecuteBatch(this.Context, sqlArrary);
        }
    }
}
