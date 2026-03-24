using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Kingdee.BOS.Authentication;
using Newtonsoft.Json;
using Kingdee.BOS.ServiceFacade.KDServiceFx;
using Kingdee.BOS.WebApi.ServicesStub;
using Kingdee.BOS;
using NH.CTCF.Kingdee.K3Cloud.Models;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.Log;
using Kingdee.BOS.ServiceHelper;

namespace NH.CTCF.Kingdee.K3Cloud.Tools
{
    public class LoginHelper
    {
        public static bool LogIn(KDServiceContext context, string DBId, string UserName, string AppId, string AppSecret, ref string Msg, ref Context Ctx)
        {
            bool result = false;
            try
            {

                AuthService Auth = new AuthService(context);
                LoginResult re = Auth.LoginByAppSecret(DBId, UserName, AppId, AppSecret);
                //LoginResult re = Auth.LoginByAppSecret("5f50632403c31c", "徐思强", "213152_T74pxcjH0vm5W80OX15KT+TKRh6cXAst", "4a4e463d39734e0893eaf30c46ef6b88");
                if (re.LoginResultType == LoginResultType.Success || re.LoginResultType == LoginResultType.DealWithForm)
                {
                    Ctx = re.Context;
                    result = true;
                }
                else
                {
                    Msg = JsonConvert.SerializeObject(new Result() { IsSuccess = false, Msg = "授权登陆失败：" + re.Message });
                }
            }
            catch (Exception e)
            {
                Msg = JsonConvert.SerializeObject(new Result() { IsSuccess = false, Msg = "授权登陆验证异常：" + e.Message });
            }
            return result;
        }
        public static bool TripartiteLogIn(KDServiceContext context, string DBId, string UserName, string AppId, string AppSecret, ref string Msg, ref Context Ctx,string json="")
        {
            bool result = false;
            try
            {

                AuthService Auth = new AuthService(context);
                LoginResult re = Auth.LoginByAppSecret(DBId, "administrator", AppId, AppSecret);
                //LoginResult re = Auth.LoginByAppSecret("5f50632403c31c", "徐思强", "213152_T74pxcjH0vm5W80OX15KT+TKRh6cXAst", "4a4e463d39734e0893eaf30c46ef6b88");
                if (re.LoginResultType == LoginResultType.Success || re.LoginResultType == LoginResultType.DealWithForm)
                {
                    if (json!="")
                    {
                        try
                        {
                            LogObject log = new LogObject();
                            log.Environment = OperatingEnvironment.BizOperate;
                            log.OperateName = "API接口";
                            log.ObjectTypeId = "BOM回传接口";  //操作的业务对象ID
                            log.SubSystemId = "BOS"; //子系统Id
                            log.Description = json;
                            LogServiceHelper.WriteLog(re.Context, log);
                        }
                        catch 
                        { }
                    }

                    string ERPUserName = GetERPUserName(re.Context, UserName);
                    LoginResult TriRe = Auth.LoginByAppSecret(DBId, ERPUserName, AppId, AppSecret);
                    //LoginResult re = Auth.LoginByAppSecret("5f50632403c31c", "徐思强", "213152_T74pxcjH0vm5W80OX15KT+TKRh6cXAst", "4a4e463d39734e0893eaf30c46ef6b88");
                    if (TriRe.LoginResultType == LoginResultType.Success || TriRe.LoginResultType == LoginResultType.DealWithForm)
                    {
                        Ctx = TriRe.Context;
                        result = true;
                    }
                    else
                    {
                        Msg = JsonConvert.SerializeObject(new Result() { IsSuccess = false, Msg = UserName+"未找到ERP登录用户：" + re.Message });
                    }
                }
                else
                {
                    Msg = JsonConvert.SerializeObject(new Result() { IsSuccess = false, Msg = "授权登陆失败：" + re.Message });
                }
            }
            catch (Exception e)
            {
                Msg = JsonConvert.SerializeObject(new Result() { IsSuccess = false, Msg = "授权登陆验证异常：" + e.Message });
            }
            return result;
        }
        
        public static string GetOAUserName(Context ctx,string ERPUserId)
        {
            string Sql = string.Format(@"/*dialect*/select FDESCRIPTION from T_SEC_USER_L where fuserid='{0}'", ERPUserId);
            DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(ctx, Sql);
            if (Dt.Count > 0)
            {
                return Convert.ToString(Dt[0]["FDESCRIPTION"]);
            }
            else
            {
                return "";
            }
        }
        public static string GetERPUserName(Context ctx, string OAUserName)
        {
            string Sql = string.Format(@"/*dialect*/select a.FUSERACCOUNT,a.FNAME from T_SEC_USER a 
                                                inner join T_SEC_USER_L b on a.FUSERID=b.FUSERID where b.FDESCRIPTION='{0}'", OAUserName.Replace(" ", ""));
            DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(ctx, Sql);
            if (Dt.Count > 0)
            {
                if (Convert.ToString(Dt[0]["FUSERACCOUNT"]) == "")
                {
                    return Convert.ToString(Dt[0]["FNAME"]);
                }
                else
                {
                    return Convert.ToString(Dt[0]["FUSERACCOUNT"]);
                }
            }
            else
            {
                return "";
            }
        }
    }
}
