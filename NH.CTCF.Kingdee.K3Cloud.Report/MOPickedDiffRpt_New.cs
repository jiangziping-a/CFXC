using Kingdee.BOS;
using Kingdee.BOS.App;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Contracts;
using Kingdee.BOS.Core.Enums;
using Kingdee.BOS.Core.Report;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using Kingdee.K3.MFG.PRD.App.ReportPlugIn.MOPickMtrl;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingdee.K3Cloud.Report
{
    /// <summary>
 /// 创建人：陈同宝
 /// 创建时间:2022-5-7 
 /// </summary>
    [Description("生产领料差异汇总表")]
    [HotUpdate]
    public class MOPickedDiffRpt_New: MOPickedDiffRpt
    {

        private string[] customRptTempTableNames;

        public override void Initialize()
        {
            this.ReportProperty.IsGroupSummary = true;
        }
        public override ReportHeader GetReportHeaders(IRptParams filter)
        {
            ReportHeader header =new ReportHeader();

            header.AddChild("FPLANSTARTDATE", new LocaleValue("计划开工日期"), SqlStorageType.SqlSysname,true);
            header.AddChild("FPLANFINISHDATE", new LocaleValue("计划完工日期"), SqlStorageType.SqlSysname, true);

            header.AddChild("FSTARTDATE", new LocaleValue("实际开工日期"), SqlStorageType.SqlSysname, true);
            header.AddChild("FFINISHDATE", new LocaleValue("实际完工日期"), SqlStorageType.SqlSysname, true);

            header.AddChild("FMOBILLNO", new LocaleValue("生产订单编号"), SqlStorageType.SqlSysname, true);
            header.AddChild("FMOENTRYSEQ", new LocaleValue("生产订单行号"), SqlStorageType.SqlSysname, true);

            header.AddChild("FMNo", new LocaleValue("产品编码"), SqlStorageType.SqlSysname, true);
            header.AddChild("FMATERIALNAME", new LocaleValue("产品名称"), SqlStorageType.SqlSysname, true);
            header.AddChild("FMATERIALMODEL", new LocaleValue("产品规格型号"), SqlStorageType.SqlSysname, true);
            header.AddChild("FPRODUCTTYPENAME", new LocaleValue("产品类型"), SqlStorageType.SqlSysname, true);
            header.AddChild("FMTONO", new LocaleValue("产品计划跟踪号"), SqlStorageType.SqlSysname, false);
            header.AddChild("FPRDAUXPROP", new LocaleValue("产品辅助属性"), SqlStorageType.SqlSysname, false);

            header.AddChild("FNH_BOMBB", new LocaleValue("版本号"), SqlStorageType.SqlSysname, true);
            header.AddChild("F_QOVL_FLOT_text", new LocaleValue("产品批号"), SqlStorageType.SqlSysname, true);
            header.AddChild("FLot", new LocaleValue("批号"), SqlStorageType.SqlSysname, true);
            header.AddChild("FBomNo", new LocaleValue("用料清单号"), SqlStorageType.SqlSysname, true);
            header.AddChild("FBomSeq", new LocaleValue("用料清单行号"), SqlStorageType.SqlSysname, true);

            header.AddChild("FOrgName", new LocaleValue("发料组织"), SqlStorageType.SqlSysname, false);
            header.AddChild("FMatNo", new LocaleValue("物料编码"), SqlStorageType.SqlSysname, true);
            header.AddChild("FCHITEMNAME", new LocaleValue("物料名称"), SqlStorageType.SqlSysname, true);
            header.AddChild("FCHITEMMODEL", new LocaleValue("物料规格型号"), SqlStorageType.SqlSysname, true);

            header.AddChild("FBOMID", new LocaleValue("BOM版本"), SqlStorageType.SqlSysname, false);
            header.AddChild("FNEEDPICKQTY", new LocaleValue("应领数量"), SqlStorageType.SqlDecimal, true);
            header.AddChild("FPickedQty1", new LocaleValue("领料数量"), SqlStorageType.SqlDecimal, true);
            string sql = @"/*dialect*/select 'F'+Ass.fnumber as AssNo,AssL.fdatavalue,FYesJS
                            from T_BAS_ASSISTANTDATAENTRY Ass
                            left join T_BAS_ASSISTANTDATAENTRY_L AssL on Ass.fentryid=AssL.fentryid
                            left join T_BAS_ASSISTANTDATA AssGroup on Ass.fid=AssGroup.fid 
                            where AssGroup.fnumber='scbl' ";
            DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(this.Context, sql);
            foreach (DynamicObject dr in Dt)
            {
                header.AddChild(Convert.ToString(dr["AssNo"]), new LocaleValue(Convert.ToString(dr["fdatavalue"])), SqlStorageType.SqlDecimal, true);
            }
            header.AddChild("FSCTL", new LocaleValue("生产退料数"), SqlStorageType.SqlDecimal, true);
            header.AddChild("FJRCYLL", new LocaleValue("计入差异领料数量"), SqlStorageType.SqlDecimal, true);
            header.AddChild("FBLCY", new LocaleValue("差异数"), SqlStorageType.SqlDecimal, true);
            header.AddChild("FJRCYSL", new LocaleValue("差异数量"), SqlStorageType.SqlDecimal, false);

            



            header.AddChild("FPICKEDQTY", new LocaleValue("整体已领数"), SqlStorageType.SqlDecimal, true);
            header.AddChild("FPICKEDDIFFQTY", new LocaleValue("整体领料差异数"), SqlStorageType.SqlDecimal, true);
            header.AddChild("FPRCDEFECTRETURNQTY", new LocaleValue("作业不良退料数量"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FINCDefectReturnQty", new LocaleValue("来料不良退料数量"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FReStkQty", new LocaleValue("退库数量"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FBACKFLUSH", new LocaleValue("倒冲时机"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FAUXPROP", new LocaleValue("辅助属性"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FNEEDBACKFLUSHQTY", new LocaleValue("应倒冲数量"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FBACKFLUSHEDQTY", new LocaleValue("已倒冲数量"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FBACKFLUSHEDDIFFQTY", new LocaleValue("倒冲差异数"), SqlStorageType.SqlDecimal, false);

            header.AddChild("FWORKSHOP", new LocaleValue("生产车间"), SqlStorageType.SqlDecimal, false);
             
            header.AddChild("FBomId1", new LocaleValue("用料清单内码"), SqlStorageType.SqlSysname, false);
            header.AddChild("FBomEId", new LocaleValue("用料清单行内码"), SqlStorageType.SqlSysname, false);

            header.AddChild("FPLANQTY", new LocaleValue("计划生产数量"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FRPTQTY", new LocaleValue("汇报数量"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FSTOCKINQUAQTY", new LocaleValue("合格品入库数量"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FSTOCKINFAILQTY", new LocaleValue("不合格品入库数量"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FSTOCKINREMADEQTY", new LocaleValue("返工品入库数量"), SqlStorageType.SqlDecimal, false);
            header.AddChild("FStockInScrapQty", new LocaleValue("报废品入库数量"), SqlStorageType.SqlDecimal, false); 

            return header;
        }
        /// <summary>
        /// 设置汇总行，只有显示财务信息时才需要汇总
        /// </summary>
        /// <param name="filter"></param>
        /// <returns></returns>
        public override List<SummaryField> GetSummaryColumnInfo(IRptParams filter)
        {

            DynamicObject customFilter = filter.FilterParameter.CustomFilter;
            bool State =Convert.ToBoolean( customFilter["FState"]);
            List<SummaryField> summaryList = new List<SummaryField>();
            string sql = @"/*dialect*/select 'F'+Ass.fnumber as AssNo,AssL.fdatavalue,FYesJS
                            from T_BAS_ASSISTANTDATAENTRY Ass
                            left join T_BAS_ASSISTANTDATAENTRY_L AssL on Ass.fentryid=AssL.fentryid
                            left join T_BAS_ASSISTANTDATA AssGroup on Ass.fid=AssGroup.fid 
                            where AssGroup.fnumber='scbl' ";
            DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(this.Context, sql);

            if (State)
            {
                foreach (DynamicObject dr in Dt)
                {
                    summaryList.Add(new SummaryField(Convert.ToString(dr["AssNo"]), BOSEnums.Enu_SummaryType.SUM));
                }
                summaryList.Add(new SummaryField("FPickedQty1", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FBLCY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FNEEDPICKQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FPICKEDQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FPICKEDDIFFQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FNEEDBACKFLUSHQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FBACKFLUSHEDQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FBACKFLUSHEDDIFFQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FReStkQty", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FJRCYLL", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FPRCDEFECTRETURNQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FINCDefectReturnQty", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FSCTL", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FJRCYSL", BOSEnums.Enu_SummaryType.SUM));

                summaryList.Add(new SummaryField("FPLANQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FRPTQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FSTOCKINQUAQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FSTOCKINFAILQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FSTOCKINREMADEQTY", BOSEnums.Enu_SummaryType.SUM));
                summaryList.Add(new SummaryField("FStockInScrapQty", BOSEnums.Enu_SummaryType.SUM));
            }
            else
            { 
                foreach (DynamicObject dr in Dt)
                {
                    summaryList.Add(new SummaryField(Convert.ToString(dr["AssNo"]), BOSEnums.Enu_SummaryType.AVERAGE));
                }
                summaryList.Add(new SummaryField("FPickedQty1", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FBLCY", BOSEnums.Enu_SummaryType.AVERAGE));

                summaryList.Add(new SummaryField("FNEEDPICKQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FPICKEDQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FPICKEDDIFFQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FNEEDBACKFLUSHQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FBACKFLUSHEDQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FBACKFLUSHEDDIFFQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FReStkQty", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FJRCYLL", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FPRCDEFECTRETURNQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FINCDefectReturnQty", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FSCTL", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FJRCYSL", BOSEnums.Enu_SummaryType.AVERAGE));

                summaryList.Add(new SummaryField("FPLANQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FRPTQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FSTOCKINQUAQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FSTOCKINFAILQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FSTOCKINREMADEQTY", BOSEnums.Enu_SummaryType.AVERAGE));
                summaryList.Add(new SummaryField("FStockInScrapQty", BOSEnums.Enu_SummaryType.AVERAGE));
            }
               
            return summaryList;
        }
        public override void BuilderReportSqlAndTempTable(IRptParams filter, string tableName)
        {
            IDBService dbservice = ServiceHelper.GetService<IDBService>();
            customRptTempTableNames = dbservice.CreateTemporaryTableName(this.Context, 1);
            string strTable = customRptTempTableNames[0];
            base.BuilderReportSqlAndTempTable(filter, strTable);
            string sql = @"/*dialect*/select 'F'+Ass.fnumber as AssNo,AssL.fdatavalue,FYesJS
                            from T_BAS_ASSISTANTDATAENTRY Ass
                            left join T_BAS_ASSISTANTDATAENTRY_L AssL on Ass.fentryid=AssL.fentryid
                            left join T_BAS_ASSISTANTDATA AssGroup on Ass.fid=AssGroup.fid 
                            where AssGroup.fnumber='scbl' ";
            DynamicObjectCollection Dt= DBUtils.ExecuteDynamicObject(this.Context, sql);
            string Title = "";
            string SumBL = "(";
            foreach (DynamicObject dr in Dt)
            {
                Title += dr["AssNo"]+",";
                if (Convert.ToString(dr["FYesJS"])=="1")
                {
                    SumBL +="isnull("+ dr["AssNo"]+",0)+";
                }
            }
            Title = Title.Substring(0,Title.Length-1);
            SumBL += "0)";


            StringBuilder sb = new StringBuilder();
            string strsql = @"/*dialect*/
select *  into {0} from (
select a.*,max(rownumber1) over(partition by a.fidentityid) as maxrownumber1 from(
select *,
ROW_NUMBER() over(partition by a.FPPBOMENTRYID order by a.fidentityid) as rownumber,
ROW_NUMBER() over(partition by a.fidentityid order by a.FPPBOMENTRYID) as rownumber1
from (
                    select distinct t1.*,Bom.*,isnull(t1.FNEEDPICKQTY,0)-isnull(Bom.FPickedQty1,0)-" + SumBL + @"+(isnull(Bom.FGoodReturnQty,0)+isnull(Bom.FPRCDEFECTRETURNQTY,0)+isnull(Bom.FINCDefectReturnQty,0)) as FBLCY,deptl.fname FWORKSHOP,mat.fnumber FMatNo,orgl.fname FOrgName,mat1.fnumber FMNo,ISNULL(FLLACTUALQTY,0)+" + SumBL + @" AS FJRCYLL, 
                   isnull(Bom.FGoodReturnQty,0)+isnull(Bom.FPRCDEFECTRETURNQTY,0)+isnull(Bom.FINCDefectReturnQty,0) FSCTL, isnull(t1.FNEEDPICKQTY,0)-(ISNULL(FLLACTUALQTY,0)+" + SumBL + @")+(isnull(Bom.FGoodReturnQty,0)+isnull(Bom.FPRCDEFECTRETURNQTY,0)+isnull(Bom.FINCDefectReturnQty,0)) as FJRCYSL
                    from {1} t1    
                    left join T_BD_DEPARTMENT_L deptl on t1.FWORKSHOPID=deptl.FDEPTID  and deptl.FLOCALEID=2052
                    left join T_BD_MATERIAL mat on mat.FMATERIALID=t1.FCHITEMID
                    left join T_ORG_ORGANIZATIONS_l orgl on t1.FSUPPLYORGID=orgl.FORGID and orgl.FLOCALEID=2052
                    left join T_BD_MATERIAL mat1 on mat1.FMATERIALID=t1.FMATERIALID
                    left join (select Bom.FMOBILLNO as FMOBILLNO1,Bom.FMOENTRYSEQ as FMOENTRYSEQ1,BomE.FMATERIALID as FMATERIALID1,Bom.fbillno FBomNo,BomE.fseq FBomSeq,Bom.fid FBomId1,
                                BomE.fentryid FBomEId,BomC.FLOT_Text FLot,Mo.FSTARTDATE,Mo.FFINISHDATE AS FFINISHDATE1 ,Bom.FNH_BOMBB,BomE.FMUSTQTY,BomQ.FPickedQty as FPickedQty1,BL.*,BomQ.FINCDefectReturnQty,BomQ.FPRCDEFECTRETURNQTY,LL.FLLACTUALQTY,BomQ.FGoodReturnQty,F_QOVL_FLOT_text
                                from T_PRD_PPBOM Bom
                                left join T_PRD_PPBOMENTRY BomE on Bom.fid=BomE.fid
                                left join T_PRD_PPBOMENTRY_C BomC on BomE.fentryid=BomC.fentryid
                                left join T_PRD_PPBOMENTRY_Q BomQ on BomE.fentryid=BomQ.fentryid 
                                left join (select Mo.fbillno,MoE.fseq,FSTARTDATE,FFINISHDATE 
                                            from T_PRD_MO Mo 
                                            left join T_PRD_MOENTRY MoE on Mo.fid=MoE.fid
                                            left join T_PRD_MOENTRY_A MoA on MoE.fentryid=MoA.fentryid) Mo on Mo.fbillno=Bom.FMOBILLNO and Mo.fseq=Bom.FMOENTRYSEQ
                                LEFT JOIN (select FPPBOMENTRYID,sum(FACTUALQTY) FLLACTUALQTY from T_PRD_PICKMTRLDATA GROUP BY FPPBOMENTRYID) LL ON LL.FPPBOMENTRYID=BomE.FENTRYID
                                left join (SELECT  *FROM    ( select 'F'+Ass.fnumber+'' as AssNo, FeeQ.FACTUALQTY,FPPBOMENTRYID
	                                            from T_PRD_FEEDMTRL Fee
	                                            left join T_PRD_FEEDMTRLDATA FeeE on Fee.fid=FeeE.fid
	                                            left join T_PRD_FEEDMTRLDATA_Q FeeQ on FeeE.fentryid=FeeQ.fentryid
	                                            left join T_BAS_ASSISTANTDATAENTRY Ass on Fee.F_PAEZ_BLLX=Ass.fentryid
	                                            where Ass.fnumber is not null
		                                            ) AS SourceTable PIVOT  ( sum(FACTUALQTY) FOR AssNo 
		                                            IN (" + Title + ") ) T) BL on BL.FPPBOMENTRYID=BomE.fentryid) Bom on Bom.FMOBILLNO1=t1.FMOBILLNO and BOM.FMOENTRYSEQ1=t1.FMOENTRYSEQ and Bom.FMATERIALID1=t1.FCHITEMID and Bom.FMUSTQTY=t1.FNEEDPICKQTY) " +
                                                    "a) a ) a where a.rownumber=rownumber1 or rownumber>maxrownumber1";

            sb.AppendFormat(strsql, tableName, strTable);
            LocalLog.WriteLog("生产领料差异汇总表：", "查询表单tableName：" + tableName, @"生产领料差异汇总表\");
            LocalLog.WriteLog("生产领料差异汇总表：", "查询表单strTable：" + strTable, @"生产领料差异汇总表\");
            LocalLog.WriteLog("生产领料差异汇总表：", "strsql：" + strsql, @"生产领料差异汇总表\");
            DBUtils.Execute(this.Context, sb.ToString());
        }
        public override void CloseReport()
        {
            if (customRptTempTableNames!=null)
            {
                if (customRptTempTableNames.Length <= 0)
                {
                    return;
                }
                IDBService dbservice = ServiceHelper.GetService<IDBService>();
                dbservice.DeleteTemporaryTableName(this.Context, customRptTempTableNames);
                base.CloseReport();
            }
        }
    }
}
