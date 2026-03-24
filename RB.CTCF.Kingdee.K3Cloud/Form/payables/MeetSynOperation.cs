using Kingdee.BOS;
using Kingdee.BOS.App.Core;
using Kingdee.BOS.Core;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Validation;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using RB.CTCF.Kingdee.K3Cloud.Form.payables.validators;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Factory;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.MaterielService;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.PayService;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Kingdee.BOS.BusinessEntity.BillTrack;
using Kingdee.BOS.Core.Metadata.EntityElement;
using System.Runtime.Remoting.Contexts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.NoticeService;

namespace RB.CTCF.Kingdee.K3Cloud.Form.payables
{
    [Description("应付单同步按钮服务插件"), HotUpdate]
    public class MeetSynOperation : AbstractOperationServicePlugIn
    {

        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            //加载字段
            e.FieldKeys.Add("FDOCUMENTSTATUS");  //单据状态
            e.FieldKeys.Add("FSetAccountType"); //立账类型
            e.FieldKeys.Add("F_RHDN_syn_state"); //同步状态
            e.FieldKeys.Add("Finvoice"); //发票号
            e.FieldKeys.Add("FSUPPLIERID");//供应商
            e.FieldKeys.Add("FWhetherInvoice");//数采是否开发票
        }
        public override void OnAddValidators(AddValidatorsEventArgs e)
        {
            SynDataValidator whetherSubmit = new SynDataValidator();
            whetherSubmit.EntityKey = "AP_PAYABLE";
            e.Validators.Add(whetherSubmit);
            base.OnAddValidators(e);
        }
        public override void AfterExecuteOperationTransaction(AfterExecuteOperationTransaction e)
        {
            base.AfterExecuteOperationTransaction(e);
            DBService dbService = new DBService();
            IList<string> sqlArrary = new List<string>();
            foreach (DynamicObject Bill in e.DataEntitys)
            {
                int type = Convert.ToInt16(Bill["FSetAccountType"]);
                //财务应付单
                if (type == 3)
                {
                    sqlArrary = new LCCommonFactory().reSynSql(
                        new PaySynService(), this.Context,
                        e.DataEntitys, UrlConst.PAYBLES_SYN_URL,
                        "AP_Payable",
                        ServiceIdConst.PAYABLE_RECONCILIATION_DATA_IMPORT
                        );

                }
            }
            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);
        }
    }
}