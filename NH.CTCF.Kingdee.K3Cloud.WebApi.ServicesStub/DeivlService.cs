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
    [Description("发货通知接口")]
    [HotUpdate]
    public class DeivlService : WebApiBaseService
    {
        KDServiceContext currentContext = null;

        public DeivlService(KDServiceContext context)
            : base(context)
        {
            currentContext = context;
            base.formid = "SAL_DELIVERYNOTICE";
        }
        public string SetDeivlState(string json)
        { 
            string BackData = "";

            GetParms getParms = JsonConvert.DeserializeObject<GetParms>(json);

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
                    BackData = base.OAUNAduit(getParms,false);
                }
            }
            else
            {
                BackData = JsonConvert.SerializeObject(new Result { IsSuccess = false, Msg = Msg });
            }
            return BackData;
        } 

    }
}
