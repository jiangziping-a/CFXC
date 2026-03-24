using Kingdee.K3.MFG.ENG.Business.PlugIn.DynamicForm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Kingdee.K3.Core.MFG.EntityHelper;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS;
using Kingdee.BOS.Util;
using Kingdee.K3.MFG.App;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Core.Metadata;
using Kingdee.K3.Core.MFG;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using System.ComponentModel;
using Kingdee.BOS.Core.Log;

namespace NH.CTCF.Kingdee.K3Cloud.FormPlug
{
    /// <summary>
    /// 创建人：陈同宝
    /// 创建时间:2022-5-7 
    /// </summary>
    [Description("更新用料清单")]
    [HotUpdate]
    public class BomSynsUpdatePpBom_New : BomSynsUpdatePpBom
    {
        //public List oldPPBOMDatas = new List();//生产用料清单
        //public List oldSubPPBOMDatas = new List();//委外用料清单
        public FormMetadata ppbomMetaData; //生产用料清单
        public FormMetadata subPPBOMMetaData;//委外用料清单
        public override void ButtonClick(ButtonClickEventArgs e)
        {
            bool Yes = false;
            switch (e.Key)
            {
                case "FBTNOK":
                    if (!moDatas.IsEmpty())
                    {
                        try
                        {
                            List<DynamicObject> LstMoDatas = moDatas.Where(s => s.GetDynamicValue<string>("PickMtrlStatus") == "1").ToList();
                            string MoEntryID = "";
                            foreach (DynamicObject row in LstMoDatas)
                            {
                                MoEntryID += "'" + row.GetDynamicValue<string>("MoEntryID") + "',";
                            }
                            if (MoEntryID != "")
                            {
                                LogObject log = new LogObject();
                                log.Environment = OperatingEnvironment.BizOperate;
                                log.OperateName = "更新用料清单版本号";
                                log.ObjectTypeId = "更新用料清单版本号";  //操作的业务对象ID
                                log.SubSystemId = "更新用料清单版本号"; //子系统Id
                                log.Description = MoEntryID;
                                LogServiceHelper.WriteLog(this.Context, log);
                                MoEntryID = MoEntryID.Substring(0, MoEntryID.Length - 1);
                                //通过生产订单，委外订单分录内码获取生产，委外用料清单的数据包
                                string sql1 = string.Format(@"/*dialect*/update T set FNH_BOMBB=Bom.F_NH_Version from  T_PRD_PPBOM T 
                                                        INNER JOIN T_PRD_MOENTRY TT ON T.FMOENTRYID=TT.fentryid
                                                        inner join T_ENG_BOM Bom on tt.FBOMID=Bom.fid
                                                        where TT.fentryid in ({0})", MoEntryID);
                                AppServiceContext.DbUtils.Execute(this.Context, sql1);
                                Yes = true;
                            }
                        }
                        catch (Exception ex)
                        {
                            throw ex;
                        }
                        //DynamicObjectCollection objs1 = AppServiceContext.DbUtils.ExecuteDynamicObject(this.Context, sql1, paramLists1.ToArray());

                        //if (objs1.IsEmpty()) return;
                        //List<object> ppbomIds = objs1.Select(s => s.GetDynamicValue<object>("PPBOMID")).Distinct().ToList();
                        //用料清单的元数据
                        //ppbomMetaData = (FormMetadata)MetaDataServiceHelper.Load(this.Context, MFGFormIdConst.SubSys_PRD.PPBOMBill);
                        //oldPPBOMDatas = BusinessDataServiceHelper.Load(this.Context, ppbomIds.ToArray(), ppbomMetaData.BusinessInfo.GetDynamicObjectType()).ToList();
                    }
                    else
                    {
                        Yes = true;
                    }
                    break;
                default:
                    break;
            }
            if (Yes)
            {
                base.ButtonClick(e);
            }
        }
        
    } 
}