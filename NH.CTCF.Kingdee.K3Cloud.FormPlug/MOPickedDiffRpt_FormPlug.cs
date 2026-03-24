using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Kingdee.BOS.Core.Bill.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Metadata.EntityElement;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.Report.PlugIn;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Core.Report.PlugIn.Args;
using Kingdee.BOS.Core.Report;
using Kingdee.BOS.Core.Bill;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.List;
using Kingdee.BOS.Core.Enums;
using Kingdee.BOS.Util;
using System.ComponentModel;

namespace NH.CTCF.Kingdee.K3Cloud.FormPlug
{
    /// <summary>
    /// 创建人：陈同宝
     /// 创建时间:2022-5-7 
    /// </summary>
    [Description("生产领料差异汇总表打开用料清单列表")]
    [HotUpdate]
    public class MOPickedDiffRpt_FormPlug : AbstractSysReportPlugIn
    {
        //单元格,双击事件
        public override void CellDbClick(CellEventArgs Args)
        {
            base.CellDbClick(Args);
            int rowIndex = Args.CellRowIndex;
            //定义一个字段,新建一个listShowParameter实例
            ListShowParameter listShowParameter = new ListShowParameter();
            //FormId你要调用那个单据的列表,通过打开未扩展的销售订单,找到唯一标识
            listShowParameter.FormId = "PRD_PPBOM";
            //IsLookUp弹出的列表界面是否有“返回数据”按钮
            listShowParameter.IsLookUp = false;
            try
            {
                string FBomId1 = ((ISysReportViewService)this.View).GetCurrentRowValue("FBomId1").ToString();
                string FBomEId = ((ISysReportViewService)this.View).GetCurrentRowValue("FBomEId").ToString();
                listShowParameter.ListFilterParameter.Filter = string.Format("t0.Fid='{0}' and t1.Fentryid='{1}'", FBomId1, FBomEId);
            }
            catch
            {
                string FMOBILLNO = ((ISysReportViewService)this.View).GetCurrentRowValue("FMOBILLNO").ToString();
                string FMOENTRYSEQ = ((ISysReportViewService)this.View).GetCurrentRowValue("FMOENTRYSEQ").ToString();
                string FCHITEMID = ((ISysReportViewService)this.View).GetCurrentRowValue("FCHITEMID").ToString();
                listShowParameter.ListFilterParameter.Filter = string.Format("t0.FMOBILLNO='{0}' and t0.FMOENTRYSEQ='{1}' and t1.FMATERIALID='{2}'", FMOBILLNO, FMOENTRYSEQ, FCHITEMID);
            }

            //列表显示类型
            //只显示基本信息
            listShowParameter.ListType = Convert.ToInt32(BOSEnums.Enu_ListType.BaseList);
            //全部显示,默认全部显示
            listShowParameter.ListType = Convert.ToInt32(BOSEnums.Enu_ListType.List);
            //是否显示复选框。默认是true，如果false就是不显示
            listShowParameter.MultiSelect = false;
            //接收返回值
            this.View.ShowForm(listShowParameter);
        }

    }
}
