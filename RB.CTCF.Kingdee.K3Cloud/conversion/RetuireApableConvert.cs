using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Core;
using Kingdee.BOS.Core.Metadata.ConvertElement.PlugIn;
using Kingdee.BOS.Core.Metadata.ConvertElement.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.conversion
{
    [Description("采购退料单推暂估应付单"), HotUpdate]
    public class RetuireApableConvert : AbstractConvertPlugIn
    {
        public override void OnAfterCreateLink(CreateLinkEventArgs e)
        {
            base.OnAfterCreateLink(e);
            // 读取已经生成的采购订单表
            ExtendedDataEntity[] bills = e.TargetExtendedDataEntities.FindByEntityKey("FBillHead");
            foreach (var Data in bills)
            {
                var Bill = Data.DataEntity;
                List<string> sqlArray = new List<string>();
                DynamicObjectCollection payableentry = Bill["AP_PAYABLEENTRY"] as DynamicObjectCollection;//明细信息
                foreach (DynamicObject entry in payableentry)
                {
                    DynamicObjectCollection Objs = entry["FEntityDetail_Link"] as DynamicObjectCollection;
                    IList<string> billsIds = new List<string>();
                    IList<string> entryIds = new List<string>();
                    if (Objs != null && Objs.Count > 0)
                    {
                        foreach (DynamicObject Obj in Objs)
                        {
                            string SbillId = Convert.ToString(Obj["SBiLLid"]);//源单号
                            billsIds.Add(SbillId);
                            string SId = Convert.ToString(Obj["SId"]);//源单
                            entryIds.Add(SId);


                        }
                    }
                    string sqlParmasEntryIds = "";
                    if (entryIds.Count > 0)
                    {
                        sqlParmasEntryIds = entryIds.Aggregate((x, y) => x + "','" + y);
                    }
                    string sqlParmasIds = "";
                    if (billsIds.Count > 0)
                    {
                        sqlParmasIds = billsIds.Aggregate((x, y) => x + "','" + y);
                    }
                    string sql = String.Format(@" select a.FBILLNO 入库编码,b.FENTRYID,a.FDATE 入库日期,b.FSTOCKID 仓库ID,c.FPRICE 单价,b.FRMREALQTY 实收数量
 from t_PUR_MRB a
 left join T_PUR_MRBENTRY b on a.FID=b.FID
 left join T_PUR_MRBENTRY_F c on b.FENTRYID = c.FENTRYID
 where a.FID in ('{0}') and b.FENTRYID in ('{1}')",
                                                         sqlParmasIds, sqlParmasEntryIds);
                    //获取查询数据
                    LocalLog.WriteLog("", "查询数据sql：" + sql, @"采购退料下推暂估应付单\");
                    DynamicObjectCollection reDatas = DBUtils.ExecuteDynamicObject(this.Context, sql);
                    //获取子单据体
                    DynamicObjectCollection dy = entry["FIncomingentry"] as DynamicObjectCollection;
                    //将查询到的数据给应付单子单据体保存
                    dy.Clear();
                    foreach (DynamicObject obj in reDatas)
                    {
                        DynamicObject stock = null;
                        if (Convert.ToString(obj["入库编码"]).IsNullOrEmptyOrWhiteSpace())
                        {
                            continue;
                        }
     
                        if (Convert.ToInt64(obj["仓库ID"]) != 0L)
                        {
                            var formMeta = MetaDataServiceHelper.Load(this.Context, "BD_STOCK") as FormMetadata;
                            stock = BusinessDataServiceHelper.LoadSingle(this.Context, long.Parse(Convert.ToString(obj["仓库ID"])), formMeta.BusinessInfo.GetDynamicObjectType());
                        }

                        //查询仓库
                        DynamicObject loadData = new DynamicObject(dy.DynamicCollectionItemPropertyType)
                        {
                            ["FIncomingNumber"] = Convert.ToString(obj["入库编码"]),
                            ["FSourceEntryId"] = Convert.ToString(obj["FEntryId"]),
                            ["F_RHDN_Datetime"] = Convert.ToString(obj["入库日期"]),
                            ["FIncomingPrince"] = Convert.ToString(obj["单价"]),
                            ["StockId_id"] = long.Parse(Convert.ToString(obj["仓库ID"])),
                            ["StockId"] = stock,
                            ["FIncomingQuantity"] = Convert.ToDecimal(obj["实收数量"])*-1
                        };
                        //数据装载
                        dy.Add(loadData);
                    }

                }
            }
        }
    }
}