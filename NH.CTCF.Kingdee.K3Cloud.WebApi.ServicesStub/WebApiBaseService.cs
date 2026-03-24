using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using Kingdee.BOS;
using Kingdee.BOS.Core;
using Kingdee.BOS.ServiceFacade.KDServiceFx;
using Kingdee.BOS.Util;
using Kingdee.BOS.WebApi.ServicesStub;
using Kingdee.BOS.Orm;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Core.DynamicForm;
using Newtonsoft.Json;
using Kingdee.BOS.JSON;
using NH.CTCF.Kingdee.K3Cloud.Tools;
using NH.CTCF.Kingdee.K3Cloud.Models;
using System.Web;

namespace NH.CTCF.Kingdee.K3Cloud.WebApi.ServicesStub
{
    /// <summary>
    /// 创建人：徐思强
    /// 创建时间：2021-2-23
    /// 作用：接口基类
    /// </summary>
    [Description("接口基类")]
    [HotUpdate]
    public class WebApiBaseService : AbstractWebApiBusinessService
    {
        public string formid = string.Empty;
        public OAFlowConfig config = new OAFlowConfig();
        public Context Context;
        public string Msg;
        public bool Validate = true;
        public string currentUserName = string.Empty;
        public HttpContext req;
        //public string AppId = HttpUtility.UrlEncode("227420_6Y2pWZlH1vBZ4a9v1cQP0YyL3NxXXrOo");//请求参数的时候，注意对参数进行 HttpUtility.UrlEncode(AppId)。防止特殊字符串无法获取、
        //public string AppSecret = "cacea93a8eff401db8b76825203e93d9";
        //public string DBId = "627f74271b2465";
        //public string AppId = "227440_219oT+to1loaSa1u1d5BTy8FQg6b0CoG";//请求参数的时候，注意对参数进行 HttpUtility.UrlEncode(AppId)。防止特殊字符串无法获取、
        //public string AppSecret = "aaed8e7cf32740c48146217e270bd73b";
        //public string DBId = "62739c4a3ba1da";

        public string AppId = "";//请求参数的时候，注意对参数进行 HttpUtility.UrlEncode(AppId)。防止特殊字符串无法获取、
        public string AppSecret = "";
        public string DBId = "";
        public WebApiBaseService(KDServiceContext context)
            : base(context)
        {
            //Context = this.KDContext.Session.AppContext;
            req = this.KDContext.WebContext.Context;
            AppId = config.ERPAppId;
            AppSecret = config.ERPAppSecret;
            DBId = config.ERPDBId;
            //string UserName = req.Request.Params["FLoginNo"] == null ? "" : req.Request.Params["FLoginNo"].ToString();
            //string UserName = req.Request["UserName"] == null ? "" : req.Request["UserName"].ToString();
            //string AppId = req.Request["AppId"] == null ? "" : req.Request["AppId"].ToString();//请求参数的时候，注意对参数进行 HttpUtility.UrlEncode(AppId)。防止特殊字符串无法获取
            //string AppSecret = req.Request["AppSecret"] == null ? "" : req.Request["AppSecret"].ToString();
            //string DBId = req.Request["DBId"] == null ? "" : req.Request["DBId"].ToString();
            //this.Validate = LoginHelper.LogIn(context, DBId, UserName, AppId, AppSecret, ref this.Msg, ref this.Context);
        }

        public virtual string Save(DynamicObject obj)
        {
            FormMetadata meta = MetaDataServiceHelper.GetFormMetaData(this.Context, this.formid);
            IOperationResult opResult = BusinessDataServiceHelper.Save(this.Context, meta.BusinessInfo, obj, OperateOption.Create());
            return GetResultMsg(opResult);
        }

        public virtual string Audit(string pkId)
        {
            FormMetadata meta = MetaDataServiceHelper.GetFormMetaData(this.Context, this.formid);
            OperateOption serviceOption = OperateOption.Create();
            serviceOption.SetIgnoreWarning(true);
            IOperationResult AuditResult = BusinessDataServiceHelper.Audit(this.Context, meta.BusinessInfo, new object[] { pkId }, serviceOption);
            return GetResultMsg(AuditResult);
        }

        public virtual string UnAudit(string pkId)
        {
            FormMetadata meta = MetaDataServiceHelper.GetFormMetaData(this.Context, this.formid);
            OperateOption serviceOption = OperateOption.Create();
            serviceOption.SetIgnoreWarning(true);
            IOperationResult UnAuditResult = BusinessDataServiceHelper.UnAudit(this.Context, meta.BusinessInfo, new object[] { pkId }, serviceOption);
            return GetResultMsg(UnAuditResult);
        }
        public string GetYJ(List<FReserved> YJ)
        {
            string data = "";
            if (YJ==null)
            {
                return ""; 
            }
            if (YJ.Count > 0)
            {
                foreach (FReserved r in YJ)
                {
                    data += r.content+",\r\n";
                }
            }
            return data;
        }
        public virtual string OAAduit(GetParms Data)
        {
            try
            {
                FormMetadata meta = MetaDataServiceHelper.GetFormMetaData(this.Context, this.formid);
                DynamicObject obj = BusinessDataServiceHelper.LoadSingle(this.Context, Data.FBillId, meta.BusinessInfo.GetDynamicObjectType());
                string data = GetYJ(Data.FReserved1);
                obj["FAduioData"] = data; //蓝凌审批路线
                //obj["FLLNo"] = p.OaNo; //蓝凌单据编号
                OperateOption serviceOption = OperateOption.Create();
                serviceOption.SetIgnoreWarning(true);
                IOperationResult AuditResult = BusinessDataServiceHelper.Audit(this.Context, meta.BusinessInfo, new DynamicObject[] { obj }, serviceOption);
                return GetResultMsg(AuditResult);
            }
            catch (Exception ex)
            {
                Result op = new Result();
                op.IsSuccess = false;
                op.Msg = "调用失败：" + ex.Message;
                op.Data = "";
                return JsonConvert.SerializeObject(op);
            }
        }

        public virtual string OAUNAduit(GetParms Data,bool YesBom)
        {

            try
            {
                FormMetadata meta = MetaDataServiceHelper.GetFormMetaData(this.Context, this.formid);
                DynamicObject obj = BusinessDataServiceHelper.LoadSingle(this.Context, Data.FBillId, meta.BusinessInfo.GetDynamicObjectType());
                string data = GetYJ(Data.FReserved1);
                obj["FAduioData"] = data; //蓝凌审批路线
                if (YesBom)
                { 
                    obj["FYesOA"] = false; //蓝凌审批路线
                }
                //obj["FLLREMARK"] = p.Remark; //蓝凌审批路线
                //obj["FLLNo"] = p.OaNo; //蓝凌单据编号
                OperateOption serviceOption = OperateOption.Create();
                serviceOption.SetIgnoreWarning(true);
                IOperationResult AuditResult = BusinessDataServiceHelper.UnAudit(this.Context, meta.BusinessInfo, new DynamicObject[] { obj }, serviceOption);
                return GetResultMsg(AuditResult);
            }
            catch (Exception ex)
            {
                Result op = new Result();
                op.IsSuccess = false;
                op.Msg = "调用失败：" + ex.Message;
                op.Data = "";
                return JsonConvert.SerializeObject(op);
            }
        }
        /// <summary>
        /// OA审批通过
        /// </summary>
        /// <param name="parms"></param>
        /// <returns></returns>
        //public virtual string OAAudit(string Parms)
        //{
        //    if (Parms == null)
        //    {
        //        return JsonConvert.SerializeObject(new Result { IsSuccess = false, Msg = "请按指定参数传入数据" });
        //    }
        //    OAParms p = JsonConvert.DeserializeObject<OAParms>(Parms);

        //    if (string.IsNullOrEmpty(p.ErpId))
        //    {
        //        return JsonConvert.SerializeObject(new Result { IsSuccess = false, Msg = "参数pkId不能为空" });
        //    }
        //    else if (string.IsNullOrEmpty(p.OaNo))
        //    {
        //        return JsonConvert.SerializeObject(new Result { IsSuccess = false, Msg = "参数OaNo不能为空" });
        //    }
        //    else if (string.IsNullOrEmpty(p.Remark))
        //    {
        //        return JsonConvert.SerializeObject(new Result { IsSuccess = false, Msg = "参数Remark不能为空" });
        //    }
        //    FormMetadata meta = MetaDataServiceHelper.GetFormMetaData(this.Context, this.formid);
        //    DynamicObject obj = BusinessDataServiceHelper.LoadSingle(this.Context, p.ErpId, meta.BusinessInfo.GetDynamicObjectType());
        //    obj["FLLREMARK"] = p.Remark; //蓝凌审批路线
        //    obj["FLLNo"] = p.OaNo; //蓝凌单据编号
        //    OperateOption serviceOption = OperateOption.Create();
        //    serviceOption.SetIgnoreWarning(true);
        //    IOperationResult AuditResult = BusinessDataServiceHelper.Audit(this.Context, meta.BusinessInfo, new DynamicObject[] { obj }, serviceOption);
        //    return GetResultMsg(AuditResult);
        //}


        public virtual string GetResultMsg(IOperationResult opResult)
        {
            Result op = new Result();
            op.IsSuccess = opResult.IsSuccess;
            op.Msg = GetOpMsg(opResult);
            op.Data = GetData(opResult);
            return JsonConvert.SerializeObject(op);
        }

        private string GetOpMsg(IOperationResult result)
        {
            string Msg = string.Empty;
            if (result.ValidationErrors != null && result.ValidationErrors.Count > 0)
            {
                int i = 1;
                foreach (var item in result.ValidationErrors)
                {
                    Msg += i + "[" + item.DisplayToFieldKey + "]" + item.Message;
                    i++;
                }
            }
            else if (result.OperateResult != null && result.OperateResult.Any())
            {
                foreach (var item in result.OperateResult)
                {
                    if (!item.SuccessStatus)
                    {
                        Msg += item.Message;
                    }
                }
            }
            else if (!string.IsNullOrWhiteSpace(result.InteractionContext.SimpleMessage))
            {
                Msg += result.InteractionContext.SimpleMessage;
            }
            return Msg;
        }

        private string GetData(IOperationResult Result)
        {
            string Data = string.Empty;
            JSONArray Ary = new JSONArray();
            foreach (var p in Result.OperateResult)
            {
                JSONObject obj = new JSONObject();
                obj.Add("PKValue", p.PKValue);
                obj.Add("Number", p.Number);
                obj.Add("Message", p.Message);
                Ary.Add(obj);
            }
            return JsonConvert.SerializeObject(Ary);
        }
    }
}
