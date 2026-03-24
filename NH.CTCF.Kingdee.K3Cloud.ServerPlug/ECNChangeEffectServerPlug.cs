using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using Kingdee;
using System.ComponentModel;

namespace NH.CTCF.Kingdee.K3Cloud.ServerPlug
{
    /// <summary>
    /// 创建人：陈同宝
    /// 创建时间:2022-05-11
    /// </summary>
    [Description("对BOM进行快照")]
    [HotUpdate]
    public class ECNChangeEffectServerPlug : AbstractOperationServicePlugIn
    {
        BOMBak bomBak = new BOMBak();
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            e.FieldKeys.Add("FBOMVERSION");//将需要应用的字段Key加入 
            e.FieldKeys.Add("F_PAEZ_bbh");
            e.FieldKeys.Add("FChangeOrgId");
            //e.FieldKeys.Add("FTaxPrice");
            //e.FieldKeys.Add("FKHPrice");
            //e.FieldKeys.Add("FEntryTaxRate");
        }
        /// <summary>
        /// 操作开始前功能处理
        /// </summary>
        /// <param name="e"></param>
        public override void BeginOperationTransaction(BeginOperationTransactionArgs e)
        {
            foreach (DynamicObject billObject in e.DataEntitys)
            {
                string Date = DateTime.Now.ToString("yyyyMMddHHmmssfff");
                string OrgId = Convert.ToString(billObject["ChangeOrgId_Id"]);
                List<string> BomIds = new List<string>();
                DynamicObjectCollection TreeEntitys = billObject["TreeEntity"] as DynamicObjectCollection;
                string strBomGroupIds = "";
                foreach (DynamicObject row in TreeEntitys)
                {
                    DynamicObject BomVersion = row["BomVersion"] as DynamicObject;
                    if (BomVersion != null)
                    {
                        strBomGroupIds += "'" + Convert.ToString(BomVersion["GROUP_Id"]) + "',";
                    }
                }
                strBomGroupIds = strBomGroupIds.Substring(0, strBomGroupIds.Length - 1);
                string SelectBomSql = string.Format(@"/*dialect*/select fid from T_ENG_BOM where FGROUP in ({0}) and FUseOrgId='{1}'", strBomGroupIds, OrgId);
                DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(this.Context, SelectBomSql);
                foreach (DynamicObject dr in Dt)
                {
                    string BomId = Convert.ToString(dr["Fid"]);
                    if (!BomIds.Contains(BomId))
                    {
                        BomIds.Add(BomId);
                    }
                }
                bomBak.SetBOMBak(this.Context, BomIds, Date);
            }
        }

        /// <summary>
        /// 操作开始前功能处理
        /// </summary>
        /// <param name="e"></param>
        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            foreach (DynamicObject billObject in e.DataEntitys)
            {
                string OrgId = Convert.ToString(billObject["ChangeOrgId_Id"]);
                DynamicObjectCollection TreeEntitys = billObject["TreeEntity"] as DynamicObjectCollection;
                string strBomGroupIds = "";
                string F_PAEZ_bbh = Convert.ToString(billObject["F_PAEZ_bbh"]);
                foreach (DynamicObject row in TreeEntitys)
                {
                    DynamicObject BomVersion = row["BomVersion"] as DynamicObject;
                    if (BomVersion != null)
                    {
                        strBomGroupIds += "'" + Convert.ToString(BomVersion["GROUP_Id"]) + "',";
                    }
                }
                strBomGroupIds = strBomGroupIds.Substring(0, strBomGroupIds.Length - 1);
                string SelectBomSql = string.Format(@"/*dialect*/select fid from T_ENG_BOM where FGROUP in ({0}) and FUseOrgId='{1}'", strBomGroupIds, OrgId);
                DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(this.Context, SelectBomSql);
                string strBomIds = "";
                foreach (DynamicObject dr in Dt)
                {
                    string BomId = Convert.ToString(dr["Fid"]);
                    strBomIds+="'"+ BomId + "',";
                }
                strBomIds = strBomIds.Substring(0, strBomIds.Length-1);
                string updateSql =string.Format(@"/*dialect*/update a set F_NH_VERSION='{0}' from T_ENG_BOM a where fid in ({1})", F_PAEZ_bbh, strBomIds);
                DBUtils.Execute(this.Context, updateSql);
            }
        }
    }
}
