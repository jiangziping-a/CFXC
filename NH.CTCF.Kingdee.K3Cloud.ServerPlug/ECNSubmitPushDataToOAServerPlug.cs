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
    [Description("ECN传送至OA")]
    [HotUpdate]
    public class ECNSubmitPushDataToOAServerPlug : AbstractOperationServicePlugIn
    {
        //OnPreparePropertys 数据加载前，确保需要的属性被加载
        //因为需要读取采购员信息,先必须加载
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            //采购员FPurchaserId
            e.FieldKeys.Add("FCreatorId");
            e.FieldKeys.Add("FCREATEDATE");
            e.FieldKeys.Add("FMATERIALID");
            e.FieldKeys.Add("F_PAEZ_BGXH");

            e.FieldKeys.Add("FApplyDeptId");
            e.FieldKeys.Add("F_PAEZ_BGZXSM2");
            e.FieldKeys.Add("F_PAEZ_BGQWZCL");

            e.FieldKeys.Add("FECNGroup");
            e.FieldKeys.Add("F_PAEZ_BOMWJBH");
            e.FieldKeys.Add("FBomVersion");

            e.FieldKeys.Add("FParentMaterialId");
            e.FieldKeys.Add("FMATERIALIDCHILD");
            e.FieldKeys.Add("FCHILDUNITID");

            e.FieldKeys.Add("FRowType");
            e.FieldKeys.Add("F_PAEZ_WJLSH");
            e.FieldKeys.Add("F_PAEZ_bbh");
            e.FieldKeys.Add("F_PAEZ_WLCLSM");
            e.FieldKeys.Add("FDescription");
            e.FieldKeys.Add("F_PAEZ_ZHBMZB");
            e.FieldKeys.Add("FChangeLabel");
            e.FieldKeys.Add("FNUMERATOR");
            e.FieldKeys.Add("F_PAEZ_ECNBGYY");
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
                if (Convert.ToString(billObject["DocumentStatus"])=="C")
                {
                    continue;
                }
                string UserId = this.Context.UserId.ToString();
                string OAUserName = LoginHelper.GetOAUserName(this.Context, UserId);
                //string OAUserName = "process";
                string FormId = this.BusinessInfo.GetForm().Id;

                string Id = Convert.ToString(billObject["Id"]);
                string BillNo = Convert.ToString(billObject["BillNo"]);

                string CreatorName = "";
                DynamicObject CreatorId = billObject["CreatorId"] as DynamicObject;
                if (CreatorId != null)
                {
                    CreatorName = Convert.ToString(CreatorId["Name"]);
                }
                string FCREATEDATE = Convert.ToString(billObject["CreateDate"]);

                DynamicObject ChangeOrgId = billObject["ChangeOrgId"] as DynamicObject;
                string ChangeOrgName = "";
                if (ChangeOrgId != null)
                {
                    ChangeOrgName = Convert.ToString(ChangeOrgId["Name"]);
                }
                DynamicObject ApplyDeptId = billObject["ApplyDeptId"] as DynamicObject;
                string ApplyDeptName = "";
                if (ApplyDeptId != null)
                {
                    ApplyDeptName = Convert.ToString(ApplyDeptId["Name"]);
                }
                DynamicObjectCollection F_PAEZ_BGZXSM2s = billObject["F_PAEZ_BGZXSM2"] as DynamicObjectCollection;
                string strF_PAEZ_BGZXSM2 = "";
                foreach (DynamicObject r in F_PAEZ_BGZXSM2s)
                {
                    DynamicObject F_PAEZ_BGZXSM2 = r["F_PAEZ_BGZXSM2"] as DynamicObject;
                    if (F_PAEZ_BGZXSM2 != null)
                    {
                        strF_PAEZ_BGZXSM2 = Convert.ToString(F_PAEZ_BGZXSM2["FDataValue"]);
                    }
                }

                DynamicObjectCollection F_PAEZ_BGQWZCLs = billObject["F_PAEZ_BGQWZCL"] as DynamicObjectCollection;
                string strF_PAEZ_BGQWZCL = "";
                foreach (DynamicObject r in F_PAEZ_BGQWZCLs)
                {
                    DynamicObject F_PAEZ_BGQWZCL = r["F_PAEZ_BGQWZCL"] as DynamicObject;
                    if (F_PAEZ_BGQWZCL != null)
                    {
                        strF_PAEZ_BGQWZCL = Convert.ToString(F_PAEZ_BGQWZCL["FDataValue"]);
                    }
                }



                List<string> Ids = new List<string>() { Id };

                string[] idss = new string[1];
                idss[0] = Id;


                DynamicObjectCollection Entrys = billObject["TreeEntity"] as DynamicObjectCollection;
                List<string> lstECNGroups = new List<string>(); 
                List<DynamicObject> lstBomVersions = new List<DynamicObject>();
                foreach (DynamicObject row in Entrys)
                {
                    string ECNGroup = Convert.ToString(row["ECNGroup"]);
                    if (!(lstECNGroups.Contains(ECNGroup)))
                    {
                        lstECNGroups.Add(ECNGroup);
                    } 
                    DynamicObject BomVersion = row["BomVersion"] as DynamicObject;
                    if (!(lstBomVersions.Contains(BomVersion)))
                    {
                        lstBomVersions.Add(BomVersion);
                    }
                } 
                string BomVersionNames = "";
                string BOMWJBHs = "";
                List<string> lstBOMWJBHs = new List<string>();

                foreach (DynamicObject r in lstBomVersions)
                {
                    if (r != null)
                    {
                        string BomVersionName = Convert.ToString(r["Name"]);
                        BomVersionNames += BomVersionName + "，";
                        if (Convert.ToString(r["F_PAEZ_WJBH"]).Replace(" ","") != "")
                        {
                            List<string> _lstBOMWJBHs = lstBOMWJBHs.Where(s => s == Convert.ToString(r["F_PAEZ_WJBH"])).ToList();
                            if (_lstBOMWJBHs.Count<=0)
                            {
                                _lstBOMWJBHs.Add(Convert.ToString(r["F_PAEZ_WJBH"]));
                            } 
                        } 
                    }
                }
                foreach (string BOMWJBH in lstBOMWJBHs)
                {
                    BOMWJBHs += BOMWJBH;
                }
                if (BomVersionNames.Length>0)
                {
                    BomVersionNames = BomVersionNames.Substring(0, BomVersionNames.Length - 1);
                }
                if (BOMWJBHs.Length>0)
                {
                    BOMWJBHs=BOMWJBHs.Substring(0,BOMWJBHs.Length-1);
                }
                string Token = getOAToken.getToken(IP, OAUserName, null, this.Context);
                Dictionary<string, string> Headers = new Dictionary<string, string> { { "token", Token } };
                string UpUrl = IP + "/seeyon/rest/bpm/process/start";

                JSONObject OAHeader = new JSONObject();
                OAHeader.Put("appName", config.OAAppName);//登录名//"collaboration" 
                JSONObject OAData = new JSONObject();
                OAHeader.Put("data", OAData);//登录名  
                OAData.Put("templateCode", "form003_test");//登录名 
                OAData.Put("subject", Convert.ToString(billObject["F_PAEZ_WJLSH"]) + "-" + Convert.ToString(billObject["F_PAEZ_Text"]) + "“叶片成型材料消耗定额”" + "工程变更单" + CreatorName + "/" + FCREATEDATE);//登录名 
                OAData.Put("draft", "0");//登录名 

                JSONObject OADataDetail = new JSONObject();
                OAData.Put("data", OADataDetail);

                JSONObject OADataformmain = new JSONObject();
                OADataDetail.Put(config.OAECNTempId, OADataformmain);
                OADataformmain.Put("变更提出部门", ChangeOrgName + ApplyDeptName);
                OADataformmain.Put("变更文件号", BOMWJBHs);
                OADataformmain.Put("文件流水号", Convert.ToString(billObject["F_PAEZ_WJLSH"]));
                OADataformmain.Put("变更文件名称", BomVersionNames);
                OADataformmain.Put("ERP单据编号", BillNo);
                OADataformmain.Put("变更型号", Convert.ToString(billObject["F_PAEZ_Text"]));
                OADataformmain.Put("版本号", Convert.ToString(billObject["F_PAEZ_bbh"]));

                OADataformmain.Put("处理情况", strF_PAEZ_BGQWZCL);
                OADataformmain.Put("处理情况说明", Convert.ToString(billObject["F_PAEZ_WLCLSM"]));
                OADataformmain.Put("执行说明", strF_PAEZ_BGZXSM2);
                OADataformmain.Put("备注", Convert.ToString(billObject["Description"]));
                OADataformmain.Put("编制以及日期", CreatorName + "/" + FCREATEDATE);
                OADataformmain.Put("审核以及日期", "");
                OADataformmain.Put("审核以及日期2", "");
                OADataformmain.Put("审批以及日期", "");
                OADataformmain.Put("送至部门总部", Convert.ToString(billObject["F_PAEZ_ZHBMZB"]));
                OADataformmain.Put("ID号", Id);

                List<JSONObject> OADataEntryformmains = new List<JSONObject>();
                foreach (string ECNGroupRow in lstECNGroups)
                {
                    DynamicObject[] GroupRows = Entrys.Where(s => Convert.ToString(s["ECNGroup"]) == ECNGroupRow).ToArray();
                    if (GroupRows.Length > 0)
                    {
                        DynamicObject ParentMaterialId = GroupRows[0]["ParentMaterialId"] as DynamicObject;
                        string ParentMaterialName = "";
                        if (ParentMaterialId != null)
                        {
                            ParentMaterialName = Convert.ToString(ParentMaterialId["Name"]);
                        }

                        DynamicObject MATERIALIDCHILD = GroupRows[0]["MATERIALIDCHILD"] as DynamicObject;
                        string ChildMaterialNo = "";
                        string ChildMaterialName = "";
                        string ChildMaterialSpecification = "";
                        if (MATERIALIDCHILD != null)
                        {
                            ChildMaterialNo = Convert.ToString(MATERIALIDCHILD["Number"]);
                            ChildMaterialName = Convert.ToString(MATERIALIDCHILD["Name"]);
                            ChildMaterialSpecification = Convert.ToString(MATERIALIDCHILD["Specification"]);
                        }

                        DynamicObject CHILDUNITID = GroupRows[0]["CHILDUNITID"] as DynamicObject;
                        string ChildUnit = "";
                        if (CHILDUNITID != null)
                        {
                            ChildUnit = Convert.ToString(CHILDUNITID["Name"]);
                        }

                        JSONObject OADataEntryformmain = new JSONObject();
                        OADataEntryformmain.Put("BOM名称", ParentMaterialName);
                        OADataEntryformmain.Put("子项物料编码", ChildMaterialNo);
                        OADataEntryformmain.Put("子项物料名称", ChildMaterialName);
                        OADataEntryformmain.Put("子项物料规格", ChildMaterialSpecification);
                        OADataEntryformmain.Put("子项单位", ChildUnit);
                        switch (Convert.ToString(GroupRows[0]["RowType"]))
                        {
                            case "1":
                                OADataEntryformmain.Put("变更前用量", "0");
                                OADataEntryformmain.Put("变更后用量", Convert.ToDecimal(GroupRows[0]["NUMERATOR"]));
                                OADataEntryformmain.Put("变更原因", Convert.ToString(GroupRows[0]["F_PAEZ_ECNBGYY"]));
                                break;
                            case "2":
                                DynamicObject[] BeforeAdd = GroupRows.Where(s => Convert.ToString(s["ChangeLabel"]) == "0").ToArray();
                                if (BeforeAdd.Length > 0)
                                {
                                    OADataEntryformmain.Put("变更前用量", Convert.ToDecimal(BeforeAdd[0]["NUMERATOR"]));
                                }
                                DynamicObject[] AfterAdd = GroupRows.Where(s => Convert.ToString(s["ChangeLabel"]) == "1").ToArray();
                                if (BeforeAdd.Length > 0)
                                {
                                    OADataEntryformmain.Put("变更后用量", Convert.ToDecimal(AfterAdd[0]["NUMERATOR"]));
                                    OADataEntryformmain.Put("变更原因", Convert.ToString(AfterAdd[0]["F_PAEZ_ECNBGYY"]));
                                }
                                break;
                            case "3":
                                OADataEntryformmain.Put("变更前用量", Convert.ToDecimal(GroupRows[0]["NUMERATOR"]));
                                OADataEntryformmain.Put("变更后用量", "0");
                                OADataEntryformmain.Put("变更原因", Convert.ToString(GroupRows[0]["F_PAEZ_ECNBGYY"]));
                                break;
                            case "4":
                                OADataEntryformmain.Put("变更前用量", Convert.ToDecimal(GroupRows[0]["NUMERATOR"]));
                                OADataEntryformmain.Put("变更后用量", "0");
                                OADataEntryformmain.Put("变更原因", Convert.ToString(GroupRows[0]["F_PAEZ_ECNBGYY"]));
                                break;
                            case "5":
                                OADataEntryformmain.Put("变更前用量", "0");
                                OADataEntryformmain.Put("变更后用量", "0");
                                OADataEntryformmain.Put("变更原因", Convert.ToString(GroupRows[0]["F_PAEZ_ECNBGYY"]));
                                break;
                            default:
                                break;
                        }
                        OADataEntryformmains.Add(OADataEntryformmain);
                    }
                }
                OADataDetail.Put(config.OAECNEntryTempId, OADataEntryformmains);
                string Data = JsonConvert.SerializeObject(OAHeader);
                LogHelper.SetLog(this.Context, "ECN推送", "ECN推送", "OA接口", "地址：" + IP + "/seeyon/rest/bpm/process/start" + ",参数：" + Data);
                string OAResult = HttpPostHelper.doHttpPost(IP + "/seeyon/rest/bpm/process/start", Data, Headers);

                LogHelper.SetLog(this.Context, "ECN推送", "ECN推送", "OA接口", "地址：" + IP + "/seeyon/rest/bpm/process/start" + ",入参：" + Data + ",回参：" + OAResult);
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
