using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.Bill.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.DynamicForm.PlugIn.ControlModel;
using Kingdee.BOS.Core.Metadata.EntityElement;
using Kingdee.BOS.Core.Metadata.Util;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using Kingdee.BOS.Orm.Metadata.DataEntity;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace RB.CTCF.Kingdee.K3Cloud.Form.payables
{
    [Description("【应付单】保存【采购明细】"), HotUpdate]
    public class PopulateTheInfoSaveBillPlugIn : AbstractDynamicFormPlugIn
    {

        public override void BeforeDoOperation(BeforeDoOperationEventArgs e)
        {
            base.BeforeDoOperation(e);
            //判断是否是保存
            if (e.Operation.FormOperation.Operation.EqualsIgnoreCase("Save"))
            {
                List<string> sqlArray = new List<string>();
                string supplierId = ((DynamicObject)this.Model.GetValue("FSUPPLIERID"))["id"].ToString();  //供应商id
                string orgId = Convert.ToString(((DynamicObject)this.Model.GetValue("FPURCHASEORGID"))["id"]);  //采购组织
                DynamicObjectCollection payableentry = this.Model.DataObject["AP_PAYABLEENTRY"] as DynamicObjectCollection;//明细信息
                foreach (DynamicObject entry in payableentry)
                {
                    string materialid = ((DynamicObject)entry["MATERIALID"])["id"].ToString(); //物料id
                    string sql = String.Format(@"select FBILLNO 入库编码,FDATE 入库日期,b.FMATERIALID 物料编码,a.FDOCUMENTSTATUS 单据状态,
                                                			b.FSTOCKID 仓库ID,c.FPRICE 单价,b.FREALQTY 实收数量,FSUPPLIERID 供应商ID,a.FPURCHASEORGID 采购组织
                                                	from T_STK_INSTOCK a
                                                left join
                                                (select FENTRYID,FID,FMATERIALID,FSTOCKID,FREALQTY from T_STK_INSTOCKENTRY )b
                                                on
                                                a.FID = b.FID
                                                left join
                                                (select FENTRYID,FID,FPRICE from T_STK_INSTOCKENTRY_F) c
                                                on
                                                b.FENTRYID = c.FENTRYID
                                                where
                                                a.FSUPPLIERID='{0}' and b.FMATERIALID='{1}' and a.FPURCHASEORGID='{2}' and a.FDOCUMENTSTATUS='C'",
                                                supplierId, materialid, orgId);
                    //获取查询数据
                    DynamicObjectCollection reDatas = DBUtils.ExecuteDynamicObject(this.Context, sql);
                    //获取子单据体
                    DynamicObjectCollection dy = entry["FIncomingentry"] as DynamicObjectCollection;
                    //清空子单据体数据
                    dy.Clear();
                    //将查询到的数据给子单据体保存
                    foreach (DynamicObject obj in reDatas)
                    {
                        DynamicObject loadData = new DynamicObject(dy.DynamicCollectionItemPropertyType)
                        {
                            ["FIncomingNumber"] = Convert.ToString(obj["入库编码"]),
                            ["F_RHDN_Datetime"] = Convert.ToString(obj["入库日期"]),
                            ["FIncomingPrince"] = Convert.ToString(obj["单价"]),
                            ["StockId_id"] = long.Parse(Convert.ToString(obj["仓库ID"])),
                            ["FIncomingQuantity"] = Convert.ToDecimal(obj["实收数量"])
                        };
                        //数据装载
                        dy.Add(loadData);
                    }
                }
                //刷新视图
                this.View.UpdateView("FIncomingentry");
            }
        }
    }
}
