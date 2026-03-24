using Kingdee.BOS;
using Kingdee.BOS.JSON;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NH.CTCF.Kingdee.K3Cloud.Tools;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingdee.K3Cloud.ServerPlug
{
    public class GetOAToken
    {
        private OAFlowConfig config = new OAFlowConfig();
        public string getToken(string IP,string ERPUser, Dictionary<string, string> Heater, Context ctx)
        { 
            string url = IP + "/seeyon/rest/token";
            JSONObject personJson = new JSONObject();
            //personJson.Put("userName", "seeyon");//登录名
            //personJson.Put("password", "91f0e38a-d6aa-4216-9310-24e2fd95cc2c");//登录名
            personJson.Put("userName", config.OAUserName);//登录名
            personJson.Put("password", config.OAPassword);//登录名
            personJson.Put("loginName", ERPUser);//登录名
            string Data = JsonConvert.SerializeObject(personJson);
            LogHelper.SetLog(ctx, "获取Token", "获取Token", "OA接口", "地址：" + url + ",参数："+ Data);
            string Result= HttpPostHelper.doHttpPost(url, Data, Heater);
            JObject obj = Newtonsoft.Json.Linq.JObject.Parse(Result);
            string resMag = obj["id"].ToString();
            return resMag;
        }
    }
}
