using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.DynamicForm.PlugIn.ControlModel;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingdee.K3Cloud.FormPlug
{
    /// <summary>
    /// 创建人：陈同宝
    /// 创建时间:2022-5-7 
    /// </summary>
    [Description("成本还原表单插件")]
    [HotUpdate]
    public class CostReductionFormPlug : AbstractDynamicFormPlugIn
    {
        DynamicObjectCollection Data = null;
        DynamicObjectCollection LotPrice = null;
        List<string> IDs = new List<string>();
        List<LotClass> _lstLotPrices = new List<LotClass>();
        public class LotClass
        {
            public string FMaterialId;
            public string FLot_Text;
        }

        /// <summary>
        ///动态表单数据包创建后
        /// </summary>
        /// <param name="e"></param>
        public override void BeforeF7Select(BeforeF7SelectEventArgs e)
        {
            DynamicObject billObj = this.Model.DataObject;
            switch (e.FieldKey.ToUpperInvariant())
            {
                case "FSTARTLOT":
                case "FENDLOT":
                    DynamicObject FMaterial = this.View.Model.GetValue("FMaterialId") as DynamicObject;
                    if (FMaterial != null)
                    {
                        string FMaterialId = Convert.ToString(FMaterial["msterID"]);
                        e.ListFilterParameter.Filter = string.Format("FMATERIALID ='{0}'", FMaterialId);
                    }
                    break;
                default:
                    break;
            }
        }
        public class ppData
        {
            public string FPPBOMNo;
            public string MaterialNo;
            public decimal FQty;
            public bool state;
        }
        public override void ButtonClick(ButtonClickEventArgs e)
        {
            try
            {
                IDs.Clear();
                _lstLotPrices.Clear();
                TreeEntryGrid grid = this.View.GetControl<TreeEntryGrid>("FTreeEntity");
                if (e.Key == "FQUERY")
                {
                    DynamicObject FMaterial = this.View.Model.GetValue("FMaterialId") as DynamicObject;
                    DynamicObject BillObject = this.View.Model.DataObject;
                    string FStartLot = Convert.ToString(BillObject["FStartLot_Text"]);
                    string FEndLot = Convert.ToString(BillObject["FEndLot_Text"]);
                    DynamicObjectCollection TreeEntrys = BillObject["FTreeEntity"] as DynamicObjectCollection;
                    if (TreeEntrys != null)
                    {
                        TreeEntrys.Clear();
                    }
                    else
                    {
                        TreeEntrys = new DynamicObjectCollection(TreeEntrys.DynamicCollectionItemPropertyType);
                    }
                    if (FMaterial == null)
                    {
                        this.View.ShowErrMessage("请选择查询条件中的物料！");
                        return;
                    }
                    if (FStartLot == "")
                    {
                        this.View.ShowErrMessage("请选择查询条件中的批号开始！");
                        return;
                    }
                    if (FEndLot == "")
                    {
                        this.View.ShowErrMessage("请选择查询条件中的批号结束！");
                        return;
                    }
                    DynamicObjectCollection dts = GetData(Convert.ToString(FMaterial["Number"]), FStartLot, FEndLot);
                    Data = new DynamicObjectCollection(dts.DynamicCollectionItemPropertyType);
                    GetDetailData(dts);
                    GetPrice();
                    int cj = 0;
                    int RowIndex = 0;
                    foreach (DynamicObject dr in dts)
                    {

                        string FROWID = Convert.ToString(dr["FROWID"]);
                        string FPARENTROWID = Convert.ToString(dr["FPARENTROWID"]);
                        this.View.Model.BatchCreateNewEntryRow("FTreeEntity", 1);
                        this.Model.SetValue("FROWID", FROWID, RowIndex);
                        this.Model.SetValue("FPARENTROWID", FPARENTROWID, RowIndex);
                        this.Model.SetValue("FROWEXPANDTYPE", "第" + 1 + "层", RowIndex);
                        this.Model.SetValue("FMONo", Convert.ToString(dr["FMONo"]), RowIndex);
                        this.Model.SetValue("FLOT_TEXT", Convert.ToString(dr["FLOT_TEXT"]), RowIndex);
                        this.Model.SetValue("FMaterialName", Convert.ToString(dr["FMaterialName"]), RowIndex);
                        decimal Price = GetLotPrice(Convert.ToString(dr["FMATERIALID"]), Convert.ToString(dr["FLOT_TEXT"]));
                        this.Model.SetValue("FQty", Convert.ToDecimal(dr["FQTY"]), RowIndex);

                        this.Model.SetValue("FPrice", Price, RowIndex);
                        this.Model.SetValue("FAmount", Convert.ToDecimal(dr["FQTY"]) * Price, RowIndex);
                        this.Model.SetValue("FMaterialNo", Convert.ToString(dr["FMaterialNo"]), RowIndex);
                        this.Model.SetValue("FPickBillNo", Convert.ToString(dr["FPickBillNo"]), RowIndex);
                        this.Model.SetValue("FPPBOMNo", Convert.ToString(dr["FPPBOMNo"]), RowIndex);
                        this.Model.SetValue("FGoryName", Convert.ToString(dr["FGoryName"]), RowIndex);
                        this.Model.SetValue("FBZPrice", Convert.ToDecimal(dr["FBZPrice"]), RowIndex);
                        this.Model.SetValue("FCEQty", Convert.ToDecimal(dr["FCEQty"]), RowIndex);
                        this.Model.SetValue("FSTDQTY", Convert.ToDecimal(dr["FSTDQTY"]), RowIndex);
                        this.Model.SetValue("FCEAmount", Convert.ToDecimal(dr["FCEAmount"]), RowIndex);
                        this.Model.SetValue("FPPSEQ", Convert.ToDecimal(dr["FPPSEQ"]), RowIndex);

                        this.Model.SetValue("FSpe", Convert.ToString(dr["FSPECIFICATION"]), RowIndex);
                        RowIndex++;
                        RowIndex = SetDetailData(FROWID, RowIndex);
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            this.View.UpdateView("FTreeEntity");
        }
        public int SetDetailData(string ParentRowId, int RowIndex, int currentIndex = 2)
        {
            DynamicObject[] Row = Data.Where(s => Convert.ToString(s["FPARENTROWID"]) == ParentRowId).OrderByDescending(od => od["FROWID"]).ToArray();
            if (Row.Length > 0)
            {
                List<ppData> lstPPDatas = new List<ppData>();
                foreach (DynamicObject dr in Row)
                {
                    List<ppData> lst = lstPPDatas.Where(s => s.FPPBOMNo == Convert.ToString(dr["FPPBOMNo"]) && s.MaterialNo == Convert.ToString(dr["FMaterialNo"])).ToList();
                    if (lst.Count > 0)
                    {
                        lst[0].FQty += Convert.ToDecimal(dr["FQTY"]);
                    }
                    else
                    {
                        ppData d = new ppData() { FPPBOMNo = Convert.ToString(dr["FPPBOMNo"]), FQty = Convert.ToDecimal(dr["FQTY"]), MaterialNo = Convert.ToString(dr["FMaterialNo"]), state = false };
                        lstPPDatas.Add(d);
                    }
                }
                foreach (DynamicObject r in Row)
                {
                    string FROWID = Convert.ToString(r["FROWID"]);
                    string FPARENTROWID = Convert.ToString(r["FPARENTROWID"]);
                    //this.View.Model.BatchCreateNewEntryRow("FTreeEntity", 1);
                    this.View.Model.InsertEntryRow("FTreeEntity", RowIndex);

                    this.Model.SetValue("FROWID", FROWID, RowIndex);
                    this.Model.SetValue("FPARENTROWID", FPARENTROWID, RowIndex);
                    this.Model.SetValue("FROWEXPANDTYPE", "第" + currentIndex + "层", RowIndex);
                    this.Model.SetValue("FMONo", Convert.ToString(r["FMONo"]), RowIndex);
                    this.Model.SetValue("FLOT_TEXT", Convert.ToString(r["FLOT_TEXT"]), RowIndex);
                    this.Model.SetValue("FMaterialName", Convert.ToString(r["FMaterialName"]), RowIndex);
                    //Down.FPRICE,Down.FAMOUNT
                    //decimal Price = GetLotPrice(Convert.ToString(r["FMATERIALID"]), Convert.ToString(r["FLOT_TEXT"]));
                    this.Model.SetValue("FQty", Convert.ToDecimal(r["FQTY"]), RowIndex);

                    this.Model.SetValue("FPrice", Convert.ToDecimal(r["FPRICE"]), RowIndex);
                    this.Model.SetValue("FAmount", Convert.ToDecimal(r["FAMOUNT"]), RowIndex);
                    this.Model.SetValue("FMaterialNo", Convert.ToString(r["FMaterialNo"]), RowIndex);
                    this.Model.SetValue("FPickBillNo", Convert.ToString(r["FPickBillNo"]), RowIndex);
                    this.Model.SetValue("FPPBOMNo", Convert.ToString(r["FPPBOMNo"]), RowIndex);
                    this.Model.SetValue("FGoryName", Convert.ToString(r["FGoryName"]), RowIndex);
                    this.Model.SetValue("FBZPrice", Convert.ToDecimal(r["FBZPrice"]), RowIndex);

                    this.Model.SetValue("FSTDQTY", Convert.ToDecimal(r["FSTDQTY"]), RowIndex);
                    this.Model.SetValue("FPPSEQ", Convert.ToDecimal(r["FPPSEQ"]), RowIndex);

                    this.Model.SetValue("FSpe", Convert.ToString(r["FSPECIFICATION"]), RowIndex);
                    List<ppData> lst = lstPPDatas.Where(s => s.FPPBOMNo == Convert.ToString(r["FPPBOMNo"]) && s.MaterialNo == Convert.ToString(r["FMaterialNo"])).ToList();
                    if (lst.Count > 0)
                    {
                        if (!lst[0].state)
                        {
                            this.Model.SetValue("FCEQty", lst[0].FQty - Convert.ToDecimal(r["FSTDQTY"]), RowIndex);
                            this.Model.SetValue("FCEAmount", (lst[0].FQty - Convert.ToDecimal(r["FSTDQTY"])) * Convert.ToDecimal(r["FBZPrice"]), RowIndex);
                            lst[0].state = true;
                        }
                    }
                    RowIndex = SetDetailData(FROWID, RowIndex, currentIndex + 1);
                    RowIndex++;
                }
            }
            return RowIndex;
        }

        public decimal GetLotPrice(string FMaterialId, string FLotText)
        {
            DynamicObject[] d = LotPrice.Where(s => Convert.ToString(s["FMATERIALID"]) == FMaterialId && Convert.ToString(s["LotNo"]) == FLotText).ToArray();
            if (d.Length > 0)
            {
                DynamicObject[] order = d.OrderByDescending(s => Convert.ToDateTime(s["FDATE"])).ToArray();
                return Convert.ToDecimal(order[0]["Price"]);
            }
            else
            {
                return 0;
            }

        }
        public void GetPrice()
        {
            try
            {
                string MaterialIDs = "";
                string LotTexts = "";
                string where = "";
                foreach (LotClass lot in _lstLotPrices)
                {
                    MaterialIDs += "'" + lot.FMaterialId + "',";
                    LotTexts += "'" + lot.FLot_Text + "',";
                }
                if (MaterialIDs != "")
                {
                    MaterialIDs = MaterialIDs.Substring(0, MaterialIDs.Length - 1);
                    where += string.Format(" and STOCKDIM.FMATERIALID in ({0})", MaterialIDs);
                }
                if (LotTexts != "")
                {
                    LotTexts = LotTexts.Substring(0, LotTexts.Length - 1);
                    where += string.Format(" and isnull(lot.FNUMBER,'') in ({0})", LotTexts);
                }

                string sql = string.Format(@"select isnull(lot.FNUMBER,'') LotNo,lot.FLOTID LotId,STOCKDIM.FMATERIALID,FSTOCKID,
                                                case when FYEARSUMQTY=0 then 0 else FYEARSUMAMOUNT/FYEARSUMQTY end Price,FYEARSUMAMOUNT,AG.FDATE
                                                from T_HS_OUTACCTG AG 
                                                left join T_HS_InivBalance IV on AG.FID = IV.FID
                                                left join T_HS_InivStockDimension STOCKDIM on IV.FDimeEntryId = STOCKDIM.FENTRYID 
                                                left join T_BD_LOTMASTER LOT on STOCKDIM.FLOT = LOT.FLOTID 
												where case when FYEARSUMQTY=0 then 0 else FYEARSUMAMOUNT/FYEARSUMQTY end !=0 {0}", where);
                LotPrice = DBUtils.ExecuteDynamicObject(this.Context, sql);
            }
            catch (Exception ex)
            {
                throw ex;
            }

        }

        public void GetDetailData(DynamicObjectCollection detailDt)
        {
            try
            {
                string MoEntryIds = "";
                if (detailDt.Count > 0)
                {
                    foreach (DynamicObject dr in detailDt)
                    {
                        MoEntryIds += "'" + Convert.ToString(dr["FROWID"]) + "',";
                    }
                    MoEntryIds = MoEntryIds.Substring(0, MoEntryIds.Length - 1);
                }
                if (MoEntryIds != "")
                {
                    string sql = string.Format(@"/*dialect*/select isnull(MOE.fentryid,Down.DownEntry) FROWID,PPBom.FMOENTRYID FPARENTROWID,Mo.FDATE,Mo.FBILLNO FMONo,Material.FNUMBER FMaterialNo,PPBomE.FMATERIALID FMATERIALID,Down.FBILLNO FPickBillNo,PPBom.fbillno FPPBOMNo,gory.fname FGoryName,
                                                    MaterialL.FNAME FMaterialName,MaterialL.FSPECIFICATION,MOE.FLOT_TEXT ,FACTUALQTY FQTY ,Down.FPRICE,Down.FAMOUNT,ISNULL(pice.FPRICE,0) AS FBZPrice,isnull(FACTUALQTY,0)-isnull(FSTDQTY,0) as FCEQty,
													isnull(FSTDQTY,0) as FSTDQTY ,ISNULL(pice.FPRICE,0)*(isnull(FACTUALQTY,0)-isnull(FSTDQTY,0)) as FCEAmount ,PPBomE.FSEQ FPPSEQ
                                                    from T_PRD_PPBOMENTRY PPBomE 
		                                                    left join T_PRD_PPBOM PPBom on PPBom.fid=PPBomE.fid
		                                                    left join(
				                                                    select '领料' Ftype, PickE.FMATERIALID,PickE.FPPBOMENTRYID ,PickE.FLOT_TEXT,FACTUALQTY,Pick.FBILLNO,'2'+CONVERT(nvarchar,PickE.FENTRYID) DownEntry,FPRICE,FAMOUNT FAMOUNT
				                                                    from T_PRD_PICKMTRL Pick
				                                                    left join T_PRD_PICKMTRLDATA PickE on pick.fid=picke.fid
				                                                    union all 
				                                                    select  '补料' Ftype,FeedE.FMATERIALID,FeedE.FPPBOMENTRYID ,FeedE.FLOT_TEXT,FACTUALQTY,Feed.FBILLNO,'3'+CONVERT(nvarchar,FeedE.FENTRYID) DownEntry,FPRICE,FAMOUNT FAMOUNT
				                                                    from T_PRD_FEEDMTRL Feed
				                                                    left join T_PRD_FEEDMTRLDATA FeedE on feed.fid=feede.fid
				                                                    left join T_PRD_FEEDMTRLDATA_Q feedQ on feedE.fentryid=feedQ.fentryid
																	union all 
																	 select  '退料' Ftype,FeedE.FMATERIALID,FeedE.FPPBOMENTRYID ,FeedE.FLOT_TEXT,-FQTY FACTUALQTY,Feed.FBILLNO,'4'+CONVERT(nvarchar,FeedE.FENTRYID) DownEntry,FPRICE,-FAMOUNT FAMOUNT
				                                                    from T_PRD_RETURNMTRL Feed
				                                                    left join T_PRD_RETURNMTRLENTRY FeedE on feed.fid=feede.fid 
																	) Down on Down.FPPBOMENTRYID=PPBomE.fentryid
		                                                    left join T_BD_MATERIAL Material on PPBomE.FMATERIALID=Material.FMATERIALID
                                                            left join T_BD_MATERIAL_L MaterialL on Material.FMATERIALID=MaterialL.FMATERIALID
		                                                    left join T_PRD_MOENTRY MOE on Down.FMATERIALID=MOE.fmaterialid and Down.FLOT_TEXT=MOE.FLOT_TEXT and Down.FLOT_TEXT!='' and Down.Ftype!='退料'
		                                                    left join T_PRD_MO MO on MOE.fid=MO.fid
                                                            left join T_BD_MATERIALBASE base on Material.FMATERIALID=base.FMATERIALID
                                                            left join T_BD_MATERIALCATEGORY_l gory on base.FCategoryID=gory.FCATEGORYID 
															left join (select a.* ,b.FUSEORGID from NH_t_PriceListEntry a
																		left join NH_t_PriceList b on a.FID=b.FID) pice on PPBomE.FMATERIALID=pice.FMATERIALID and FEFFECTIVEDATE<=GETDATE() and FEXPIRYDATE>=GETDATE()
                                                            where isnull(MOE.fentryid,Down.DownEntry) is not null and PPBom.FMOENTRYID in ({0}) ", MoEntryIds);

                    DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(this.Context, sql);
                    foreach (DynamicObject d in Dt)
                    {
                        Data.Add(d);
                        LotClass _lot = new LotClass()
                        {
                            FMaterialId = Convert.ToString(d["FMATERIALID"]),
                            FLot_Text = Convert.ToString(d["FLOT_TEXT"])
                        };
                        _lstLotPrices.Add(_lot);
                    }
                    GetDetailData(Dt);
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        public DynamicObjectCollection GetData(string FmaterialNo, string StartLot, string EndLot)
        {
            try
            {
                string where = "";
                if (FmaterialNo != "")
                {
                    where += string.Format("and Material.fnumber='{0}' ", FmaterialNo);
                }
                if (StartLot != "")
                {
                    where += string.Format(" and MOE.FLOT_TEXT>='{0}' ", StartLot);
                }
                if (EndLot != "")
                {
                    where += string.Format(" and  MOE.FLOT_TEXT<='{0}' ", EndLot);
                }
                string sql = @"/*dialect*/select MOE.fentryid FROWID,0 FPARENTROWID,Mo.FDATE,Mo.FBILLNO FMONo,Material.FNUMBER FMaterialNo,MOE.FMATERIALID,'' FPickBillNo,'' FPPBOMNo,gory.fname FGoryName,
									MaterialL.FNAME FMaterialName,MaterialL.FSPECIFICATION,MOE.FLOT_TEXT ,FQTY FQTY ,0 as FPRICE, 0 as  FAMOUNT,0 as FBZPrice,0 as FCEQty,0 as FSTDQTY,0 as FCEAmount,0 as FPPSEQ
                                    from T_PRD_MO Mo
                                    left join T_PRD_MOENTRY MOE on MO.FID=MOE.FID
                                    left join T_BD_MATERIAL Material on MOE.FMATERIALID=Material.FMATERIALID
                                    left join T_BD_MATERIAL_L MaterialL on Material.FMATERIALID=MaterialL.FMATERIALID
                                    left join T_BD_MATERIALBASE base on Material.FMATERIALID=base.FMATERIALID
                                    left join T_BD_MATERIALCATEGORY_l gory on base.FCategoryID=gory.FCATEGORYID 
                                    where 1=1 " + where;

                DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(this.Context, sql);
                foreach (DynamicObject dr in Dt)
                {
                    LotClass _lot = new LotClass()
                    {
                        FMaterialId = Convert.ToString(dr["FMATERIALID"]),
                        FLot_Text = Convert.ToString(dr["FLOT_TEXT"])
                    };
                    _lstLotPrices.Add(_lot);
                }
                return Dt;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
    }
}
