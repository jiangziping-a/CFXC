using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NH.CTCF.Kingdee.K3Cloud.Models
{
    public class OAParms
    {
        public string ErpId;//单据主键ID  
        public string OaNo;//OA单据编码
        public string Remark;//备注
    }
    public class GetParms
    {
        public bool FReturnType;
        public string FBillId;
        public string FBillType;
        public string FLoginNo;
        public List<FReserved> FReserved1;
        public string FReserved2;
        public string FReserved3;
    }
    public class FReserved
    {
        public string content;
        public string createName;
        public string createDate;

    }
    public class TDData
    {
        public List<string> billds;//单据内码
        public List<string> tempIds ;//套打模板标识
        public string FormId;
        public string FileName;
        public string FilePath;
    }
    public class TDBackData
    {
        public bool State;
        public string FilePath;
        public string FileName;
        public string Message;
    }

    public class New_Parms
    {
        public string FLoginNo;
        public List<GetParms> getParms;
    }
}
