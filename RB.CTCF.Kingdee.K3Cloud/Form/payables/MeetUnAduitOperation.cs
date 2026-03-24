using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Form.payables
{
    [Description("应付单反审核钮服务插件"), HotUpdate]
    public class MeetUnAduitOperation : AbstractOperationServicePlugIn
    {
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            //加载字段
            e.FieldKeys.Add("FDOCUMENTSTATUS");  //单据状态
            e.FieldKeys.Add("FSetAccountType"); //立账类型
            e.FieldKeys.Add("Fsyn_state"); //同步状态
            e.FieldKeys.Add("FInvoicenumber"); //发票号
            e.FieldKeys.Add("FSUPPLIERID");//供应商
        }
        public override void AfterExecuteOperationTransaction(AfterExecuteOperationTransaction e)
        {
            base.AfterExecuteOperationTransaction(e);
            foreach (DynamicObject Bill in e.DataEntitys)
            {
                int type = Convert.ToInt16(Bill["FSetAccountType"]);

                //立账类型暂估类型
                if (type == 2)
                {
                    //反审核
                   //暂估应付单反审核、作废之后调用浪潮接口，删除已经推送至浪潮的暂估应付单数据，同步结果反写至同步相关字段
                }
            }
        }
    }
}
