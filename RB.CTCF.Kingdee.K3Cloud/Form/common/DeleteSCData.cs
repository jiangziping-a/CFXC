using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using Newtonsoft.Json.Linq;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Form.common
{
    [HotUpdate, Description("删除服务类")]
    public class DeleteSCData : AbstractOperationServicePlugIn
    {
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            e.FieldKeys.Add("FPurchaseOrgId");
            e.FieldKeys.Add("FPurOrgId");
            e.FieldKeys.Add("FStockOrgId");
            e.FieldKeys.Add("FPURCHASEORGID");
        }

        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            string FormId = this.BusinessInfo.GetForm().Id;
            string serviceId = string.Empty;
            string url = string.Empty;
            string code = string.Empty;
            string matCompany = string.Empty;
            string orgField = string.Empty;
            IList<JObject> RequestArgList = new List<JObject>();
            DynamicObject[] Bills = e.DataEntitys;
            switch (FormId)
            {
                //采购订单
                case "PUR_PurchaseOrder":
                    serviceId = ServiceIdConst.PURCHASEORDER_DATA_DELETE;
                    url = UrlConst.PURCHASEORDER_SYN_URL;
                    orgField = "PurchaseOrgId";
                    break;
                //收料通知单
                case "PUR_ReceiveBill":
                    serviceId = ServiceIdConst.NOTICE_DATA_DELETE;
                    url = UrlConst.NOTICE_SYN_URL;
                    orgField = "PurOrgId";
                    break;
                //采购入库单
                case "STK_InStock":
                    serviceId = ServiceIdConst.PURCHASERECEIPT_DATA_DELETE;
                    url = UrlConst.PURCHASERECEIPT_SYN_URL;
                    orgField = "StockOrgId";
                    break;
                //应付单
                case "AP_Payable":
                    url = UrlConst.PAYBLES_SYN_URL;
                    serviceId = ServiceIdConst.PAYABLE_RECONCILIATION_DATA_DELETE;
                    orgField = "PURCHASEORGID";
                    break;
            }
            DynamicObject OrgDy = new SingleByFieldHelper().ORGRELATByNumber(this.Context, ((DynamicObject)Bills[0][orgField])["Number"].ToString());
            if (OrgDy.IsNullOrEmpty())
            {
                throw new Exception("根据组织编码未查询到对应系统组织");
            }
            if (Bills[0].Contains("Number"))
            {
                code = "Number";
            }
            else if (Bills[0].Contains("BillNo"))
            {
                code = "BillNo";
            }
            foreach (DynamicObject Bill in Bills)
            {
                matCompany = OrgDy["Number"].ToString();  //数采平台组织编码
                JObject RequestArg = new JObject();
                RequestArg.Add("code", Bill[code].ToString());
                RequestArg.Add("matCompany", matCompany);
                RequestArgList.Add(RequestArg);

            }
            if (RequestArgList.Count <= 0)
            {
                return;
            }
            //调用接口
            JObject RouteArg = CTUtil.MakeSynHeadData(serviceId);
            JObject Obj = new JObject();
            JObject ServiceArg = new JObject();
            JObject DataArg = new JObject();
            JObject dataArg = new JObject();
            dataArg.Add("data", JArray.FromObject(RequestArgList));
            DataArg.Add("Request", dataArg);
            ServiceArg.Add("Route", RouteArg);
            ServiceArg.Add("Data", DataArg);
            Obj.Add("Service", ServiceArg);
            //获取请求参数
            string context = IsCommonHelper.getJsonSerializ(Obj);
            LocalLog.WriteLog("单据：", "请求报文：" + context, @"推送数据报文\");
            //发起请求
            Dictionary<string, object> resultMap = WebServicesHelper.PostRequestBacth(url, context, this.Context);
        }
    }
}
