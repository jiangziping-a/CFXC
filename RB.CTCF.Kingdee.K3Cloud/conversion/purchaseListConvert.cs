using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Core.Metadata.ConvertElement.PlugIn;
using Kingdee.BOS.Core.Metadata.ConvertElement.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.conversion
{
    [HotUpdate, Description("采购申请单下推采购订单填充值")]
    public class purchaseListConvert : AbstractConvertPlugIn
    {
        public override void OnAfterCreateLink(CreateLinkEventArgs e)
        {
            base.OnAfterCreateLink(e);
            // 读取已经生成的采购订单表
            ExtendedDataEntity[] bills = e.TargetExtendedDataEntities.FindByEntityKey("FBillHead");
            foreach (var Data in bills)
            {
                var Bill = Data.DataEntity;
                string SupplierId = Bill["SupplierId"]==null ? "": Convert.ToString((Bill["SupplierId"]as DynamicObject)["FNUMBER"]);
                string orgId = Bill["PurchaseOrgId"] == null ? "" : Convert.ToString((Bill["PurchaseOrgId"] as DynamicObject)["ID"]);
                if (SupplierId.IsNullOrEmptyOrWhiteSpace() || orgId.IsNullOrEmptyOrWhiteSpace())
                {
                    return;
                }
                //获取明细信息
                DynamicObjectCollection entrys = Bill["POOrderEntry"] as DynamicObjectCollection;
                //根据字段获取单个数据帮助类
                SingleByFieldHelper helper = new SingleByFieldHelper();
                foreach (DynamicObject entry in entrys)
                {
                    string MaterialId = entry["MaterialId"]==null?"": Convert.ToString((entry["MaterialId"] as DynamicObject)["Number"]);
                    if (MaterialId.IsNullOrEmptyOrWhiteSpace())
                    {
                        continue;
                    }
                    //根据物料供应商和采购组织查询未禁用的采购价目表
                    string sql = string.Format(@"select b.FTAXPRICE,b.FPRICE as Price,b.FTAXRATE as TaxRate,a.FLCONTRACTNUMBER as FlcontractNumber from T_PUR_PRICELIST a
left join T_BD_SUPPLIER e on a.FSUPPLIERID=e.FSUPPLIERID
right join T_PUR_PRICELISTENTRY b on a.FID = b.FID
left join T_BD_MATERIAL c on b.FMATERIALID=c.FMATERIALID
where b.FDISABLESTATUS='B' and e.FNUMBER='{0}' and c.FNUMBER='{1}' and a.FUSEORGID={2}", SupplierId, MaterialId, orgId);
                    DynamicObjectCollection data = DBUtils.ExecuteDynamicObject(this.Context, sql);
                    if (data != null && data.Count > 0)
                    {
                        DynamicObject de = data[0];
                        //entry["Qty"] = de["Fquantity"].IsNullOrEmptyOrWhiteSpace()? "0" : de["Fquantity"].ToString();   //采购数量
                        //entry["FLCONTRACTNUMBER"] = Convert.ToString(data["FLCONTRACTNUMBER"]);
                        // entry["Price"] = Convert.ToString(de["Price"]);        //单价
                        entry["F_QOVL_Price"] = de["Price"].IsNullOrEmptyOrWhiteSpace() ? "0" : de["Price"].ToString();       //单价
                        Double price = Double.Parse(de["Price"].IsNullOrEmptyOrWhiteSpace() ? "0" : de["Price"].ToString());
                       // entry["FPrice"] = price;
                       // Double FTAXPRICE = Double.Parse(de["FTAXPRICE"].IsNullOrEmptyOrWhiteSpace() ? "0" : de["FTAXPRICE"].ToString());
                       // entry["FTaxPrice"] = FTAXPRICE;

                        //entry["TaxRate"] = Convert.ToString(de["TaxRate"]);   //税率
                        entry["TaxRate"] = de["TaxRate"].IsNullOrEmptyOrWhiteSpace() ? "0" : de["TaxRate"].ToString(); ;   //税率
                        entry["FlcontractNumber"] = de["FlcontractNumber"].IsNullOrEmptyOrWhiteSpace() ? "" : de["FlcontractNumber"].ToString(); ;   //数采合同号
                    }

                }
            }
        }

    }
}
