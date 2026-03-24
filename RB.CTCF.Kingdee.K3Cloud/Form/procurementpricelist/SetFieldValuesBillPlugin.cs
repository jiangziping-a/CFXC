using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.Bill;
using Kingdee.BOS.Core.Bill.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Form.procurementpricelist
{
    [Description("采购价目表自动带出数采字段"), HotUpdate]
    public class SetFieldValuesBillPlugin : AbstractBillPlugIn
    {
        public override void AfterUpdateViewState(EventArgs e)
        {
            base.AfterUpdateViewState(e);
        }
        public override void BeforeUpdateValue(BeforeUpdateValueEventArgs e)
        {
            base.BeforeUpdateValue(e);
            string name = e.Key;

        }
        public override void DataChanged(DataChangedEventArgs e)
        {
            base.DataChanged(e);

            string name = e.Field.OriginKey;

            if (name.EqualsIgnoreCase("FSupplierID") || name.EqualsIgnoreCase("FPurchaseOrgId") ||
                 name.EqualsIgnoreCase("FMaterialId"))
            {
                IBillModel model = this.View.Model;
                string SupplierId = model.GetValue("FSupplierID") == null ? "" : (model.GetValue("FSupplierID") as DynamicObject)["Number"].ToString();
                string orgId = model.GetValue("FPurchaseOrgId") == null ? "" : (model.GetValue("FPurchaseOrgId") as DynamicObject)["ID"].ToString();
                if (SupplierId.IsNullOrEmptyOrWhiteSpace() || orgId.IsNullOrEmptyOrWhiteSpace())
                {
                    return;
                }

                DynamicObjectCollection bodys = (DynamicObjectCollection)model.DataObject["POOrderEntry"];
                SingleByFieldHelper helper = new SingleByFieldHelper();
                for (int i = 0; i < bodys.Count; i++)
                {
                    DynamicObject body = bodys[i];
                    string MaterialId = body["MaterialId"] == null ? "" : Convert.ToString((body["MaterialId"] as DynamicObject)["Number"]);
                    if (MaterialId.IsNullOrEmptyOrWhiteSpace())
                    {
                        return;
                    }
                    string sql = string.Format(@"select b.FTAXPRICE,b.FPRICE as Price,b.FTAXRATE as TaxRate,a.FLCONTRACTNUMBER as FlcontractNumber from T_PUR_PRICELIST a
left join T_BD_SUPPLIER e on a.FSUPPLIERID=e.FSUPPLIERID
right join T_PUR_PRICELISTENTRY b on a.FID = b.FID
left join T_BD_MATERIAL c on b.FMATERIALID=c.FMATERIALID
where b.FDISABLESTATUS='B' and e.FNUMBER='{0}' and c.FNUMBER='{1}' and a.FUSEORGID={2} and a.FLCONTRACTNUMBER!='' order by a.FMODIFYDATE desc", SupplierId, MaterialId, orgId);
                    DynamicObjectCollection data = DBUtils.ExecuteDynamicObject(this.Context, sql);
                    //DynamicObject data = helper.PurchasePriceListByNumber(this.Context, MaterialNumber, SupplierNumber, orgNumber);
                    if (data != null && data.Count > 0)
                    {
                        DynamicObject de = data[0];
                        // string Qty = de["Fquantity"].IsNullOrEmptyOrWhiteSpace() ? "0" : de["Fquantity"].ToString();   //采购数量                                                                                       // entry["Price"] = Convert.ToString(de["Price"]);        //单价
                        string F_QOVL_Price = de["Price"].IsNullOrEmptyOrWhiteSpace() ? "0" : de["Price"].ToString();       //单价
                        //entry["TaxRate"] = Convert.ToString(de["TaxRate"]);   //税率
                        string TaxRate = de["TaxRate"].IsNullOrEmptyOrWhiteSpace() ? "0" : de["TaxRate"].ToString(); ;   //税率
                        string FlcontractNumber = de["FlcontractNumber"].IsNullOrEmptyOrWhiteSpace() ? "" : de["FlcontractNumber"].ToString();    //数采合同号
                        Double FTaxPrice = Double.Parse(de["FTAXPRICE"].IsNullOrEmptyOrWhiteSpace() ? "0" : de["FTAXPRICE"].ToString());                                                                                                                         //if (!Qty.EqualsIgnoreCase("0")) {
                                                                                                                                                                                                                                                                 //model.SetValue("FTaxPrice", FTaxPrice,i);                                                                                                                            //    model.SetValue("FQty", Qty, i);
                                                                                                                                                                                                                                                                 //this.View.InvokeFieldUpdateService("FTaxPrice", e.Row);                                                                                                                                            //};
                        if (!F_QOVL_Price.EqualsIgnoreCase("0"))
                        {
                            model.SetValue("F_QOVL_Price", F_QOVL_Price, i);
                            Double price = Double.Parse(F_QOVL_Price);
                            model.SetValue("FPrice", price, i);

                            //  this.View.InvokeFieldUpdateService("FPrice", i);
                        }
                        if (!TaxRate.EqualsIgnoreCase("0"))
                        {
                            model.SetValue("FEntryTaxRate", TaxRate, i);
                        }
                        if (!FlcontractNumber.IsNullOrEmptyOrWhiteSpace())
                        {
                            model.SetValue("FlcontractNumber", FlcontractNumber, i);
                        }
                    }
                    else
                    {
                        model.SetValue("F_QOVL_Price", "", i);
                        // model.SetValue("FEntryTaxRate", "", i);
                        model.SetValue("FlcontractNumber", "", i);
                        model.SetValue("FPrice", null, i);
                    }
                     
                    }
                   // this.View.UpdateView("FPOOrderEntry");//有刷新
                
            }

        }
    }
}
