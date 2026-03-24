using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Model
{
    public class MaterilRequestDto
    {
        public MaterilSyncData data { get; set; }
    }
    public class MaterilSyncData
    {
        public string orgCode { get; set; }
        public List<MaterilOrgCodes> productOrges { get; set; }
        public string code { get; set; }
        /// <summary>
        /// 物料名称,支持多语
        /// </summary>
        public Multilingual name { get; set; }
        /// <summary>
        /// 规格说明,支持多语
        /// </summary>
        public Multilingual modelDescription { get; set; }
        /// <summary>
        /// 型号,支持多语
        /// </summary>
        public Multilingual model { get; set; }
        /// <summary>
        /// 助记码
        /// </summary>
        public string mnemonicCode { get; set; }
        /// <summary>
        /// 外部编码
        /// </summary>
        public string erpCode { get; set; }
        /// <summary>
        /// 商家商品外部编码
        /// </summary>
        public string erpOuterCode { get; set; }
        /// <summary>
        /// 条形码
        /// </summary>
        public string barCode { get; set; }
        /// <summary>
        /// 物料类型
        /// </summary>
        public string transTypeCode { get; set; }
        /// <summary>
        /// 物料分类
        /// </summary>
        public string manageClassCode { get; set; }
        /// <summary>
        /// 商品分类
        /// </summary>
        public string productClassCode { get; set; }
        /// <summary>
        /// 采购品类
        /// </summary>
        public string purchaseClassCode { get; set; }
        /// <summary>
        /// 物料模板
        /// </summary>
        public string productTemplateName { get; set; }
        /// <summary>
        /// 商品SKU，（1-是，0-否）；为是时表示需要物料建档+SKU建档来满足业务需要，支持自动勾选/手工勾选，销售渠道字段非空/物料模板定义了敏感SKU的自定义特征，商品SKU自动勾选。为否时表示物料建档即可满足业务需要，不涉及SKU建档，从“是”改为“否”，需删除物料对应全部SKU。    示例: 1
        /// </summary>
       // public Int32 useSku { get; set; }
        /// <summary>
        /// 产品线
        /// </summary>
        public string productLineCode { get; set; }
        /// <summary>
        /// 物料品牌
        /// </summary>
        public string brandCode { get; set; }
        /// <summary>
        /// 产地
        /// </summary>
        public string placeOfOrigin { get; set; }
        /// <summary>
        /// 生产厂商
        /// </summary>
        public string manufacturer { get; set; }
        /// <summary>
        /// 备注，支持多语
        /// </summary>
        public Multilingual remark { get; set; }
        /// <summary>
        /// 物料标签
        /// </summary>
        public MaterilTag productTags { get; set; }
        /// <summary>
        /// 费用项目
        /// </summary>
        public string costItemsCode { get; set; }
        /// <summary>
        /// 物料性质，1：实物物料，2：虚拟物料    示例: 1
        /// </summary>
        public Int32 realProductAttribute { get; set; }
        /// <summary>
        /// 实物物料属性，1：普通物料，2：实体卡券，3：实体储值卡，20：描述性物料，4：设备    示例: 1
        /// </summary>
        public Int32 realProductAttributeType { get; set; }
        /// <summary>
        /// 配送方式（1表示门店自提，2表示门店配送，3表示快递物流）    示例: 1,2,3
        /// </summary>
        public string deliveryMethod { get; set; }
        /// <summary>
        /// 物料详情
        /// </summary>
        public MaterilData detail { get; set; }
        /// <summary>
        /// 设置规则, 1:使用物料模板的计量单位、2:使用物料自己的计量单位、    示例: 2
        /// </summary>
        public long unitUseType { get; set; }
        /// <summary>
        /// 主计量单位
        /// </summary>
        public string unitCode { get; set; }
        /// <summary>
        /// 毛重
        /// </summary>
        //public decimal weight { get; set; }
        /// <summary>
        /// 毛重单位
        /// </summary>
      //  public string weightUnitCode { get; set; }
        /// <summary>
        /// 净重
        /// </summary>
       // public decimal netWeight { get; set; }
        /// <summary>
        /// 净重单位
        /// </summary>
       // public string netWeightUnitCode { get; set; }
        /// <summary>
        /// 体积
        /// </summary>
        //public decimal volume { get; set; }
        /// <summary>
        /// 体积单位
        /// </summary>
       // public string volumeUnitCode { get; set; }
        /// <summary>
        /// 长 
        /// </summary>
        public string length { get; set; }
        /// <summary>
        /// 宽
        /// </summary>
        public string width { get; set; }
        /// <summary>
        /// 高
        /// </summary>
        public string height { get; set; }
        /// <summary>
        /// 税收分类码
        /// </summary>
        public string taxClassCode { get; set; }
        /// <summary>
        /// 开票名称,支持多语
        /// </summary>
        public Multilingual receiptName { get; set; }
        /// <summary>
        /// 开票规格，支持多语
        /// </summary>
        public Multilingual receiptSpecMultilingual { get; set; }
        /// <summary>
        /// 开票型号，支持多语
        /// </summary>
        public Multilingual receiptModelMultilingual { get; set; }
        /// <summary>
        /// 进项税率%编码
        /// </summary>
        public string incomeTaxRatesCode { get; set; }
        /// <summary>
        /// 销项税率%编码
        /// </summary>
        public string outTaxRateCode { get; set; }
        /// <summary>
        /// 排序号    示例: 0
        /// </summary>
        public long order { get; set; }
        /// <summary>
        /// 启用状态，false代表启用，true代表停用。新增时不传，默认为false。    示例: true
        /// </summary>
        public bool stopstatus { get; set; }
        /// <summary>
        /// 商城上架, true:是、false:否。新增时不传，默认为false。    示例: false
        /// </summary>
        public bool storeOffAndOffState { get; set; }
        /// <summary>
        /// 订货上架, true:是、false:否。新增时不传，默认为false。    示例: false
        /// </summary>
        public bool orderLoadAndUnloadStatus { get; set; }
        /// <summary>
        /// 启用辅计量, true:启用。新增时不传，默认为false。    示例: false
        /// </summary>
        public bool enableAssistUnit { get; set; }
        /// <summary>
        /// 自动生成组织数据,true：自动生成组织数据，false：不自动生成组织数据。默认值: false
        /// </summary>
        public bool autoGenerateRangeData { get; set; }
    }
    public class Multilingual
    {
        /// <summary>
        /// 开票型号
        /// </summary>
        public string simplifiedName { get; set; }
        /// <summary>
        /// 英文   
        /// </summary>
        public string englishName { get; set; }
        /// <summary>
        /// 繁体
        /// </summary>
        public string traditionalName { get; set; }
    }
    public class MaterilTag
    {
        /// <summary>
        /// 物料标签
        /// </summary>
        public string tagName { get; set; }
    }
    public class MaterilData
    {
        /// <summary>
        /// 物料简称
        /// </summary>
        public string shortName { get; set; }
        /// <summary>
        /// 采购单位
        /// </summary>
        public string purchaseUnitCode { get; set; }
        /// <summary>
        /// 采购计价单位
        /// </summary>
        public string purchasePriceUnitCode { get; set; }
        /// <summary>
        /// 库存单位
        /// </summary>
        public string stockUnitCode { get; set; }
        /// <summary>
        /// 生产单位
        /// </summary>
        public string produceUnitCode { get; set; }
        /// <summary>
        /// 批发计价单位
        /// </summary>
        public string batchPriceUnitCode { get; set; }
        /// <summary>
        /// 检验单位
        /// </summary>
        public string inspectionUnitCode { get; set; }
        /// <summary>
        /// 批发销售单位
        /// </summary>
        public string batchUnitCode { get; set; }
        /// <summary>
        /// 线上零售单位
        /// </summary>
        public string onlineUnitCode { get; set; }
        /// <summary>
        /// 线下零售单位
        /// </summary>
        public string offlineUnitCode { get; set; }
        /// <summary>
        /// 要货单位
        /// </summary>
        public string requireUnitCode { get; set; }
        /// <summary>
        /// 线上显示价格
        /// </summary>
        public bool displayPrice { get; set; }
        /// <summary>
        /// 业务属性, 1:采购、7:销售、3:自制、2:委外,可多选，逗号分隔    示例: 1,7
        /// </summary>
        public string businessAttribute { get; set; }
        /// <summary>
        /// 销售渠道, 1:销售批发、2:线上零售、3:线下零售、4:微分销，可多选，逗号分隔    示例: 1,2,3
        /// </summary>
        public string saleChannel { get; set; }

    }
    public class MaterilOrgCodes
    {
        /// <summary>
        /// 使用组织
        /// </summary>
        public string orgCode { get; set; }
    }
}
