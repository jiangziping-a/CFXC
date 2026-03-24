using Kingdee.BOS;
using Kingdee.BOS.BusinessEntity.CloudPlatform;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using Kingdee.K3.SCM.App.Pur.ServicePlugIn.PurchaseOrder;
using Newtonsoft.Json.Linq;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.PayService
{
    public class GetPayablesService : DataConversionInter
    {
        private string msg;

        public string Msg { get => msg; set => msg = value; }
        public string getContext(object o)
        {
            return IsCommonHelper.getJsonSerializ(o);
        }

        public JObject GetJObject(Context ctx, DynamicObject table, long fid = 0)
        {
            //获取fid
            if (fid == 0)
            {
                fid = table["Fid"] == null ? 0 : long.Parse(table["Fid"].ToString());
                if (fid == 0)
                {
                    //Msg = "Fid为空可能未保存";
                    return null;
                }
            }
            //通过fid查询完整单据信息
            var formMeta = MetaDataServiceHelper.Load(ctx, "AP_Payable") as FormMetadata;
            DynamicObject Bill = BusinessDataServiceHelper.LoadSingle(ctx, fid, formMeta.BusinessInfo, null);
            DynamicObjectCollection poorderEntry = Bill["AP_PAYABLEENTRY"] as DynamicObjectCollection;//明细信息

            JObject RouteArg, RequestArg;
            //请求头参数
            RouteArg = CTUtil.MakeSynHeadData(ServiceIdConst.PAYABLE_RECONCILIATION_READ);
            //表单信息参数
            string matCompany = string.Empty;
            DynamicObject OrgDy = new SingleByFieldHelper().ORGRELATByNumber(ctx, (Bill["PURCHASEORGID"] as DynamicObject)["Number"].ToString());

            if (OrgDy.IsNullOrEmpty())
            {
                this.msg += "暂无查出数采组织对应编码：【" + (Bill["PURCHASEORGID"] as DynamicObject)["Number"].ToString() + "】";
                return null;
            }
            matCompany = OrgDy["Number"].ToString();  //数采平台组织编码
            RequestArg = new JObject();
            RequestArg.Add("isdCode", Bill["BillNo"].ToString());
            RequestArg.Add("matCompany", matCompany);
            matCompany = OrgDy["Number"].ToString();  //数采平台组织编码
            //RequestArg.Add("isdCode", "291201");
            JObject Obj = new JObject();
            JObject ServiceArg = new JObject();
            JObject DataArg = new JObject();
            DataArg.Add("Request", RequestArg);
            ServiceArg.Add("Route", RouteArg);
            ServiceArg.Add("Data", DataArg);
            Obj.Add("Service", ServiceArg);
            return Obj;
        }

        public string getMsg()
        {
            return msg;
        }

        public string getWriteBackSqlString(Dictionary<string, string> dic)
        {
            throw new NotImplementedException();
        }
    }
}
