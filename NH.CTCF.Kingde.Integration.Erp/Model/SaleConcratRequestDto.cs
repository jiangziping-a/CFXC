using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Model
{
    /// <summary>
    /// 销售合同同步集团ERP实体对象类
    /// </summary>
    public class SaleConcratRequestDto
    {
        public SaleBill data { get; set; }

    }
    public class SaleBill
    {
        public string salesOrgId { get; set; }//销售组织编码
        public string transactionTypeId { get; set; }//交易类型编码
        public string contractCtrlType { get; set; }//合同控制类型：1标准合同，2数量合同，3价格合同，4金额合同
        public string code { get; set; }//合同编号
        public string name { get; set; }//合同名称
        public long contractStatus { get; set; }//合同状态
        public string vouchdate { get; set; }//单据日期
        public string planEffectiveDate { get; set; }//计划生效日期
        public string agentId { get; set; }//客户编码
        public string invoiceAgentId { get; set; }//开票客户编码
        public string currency { get; set; }//币种
        public string natCurrency { get; set; }//本币
        public string exchangeRateType { get; set; }//汇率类型
        public long exchRate { get; set; }//汇率
        public SaleBillId salesContractDefineCharacter { get; set; }//销售合同自定义项特征属性组
        public string _status { get; set; }//数据操作状态 Insert:新增, Update更新
        public List<SaleEntitys> childs { get; set; }
    }
    public class SaleEntitys
    {
        public string productId { get; set; }//商品编码
        public decimal subQty { get; set; }//销售数量
        public string cqtUnitId { get; set; }//计价单位
        public string saleunitId { get; set; }//销售单位
        public decimal qty { get; set; }//数量
        public string masterUnitId { get; set; }//主计量
        public decimal oriTaxUnitPrice { get; set; }//含税单价
        public decimal natTaxUnitPrice { get; set; }//本币含税单价
        public decimal oriSum { get; set; }//含税金额
        public decimal natSum { get; set; }//本币含税金额
        public decimal taxRate { get; set; }//税率
        public decimal oriTax { get; set; }//税额
        public string finOrgId { get; set; }//开票组织编码
        public string taxcCodeId { get; set; }//税率编码
        public decimal natTax { get; set; }//本币税额 
        public long invPriceExchRate { get; set; }//计价换算率
        public decimal oriUnitPrice { get; set; }//无税单价
        public decimal priceQty { get; set; }//计价数量
        public decimal oriMoney { get; set; }//无税金额
        public long invExchRate { get; set; }//销售换算率 
        public decimal natMoney { get; set; }//本币无税金额
        public decimal natUnitPrice { get; set; }//本币无税单价
        public SaleEntityId contractObjectDefineCharacter { get; set; }//销售合同标的自定义项特征属性组
        public string _status { get; set; }//状态, Insert:新增,Update更新
    }
    public class SaleBillId
    {
        public string JD015 { get; set; }//三方系统主表ID
    }
    public class SaleEntityId
    {
        public string JD016 { get; set; }//三方系统子表ID
    }
}
