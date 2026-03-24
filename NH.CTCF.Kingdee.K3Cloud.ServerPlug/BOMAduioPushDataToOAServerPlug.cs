using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Log;
using Kingdee.BOS.Core.Metadata;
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
    [Description("传送值OA")]
    [HotUpdate]
    public class BOMAduioPushDataToOAServerPlug : AbstractOperationServicePlugIn
    {
        //OnPreparePropertys 数据加载前，确保需要的属性被加载
        //因为需要读取采购员信息,先必须加载
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            //采购员FPurchaserId
            e.FieldKeys.Add("F_PAEZ_WJBH");
            e.FieldKeys.Add("F_NH_VERSION");
            e.FieldKeys.Add("FCreatorId");
            e.FieldKeys.Add("FCREATEDATE");
            e.FieldKeys.Add("MATERIALID");
            e.FieldKeys.Add("FDocumentStatus");
            e.FieldKeys.Add("FYesOA");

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
                if (Convert.ToBoolean(billObject["FYesOA"]) )
                {
                    continue;
                }
                string UserId = this.Context.UserId.ToString();
                string OAUserName = LoginHelper.GetOAUserName(this.Context, UserId);
                //string OAUserName = "process";
                string PageID = "1";
                string FormId = this.BusinessInfo.GetForm().Id;
                //string TempId = "edf7be5d-056e-4eff-a468-2ea21a71a32c";
                string TempId = config.BomTempId;

                string fileName = Convert.ToString(billObject["Number"]);
                string Id = Convert.ToString(billObject["Id"]);
                string F_PAEZ_WJBH = Convert.ToString(billObject["F_PAEZ_WJBH"]);
                string F_NH_VERSION = Convert.ToString(billObject["F_NH_VERSION"]);
                string Name = Convert.ToString(billObject["Name"]);

                string CreatorName = "";
                DynamicObject CreatorId = billObject["CreatorId"] as DynamicObject;
                DynamicObject MATERIALID = billObject["MATERIALID"] as DynamicObject; 
                if (CreatorId != null)
                {
                    CreatorName = Convert.ToString(CreatorId["Name"]);
                }
                if (MATERIALID != null)
                {
                    fileName = Convert.ToString(MATERIALID["Number"]);
                }
                string FCREATEDATE = Convert.ToString(billObject["CreateDate"]);

                string FName = Name + "-" + F_NH_VERSION + "-" + fileName +"-"+ DateTime.Now.ToString("yyyy-MM-dd-hhmmss");


                List<string> Ids = new List<string>() { Id };
                List<string> TempIds = new List<string>() { TempId };

                string[] idss = new string[1];
                idss[0] = Id;
                ///套打PDF生成
                TDBackData getParms = export.NotePrintExport(this.Context, idss, FormId, TempId, FName);
                if (getParms.State)
                {
                    string FilePath = getParms.FilePath;
                    string td_fileName = getParms.FileName;

                    string Token = getOAToken.getToken(IP, OAUserName, null,this.Context);
                    Dictionary<string, string> Headers = new Dictionary<string, string> { { "token", Token } };
                    Dictionary<string, string> dic = new Dictionary<string, string> { { "file", FilePath } };
                    string UpUrl = IP + "/seeyon/rest/attachment";
                    UploadParameterType FileType = new UploadParameterType()
                    {
                        Url = UpUrl,
                        FileNameKey = "file",
                        FileNameValue = td_fileName,
                        UploadStream = HttpPostHelper.FileToStream(FilePath)
                    };
                    string FileResult = HttpPostHelper.HttpUploadFile(FileType, Headers);//Adress + td_fileName

                    JObject obj = Newtonsoft.Json.Linq.JObject.Parse(FileResult);
                    string ResState = "";
                    try
                    { ResState = obj["n_a_s"].ToString(); }
                    catch
                    { ResState = obj["code"].ToString(); }

                    if (ResState == "1")
                    {

                        System.IO.File.Delete(FilePath);
                        string resMag = obj["atts"][0]["fileUrl"].ToString();
                        List<string> OAFileID = new List<string>() { resMag };
                        JSONObject OAHeader = new JSONObject();
                        OAHeader.Put("appName", config.OAAppName);//登录名//"collaboration" 
                        JSONObject OAData = new JSONObject();
                        OAHeader.Put("data", OAData);//登录名 
                        OAData.Put("attachments", OAFileID);//登录名 
                        OAData.Put("templateCode", "form001_test");//登录名 
                        OAData.Put("subject", "");//登录名 
                        OAData.Put("draft", "0");//登录名 

                        JSONObject OADataDetail = new JSONObject();
                        OAData.Put("data", OADataDetail);

                        JSONObject OADataformmain = new JSONObject();
                        OADataDetail.Put(config.OABOMTempId, OADataformmain);
                        OADataformmain.Put("标题", "");
                        OADataformmain.Put("文件编号", Name);
                        OADataformmain.Put("版本", F_NH_VERSION);
                        OADataformmain.Put("分发号", "");
                        OADataformmain.Put("状态", "");
                        OADataformmain.Put("密级", "");
                        OADataformmain.Put("编制", CreatorName + "/" + FCREATEDATE);
                        OADataformmain.Put("校对", "");
                        OADataformmain.Put("审核", "");
                        OADataformmain.Put("批准", "");
                        OADataformmain.Put("发布日期", "");
                        OADataformmain.Put("实施日期", "");
                        OADataformmain.Put("标准化", "");
                        OADataformmain.Put("ERP单据号", Id);

                        string Data = JsonConvert.SerializeObject(OAHeader);
                        LogHelper.SetLog(this.Context, "BOM推送", "BOM推送", "OA接口", "地址：" + IP + "/seeyon/rest/bpm/process/start" + ",参数：" + Data);
                        string OAResult = HttpPostHelper.doHttpPost(IP + "/seeyon/rest/bpm/process/start", Data, Headers);

                        LogHelper.SetLog(this.Context, "BOM推送成功", "BOM推送成功", "OA接口", "地址：" + IP + "/seeyon/rest/bpm/process/start" + ",入参：" + Data + ",回参：" + OAResult);
                        JObject oaResult = Newtonsoft.Json.Linq.JObject.Parse(OAResult);

                        if (oaResult["code"].ToString() == "1")
                        {
                            throw new Exception("调用OA接口失败：" + oaResult["message"].ToString());
                        }
                        else if (oaResult["code"].ToString() == "0")
                        { 
                            FormMetadata BomMate = MetaDataServiceHelper.GetFormMetaData(this.Context, this.BusinessInfo.GetForm().Id);
                            DynamicObject[] BomObjects = BusinessDataServiceHelper.Load(this.Context, Ids.ToArray(), BomMate.BusinessInfo.GetDynamicObjectType());
                            foreach (DynamicObject r in BomObjects)
                            {
                                r["FYesOA"] = true; 
                            }
                            IOperationResult saveResultSave = BusinessDataServiceHelper.Save(this.Context, this.BusinessInfo, BomObjects);
                            return;
                        }
                        else
                        {
                            throw new Exception("未知返回错误！");
                        }

                    }
                    else
                    {
                        try
                        {
                            ResState = obj["code"].ToString();
                            throw new Exception(ResState);
                        }
                        catch
                        {
                            throw new Exception("未知错误!");
                        }
                    }
                }
                else
                {
                    throw new Exception(getParms.Message);
                }
            }
        }

    }
}
