using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Open;
using Kingdee.BOS.Orm.DataEntity;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Collections.Generic;
using System;
using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using System.Data;
using Kingdee.BOS.ServiceHelper;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.CertificateService;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using Kingdee.BOS.Util;
using System.ComponentModel;
using Kingdee.BOS.Core.Validation;

namespace RB.CTCF.Kingdee.K3Cloud.Form.certificate
{
    [HotUpdate, Description("凭证推送")]
    public class PushCertificate : AbstractOperationServicePlugIn
    {
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            e.FieldKeys.Add("FACCBOOKORGID");  //核算组织
            e.FieldKeys.Add("FAccountBookID");  //账簿
            e.FieldKeys.Add("FPERIOD");  //期间
            e.FieldKeys.Add("FVOUCHERGROUPNO");  //凭证号
            e.FieldKeys.Add("FDocumentStatus");  //单据状态
            e.FieldKeys.Add("FDate");  //记账日期
            e.FieldKeys.Add("FEXPLANATION");  //摘要
            e.FieldKeys.Add("FCreateDate");  //创建时间
            e.FieldKeys.Add("FDEBIT");  //借方金额
            e.FieldKeys.Add("FCREDIT");  //贷方金额
            e.FieldKeys.Add("FEXCHANGERATE");  //汇率
            e.FieldKeys.Add("FQty");  //数量
            e.FieldKeys.Add("FDetailID");  //数量
            e.FieldKeys.Add("FCURRENCYID");  //币别
            e.FieldKeys.Add("FACCOUNTID");  //科目编码 属性：FITEMDETAILID（核算维度）
            e.FieldKeys.Add("FVOUCHERGROUPID");  //凭证字
            e.FieldKeys.Add("FXINHANID");  //星瀚方ID
            e.FieldKeys.Add("FBUSDATE");  //业务日期
            e.FieldKeys.Add("FATTACHMENTS");  //附件数
            e.FieldKeys.Add("FPrice");  //单价
            e.FieldKeys.Add("FBUSNO");  //业务编号
            e.FieldKeys.Add("FUnitId");  //单位
            e.FieldKeys.Add("F_QOVL_swhbkh");  //商务伙伴客户
            e.FieldKeys.Add("F_QOVL_swhbgys");  //商务伙伴供应商
        }

        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            CertificateService service = new CertificateService();
            DynamicObject[] Bills = e.DataEntitys;
            string msg = string.Empty;
            //获取组织对应关系信息
            string ConfigOrgNumber = CTUtil.GetConfigKey(this.Context, "XingHanOrgNumber").ToString();
            JObject orgMap = JsonConvert.DeserializeObject<JObject>(ConfigOrgNumber);
            //获取帐薄编码对应关系信息
            string CofigAccountBook = CTUtil.GetConfigKey(this.Context, "XingHanAccountBookNumber").ToString();
            JObject AccountBookMap = JsonConvert.DeserializeObject<JObject>(CofigAccountBook);
            //获取维度名称对应关系
            string CredentialDimensionNames = CTUtil.GetConfigKey(this.Context, "CredentialDimensionNames").ToString();
            JObject NamesConfig = JsonConvert.DeserializeObject<JObject>(CredentialDimensionNames);
            //凭证字对应关系
            string VoucherWordMaintenances = CTUtil.GetConfigKey(this.Context, "VoucherWordMaintenance").ToString();
            JObject PpzConfig = JsonConvert.DeserializeObject<JObject>(VoucherWordMaintenances);
            //获取凭证接口
            string ConfigKeyAudit = CTUtil.GetConfigKey(this.Context, "VoucherPushXingHan").ToString();
            XinHanConfigInfo XHConfig = JsonConvert.DeserializeObject<XinHanConfigInfo>(CTUtil.GetConfigKey(this.Context, "XinHanUserInfo").ToString());
            //获取单位编码对应关系
            string UnitKeyConfigSql = CTUtil.GetConfigKey(this.Context, "UnitWordNumbers").ToString();
            JObject UnitConfig = JsonConvert.DeserializeObject<JObject>(UnitKeyConfigSql);

            List<string> sqls = new List<string>();
            List<CertificateInfo> listData = new List<CertificateInfo>();
            //查看热部署是否启用
            LocalLog.WriteLog("凭证", "版本:V1.6", "凭证");
            foreach (var Bill in Bills)
            {
                long billId = Convert.ToInt64(Bill["id"]);
                CertificateInfo data = service.GetJObject(this.Context, Bill, NamesConfig, sqls, PpzConfig, UnitConfig);
                if (data == null)
                {
                    continue;
                }
                if (AccountBookMap.Property(data.booktype_number) != null)
                {
                    data.booktype_number = AccountBookMap[data.booktype_number].ToString();
                }
                else
                {
                    msg = "用户参数配置中：XingHanAccountBookNumber未配置编码为【" + data.booktype_number + "】请维护";
                    sqls.Add(getUpSql(billId, msg, false, string.Empty));
                    continue;
                }
                if (orgMap.Property(data.org_number) != null)
                {
                    data.org_number = orgMap[data.org_number].ToString();
                }
                else
                {
                    msg = "用户参数配置中：XingHanOrgNumber未配置编码为【" + data.org_number + "】请维护";
                    sqls.Add(getUpSql(billId, msg, false, string.Empty));
                    continue;
                }
                listData.Add(data);
                JObject JContent = new JObject();
                JContent.Add("data", JArray.FromObject(listData));
                string ServerUrl = CTUtil.GetCloudUrl(this.Context);
                string AccessToken = CTUtil.GetAccessToken(ServerUrl, XHConfig.AppId, XHConfig.AppSecuret, XHConfig.UserId, this.Context, XHConfig.DBId);
                string PostUrl = ServerUrl + ConfigKeyAudit;
                Dictionary<string, string> Headers = new Dictionary<string, string>();
                Headers.Add("accessToken", AccessToken);
                string PostJson = JsonConvert.SerializeObject(JContent);
                LocalLog.WriteLog("凭证", "请求参数:" + PostJson, "凭证");
                string strResult = WebServicesHelper.Post(PostUrl, PostJson, Headers);
                LocalLog.WriteLog("凭证", "返回数据:" + strResult, "凭证");
                XinHanPZResult Response = JsonConvert.DeserializeObject<XinHanPZResult>(strResult);
                JArray results = Response.result;
                msg = string.Empty;
                try
                {
                    foreach (var result in results)
                    {
                        JObject keys = JObject.Parse(result["keys"].ToString());
                        JArray errors = JArray.Parse(result["errors"].ToString());
                        string id = result["id"].ToString();
                        bool isEr = false;
                        foreach (var error in errors)
                        {
                            msg += error["rowMsg"].ToString();
                            isEr = true;
                        }
                        if (msg.Length > 255) {
                            msg = msg.Substring(0, 252) + "...";
                        }
                        sqls.Add(getUpSql(billId, msg, Convert.ToBoolean(result["billStatus"].ToString())
                            , id));
                        if (isEr) {
                            var ere = new ValidationErrorInfo(
                            
                            "", // 出错的字段Key，可以空
                            
                            Convert.ToString(billId), // 数据包内码，必填，后续操作会据此内码避开此数据包
                            
                            0, // 出错的数据包在全部数据包中的顺序
                            
                            0, // 出错的数据行在全部数据行中的顺序，如果校验基于单据头，此为0
                            
                            "凭证推送星瀚返回失败：", // 错误编码，可以任意设定一个字符，主要用于追查错误来源
                            
                            string.Format("单据编号【{0}】，" + msg, Bill["BillNo"]), // 错误的详细提示信息
                            
                            "单据合法性检查", // 错误的简明提示信息
                            
                            ErrorLevel.FatalError // 错误级别：警告、错误
                            
                            );
                            this.OperationResult.ValidationErrors.Add(ere);
                        }
                    }
                }
                catch (Exception ex) {
                    var ere = new ValidationErrorInfo(

  "", // 出错的字段Key，可以空

  Convert.ToString(billId), // 数据包内码，必填，后续操作会据此内码避开此数据包

  0, // 出错的数据包在全部数据包中的顺序

  0, // 出错的数据行在全部数据行中的顺序，如果校验基于单据头，此为0

  "星瀚返回异常：", // 错误编码，可以任意设定一个字符，主要用于追查错误来源

  string.Format("单据编号【{0}】，" + strResult, Bill["BillNo"]), // 错误的详细提示信息

  "单据合法性检查", // 错误的简明提示信息

  ErrorLevel.FatalError // 错误级别：警告、错误

  );
                    this.OperationResult.ValidationErrors.Add(ere);
                    //throw new Exception("星瀚返回异常：" + strResult);
                }
                listData.Clear();
            }

            if (sqls.Count > 0)
            {
                DBUtils.ExecuteBatch(this.Context, sqls, sqls.Count + 1);
            }
        }
        public static string getUpSql(long id, string msg, bool isSucess, string XingHanId)
        {
            string isOk;
            if (isSucess)
            {
                isOk = "1";
            }
            else
            {
                isOk = "0";
            }
            return string.Format(@"
update T_GL_VOUCHER set FXINGHANID1='{0}',FISPUSHXINHAN='{1}',FCausefailure='{2}',FXIngHanPushDate='{3}' where FVOUCHERID='{4}'",
    XingHanId, isOk, msg, DateTime.Now, id
    );
        }

    }
    public class XinHanPZResult
    {
        /// <summary>
        /// 
        /// </summary>
        //public Data data { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public int failCount { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public string id { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public bool sucessCount { get; set; }
        public JArray result { get; set; }

    }
    public class ConfigHelper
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
            string CloudUrl = ConfigHelper.GetConfigKey(Context, "XingHanCloud").ToString();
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
    }
    public class XinHanResult
    {
        public bool status;
        public string message;
        public string errorCode;
        public string url;

    }
    public class XinHanConfigInfo
    {
        public string AppId;
        public string AppSecuret;
        public string UserId; //星空传入星瀚，默认采用的星瀚用户
        public string DBId;
    }
}
