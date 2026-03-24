using Kingdee.BOS.App.Core;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Factory;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.MaterielService;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.NoticeService;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.PurchaseOrderService;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Form.purchaseorder
{
    [Description("采购订单同步按钮服务"), HotUpdate]
    public class PurchaseSynOperation : AbstractOperationServicePlugIn
    {
        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            DBService dbService = new DBService();
            IList<string> sqlArrary;
            sqlArrary = new LCCommonFactory().reSynSql(
                new PurchaseOrderSynService(), this.Context,
                e.DataEntitys, UrlConst.PURCHASEORDER_SYN_URL,
                "PUR_PurchaseOrder",
                ServiceIdConst.PURCHASEORDER_DATA_IMPORT
                );
          
            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);
         //     DBService dbService = new DBService();
         //     List<string> sqlArrary = new List<string>();
         //     foreach (DynamicObject Bill in e.DataEntitys)
         //     {
         //         string sql = new LCCommonFactory().reSingleSynSql(new PurchaseOrderSynService(), this.Context, Bill, UrlConst.PURCHASEORDER_SYN_URL);
         //         if (!sql.IsNullOrEmptyOrWhiteSpace())
         //         {
         //             if (!sql.IsNullOrEmptyOrWhiteSpace())
         //             {
         //                 sqlArrary.Add(sql);
         //             }
         //         }
         //     }
         //     //执行sql语句
         //     dbService.ExecuteBatch(this.Context, sqlArrary);
        }

    }
}
