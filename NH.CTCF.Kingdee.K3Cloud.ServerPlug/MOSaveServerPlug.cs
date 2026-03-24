using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingdee.K3Cloud.ServerPlug
{
    /// <summary>
    /// 创建人：陈同宝
    /// 创建时间:2022-05-11
    /// </summary>
    [Description("生产订单保存更新生产用料清单")]
    [HotUpdate]
   public class MOSaveServerPlug : AbstractOperationServicePlugIn
    {
        //OnPreparePropertys 数据加载前，确保需要的属性被加载
        //因为需要读取采购员信息,先必须加载
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            //采购员FPurchaserId
            e.FieldKeys.Add("TreeEntity");
            e.FieldKeys.Add("FBomId"); 

        }
        /// <summary>
        /// 操作开始前功能处理
        /// </summary>
        /// <param name="e"></param>
        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            foreach (DynamicObject billObject in e.DataEntitys)
            {
                if (Convert.ToString(billObject["DocumentStatus"]) == "A" || Convert.ToString(billObject["DocumentStatus"]) != "Z")
                {
                    DynamicObjectCollection TreeEntitys = billObject["TreeEntity"] as DynamicObjectCollection;
                    List<string> sqls = new List<string>();
                    foreach (DynamicObject row in TreeEntitys)
                    {
                        DynamicObject BOM = row["BomId"] as DynamicObject;
                        if (BOM != null)
                        {
                            string F_NH_Version = Convert.ToString(BOM["F_NH_Version"]);
                            string ID = Convert.ToString(billObject["Id"]);
                            string EntryId = Convert.ToString(row["Id"]);
                            string sql = string.Format(@"update  T_PRD_PPBOM set FNH_BOMBB='{0}' where FMoId='{1}' and FMOENTRYID='{2}'", F_NH_Version, ID, EntryId);
                            sqls.Add(sql);
                        }
                    }
                    DBUtils.ExecuteBatch(this.Context, sqls, sqls.Count + 1);
                }
            }
        }
    }
}
