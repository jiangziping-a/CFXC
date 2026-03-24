using Kingdee.BOS;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Net.Security;
using System.Net;
using System.Text;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.CertificateService;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter;
using System.Security.Cryptography.X509Certificates;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;

namespace RB.CTCF.Kingdee.K3Cloud.Form
{
    [HotUpdate, Description("测试按钮")]
    public class TestButton : AbstractOperationServicePlugIn
    {

        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
           
        }
    }

    public class XinHanConfigInfo
    {
        public string AppId;
        public string AppSecuret;
        public string UserId; //星空传入星瀚，默认采用的星瀚用户
        public string Usertype;
        public string Org;//星空在星瀚的组织编码
        public string OrgId;//星空在星瀚的组织内码
        public string XingHanOrg;//测试时org必须填1，改用配置填写
    }
    public class XingHanTokenData
    {
        /// <summary>
        /// 
        /// </summary>
        public string app_token { get; set; }


        /// <summary>
        /// 
        /// </summary>
        public string access_token { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public bool success { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public string error_desc { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public long expire_time { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public string error_code { get; set; }
    }
    public class XingHanTokenResult
    {
        /// <summary>
        /// 
        /// </summary>
        public XingHanTokenData data { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public string state { get; set; }

        public bool status { get; set; }

        public string message { get; set; }

        public string errorMsg { get; set; }

        public string errorCode { get; set; }

    }

}
