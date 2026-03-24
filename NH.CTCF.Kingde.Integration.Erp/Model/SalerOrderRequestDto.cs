using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Model
{
    public class SalerOrderRequestDto
    {
        public OrderBill data { get; set; }
    }
    public class OrderBill
    {
        //销售组织编码
        [JsonProperty("salesOrgId")]
        public string SalesOrgId { get; set; }
        //交易类型
        [JsonProperty("transactionTypeId")]
        public string TransactionTypeId { get; set; }
        //单据编号
        [JsonProperty("code")]
        public string Code { get; set; }
        //单据日期
        [JsonProperty("vouchdate")]
        public string VouchDate { get; set; }
        //客户
        [JsonProperty("agentId")]
        public string AgentId { get; set; }
        //币种
        [JsonProperty("orderPrices!currency")]
        public string OrderPricesCurrency { get; set; }
        //单价含税
        [JsonProperty("orderPrices!taxInclusive")]
        public bool OrderPricesTaxInclusive { get; set; }
        //开票组织
        [JsonProperty("settlementOrgId")]
        public string SettlementOrgId { get; set; }
        //汇率
        [JsonProperty("orderPrices!exchRate")]
        public decimal? OrderPricesExchRate { get; set; }
        //汇率类型
        [JsonProperty("orderPrices!exchangeRateType")]
        public string OrderPricesExchangeRateType { get; set; }
        //本币
        [JsonProperty("orderPrices!natCurrency")]
        public string OrderPricesNatCurrency { get; set; }
        //开票客户
        [JsonProperty("invoiceAgentId")]
        public string InvoiceAgentId { get; set; }
        //合计含税金额
        [JsonProperty("payMoney")]
        public decimal PayMoney { get; set; }
        //商品本币无税金额
        [JsonProperty("orderPrices!orderPayMoneyDomesticTaxfree")]
        public decimal? OrderPricesOrderPayMoneyDomesticTaxfree { get; set; }
        //表头自定义项特征组
        [JsonProperty("orderDefineCharacter")]
        public OrderBillId OrderDefineCharacter { get; set; }
        //状态
        [JsonProperty("_status")]
        public string Status { get; set; }
        //子表数据对象
        [JsonProperty("orderDetails")]
        public List<OrderDetail> OrderDetails { get; set; }


    }
    public class OrderBillId
    {
        [JsonProperty("JD015")]
        public string BillId { get; set; }
    }
    public class OrderDetail
    {
        //商品编码
        [JsonProperty("productId")]
        public string ProductId { get; set; }
        //销售数量
        [JsonProperty("subQty")]
        public string SubQty { get; set; }
        //销售单位
        [JsonProperty("iProductAuxUnitId")]
        public string IProductAuxUnitId { get; set; }
        //数量
        [JsonProperty("qty")]
        public string Qty { get; set; }
        //主计量
        [JsonProperty("masterUnitId")]
        public string MasterUnitId { get; set; }
        //含税成交价
        [JsonProperty("oriTaxUnitPrice")]
        public string OriTaxUnitPrice { get; set; }
        //含税金额
        [JsonProperty("oriSum")]
        public decimal? OriSum { get; set; }
        //税率
        [JsonProperty("taxId")]
        public string TaxId { get; set; }
        //税额
        [JsonProperty("orderDetailPrices!oriTax")]
        public decimal? OrderDetailPricesOriTax { get; set; }
        //计划发货日期
        [JsonProperty("consignTime")]
        public string ConsignTime { get; set; }
        //库存组织  
        [JsonProperty("stockOrgId")]
        public string StockOrgId { get; set; }
        //表体自定义项特征组
        [JsonProperty("orderDetailDefineCharacter")]
        public OrderDetailDefine OrderDetailDefineCharacter { get; set; }

        //本币含税金额 
        [JsonProperty("orderDetailPrices!natSum")]
        public Decimal? OrderDetailPricesNatSum { get; set; }
        //本币无税金额 
        [JsonProperty("orderDetailPrices!natMoney")]
        public Decimal? OrderDetailPricesNatMoney { get; set; }

        //销售换算率
        [JsonProperty("invExchRate")]
        public Decimal? InvExchRate { get; set; }

        //计价单位是否浮动换算率
        [JsonProperty("unitExchangeTypePrice")]
        public Int32 UnitExchangeTypePrice { get; set; }

        //本币无税单价 
        [JsonProperty("orderDetailPrices!natUnitPrice")]
        public decimal? OrderDetailPricesNatUnitPrice { get; set; }

        //计价换算率  
        [JsonProperty("invPriceExchRate")]
        public Decimal? InvPriceExchRate { get; set; }

        //无税金额
        [JsonProperty("orderDetailPrices!oriMoney")]
        public Decimal? OrderDetailPricesOriMoney { get; set; }

        //计价数量
        [JsonProperty("priceQty")]
        public string PriceQty { get; set; }

        //计价单位
        [JsonProperty("iProductUnitId")]
        public string IProductUnitId { get; set; }

        //本币含税单价
        [JsonProperty("orderDetailPrices!natTaxUnitPrice")]
        public string OrderDetailPricesnatTaxUnitPrice { get; set; }
        //商品售卖类型
        [JsonProperty("orderProductType")]
        public string OrderProductType { get; set; }

        //开票组织
        [JsonProperty("settlementOrgId")]
        public string SettlementOrgId { get; set; }

        //本币税额
        [JsonProperty("orderDetailPrices!natTax")]
        public Decimal? OrderDetailPricesNatTax { get; set; }

        //销售单位是否浮动换算率
        [JsonProperty("unitExchangeType")]
        public Int32 UnitExchangeType { get; set; }

        //无税成交价
        [JsonProperty("orderDetailPrices!oriUnitPrice")]
        public decimal? OrderDetailPricesOriUnitPrice { get; set; }

        //操作标识
        [JsonProperty("_status")]
        public string Status { get; set; }
    }
    public class OrderDetailDefine
    {
        //三方系统子表ID
        [JsonProperty("JD016")]
        public string EntityId { get; set; }
        //三方系统来源主表ID
        [JsonProperty("JD017")]
        public string BillId { get; set; }
        //三方系统来源子表ID
        [JsonProperty("JD018")]
        public string MxId { get; set; }
    }
}
