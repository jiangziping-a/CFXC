using Kingdee.BOS.App.Core;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Factory;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.MaterielService;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.NoticeService;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Form.notice
{
    [HotUpdate,Description("收料通知单同步到采集平台")]
    public class NoticeSynOperation : AbstractOperationServicePlugIn
    {

        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            DBService dbService = new DBService();
            IList<string> sqlArrary;
            sqlArrary = new LCCommonFactory().reSynSql(
                new NoticeSynService(), this.Context,
                e.DataEntitys, UrlConst.NOTICE_SYN_URL,
                "PUR_ReceiveBill",
                ServiceIdConst.NOTICE_DATA_IMPORT
                );

            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);
            // DBService dbService = new DBService();
            // List<string> sqlArrary = new List<string>();
            // foreach (DynamicObject Bill in e.DataEntitys)
            // {
            //     string sql = new LCCommonFactory().reSingleSynSql(new NoticeSynService(), this.Context, Bill, UrlConst.NOTICE_SYN_URL);
            //     if (!sql.IsNullOrEmptyOrWhiteSpace()) {
            //         sqlArrary.Add(sql);
            //     }
            // }
            // //执行sql语句
            // dbService.ExecuteBatch(this.Context, sqlArrary);
        }
    }
}
