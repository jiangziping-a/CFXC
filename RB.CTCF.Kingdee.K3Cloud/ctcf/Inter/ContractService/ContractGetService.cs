using Kingdee.BOS;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using Newtonsoft.Json.Linq;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.ContractService
{
    public class ContractGetService : DataConversionInter
    {
        private string msg;

        public string Msg { get => msg; set => msg = value; }
        public string getContext(object o)
        {
            return IsCommonHelper.getJsonSerializ(o);
        }

        public JObject GetJObject(Context ctx, DynamicObject table, long fid = 0)
        {
            IList<string> list = new List<string>();
            list.Add("Number");
            string copyMsg = this.Msg;
            this.Msg = IsCommonHelper.DynamicExistsList(table, list, this.Msg);
            if (!copyMsg.EqualsIgnoreCase(this.Msg))
            {
                return null;
            }
            //报文组装
            JObject RouteArg = CTUtil.MakeSynHeadData(ServiceIdConst.CONTRACT_DATA_READ);
            JObject RequestArg = MakeBaseData(ctx,table);
            if (RequestArg.IsNullOrEmptyOrWhiteSpace()) {
                return null;
            }
            JObject Obj = new JObject();
            JObject ServiceArg = new JObject();
            JObject DataArg = new JObject();
            DataArg.Add("Request", RequestArg);
            ServiceArg.Add("Route", RouteArg);
            ServiceArg.Add("Data", DataArg);
            Obj.Add("Service", ServiceArg);
            return Obj;
        }

        public string getMsg()
        {
            return msg;
        }

        public string getWriteBackSqlString(Dictionary<string, string> dic)
        {
            throw new NotImplementedException();
        }

        private JObject MakeBaseData(Context ctx,DynamicObject Bill)
        {
            //字段准备
            string de;
            string matCompany;
            int readStatus;
            DynamicObject OrgDy = new SingleByFieldHelper().ORGRELATByNumber(ctx, ((DynamicObject)Bill["FUSEORGID"])["Number"].ToString());
            if (OrgDy.IsNullOrEmpty())
            {
                this.msg += "暂无查出数采组织对应编码：【" + Convert.ToString((Bill["FUSEORGID"] as DynamicObject)["Number"]) + "】";
                return null;
            }
            matCompany = OrgDy["Number"].ToString();  //数采平台组织编码

            readStatus = 0;
            //设置在配置文件中 CTUtil.getContractInterDate()
            //de = new DateTime(DateTime.Now.Year,DateTime.Now.Month,DateTime.Now.Day-1).ToString("yyyy-MM-dd HH:mm:ss");
            de = DateTime.Now.AddDays(-1).Subtract(new TimeSpan(1, 0, 0, 0)).ToString("yyyy-MM-dd");
            de += " 00:00:00";
            JObject jo= new JObject();
            jo.Add("DateTime", de);
            jo.Add("matCompany", matCompany);
            jo.Add("readStatus", readStatus);
            return jo;
        }
    }

}
