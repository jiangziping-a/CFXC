using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Log;
using Kingdee.BOS.FileServer.Core.Object;
using Kingdee.BOS.JSON;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NH.CTCF.Kingdee.K3Cloud.Models;
using NH.CTCF.Kingdee.K3Cloud.Tools;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingdee.K3Cloud.ServerPlug
{
    /// <summary>
    /// 创建人：陈同宝
    /// 创建时间:2022-05-11
    /// </summary>
    [Description("发货通知传送至OA")]
    [HotUpdate]
    public class DeilSubmitPushDataToOAServerPlug : AbstractOperationServicePlugIn
    {
        //OnPreparePropertys 数据加载前，确保需要的属性被加载
        //因为需要读取采购员信息,先必须加载
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            //采购员FPurchaserId
            e.FieldKeys.Add("FCreatorId");
            e.FieldKeys.Add("FCREATEDATE");
            e.FieldKeys.Add("FCustomerID");
            e.FieldKeys.Add("F_PAEZ_shdz");
            e.FieldKeys.Add("FDeliveryOrgID");
            e.FieldKeys.Add("FQty");
            e.FieldKeys.Add("FNoteEntry");
            e.FieldKeys.Add("FMaterialID");
            e.FieldKeys.Add("FUnitID");
            e.FieldKeys.Add("FDocumentStatus");

        }

        private OAFlowConfig config = new OAFlowConfig();
        private Export2Excel export = new Export2Excel();
        private GetOAToken getOAToken = new GetOAToken();
        /// <summary>
        /// 操作开始前功能处理
        /// </summary>
        /// <param name="e"></param>
        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            string IP = "";// "http://zhanghan.free.idcfengye.com"; 
            IP = config.OAIp;
            foreach (DynamicObject billObject in e.DataEntitys)
            {
                if (Convert.ToString(billObject["DocumentStatus"]) == "C")
                {
                    continue;
                }
                string UserId = this.Context.UserId.ToString();
                string OAUserName = LoginHelper.GetOAUserName(this.Context, UserId);
                //string OAUserName = "process";
                string FormId = this.BusinessInfo.GetForm().Id;

                string Id = Convert.ToString(billObject["Id"]);
                string FBillNo = Convert.ToString(billObject["BillNo"]);
                string FCustomerName = "", shdz = "", OrgName = "";
                DynamicObject CustomerID = billObject["CustomerID"] as DynamicObject;
                if (CustomerID != null)
                {
                    FCustomerName = Convert.ToString(CustomerID["Name"]);
                }
                DynamicObject F_PAEZ_shdz = billObject["F_PAEZ_Assistant"] as DynamicObject;
                if (F_PAEZ_shdz != null)
                {
                    shdz = Convert.ToString(F_PAEZ_shdz["FDataValue"]);
                }
                DynamicObject DeliveryOrgID = billObject["DeliveryOrgID"] as DynamicObject;
                if (DeliveryOrgID != null)
                {
                    OrgName = Convert.ToString(DeliveryOrgID["Name"]);
                }
                DynamicObjectCollection Entrys = billObject["SAL_DELIVERYNOTICEENTRY"] as DynamicObjectCollection;
                string CreatorName = "";
                DynamicObject CreatorId = billObject["CreatorId"] as DynamicObject;
                if (CreatorId != null)
                {
                    CreatorName = Convert.ToString(CreatorId["Name"]);
                }
                string FCREATEDATE = Convert.ToString(billObject["CreateDate"]);



                List<string> Ids = new List<string>() { Id };

                string[] idss = new string[1];
                idss[0] = Id;

                string Token = getOAToken.getToken(IP, OAUserName, null, this.Context);
                Dictionary<string, string> Headers = new Dictionary<string, string> { { "token", Token } };
                string UpUrl = IP + "/seeyon/rest/bpm/process/start"; 
                JSONObject OAHeader = new JSONObject();
                OAHeader.Put("appName", config.OAAppName);//登录名//"collaboration" 
                JSONObject OAData = new JSONObject();
                OAHeader.Put("data", OAData);//登录名  
                OAData.Put("templateCode", "form002_test");//登录名 
                OAData.Put("subject", "");//登录名 
                OAData.Put("draft", "0");//登录名 

                JSONObject OADataDetail = new JSONObject();
                OAData.Put("data", OADataDetail);

                JSONObject OADataformmain = new JSONObject();
                OADataDetail.Put(config.OADeilTempId, OADataformmain);
                OADataformmain.Put("收货单位", FCustomerName);
                OADataformmain.Put("收货联系人", "");
                OADataformmain.Put("收货地址", shdz);
                OADataformmain.Put("提货联系人", "");
                OADataformmain.Put("提货单位", "");
                OADataformmain.Put("车林到厂时间", "");
                OADataformmain.Put("经办人", "");
                OADataformmain.Put("接收人", "");
                OADataformmain.Put("接收人日期", "");
                OADataformmain.Put("车辆信息", "");
                OADataformmain.Put("接收人意见", "");
                OADataformmain.Put("市场部部长审核", "");
                OADataformmain.Put("财务经办人员审核", "");
                OADataformmain.Put("市场分管领导审核", "");
                OADataformmain.Put("财务总监审核", "");
                OADataformmain.Put("总经理审核", "");
                OADataformmain.Put("财务部部长审核", "");
                OADataformmain.Put("ERP单据号", FBillNo);
                OADataformmain.Put("发货单位", OrgName);
                OADataformmain.Put("ID号", Id);
                List<JSONObject> OADataEntryformmains = new List<JSONObject>();
                foreach (DynamicObject row in Entrys)
                {
                    DynamicObject MaterialID = row["MaterialID"] as DynamicObject;
                    string FMaterialName = "";
                    string FMaterialGG = "";
                    string FMaterialNo = "";
                    if (MaterialID!=null)
                    {
                        FMaterialName=Convert.ToString(MaterialID["Name"]);
                        FMaterialNo = Convert.ToString(MaterialID["Number"]);
                        FMaterialGG = Convert.ToString(MaterialID["Specification"]);
                    }
                    string Sub = FMaterialNo.Substring(0,2);
                    if (Sub!="98")
                    {
                        continue;
                    }
                    decimal FQty = Convert.ToDecimal(row["Qty"]);
                    string NoteEntry = Convert.ToString(row["NoteEntry"]);

                    DynamicObject UnitID = row["UnitID"] as DynamicObject;
                    string UnitName = "";
                    if (UnitID!=null)
                    {
                        UnitName = Convert.ToString(UnitID["Name"]);
                    }
                    JSONObject OADataEntryformmain = new JSONObject();
                    OADataEntryformmain.Put("序号", row["Seq"]);
                    OADataEntryformmain.Put("产品名称", FMaterialName);
                    OADataEntryformmain.Put("产品型号", FMaterialGG);
                    OADataEntryformmain.Put("数量", FQty);
                    OADataEntryformmain.Put("备注", NoteEntry);
                    OADataEntryformmain.Put("单位", UnitName);
                    OADataEntryformmains.Add(OADataEntryformmain);
                }
                OADataDetail.Put(config.OADeilEntryTempId, OADataEntryformmains);

                string Data = JsonConvert.SerializeObject(OAHeader);
                LogHelper.SetLog(this.Context, "发货推送", "发货推送", "OA接口", "地址：" + IP + "/seeyon/rest/bpm/process/start" + ",参数：" + Data);
                string OAResult = HttpPostHelper.doHttpPost(IP + "/seeyon/rest/bpm/process/start", Data, Headers);

                LogHelper.SetLog(this.Context, "发货推送", "发货推送", "OA接口", "地址：" + IP + "/seeyon/rest/bpm/process/start" + ",入参：" + Data + ",回参：" + OAResult);
                JObject oaResult = Newtonsoft.Json.Linq.JObject.Parse(OAResult);

                if (oaResult["code"].ToString() == "1")
                {
                    throw new Exception("调用OA接口失败：" + oaResult["message"].ToString());
                }
                else if (oaResult["code"].ToString() == "0")
                {
                    return;
                }
                else
                {
                    throw new Exception("未知返回错误！");
                }

            }
        }

    }
}
