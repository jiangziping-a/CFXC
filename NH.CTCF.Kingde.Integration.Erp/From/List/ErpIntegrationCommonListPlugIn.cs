using Kingdee.BOS.Core.List.PlugIn;
using Kingdee.BOS.Core.List.PlugIn.Args;
using Kingdee.BOS.Core.Metadata.FieldElement;
using Kingdee.BOS.Util;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NH.CTCF.Kingde.Integration.Erp.Helper;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.From.List
{
    [HotUpdate]
    [Description("集成集团ERP列表公用插件")]
    public class ErpIntegrationCommonListPlugIn : AbstractListPlugIn
    {
        public override void PrepareFilterParameter(FilterArgs e)
        {
            //继承标准的方法
            base.PrepareFilterParameter(e);
            ////当前不包含创建时间
            //if (e.FilterString.IndexOf("FCREATEDATE") < 0)
            //{
            //    var oneYearAgo = DateTime.Now.AddYears(-1).ToString("yyyy-MM-dd hh:mm:ss");
            //    string filter = string.Format("FCREATEDATE >= '{0}'", oneYearAgo);
            //    e.FilterString.JoinFilterString(filter);
            //}
            e.SQLType = 0;
        }

        public override void BeforeGetDataForTempTableAccess(BeforeGetDataForTempTableAccessArgs e)
        {
            base.BeforeGetDataForTempTableAccess(e);
        }
    }
}
