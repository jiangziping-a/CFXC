using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Contracts.Report;
using Kingdee.BOS.Core.Enums;
using Kingdee.BOS.Core.Report;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingdee.K3Cloud
{
    /// <summary>
    /// 创建人：陈同宝
    /// 创建时间:2022-5-9
    /// 作用：值更新事件创建成品自编号表单插件
    /// </summary>
    [Description("应付单报表")]
    [HotUpdate]
    public class APReceiveReportPlug : SysReportBaseService
    {

        public List<string> lst = new List<string>();
        string tempTableName = null;
        int FIDENTITYID = 1;
        public override void Initialize()
        {
            this.ReportProperty.IsGroupSummary = true;
        }
        public override ReportHeader GetReportHeaders(IRptParams filter)
        {
            ReportHeader header = new ReportHeader();
            //header.AddChild("FSubName", new LocaleValue("供应商"));
            //header.AddChild("FMaitNo", new LocaleValue("物料编码"));
            //header.AddChild("FMaitName", new LocaleValue("物料名"));
            //header.AddChild("FSPECIFICATION", new LocaleValue("规格型号"));
            //header.AddChild("FUnitName", new LocaleValue("单位"));
            //header.AddChild("FREALQTY", new LocaleValue("数量"));
            //header.AddChild("FCSPrice", new LocaleValue("初始&单价"));
            //header.AddChild("FCSTaxPrice", new LocaleValue("初始&含税单价"));
            //header.AddChild("FCSAmount", new LocaleValue("初始&金额"));
            //header.AddChild("FCSTaxAmount", new LocaleValue("初始&含税金额"));
            //header.AddChild("FInPrice", new LocaleValue("业务&单价"));
            //header.AddChild("FInTaxPrice", new LocaleValue("业务&含税单价"));
            //header.AddChild("FInAmount", new LocaleValue("业务&金额"));
            //header.AddChild("FInTaxAmount", new LocaleValue("业务&含税金额"));
            //header.AddChild("FCSCAmount", new LocaleValue("差额"));
            //header.AddChild("FTAXCAmount", new LocaleValue("含税差额"));
            //header.AddChild("FInNo", new LocaleValue("业务单号"));
            return header;
        }
        /// <summary>
        /// 设置汇总行，只有显示财务信息时才需要汇总
        /// </summary>
        /// <param name="filter"></param>
        /// <returns></returns>
        public override List<SummaryField> GetSummaryColumnInfo(IRptParams filter)
        {

            List<SummaryField> summaryList = new List<SummaryField>();
            summaryList.Add(new SummaryField("FREALQTY", BOSEnums.Enu_SummaryType.SUM));
            summaryList.Add(new SummaryField("FCSAmount", BOSEnums.Enu_SummaryType.SUM));
            summaryList.Add(new SummaryField("FCSTaxAmount", BOSEnums.Enu_SummaryType.SUM));
            summaryList.Add(new SummaryField("FInAmount", BOSEnums.Enu_SummaryType.SUM));
            summaryList.Add(new SummaryField("FInTaxAmount", BOSEnums.Enu_SummaryType.SUM));
            summaryList.Add(new SummaryField("FCSCAmount", BOSEnums.Enu_SummaryType.SUM));
            summaryList.Add(new SummaryField("FTAXCAmount", BOSEnums.Enu_SummaryType.SUM));
            summaryList.Add(new SummaryField("FQty", BOSEnums.Enu_SummaryType.SUM));
            summaryList.Add(new SummaryField("FZGAmount", BOSEnums.Enu_SummaryType.SUM));
            summaryList.Add(new SummaryField("FZGTaxAmount", BOSEnums.Enu_SummaryType.SUM));
             
            return summaryList;
        }
        /// <summary>
        /// 构造取数Sql，取数据填充到临时表：tableName
        /// </summary>
        /// <param name="filter"></param>
        /// <param name="tableName"></param>
        public override void BuilderReportSqlAndTempTable(IRptParams filter, string tableName)
        {
            lst.Clear();
            Random rd = new Random();
            tempTableName = "#t_SalMargin" + rd.Next().ToString();

            /* -----------------------------获取查询条件--------------------------*/
            DynamicObject customFilter = filter.FilterParameter.CustomFilter;
            string startTime = customFilter["FStartTime"] != null ? customFilter["FStartTime"].ToString() : "";
            string endTime = customFilter["FEndTime"] != null ? customFilter["FEndTime"].ToString() : "";
            string InstartTime = customFilter["FInStartTime"] != null ? customFilter["FInStartTime"].ToString() : "";
            string InendTime = customFilter["FInEndTime"] != null ? customFilter["FInEndTime"].ToString() : "";
            //string FCombo= customFilter["FCombo1"] != null ? customFilter["FCombo1"].ToString() : "";
            Boolean FCombo = Convert.ToBoolean(customFilter["FCombo1"]);
            //DynamicObjectCollection Orgs = customFilter["F_OrgIds"] as DynamicObjectCollection;
            DynamicObjectCollection FSupNoObjs = customFilter["FSupNo"] as DynamicObjectCollection;
            DynamicObjectCollection FMaterialNoObjs = customFilter["FMaterialNo"] as DynamicObjectCollection;
            string OrgId = this.Context.CurrentOrganizationInfo.ID.ToString();
            string FSupNos = "";
            string FMaterialNos = "";
            string where = string.Format("where AP.FDocumentStatus='C' and ap.fdate between '{0}' and '{1}' and ap.FPurchaseOrgId='{2}' ", startTime, endTime, OrgId);
            foreach (DynamicObject FSupObj in FSupNoObjs)
            {
                DynamicObject dxFSupObj = FSupObj["FSupNo"] as DynamicObject;
                FSupNos += "'" + Convert.ToString(dxFSupObj["Number"]) + "',";
            }
            foreach (DynamicObject FMaterialNoObj in FMaterialNoObjs)
            {
                DynamicObject dxFMaterialNoObj = FMaterialNoObj["FMaterialNo"] as DynamicObject;
                FMaterialNos += "'" + Convert.ToString(dxFMaterialNoObj["Number"]) + "',";
            }
            if (FSupNos != "")
            {
                FSupNos = FSupNos.Substring(0, FSupNos.Length - 1);
                where += string.Format(" and Sup.fnumber in ({0})", FSupNos);
            }
            if (FMaterialNos != "")
            {
                FMaterialNos = FMaterialNos.Substring(0, FMaterialNos.Length - 1);
                where += string.Format(" and Mait.fnumber in ({0})", FMaterialNos);
            }
            string sql = "";
            if (FCombo)
            {
                #region
                sql = string.Format(@"select ROW_NUMBER() over (order by AP.fdate)FIDENTITYID,APE.fentryid FAPEID,Supl.fname FSubName, Mait.fnumber FMaitNo,MaitL.fname FMaitName,FSPECIFICATION,Un.fname FUnitName,round(APE.FPriceQty,2) FREALQTY,
                            round(PriLst.FPRICE,6) FCSPrice,round(PriLst.FTAXPRICE,6) FCSTaxPrice,round(isnull(PriLst.FPRICE,0)*isnull(APE.FPriceQty,0),2) FCSAmount,round(isnull(PriLst.FTAXPRICE,0)*isnull(APE.FPriceQty,0),2) FCSTaxAmount,
                            round(APE.FPRICE,6) FInPrice,round(APE.FTAXPRICE,6) FInTaxPrice,round(APE.FNOTAXAMOUNTFOR,2) FInAmount,round(APE.FALLAMOUNTFOR,2) FInTaxAmount,                     
                                round(ZG.FPRICE,6) FZGPrice,round(ZG.FTAXPRICE,6) FZGTaxPrice,round(isnull(ZG.FPRICE,0)*isnull(INHE.FREALQTY,0),2) FZGAmount,round(isnull(ZG.FTAXPRICE,0)*isnull(INHE.FREALQTY,0),2) FZGTaxAmount,           
                           round(isnull(APE.FPRICE,0)*isnull(APE.FPriceQty,0)-isnull(PriLst.FPRICE,0)*isnull(APE.FPriceQty,0),2) FCSCAmount,
                            round(isnull(APE.FTAXPRICE,0)*isnull(APE.FPriceQty,0)-isnull(PriLst.FTAXPRICE,0)*isnull(APE.FPriceQty,0),2) FTAXCAmount,
                            AP.fbillno FInNo,INH.fbillno FSOURCEBILLNO,ap.fdate FDate,round(APE.FPriceQty,2)  FQty, INH.fbillno FInBillNo,INH.FDate FInDate
                            from T_AP_PAYABLE AP 
                            left join T_AP_PAYABLEEntry APE on ap.fid=ape.fid
                            left join t_bd_supplier Sup on AP.FSUPPLIERID=Sup.FSUPPLIERID
                            left join t_bd_supplier_L SupL on sup.FSUPPLIERID=SupL.FSUPPLIERID
                            left join t_bd_material Mait on Mait.fmaterialid=APE.fmaterialid
                            left join t_bd_material_l MaitL on Mait.fmaterialid=MaitL.fmaterialid
                            left join t_bd_unit_L Un on APE.FPRICEUNITID=Un.funitid
                            left join NH_t_PriceListEntry PriLst on PriLst.fmaterialid=Mait.fmaterialid 
			                            and ap.fdate between PriLst.FEFFECTIVEDATE and PriLst.FEXPIRYDATE 
                                left join T_AP_PAYABLE_LK APlk on APlk.FENTRYID=APE.FENTRYID and APlk.FSTABLENAME='T_AP_PAYABLEENTRY'
                                left join T_AP_PAYABLEEntry ZG on ZG.fentryid=APlk.FSID
                                left join T_AP_PAYABLE_LK ZGLK on zg.FENTRYID=ZGLK.FENTRYID and ZGLK.FSTABLENAME='T_STK_INSTOCKENTRY' 
                                left join T_STK_INSTOCKENTRY INHE on INHE.FENTRYID=ZGLK.FSID
                                left join T_STK_INSTOCK INH on INHE.FID=INH.FID
                            {0} and  AP.FSETACCOUNTTYPE='3' and FISINIT=0", where);

                #endregion
                #region
                /*select ROW_NUMBER() over (order by AP.fdate)FIDENTITYID,Supl.fname FSubName, Mait.fnumber FMaitNo,MaitL.fname FMaitName,FSPECIFICATION,Un.fname FUnitName,round(APE.FPriceQty,2) FREALQTY,
                                round(PriLst.FPRICE,6) FCSPrice,round(PriLst.FTAXPRICE,6) FCSTaxPrice,round(isnull(PriLst.FPRICE,0)*isnull(APE.FPriceQty,0),2) FCSAmount,round(isnull(PriLst.FTAXPRICE,0)*isnull(APE.FPriceQty,0),2) FCSTaxAmount,
                                round(APE.FPRICE,6) FInPrice,round(APE.FTAXPRICE,6) FInTaxPrice,round(APE.FNOTAXAMOUNTFOR,2) FInAmount,round(APE.FALLAMOUNTFOR,2) FInTaxAmount,            
                                0 FZGPrice,0 FZGTaxPrice,0 FZGAmount,0 FZGTaxAmount,                     
                               round(isnull(APE.FPRICE,0)*isnull(APE.FPriceQty,0)-isnull(PriLst.FPRICE,0)*isnull(APE.FPriceQty,0),2) FCSCAmount,
                                round(isnull(APE.FTAXPRICE,0)*isnull(APE.FPriceQty,0)-isnull(PriLst.FTAXPRICE,0)*isnull(APE.FPriceQty,0),2) FTAXCAmount,
                                AP.fbillno FInNo,'' FSOURCEBILLNO,ap.fdate FDate,round(APE.FPriceQty,2)  FQty, InStock.FInNo FInBillNo,InStock.FInDate FInDate
                                from T_AP_PAYABLE AP 
                                left join T_AP_PAYABLEEntry APE on ap.fid=ape.fid
                                left join t_bd_supplier Sup on AP.FSUPPLIERID=Sup.FSUPPLIERID
                                left join t_bd_supplier_L SupL on sup.FSUPPLIERID=SupL.FSUPPLIERID
                                left join t_bd_material Mait on Mait.fmaterialid=APE.fmaterialid
                                left join t_bd_material_l MaitL on Mait.fmaterialid=MaitL.fmaterialid
                                left join t_bd_unit_L Un on APE.FPRICEUNITID=Un.funitid
                                left join NH_t_PriceListEntry PriLst on PriLst.fmaterialid=Mait.fmaterialid 
                                            and ap.fdate between PriLst.FEFFECTIVEDATE and PriLst.FEXPIRYDATE 
                                left join (select FENTRYID,
                                                FInNo=stuff(
                                                            (select ',' + FInNo from (select distinct APE.FENTRYID,INH.fbillno FInNo,Inh.FDATE FInDate from T_AP_PAYABLEEntry APE
                                                                            left join T_AP_PAYABLE_LK APlk on APlk.FENTRYID=APE.FENTRYID and APlk.FSTABLENAME='T_AP_PAYABLEENTRY'
                                                                            left join T_AP_PAYABLEEntry ZG on ZG.fentryid=APlk.FSID
                                                                            left join T_AP_PAYABLE_LK ZGLK on zg.FENTRYID=ZGLK.FENTRYID and ZGLK.FSTABLENAME='T_STK_INSTOCKENTRY' 
                                                                            left join T_STK_INSTOCKENTRY INHE on INHE.FENTRYID=ZGLK.FSID
                                                                            left join T_STK_INSTOCK INH on INHE.FID=INH.FID) a where FENTRYID = A.FENTRYID for xml path('')),
                                                            1,
                                                            1,
                                                            ''
                                                        ),
                                                FInDate=stuff(
                                                            (select ',' + CONVERT(varchar (100), FInDate, 23) from (select distinct APE.FENTRYID,INH.fbillno FInNo,Inh.FDATE FInDate from T_AP_PAYABLEEntry APE
                                                                            left join T_AP_PAYABLE_LK APlk on APlk.FENTRYID=APE.FENTRYID and APlk.FSTABLENAME='T_AP_PAYABLEENTRY'
                                                                            left join T_AP_PAYABLEEntry ZG on ZG.fentryid=APlk.FSID
                                                                            left join T_AP_PAYABLE_LK ZGLK on zg.FENTRYID=ZGLK.FENTRYID and ZGLK.FSTABLENAME='T_STK_INSTOCKENTRY' 
                                                                            left join T_STK_INSTOCKENTRY INHE on INHE.FENTRYID=ZGLK.FSID
                                                                            left join T_STK_INSTOCK INH on INHE.FID=INH.FID) a where FENTRYID = A.FENTRYID for xml path('')),
                                                            1,
                                                            1,
                                                            ''
                                                        )
                                                 from (select distinct  APE.FENTRYID,INH.fbillno FInNo,Inh.FDATE FInDate from T_AP_PAYABLEEntry APE
                                                                            left join T_AP_PAYABLE_LK APlk on APlk.FENTRYID=APE.FENTRYID and APlk.FSTABLENAME='T_AP_PAYABLEENTRY'
                                                                            left join T_AP_PAYABLEEntry ZG on ZG.fentryid=APlk.FSID
                                                                            left join T_AP_PAYABLE_LK ZGLK on zg.FENTRYID=ZGLK.FENTRYID and ZGLK.FSTABLENAME='T_STK_INSTOCKENTRY' 
                                                                            left join T_STK_INSTOCKENTRY INHE on INHE.FENTRYID=ZGLK.FSID
                                                                            left join T_STK_INSTOCK INH on INHE.FID=INH.FID) a) InStock on InStock.FENTRYID=ape.FENTRYID*/
                #endregion
            }
                else if (!FCombo)
                {
                    if (InstartTime != null && InendTime != null)
                    {
                        where += string.Format(" and INH.fdate between '{0}' and '{1}' ", InstartTime, InendTime);
                    }
                    sql = string.Format(@"select ROW_NUMBER() over (order by AP.fdate)FIDENTITYID,APE.fentryid FAPEID,Supl.fname FSubName, Mait.fnumber FMaitNo,MaitL.fname FMaitName,FSPECIFICATION,Un.fname FUnitName,round(INHE.FREALQTY,2) FREALQTY,
                                round(PriLst.FPRICE,6) FCSPrice,round(PriLst.FTAXPRICE,6) FCSTaxPrice,round(isnull(PriLst.FPRICE,0)*isnull(INHE.FREALQTY,0),2) FCSAmount,round(isnull(PriLst.FTAXPRICE,0)*isnull(INHE.FREALQTY,0),2) FCSTaxAmount,
                                round(APE.FPRICE,6) FInPrice,round(APE.FTAXPRICE,6) FInTaxPrice,round(isnull(APE.FPRICE,0)*isnull(INHE.FREALQTY,0),2) FInAmount,round(isnull(APE.FTAXPRICE,0)*isnull(INHE.FREALQTY,0),2) FInTaxAmount,             
                                round(ZG.FPRICE,6) FZGPrice,round(ZG.FTAXPRICE,6) FZGTaxPrice,round(isnull(ZG.FPRICE,0)*isnull(INHE.FREALQTY,0),2) FZGAmount,round(isnull(ZG.FTAXPRICE,0)*isnull(INHE.FREALQTY,0),2) FZGTaxAmount,                     
                               round(isnull(APE.FPRICE,0)*isnull(INHE.FREALQTY,0)-isnull(PriLst.FPRICE,0)*isnull(INHE.FREALQTY,0),2) FCSCAmount,
                                round(isnull(APE.FTAXPRICE,0)*isnull(INHE.FREALQTY,0)-isnull(PriLst.FTAXPRICE,0)*isnull(INHE.FREALQTY,0),2) FTAXCAmount,
                                AP.fbillno FInNo,INH.fbillno FSOURCEBILLNO,ap.fdate FDate,round(INHE.FREALQTY,2)  FQty, INH.fbillno FInBillNo,INH.FDate FInDate
                                from T_AP_PAYABLE AP 
                                left join T_AP_PAYABLEEntry APE on ap.fid=ape.fid
                                left join t_bd_supplier Sup on AP.FSUPPLIERID=Sup.FSUPPLIERID
                                left join t_bd_supplier_L SupL on sup.FSUPPLIERID=SupL.FSUPPLIERID
                                left join t_bd_material Mait on Mait.fmaterialid=APE.fmaterialid
                                left join t_bd_material_l MaitL on Mait.fmaterialid=MaitL.fmaterialid
                                left join t_bd_unit_L Un on APE.FPRICEUNITID=Un.funitid
                                left join NH_t_PriceListEntry PriLst on PriLst.fmaterialid=Mait.fmaterialid 
                                            and ap.fdate between PriLst.FEFFECTIVEDATE and PriLst.FEXPIRYDATE 
                                left join T_AP_PAYABLE_LK APlk on APlk.FENTRYID=APE.FENTRYID and APlk.FSTABLENAME='T_AP_PAYABLEENTRY'
                                left join T_AP_PAYABLEEntry ZG on ZG.fentryid=APlk.FSID
                                left join T_AP_PAYABLE_LK ZGLK on zg.FENTRYID=ZGLK.FENTRYID and ZGLK.FSTABLENAME='T_STK_INSTOCKENTRY' 
                                left join T_STK_INSTOCKENTRY INHE on INHE.FENTRYID=ZGLK.FSID
                                left join T_STK_INSTOCK INH on INHE.FID=INH.FID
                                {0} and  AP.FSETACCOUNTTYPE='3' and FISINIT=0", where);
                }


                string createSql = @"create table  " + tempTableName +
                                               @" (
                                                    FIDENTITYID int , 
                                                    FAPEID varchar(20), 
                                                    FSubName varchar(400), 
                                                    FMaitNo varchar(400), 
                                                    FMaitName varchar(400), 
                                                    FSPECIFICATION varchar(400), 
                                                    FUnitName varchar(400), 
                                                    FREALQTY Decimal(18,6),
                                                    FCSPrice Decimal(18,6),
                                                    FCSTaxPrice Decimal(18,6),
                                                    FCSAmount Decimal(18,6),
                                                    FCSTaxAmount Decimal(18,6),
                                                    FInPrice Decimal(18,6),
                                                    FInTaxPrice Decimal(18,6),
                                                    FInAmount Decimal(18,6),
                                                    FInTaxAmount Decimal(18,6),
                                                    FZGPrice Decimal(18,6),
                                                    FZGTaxPrice Decimal(18,6), 
                                                    FZGAmount Decimal(18,6),
                                                    FZGTaxAmount Decimal(18,6), 
                                                    FCSCAmount Decimal(18,6),
                                                    FTAXCAmount Decimal(18,6),
                                                    FInNo varchar(400), 
                                                    FSOURCEBILLNO varchar(400),
                                                    FDate varchar(400),
                                                    FQty Decimal(18,6),
                                                    FInBillNo varchar(400) , 
                                                    FInDate varchar(400)
                                                );";
                lst.Add(createSql);
                DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(this.Context, sql);
                foreach (DynamicObject row in Dt)
                {
                    string s = "insert into " + tempTableName + " ({0}) values ({1})";
                    string FileKey = "";
                    string Value = "";
                    foreach (var file in row.DynamicObjectType.Properties)
                    {
                        FileKey += file.Name + ",";
                        switch (file.PropertyType.Name)
                        {
                            case "Int64":
                            case "Int32":
                            case "Int16":
                            case "Decimal":
                                Value += row[file.Name] + ",";
                                break;
                            default:
                                Value += "'" + row[file.Name] + "',";
                                break;

                        }
                    }
                    if (FileKey.Length > 0)
                    {
                        FileKey = FileKey.Substring(0, FileKey.Length - 1);
                    }
                    if (Value.Length > 0)
                    {
                        Value = Value.Substring(0, Value.Length - 1);
                    }
                    string insertSql = string.Format(s, FileKey, Value);
                    lst.Add(insertSql);

                }
                /*--------------------------获取进销存数据信息-----------------------*/

                //             sql = @"insert into " + tempTableName + @" (FIDENTITYID, FSubName ,  FMaitNo, FMaitName, FSPECIFICATION , FUnitName,FREALQTY,FCSPrice ,FCSTaxPrice,FCSAmount,
                //                                                FCSTaxAmount,FInPrice, FInTaxPrice , FInAmount, FInTaxAmount,FCSCAmount,FTAXCAmount ,FInNo))  values (" + sql + ")";
                //             lst.Add(sql);
                lst.Add(@"select *  into " + tableName + " from  " + tempTableName);
            DBUtils.ExecuteBatch(this.Context, lst, lst.Count + 1);
        }
    }
}
