using Kingdee.BOS;
using Kingdee.BOS.Core;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Validation;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using RB.CTCF.Kingdee.K3Cloud.Form.payables.validators;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Form.payables
{
    [Description("应付单审核钮服务插件"), HotUpdate]
    public class MeetAduitOperation : AbstractOperationServicePlugIn
    {
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            //加载字段
            e.FieldKeys.Add("FDOCUMENTSTATUS");  //单据状态
            e.FieldKeys.Add("FSetAccountType"); //立账类型
            e.FieldKeys.Add("F_RHDN_syn_state"); //同步状态
            e.FieldKeys.Add("FSUPPLIERID");//供应商
            e.FieldKeys.Add("Finvoice");//发票号
            e.FieldKeys.Add("FTaxPrice");//含税单价
            e.FieldKeys.Add("F_QOVL_Price");//数采合同价格
        }
        public override void OnAddValidators(AddValidatorsEventArgs e)
        {
            AduitValidator whetherSubmit = new AduitValidator();
            whetherSubmit.EntityKey = "AP_PAYABLE";
            e.Validators.Add(whetherSubmit);
            base.OnAddValidators(e);
        }
    }
}
