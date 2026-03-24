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
    public class CostReductionFormPlug_Old : AbstractDynamicFormPlugIn
    {
        DynamicObjectCollection Data = null;
        List<string> IDs = new List<string>();
        List<string> FPARENTROWIDs = new List<string>();
        public override void ButtonClick(ButtonClickEventArgs e)
        {
            try
            {
                IDs.Clear();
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
                    //this.View.Model.BatchCreateNewEntryRow("FTreeEntity", dts.Count);
                    int rowIndex = 0;
                    Data = new DynamicObjectCollection(dts.DynamicCollectionItemPropertyType);
                    foreach (DynamicObject r in dts)
                    {
                        Data.Add(r);
                    }
                    GetDetailData(dts);
                    
                    if (Data.Count > 0)
                    {
                        DynamicObject[] First = Data.Where(s => Convert.ToString(s["FPARENTROWID"]) == "0").ToArray();
                        int RowIndex = 1;
                        SetDetailData(First, RowIndex);
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            this.View.UpdateView("FTreeEntity");
        }

        public void SetDetailData(DynamicObject[] First, int RowIndex,  int currentIndex = 1)
        {
            foreach (DynamicObject d in First)
            {
                string FROWID = Convert.ToString(d["FROWID"]);
                string FPARENTROWID = Convert.ToString(d["FPARENTROWID"]);
                if (!IDs.Contains(FROWID))
                {
                    IDs.Add(FROWID);
                }
                else
                {
                    continue;
                }
                if (FPARENTROWID != "0")
                {
                    if (FPARENTROWIDs.Contains(FPARENTROWID))
                    {
                        FPARENTROWIDs.Add(FROWID);
                    }
                    else
                    {
                        continue;
                    }
                }
                else
                {
                    FPARENTROWIDs.Add(FROWID);
                }
                if (currentIndex == 1)
                {
                    this.View.Model.CreateNewEntryRow("FTreeEntity");
                }
                else
                { 
                    this.View.Model.InsertEntryRow("FTreeEntity", RowIndex-1);
                }
                this.Model.SetValue("FROWID", FROWID, RowIndex);
                this.Model.SetValue("FPARENTROWID", FPARENTROWID, RowIndex);
                this.Model.SetValue("FROWEXPANDTYPE","第"+ currentIndex+"层", RowIndex);
                //this.View.InvokeFieldUpdateService("FTreeEntity", RowIndex);
                //data.Insert(RowIndex,NewRow);
                DynamicObject[] Row = Data.Where(s => Convert.ToString(s["FPARENTROWID"]) == FROWID).ToArray();
                RowIndex++;
                if (Row.Length > 0)
                {
                    SetDetailData(Row, RowIndex,  currentIndex + 1);
                }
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
                        if (Convert.ToString(dr["FMONo"])!="")
                        {
                            MoEntryIds += "'" + Convert.ToString(dr["FROWID"]) + "',";
                        }
                    }
                    if (MoEntryIds.Length>0)
                    {
                        MoEntryIds = MoEntryIds.Substring(0, MoEntryIds.Length - 1);
                    }
                }
                if (MoEntryIds != "")
                {
                    string sql = string.Format(@"/*dialect*/select isnull(MOE.fentryid,Down.DownEntry) FROWID,PPBom.FMOENTRYID FPARENTROWID,Mo.FDATE,Mo.FBILLNO FMONo,Material.FNUMBER FMaterialNo,
                                                    MaterialL.FNAME FMaterialName,MaterialL.FSPECIFICATION,MOE.FLOT_TEXT ,FACTUALQTY FQTY 
                                                    from T_PRD_PPBOMENTRY PPBomE 
		                                                    left join T_PRD_PPBOM PPBom on PPBom.fid=PPBomE.fid
		                                                    left join(
				                                                    select PickE.FMATERIALID,PickE.FPPBOMENTRYID ,PickE.FLOT_TEXT,FACTUALQTY,Pick.FBILLNO,'2'+CONVERT(nvarchar,PickE.FENTRYID) DownEntry
				                                                    from T_PRD_PICKMTRL Pick
				                                                    left join T_PRD_PICKMTRLDATA PickE on pick.fid=picke.fid
				                                                    union all 
				                                                    select FeedE.FMATERIALID,FeedE.FPPBOMENTRYID ,FeedE.FLOT_TEXT,FACTUALQTY,Feed.FBILLNO,'3'+CONVERT(nvarchar,FeedE.FENTRYID) DownEntry
				                                                    from T_PRD_FEEDMTRL Feed
				                                                    left join T_PRD_FEEDMTRLDATA FeedE on feed.fid=feede.fid
				                                                    left join T_PRD_FEEDMTRLDATA_Q feedQ on feedE.fentryid=feedQ.fentryid) Down on Down.FPPBOMENTRYID=PPBomE.fentryid
		                                                    left join T_BD_MATERIAL Material on PPBomE.FMATERIALID=Material.FMATERIALID
                                                            left join T_BD_MATERIAL_L MaterialL on Material.FMATERIALID=MaterialL.FMATERIALID
		                                                    left join T_PRD_MOENTRY MOE on Down.FMATERIALID=MOE.fmaterialid and Down.FLOT_TEXT=MOE.FLOT_TEXT and Down.FLOT_TEXT!=''
		                                                    left join T_PRD_MO MO on MOE.fid=MO.fid
                                                            where isnull(MOE.fentryid,Down.DownEntry) is not null and PPBom.FMOENTRYID in ({0}) ", MoEntryIds);

                    DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(this.Context, sql);
                    foreach (DynamicObject d in Dt)
                    {
                        Data.Add(d);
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
                if (FmaterialNo!="")
                {
                    where += string.Format("and Material.fnumber='{0}' ", FmaterialNo);
                }
                if (StartLot!="")
                { 
                    where += string.Format(" and MOE.FLOT_TEXT>='{0}' ",  StartLot);
                }
                if (EndLot != "")
                {
                    where += string.Format(" and  MOE.FLOT_TEXT<='{0}' ",  EndLot);
                }
                string sql = @"/*dialect*/select MOE.fentryid FROWID,0 FPARENTROWID,Mo.FDATE,Mo.FBILLNO FMONo,Material.FNUMBER FMaterialNo,
									MaterialL.FNAME FMaterialName,MaterialL.FSPECIFICATION,MOE.FLOT_TEXT ,FQTY FQTY 
                                    from T_PRD_MO Mo
                                    left join T_PRD_MOENTRY MOE on MO.FID=MOE.FID
                                    left join T_BD_MATERIAL Material on MOE.FMATERIALID=Material.FMATERIALID
                                    left join T_BD_MATERIAL_L MaterialL on Material.FMATERIALID=MaterialL.FMATERIALID
                                    where 1=1 " + where;

                DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(this.Context, sql);
                return Dt;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
    }
}
