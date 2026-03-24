using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.BusinessEntity.YunZhiJia;
using Kingdee.BOS.JSON;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.Form;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Data;
using System.IO;
using System.Net;
using System.Text;

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Utils
{
    public class CTUtil
    {
        /// <summary>
        /// 获取DataTable
        /// </summary>
        /// <param name="Context"></param>
        /// <param name="strSql"></param>
        /// <returns></returns>
        public static DataTable GetDataTable(Context Context, string strSql)
        {
            DataSet Ds = DBServiceHelper.ExecuteDataSet(Context, strSql);
            if (Ds.Tables.Count > 0)
            {
                return Ds.Tables[0];
            }
            else
            {
                return null;
            }
        }
        public static object GetSingle(Context Context, string strSql)
        {
            DataTable dt = GetDataTable(Context, strSql);
            if (dt != null && dt.Rows.Count > 0)
            {
                return dt.Rows[0][0];
            }
            else
            {
                return null;
            }
        }
        public static string GetCloudUrl(Context Context)
        {
            string CloudUrl = GetConfigKey(Context, "XingHanCloud").ToString();
            if (CloudUrl.EndsWith("/"))
            {
                CloudUrl = CloudUrl.Substring(0, CloudUrl.Length - 1);
            }
            return CloudUrl;
        }
        public static object GetConfigKey(Context Ctx, string Key)
        {
            string strSQL = string.Format("/*dialect*/SELECT FConfigValue FROM C_Configure WHERE FNUMBER='{0}'", Key);

            object Obj = GetSingle(Ctx, strSQL);
            if (Obj == null)
            {
                return "";
            }
            else
            {
                return GetSingle(Ctx, strSQL);
            }

        }


        /// <summary>
        /// 获取当前用户的账号
        /// </summary>
        /// <param name="ctx"></param>
        /// <returns></returns>
        public static string GetUserAccountByUserId(Context ctx)
        {
            string userAccount = string.Empty;
            string strSQL = string.Format("/*dialect*/Select F_QOVLUSERPINYIN from  T_SEC_USER  WHERE FUserId='{0}'", ctx.UserId);
            try
            {
                var dyc = DBUtils.ExecuteDynamicObject(ctx, strSQL);
                if (dyc != null && dyc.Count > 0)
                {
                    userAccount = dyc[0]["F_QOVLUSERPINYIN"].ToString();

                    if (string.IsNullOrEmpty(userAccount))
                        return string.Empty;
                }
            }
            catch (Exception ex)
            {
                LocalLog.WriteLog("用户：" + ctx.UserName + "获取账号异常", "原因:" + ex.Message, @"星瀚任务\" + "SEC_User");
                LocalLog.WriteLog("用户：" + ctx.UserName + "获取账号异常", "原因:" + strSQL, @"星瀚任务\" + "SEC_User");
                return userAccount;
            }
            return userAccount;
        }
        public static string GetAccessToken(string CloudUrl, string appId, string appSecuret, string user, Context context, string DBId)
        {
            string Token = string.Empty;
             Token = GetAccessTokenFromDB(context,false);
             if (string.IsNullOrWhiteSpace(Token))
            {
                string username = GetUserAccountByUserId(context);
           
                try
                {
                    JObject JContent = new JObject();
                    JContent.Add("client_id", appId);
                    JContent.Add("client_secret", appSecuret);
                    JContent.Add("username", username);
                    JContent.Add("accountId", DBId);
                    JContent.Add("timestamp", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    JContent.Add("nonce", Guid.NewGuid().ToString());
                    JContent.Add("language","zh_CN");
                    string postData = JsonConvert.SerializeObject(JContent);
                    string Json = WebServicesHelper.Post(CloudUrl + "/kapi/oauth2/getToken", postData);
                    XingHanTokenResult AccessToken = JsonConvert.DeserializeObject<XingHanTokenResult>(Json);
                    LocalLog.WriteLog("用户：" + context.UserName, "AccessToken获取状态:" + AccessToken.status, @"星瀚任务\" + "SEC_User");
                    if (AccessToken.status)
                    {
                        var startTime = TimeZone.CurrentTimeZone.ToLocalTime(new DateTime(1970, 1, 1)); // 当地时区
                        var expireTime = startTime.AddTicks(60 * 60 * 1000);
                        //var expireTime = startTime.AddTicks(AccessToken.data.expire_time * 10000);
                        //保存token
                        SetAccessTokenToDB(AccessToken.data.access_token,
                               DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                               expireTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                (1.5 * 60 * 60 * 1000).ToString(), context, false);
                        Token = AccessToken.data.access_token;
                    }
                    else
                    {

                    LocalLog.WriteLog("用户：" + context.UserName, "【"+username+"】获取token失败:" + AccessToken.message, @"星瀚任务\" + "SEC_User");
                    throw new Exception("星瀚接口   用户：" + context.UserName+  "【"+username+"】"+"获取token失败:" + AccessToken.message);
                    }
                    
                }
                catch (Exception ex)
                {
                    LocalLog.WriteLog("用户：" + context.UserName, "获取token异常:" + ex.Message, @"星瀚任务\" + "SEC_User");
                    throw new Exception("星瀚接口   用户：" + context.UserName + "【" + username + "】" + "获取token异常:" + ex.Message);
                return Token;
                }
            }
            else {
                LocalLog.WriteLog("用户：" + context.UserName, "获取结果:" + Token, @"星瀚任务\" + "SEC_User");
            }
            
            return Token;
        }


        public string getHttpToken(Context ctx)
        {
            string sysCode = "ctcf";
            string ak = "jWVP+JR9bhpkc38+4FSn5PjK6gzFurpR/ZygZ1/4EZkHwMzxjUDjXjruC1tssi/8";
            string sk = "ILAxt/4qOmZHsHNG3eguKR2ITULfUkVDuyrgdhhsHc0HwMzxjUDjXjruC1tssi/8";

            string key = IsCommonHelper.MD5Hash(sysCode + ak + sk);  //根据MD5加密
            //获取请求报文
            JObject RouteArg = MakeSynHeadData(ServiceIdConst.TOEKN_GET);
            JObject RequestArg = MakeBaseData(key, sysCode);
            string context = MakeData(RouteArg, RequestArg);
            string response = sendPost(UrlConst.AUTHENTICATETOKEN_URL, context);
            string token = string.Empty;
            if (!response.IsNullOrEmptyOrWhiteSpace())
            {
                //解析返回数据
                JSONObject Array = JsonConvert.DeserializeObject<JSONObject>(response);

                //判断是否请求成功
                if (Array.Count > 0)
                {
                    JObject obj = (JsonConvert.DeserializeObject(Array["Service"].ToString())) as JObject;
                    //获取请求头返回结果
                    JObject routeHead = obj["Route"] as JObject;
                    JObject serHead = routeHead["ServiceResponse"] as JObject;
                    //请求接口是否失败
                    if (serHead["Status"].ToString().ToUpper() == "FAIL")
                    {
                        string msg = serHead["Desc"].ToString();
                    }
                    else
                    {
                        // JObject response = obj["Response"] as JObject;
                        JObject Data = obj["Data"] as JObject;
                        JObject res = Data["Response"] as JObject;
                        token = Convert.ToString(res["value"]);

                        var startTime = TimeZone.CurrentTimeZone.ToLocalTime(new DateTime(1970, 1, 1)); // 当地时区
                        var expireTime = startTime.AddTicks(11 * 60 * 60 * 1000);
                        //var expireTime = TimeZone.CurrentTimeZone.ToLocalTime(new DateTime().AddHours(11));

                        //保存token
                        SetAccessTokenToDB(token,
                                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                                    expireTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                   (11*60*60*1000).ToString(), ctx);

                    }
                }
            }
            return token;
        }

        public static string GetAccessTokenFromDB(Context ctx,bool isOk=true) {
            string strSQL;
            if (isOk)
            {
                strSQL = string.Format("/*dialect*/SELECT FXingHanAccessToken, FXingHanTimestamp FROM T_BD_AccessToken where FID=1");
            }
            else {
                strSQL = string.Format("/*dialect*/SELECT FXingHanAccessToken, FXingHanTimestamp FROM T_BD_AccessToken where FID=2");
            }
            var dyc = DBUtils.ExecuteDynamicObject(ctx, strSQL);
            if (dyc != null && dyc.Count > 0)
            {
                var token = dyc[0]["FXingHanAccessToken"].ToString();
                var expireTime = dyc[0]["FXingHanTimestamp"].ToString();

                if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(expireTime))
                    return string.Empty;

                var currentTimestamp = DateTime.Now - TimeZone.CurrentTimeZone.ToLocalTime(new DateTime(1970, 1, 1));
                if (isOk) {
                    if ((long)currentTimestamp.TotalMilliseconds - 11 * 60 * 60 * 1000 > long.Parse(expireTime)) {
                        return string.Empty;
                    }
                }
                else{
                    if ((long)currentTimestamp.TotalMilliseconds - 1.5 * 60 * 60 * 1000 > long.Parse(expireTime)) {
                        return string.Empty;
                    }

                }

                return token;
            }
            else
            {
                return string.Empty;
            }

        }

        public static void SetAccessTokenToDB(string token, string updateTime, string expireTime, string timestamp, Context ctx,bool isOk = true)
        {
            var fields = new StringBuilder()
                 .AppendFormat("FXingHanAccessToken = '{0}',", token)
                 .AppendFormat("FXingHanExpireTime = '{0}',", expireTime)
                 .AppendFormat("FXingHanUpdateTime = '{0}',", updateTime)
                 .AppendFormat("FXingHanTimestamp = '{0}'", timestamp);

            string strSQL;
            if (isOk)
            {
                strSQL = string.Format("/*dialect*/UPDATE T_BD_AccessToken SET {0} where FID=1", fields);
            }
            else {
                strSQL = string.Format("/*dialect*/UPDATE T_BD_AccessToken SET {0} where FID=2", fields);
            }

            if (DBUtils.Execute(ctx, strSQL) <= 0)
                throw new Exception();
        }

        public static string GetAccessToken(Context context)
        {
            string token = GetAccessTokenFromDB(context);
            if (token.IsNullOrEmptyOrWhiteSpace()) {
                token = new CTUtil().getHttpToken(context);
            }

            return token;


        }



            #region 请求第三方接口信息组装
            /// <summary>
            /// 根据表头信息，表单信息参数返回序列化后参数
            /// </summary>
            /// <param name="RouteArg">请求头信息</param>
            /// <param name="RequestArg">表单信息</param>
            /// <returns>返回请求参数</returns>
            public static string MakeData(JObject RouteArg, JObject RequestArg)
        {
            JObject Obj = new JObject();
            JObject ServiceArg = new JObject();
            JObject DataArg = new JObject();
            DataArg.Add("Request", RequestArg);
            ServiceArg.Add("Route", RouteArg);
            ServiceArg.Add("Data", DataArg);
            Obj.Add("Service", ServiceArg);
            return IsCommonHelper.getJsonSerializ(Obj);
        }
        #endregion

        /// <summary>
        /// 请求头信息组装
        /// </summary>
        /// <returns>返回一个组装好的JObject</returns>
        public static JObject MakeSynHeadData(string serviceId)
        {
            JObject RouteArg = new JObject();
            RouteArg.Add("SerialNO", "4b358849fa-9fdc-96df25ff6583"); //UUID
            //RouteArg.Add("ServiceID", "01001000000020"); //接口服务编号
            RouteArg.Add("ServiceID", serviceId); //接口服务编号
            RouteArg.Add("ServiceTime", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString()); //当前时间戳
            RouteArg.Add("SourceSysID", "01005"); //服务调用系统的编号
            return RouteArg;
        }
        private JObject MakeBaseData(string MD5Key, string sysCode)
        {
            JObject RequestArg = new JObject();
            RequestArg.Add("key", MD5Key);
            RequestArg.Add("sysCode", sysCode);
            return RequestArg;
        }


        private string sendPost(string url, string data)
        {
            string response = string.Empty;
            if (!string.IsNullOrEmpty(data) && !string.IsNullOrEmpty(url))
            { // 创建请求对象
                HttpWebRequest myRequest = (HttpWebRequest)WebRequest.Create(url);
                //数据转成“UTF-8”的字节流
                byte[] buf = System.Text.Encoding.GetEncoding("UTF-8").GetBytes(data);
                //调用方式
                myRequest.Method = "POST";
                myRequest.ContentLength = buf.Length;
                //设置请求报文类型
                myRequest.ContentType = "application/json";
                myRequest.MaximumAutomaticRedirections = 1;
                myRequest.AllowAutoRedirect = true;
                myRequest.MediaType = "application/json";
                //发送请求
                Stream stream = myRequest.GetRequestStream();
                stream.Write(buf, 0, buf.Length);
                //关闭流
                stream.Close();
                HttpWebResponse myResponse = (HttpWebResponse)myRequest.GetResponse();
                //通过响应内容流创建StreamReader对象，因为StreamReader更高级更快
                StreamReader reader = new StreamReader(myResponse.GetResponseStream(), Encoding.UTF8);

                response = reader.ReadToEnd();//利用StreamReader就可以从响应内容从头读到尾
                reader.Close();
                myResponse.Close();

            }
            return response;
        }

        //根据合同号查询数采物料分类编码
        public static string getRhdMaterielNumberByContract(Context ctx,string contractNumber,string purorderOrgId,string mater) {
            string sql = string.Format(@"select a.FCREATEORGID,b.FMATERIALID,b.FMATPLATCODE from T_PUR_PRICELIST a
right join T_PUR_PRICELISTENTRY b
on a.FID = b.FID
where a.FlcontractNumber='{0}'  and b.FMATERIALID='{1}' and a.FCREATEORGID='{2}'", contractNumber,mater,purorderOrgId);
            DynamicObjectCollection purs = DBUtils.ExecuteDynamicObject(ctx, sql);
            if (purs != null && purs.Count > 0) {
                return purs[0]["FMATPLATCODE"].ToString();
            }
            return null;
        }


        //更改参数值
        public static bool setRequestContext(JObject contextJObject,string key,string value) {
            try {
                (((contextJObject["Service"] as JObject)["Data"] as JObject)["Request"] as JObject)[key] = value;
                return true;
            } catch (Exception) {
                return false;
            }
        }  

        //增加参数值
        public static bool addRequestContext(JObject contextJObject,string key,string value) {
            try {
                (((contextJObject["Service"] as JObject)["Data"] as JObject)["Request"] as JObject).Add(key, value);
                return true;
            } catch (Exception) {
                return false;
            }
        }  
        
        //获取参数
        public static string GetRequestContext(JObject contextJObject,string key) {
            try {
                return (((contextJObject["Service"] as JObject)["Data"] as JObject)["Request"] as JObject)[key].ToString();
            } catch (Exception) {
                return null;
            }
        }
    }
}
