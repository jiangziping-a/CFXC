using Kingdee.BOS;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NH.CTCF.Kingde.Integration.Erp.AccessToken;
using NH.CTCF.Kingde.Integration.Erp.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Helper
{
    /// <summary>
    /// 业务公共方法类
    /// </summary>
    public class BizCommonHelper
    {
        /// <summary>
        /// 业务集成参数检查
        /// </summary>
        /// <param name="Context"></param>
        /// <param name="paramKey"></param>
        /// <returns></returns>
        public static string CheckParams(Context ctx, string paramKey, out string paramStrVal)
        {
            string errorMsg = string.Empty;
            object param = KDTypeUtil.GetConfigKey(ctx, paramKey);
            paramStrVal = string.Empty;
            if (param == null)
            {
                errorMsg = string.Format(@"请检查【用户参数设置】中是否存在编码为【{0}】的参数值!", paramKey);
            }
            else
            {
                paramStrVal = param.ToString(); ;
            }
            return errorMsg;
        }
        /// <summary>
        /// 获取token公共方法
        /// </summary>
        /// <param name="ctx"></param>
        /// <returns></returns>
        public static string GetAssessToken(Context ctx)
        {
            string token = string.Empty;
            ErpTokenInfo ErpTokenConfig = JsonConvert.DeserializeObject<ErpTokenInfo>(KDTypeUtil.GetConfigKey(ctx, "ErpTokenParams").ToString());
            if (ErpTokenConfig != null)
            {
                string accessToken = HttpHelper.GetAccessToken(ctx, ErpTokenConfig.AppKey, ErpTokenConfig.appSecret);
                if (!string.IsNullOrEmpty(accessToken))
                {
                    return accessToken;
                }
            }
            return token;
        }
        /// <summary>
        /// 清理不可见字符
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public static string RemoveControlChars(string input)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in input)
            {
                // 保留普通字符及 JSON 中允许的空白（制表、换行、回车）
                if (!char.IsControl(c) || c == '\t' || c == '\n' || c == '\r')
                    sb.Append(c);
            }
            return sb.ToString();
        }
        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="tex"></param>
        /// <param name="sourceBills"></param>
        /// <param name="fromId"></param>
        /// <returns></returns>
        public static DynamicObject[] GetBillData(Context tex, DynamicObject[] sourceBills, string fromId)
        {
            Object[] ids = new object[sourceBills.Length];
            int i = 0;
            long fid = 0;
            foreach (DynamicObject dy in sourceBills)
            {
                //获取fid
                if (dy.Contains("id"))
                {
                    fid = dy["id"] == null ? 0 : long.Parse(dy["id"].ToString());

                }
                else if (dy.Contains("FMATERIALID"))
                {
                    fid = dy["FMATERIALID"] == null ? 0 : long.Parse(dy["FMATERIALID"].ToString());
                }
                ids[i] = fid;
                i++;
            }
            //根据id查询表单信息
            FormMetadata formMeta = MetaDataServiceHelper.Load(tex, fromId) as FormMetadata;
            DynamicObject[] Bills = null;
            Bills = BusinessDataServiceHelper.Load(tex, ids, formMeta.BusinessInfo.GetDynamicObjectType());
            return Bills;
        }
        /// <summary>
        /// 调用集团审核接口
        /// </summary>
        /// <param name="Bills"></param>
        /// <param name="token"></param>
        public static void DoSyncDataAudit(Context ctx, DynamicObject Bills, string token, string fromId)
        {
            DoSyncDataAudit(ctx, Bills, token, fromId, KDTypeUtil.ToString(Bills["Id"]));
        }

        /// <summary>
        /// 调用集团审核接口；<paramref name="auditSrcId"/> 为对方审核定位用主键（分单同步时传集团返回的单据 id）。
        /// </summary>
        public static void DoSyncDataAudit(Context ctx, DynamicObject Bills, string token, string fromId, string auditSrcId)
        {
            string unAuditUrl = KDTypeUtil.GetConfigKey(ctx, "ErpUnAuditUrl").ToString();
            string canclAuditUrl = unAuditUrl.ToString() + "?access_token=" + token;
            string accessToken = GetAssessToken(ctx);
            var fromMapping = KDTypeUtil.GetConfigKey(ctx, "FromTypeMapping").ToString();
            JObject fromMap = JsonConvert.DeserializeObject<JObject>(fromMapping);
            var tableMapping = KDTypeUtil.GetConfigKey(ctx, "TableMapping").ToString();
            JObject tableMap = JsonConvert.DeserializeObject<JObject>(tableMapping);
            var erpKeyMapping = KDTypeUtil.GetConfigKey(ctx, "ErpKeyMapping").ToString();
            JObject erpKeyMap = JsonConvert.DeserializeObject<JObject>(erpKeyMapping);
            Dictionary<string, string> requestParam = new Dictionary<string, string>();
            string tableName = tableMap[fromId].ToString();//表名
            string erpKey = erpKeyMap[fromId].ToString();//集团对应单据主键字段名
            string erpBillType = fromMap[fromId].ToString();//集团对单据类型编码

            string billId = string.IsNullOrWhiteSpace(auditSrcId) ? KDTypeUtil.ToString(Bills["Id"]) : auditSrcId;
            string BILLNO = KDTypeUtil.ToString(Bills["BILLNO"]);

            CancelDto cdto = new CancelDto();
            cdto.data = new CancelData() { srcbilltype = erpBillType, srcid = billId, isaudit = true };

            string cancelStr = JsonConvert.SerializeObject(cdto);
            JCLocalLog.WriteLog(erpBillType, BILLNO + ":调用集团审核接口送报文:" + cancelStr);
            string cancelResponse = string.Empty;
            bool cancelResult = HttpHelper.DoPostApi(canclAuditUrl, requestParam, cancelStr, ref cancelResponse, "application/json");
            JCLocalLog.WriteLog(erpBillType, BILLNO + "调用集团审核接口结果：" + cancelResult + "返回报文:" + cancelResponse);

        }
        public static void DoSyncDataAudit_PRICE(Context ctx, DynamicObject Bills, string token, string fromId)
        {
            string unAuditUrl = KDTypeUtil.GetConfigKey(ctx, "ErpUnAuditUrl").ToString();
            string canclAuditUrl = unAuditUrl.ToString() + "?access_token=" + token;
            string accessToken = GetAssessToken(ctx);
            var fromMapping = KDTypeUtil.GetConfigKey(ctx, "FromTypeMapping").ToString();
            JObject fromMap = JsonConvert.DeserializeObject<JObject>(fromMapping);
            var tableMapping = KDTypeUtil.GetConfigKey(ctx, "TableMapping").ToString();
            JObject tableMap = JsonConvert.DeserializeObject<JObject>(tableMapping);
            var erpKeyMapping = KDTypeUtil.GetConfigKey(ctx, "ErpKeyMapping").ToString();
            JObject erpKeyMap = JsonConvert.DeserializeObject<JObject>(erpKeyMapping);
            Dictionary<string, string> requestParam = new Dictionary<string, string>();
            string tableName = tableMap[fromId].ToString();//表名
            string erpKey = erpKeyMap[fromId].ToString();//集团对应单据主键字段名
            string erpBillType = fromMap[fromId].ToString();//集团对单据类型编码

            string billId = KDTypeUtil.ToString(Bills["Id"]);
            string BILLNO = KDTypeUtil.ToString(Bills["Number"]);

            CancelDto cdto = new CancelDto();
            cdto.data = new CancelData() { srcbilltype = erpBillType, srcid = billId, isaudit = true };

            string cancelStr = JsonConvert.SerializeObject(cdto);
            JCLocalLog.WriteLog(erpBillType, BILLNO + ":调用集团审核接口送报文:" + cancelStr);
            string cancelResponse = string.Empty;
            bool cancelResult = HttpHelper.DoPostApi(canclAuditUrl, requestParam, cancelStr, ref cancelResponse, "application/json");
            JCLocalLog.WriteLog(erpBillType, BILLNO + "调用集团审核接口结果：" + cancelResult + "返回报文:" + cancelResponse);

        }
        /// <summary>
        /// 小数位数处理
        /// </summary>
        /// <param name="value"></param>
        /// <param name="decimals"></param>
        /// <returns></returns>
        public static decimal TruncateDecimal(decimal value, int decimals)
        {
            decimal multiplier = (decimal)Math.Pow(10, decimals);
            return Math.Truncate(value * multiplier) / multiplier;
        }

        /// <summary>
        /// 拼装集团仓库编码：星空对应ERP组织编码_仓库编码（如 C030_CK0001）
        /// </summary>
        public static string BuildErpWarehouseCode(string erpOrgCode, string stockNumber)
        {
            if (string.IsNullOrWhiteSpace(stockNumber))
            {
                return string.Empty;
            }
            if (string.IsNullOrWhiteSpace(erpOrgCode))
            {
                return stockNumber;
            }
            return erpOrgCode + "_" + stockNumber;
        }

        /// <summary>
        /// 解析集团接口通用返回结构：code/message/data.id
        /// </summary>
        /// <param name="responseStr">接口返回字符串(JSON)</param>
        /// <param name="code">返回码</param>
        /// <param name="message">返回消息</param>
        /// <param name="erpCid">data.id</param>
        /// <returns>解析成功(能正确读取到code/message至少其一)；不保证code是否为200</returns>
        public static bool TryParseCommonErpResponse(string responseStr, out string code, out string message, out string erpCid)
        {
            code = string.Empty;
            message = string.Empty;
            erpCid = string.Empty;
            if (string.IsNullOrWhiteSpace(responseStr))
            {
                return false;
            }
            try
            {
                JObject obj = JObject.Parse(responseStr);
                code = obj["code"]?.Value<string>() ?? string.Empty;
                message = ExpandErpResponseMessage(obj["message"]?.Value<string>() ?? string.Empty);
                erpCid = obj["data"]?["code"]?.Value<string>() ?? string.Empty;
                return !string.IsNullOrEmpty(code) || !string.IsNullOrEmpty(message) || !string.IsNullOrEmpty(erpCid);
            }
            catch
            {
                return false;
            }
        }

        public static bool TryParseCommonErpResponse_producation(string responseStr, out string code, out string message, out string erpCid)
        {
            code = string.Empty;
            message = string.Empty;
            erpCid = string.Empty;
            if (string.IsNullOrWhiteSpace(responseStr))
            {
                return false;
            }
            try
            {
                JObject obj = JObject.Parse(responseStr);
                code = obj["code"]?.Value<string>() ?? string.Empty;
                message = obj["message"]?.Value<string>() ?? string.Empty;
                var failCount = obj["data"]?["failCount"]?.Value<string>() ?? string.Empty;
                if (failCount.Equals("1"))
                {
                    message = obj["data"]?["messages"]?[0].Value<string>() ?? string.Empty;
                }
                message = ExpandErpResponseMessage(message);
                erpCid = obj["data"]?["infos"]?[0]["code"].Value<string>() ?? string.Empty;
                return !string.IsNullOrEmpty(code) || !string.IsNullOrEmpty(message) || !string.IsNullOrEmpty(erpCid);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 集团返回 message 为 JSON 数组字符串时，拼接各元素内的 message 字段为可读错误信息。
        /// </summary>
        private static string ExpandErpResponseMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return message ?? string.Empty;
            }
            string trimmed = message.TrimStart();
            if (!trimmed.StartsWith("["))
            {
                return message;
            }
            try
            {
                JArray arr = JArray.Parse(message);
                StringBuilder sb = new StringBuilder();
                foreach (JToken item in arr)
                {
                    if (item.Type != JTokenType.Object)
                    {
                        continue;
                    }
                    string itemMsg = item["message"]?.Value<string>();
                    if (string.IsNullOrWhiteSpace(itemMsg))
                    {
                        continue;
                    }
                    if (sb.Length > 0)
                    {
                        sb.Append("; ");
                    }
                    sb.Append(itemMsg);
                }
                return sb.Length > 0 ? sb.ToString() : message;
            }
            catch
            {
                return message;
            }
        }

        public static bool TryParseCommonErpResponse_contract(string responseStr, out string code, out string message, out string erpCid)
        {
            code = string.Empty;
            message = string.Empty;
            erpCid = string.Empty;
            if (string.IsNullOrWhiteSpace(responseStr))
            {
                return false;
            }
            try
            {
                JObject obj = JObject.Parse(responseStr);
                code = obj["code"]?.Value<string>() ?? string.Empty;
                message = obj["msg"]?.Value<string>() ?? string.Empty;
                string dataStr = obj["data"]?.Value<string>() ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(dataStr))
                {
                    JObject dataObj = JObject.Parse(dataStr);
                    erpCid = dataObj["code"]?.Value<string>() ?? string.Empty;
                }
                else
                {
                    message = "数据同步成功，财务系统未返回对应的合同主键!";
                }
                return !string.IsNullOrEmpty(code) || !string.IsNullOrEmpty(message) || !string.IsNullOrEmpty(erpCid);
            }
            catch
            {
                return false;
            }
        }

    }
}
