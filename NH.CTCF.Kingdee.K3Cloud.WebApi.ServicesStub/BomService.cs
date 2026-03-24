using Kingdee.BOS.Core.Log;
using Kingdee.BOS.ServiceFacade.KDServiceFx;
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
using System.Web;

namespace NH.CTCF.Kingdee.K3Cloud.WebApi.ServicesStub
{

    /// <summary>
    /// 创建人：徐思强
    /// 创建时间：2021-3-22
    /// 作用：采购申请单，OA状态回传接口
    /// </summary>
    [Description("BOM接口")]
    [HotUpdate]
    public class BomService : WebApiBaseService
    {
        KDServiceContext currentContext = null; 
         
        public BomService(KDServiceContext context)
            : base(context)
        {  
            currentContext = context;
            base.formid = "ENG_BOM";
        }
        public string SetBomState(string json)
        {
            #region
            //GetParms getParms1 = new GetParms()
            //{
            //    FReturnType = Convert.ToBoolean(req.Request["FReturnType"]),
            //    FBillId = req.Request.Params["FBillId"] == null ? "" : req.Request.Params["FBillId"].ToString(),
            //    FBillType = req.Request.Params["FBillType"] == null ? "" : req.Request.Params["FBillType"].ToString(),
            //    FLoginNo = req.Request.Params["FLoginNo"] == null ? "" : req.Request.Params["FLoginNo"].ToString(),
            //    FReserved1 = new List<FReserved>() ,
            //    FReserved2 = req.Request.Params["FReserved2"] == null ? "" : req.Request.Params["FReserved2"].ToString(),
            //    FReserved3 = req.Request.Params["FReserved3"] == null ? "" : req.Request.Params["FReserved3"].ToString(),
            //};
            //FReserved r = new FReserved()
            //{
            //    content = "",
            //  createName="",
            //   createDate=""
            //};
            //getParms1.FReserved1.Add(r);
            //string a = JsonConvert.SerializeObject(getParms1);
            #endregion
            string BackData = "";

            GetParms getParms = JsonConvert.DeserializeObject<GetParms>(json)  ;

            string UserName = getParms.FLoginNo;
            //string ERPName = LoginHelper.GetERPUserName(this.Context, UserName);
            this.Validate = LoginHelper.TripartiteLogIn(currentContext, DBId, UserName, AppId, AppSecret, ref this.Msg, ref this.Context, json);

            if (this.Validate)
            {
                if (getParms.FReturnType)
                { 
                    BackData = base.OAAduit(getParms);
                }
                else
                {
                    BackData = base.OAUNAduit(getParms,true);
                }
            }
            else
            {
                BackData = JsonConvert.SerializeObject(new Result { IsSuccess = false, Msg = Msg });
            }
            return BackData;
        }
        /// <summary>
        /// 驳回
        /// </summary>
        /// <param name="Parms"></param>
        /// <returns></returns>
        //public override string OAUnAudit(string Parms)
        //{
        //    return base.OAUnAudit(Parms);
        //}

        ///// <summary>
        ///// 审核通过
        ///// </summary>
        ///// <param name="Parms"></param>
        ///// <returns></returns>
        //public override string OAAudit(string Parms)
        //{
        //    return base.OAAudit(Parms);
        //}

    }
}
