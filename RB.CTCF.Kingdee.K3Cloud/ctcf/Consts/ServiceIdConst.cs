using Kingdee.K3.Core.SCM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Consts
{
    public class ServiceIdConst
    {
         public static readonly string MATERIEL_DATA_IMPORT = "01001000000017";  //物料数据导入（正式环境）
         public static readonly string TOEKN_GET = "01001000000020";  //TOKEN认证获取
         public static readonly string CONTRACT_DATA_READ = "01001000000014";  //合同数据读取（正式环境）
         public static readonly string CONTRACT_STATUS_UPDATE = "01001000000018";  //合同读取完成状态更新（正式环境）
         public static readonly string PURCHASEORDER_DATA_IMPORT = "01001000000010";  //采购订单导入（正式环境）
         public static readonly string PURCHASERECEIPT_DATA_IMPORT = "01001000000013";  //采购入库导入（测试环境）
         public static readonly string NOTICE_DATA_IMPORT = "01001000000011";  //采购到货单导入（正式环境）
         public static readonly string PAYABLE_RECONCILIATION_DATA_IMPORT = "01007000000004";  //企业发票对账单导入（正式环境）
         public static readonly string PAYABLE_RECONCILIATION_READ = "01007000000006";  //企业发票信息读取（正式环境）
         public static readonly string PURCHASEORDER_DATA_DELETE = "01001000000032";             //采购订单删除（正式环境）
         public static readonly string NOTICE_DATA_DELETE = "01001000000033";                    //收料（正式环境）
         public static readonly string PURCHASERECEIPT_DATA_DELETE = "01001000000034";           //入库（正式环境）
         public static readonly string PAYABLE_RECONCILIATION_DATA_DELETE = "01007000000008";    //对账（正式环境）


        //测试环境
        //public static readonly string MATERIEL_DATA_IMPORT = "01001000000021";  //物料数据导入
        //public static readonly string TOEKN_GET = "01001000000020";  //TOKEN认证获取
        //public static readonly string CONTRACT_DATA_READ = "01001000000007";  //合同数据读取
        //public static readonly string CONTRACT_STATUS_UPDATE = "01001000000022";  //合同读取完成状态更新
        //public static readonly string PURCHASEORDER_DATA_IMPORT = "01001000000003";  //采购订单导入
        //public static readonly string PURCHASERECEIPT_DATA_IMPORT = "01001000000006";  //采购入库导入
        //public static readonly string NOTICE_DATA_IMPORT = "01001000000004";  //采购到货单导入
        //public static readonly string PAYABLE_RECONCILIATION_DATA_IMPORT = "01007000000001";  //企业发票对账单导入
        //public static readonly string PAYABLE_RECONCILIATION_READ = "01007000000003";          //企业发票信息读取
        //public static readonly string PURCHASEORDER_DATA_DELETE = "01001000000028";             //采购订单导入（测试环境）
        //public static readonly string NOTICE_DATA_DELETE = "01001000000029";                    //收料（测试环境）
        //public static readonly string PURCHASERECEIPT_DATA_DELETE = "01001000000031";           //入库（测试环境）
        //public static readonly string PAYABLE_RECONCILIATION_DATA_DELETE = "01007000000007";    //对账（测试环境）
    }
}
