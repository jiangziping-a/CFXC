using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Consts
{
    public class UrlConst
    {
        private static readonly string common = "https://api.scm-spwz.com/restStandard";
        public static readonly string AUTHENTICATETOKEN_URL = common;
        /// <summary>
        /// 物料同步Url
        /// </summary>
        public static readonly string MATERIEL_SYN_URL = common; 

        /// <summary>
        /// 采购订单同步Url
        /// </summary>
        public static readonly string PURCHASEORDER_SYN_URL = common;

        /// <summary>
        /// 收料通知单同步Url
        /// </summary>
        public static readonly string NOTICE_SYN_URL = common;


        /// <summary>
        /// 采购入库同步Url
        /// </summary>
        public static readonly string PURCHASERECEIPT_SYN_URL = common;


        /// <summary>
        /// 对账应付单同步Url
        /// </summary>
        public static readonly string PAYBLES_SYN_URL = common;
        /// <summary>
        /// 企业发票信息读取
        /// </summary>
        public static readonly string PAYBLES_GET_URL = common;
        /// <summary>
        /// 合同获取
        /// </summary>
        public static readonly string GETCONTRACT_URL = common;
        /// <summary>
        /// 更新合同数据
        /// </summary>
        public static readonly string UPDATECONTRACT_URL = common;


    }
}
