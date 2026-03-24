using Kingdee.BOS;
using Kingdee.BOS.Core.Log;
using Kingdee.BOS.ServiceHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NH.CTCF.Kingdee.K3Cloud.Tools
{
   public class LogHelper
    {
        public static void SetLog(Context ctx, string OperateName, string ObjectTypeId, string SubSystemId, string Description)
        {

            LogObject log = new LogObject();
            log.Environment = OperatingEnvironment.BizOperate;
            log.OperateName = OperateName;
            log.ObjectTypeId = ObjectTypeId;  //操作的业务对象ID
            log.SubSystemId = SubSystemId; //子系统Id
            log.Description = Description;
            LogServiceHelper.WriteLog(ctx, log);
        }
    }
}
