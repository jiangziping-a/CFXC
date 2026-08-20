using Kingdee.BOS.App.Core;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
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

namespace NH.CTCF.Kingde.Integration.Erp.Operation
{
    [Description("销售退货同步集团用友操作插件"), HotUpdate]
    public class SalesReturnSyncYouyouOpreationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "销售退货";
        public override void AfterExecuteOperationTransaction(AfterExecuteOperationTransaction e)
        {
            base.AfterExecuteOperationTransaction(e);
            DBService dbService = new DBService();
            string formId = this.BusinessInfo.GetForm().Id;
            #region 同步所需关键参数
            string interfaceUrl = string.Empty;
            string orgMappingStr = KDTypeUtil.GetConfigKey(this.Context, "ErpOrgMapping").ToString();
            string taxMappingStr = KDTypeUtil.GetConfigKey(this.Context, "ErpTaxMapping").ToString();
            string accessToken = string.Empty;
            string unAuditUrl = KDTypeUtil.GetConfigKey(this.Context, "ErpUnAuditUrl").ToString();
            string deleteUrl = KDTypeUtil.GetConfigKey(this.Context, "ErpDelUrl").ToString();
            IList<string> sqlArrary = new List<string>();
            #endregion
            IOperationResult result = new OperationResult();
            #region 定义操作结果公共部分
            this.OperationResult.IsShowMessage = true;
            #endregion
            #region 参数校验
            string errorMsg = string.Empty;
            errorMsg = BizCommonHelper.CheckParams(this.Context, "SalesReturnErpUrl", out interfaceUrl);
            if (!string.IsNullOrEmpty(errorMsg))
            {
                // 兼容可能存在的其它配置Key（如你们后续修正了拼写）
                errorMsg = BizCommonHelper.CheckParams(this.Context, "SalesReturnErpUrl", out interfaceUrl);
            }

            if (!string.IsNullOrEmpty(errorMsg))
            {
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团失败:未配置接口地址," + errorMsg);
                result.OperateResult.Add(new OperateResult()
                {
                    SuccessStatus = false,
                    Message = errorMsg,
                    MessageType = MessageType.Warning,
                    PKValue = 0,
                });
                this.OperationResult.MergeResult(result);
                return;
            }

            accessToken = BizCommonHelper.GetAssessToken(this.Context);
            if (string.IsNullOrEmpty(accessToken))
            {
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团失败:获取token失败!");
                result.OperateResult.Add(new OperateResult()
                {
                    SuccessStatus = false,
                    Message = "同步集团失败:获取token失败!",
                    MessageType = MessageType.Warning,
                    PKValue = 0,
                });
                this.OperationResult.MergeResult(result);
                return;
            }
            #endregion

            JObject orgMap = JsonConvert.DeserializeObject<JObject>(orgMappingStr);
            JObject taxMap = JsonConvert.DeserializeObject<JObject>(taxMappingStr);
            JObject fromMap = JsonConvert.DeserializeObject<JObject>(KDTypeUtil.GetConfigKey(this.Context, "FromTypeMapping").ToString());
            string erpBillType = fromMap[formId].ToString();
            var baseUnitMapping = KDTypeUtil.GetNumMapping(this.Context, "计量单位");
            var CustomerMapping = KDTypeUtil.GetNumMapping(this.Context, "客户");

            DynamicObject[] Bills = BizCommonHelper.GetBillData(this.Context, e.DataEntitys, formId);

            foreach (DynamicObject dy in Bills)
            {
                string erpId = KDTypeUtil.ToString(dy["FErpSalesRetrunID"]);

                if (string.IsNullOrWhiteSpace(erpId))
                {
                    var syncResult = this.SyncData(formId, orgMap, accessToken, interfaceUrl, unAuditUrl, deleteUrl, erpBillType, dy, baseUnitMapping, CustomerMapping, taxMap, ref sqlArrary);
                    result.OperateResult.Add(syncResult);
                }
                else
                {
                    result.OperateResult.Add(new OperateResult()
                    {
                        SuccessStatus = false,
                        Message = "已同步的数据请勿重复同步！",
                        MessageType = MessageType.Warning,
                        PKValue = 0,
                    });
                }

            }
            this.OperationResult.MergeResult(result);
            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);
        }

        private OperateResult SyncData(string formId, JObject orgMap, string accessToken, string interfaceUrl, string unAuditUrl, string deleteUrl, string erpBillType, DynamicObject dyObject, Dictionary<string, string> baseUnitMapping, Dictionary<string, string> customerMapping, JObject taxMap, ref IList<string> sqlArrary)
        {
            var result = new OperateResult();
            string billNo = KDTypeUtil.ToString(dyObject["BILLNO"]);
            string fid = dyObject["Id"].ToString();
            string tableName, erpKey;
            GetTableAndKey(formId, out tableName, out erpKey);

            DynamicObjectCollection entitys = dyObject["SAL_RETURNSTOCKENTRY"] as DynamicObjectCollection;

            JArray materialList = new JArray();

            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["SaleOrgId"]);
            var erpOrgCode = orgMap[orgNumber]?.Value<string>();
            var cusCode = KDTypeUtil.GetDynamicObjectNumber(dyObject["RetcustId"]);
            string erpCustomerCode = customerMapping.ContainsKey(cusCode) ? customerMapping[cusCode] : string.Empty;
            decimal linePay = decimal.Zero;

            foreach (DynamicObject entryLine in entitys)
            {
                string materialId = KDTypeUtil.GetDynamicObjectNumber(entryLine["MaterialId"]);

                var baseUnitCode = KDTypeUtil.GetDynamicObjectNumber(entryLine["BaseunitId"]);
                var erpUntiCode = baseUnitMapping.ContainsKey(baseUnitCode) ? baseUnitMapping[baseUnitCode] : baseUnitCode;
                linePay += KDTypeUtil.ToDecimal(entryLine["AllAmount"]);
                JObject body = new JObject
                {
                    ["productId"] = "C030_" + materialId,
                    ["qty"] = KDTypeUtil.ToDecimal(entryLine["RealQty"]),
                    ["oriTaxUnitPrice"] = KDTypeUtil.ToDecimal(entryLine["TaxPrice"]),
                    ["oriSum"] = KDTypeUtil.ToDecimal(entryLine["AllAmount"]),
                    ["taxId"] = taxMap[KDTypeUtil.ToDouble(entryLine["TaxRate"]).ToString()].ToString(),
                    ["unitExchangeType"] = "0",
                    ["unitExchangeTypePrice"] = "0",
                    ["stockOrgId"] = erpOrgCode,
                    ["iProductAuxUnitId"] = erpUntiCode,
                    ["iProductUnitId"] = erpUntiCode,
                    ["masterUnitId"] = erpUntiCode,
                    ["invExchRate"] = "1",
                    ["subQty"] = KDTypeUtil.ToDecimal(entryLine["RealQty"]),
                    ["invPriceExchRate"] = "1",
                    ["priceQty"] = KDTypeUtil.ToDecimal(entryLine["RealQty"]),
                    ["oriUnitPrice"] = KDTypeUtil.ToDecimal(entryLine["Price"]),
                    ["oriMoney"] = KDTypeUtil.ToDecimal(entryLine["Amount"]),
                    ["oriTax"] = KDTypeUtil.ToDecimal(entryLine["TaxAmount"]),
                    ["natTaxUnitPrice"] = KDTypeUtil.ToDecimal(entryLine["TaxPrice"]),
                    ["natUnitPrice"] = KDTypeUtil.ToDecimal(entryLine["Price"]),
                    ["natSum"] = KDTypeUtil.ToDecimal(entryLine["AllAmount"]),
                    ["natMoney"] = KDTypeUtil.ToDecimal(entryLine["Amount"]),
                    ["natTax"] = KDTypeUtil.ToDecimal(entryLine["TaxAmount"]),
                    ["saleReturnDetailDefineCharacter"] = new JObject
                    {
                        ["JD016"] = entryLine["Id"]?.ToString()
                    },
                    ["_status"] = "Insert"
                };
                materialList.Add(body);
            }
            JObject dataObj = new JObject
            {
                ["salereturnDefineCharacter"] = new JObject
                {
                    ["JD006"] = dyObject["ReturnReason"]?.ToString(),
                    ["JD015"] = dyObject["Id"].ToString()
                },
                ["salesOrgId"] = erpOrgCode,
                ["code"] = dyObject["BILLNO"]?.ToString(),
                ["vouchdate"] = KDTypeUtil.ToDateTime(dyObject["Date"]).ToString("yyyy-MM-dd"),
                ["transactionTypeId"] = "RET001",
                ["agentId"] = erpCustomerCode,
                ["settlementOrgId"] = erpOrgCode,
                ["currency"] = "CNY",
                ["exchangeRateType"] = "01",
                ["natCurrency"] = "CNY",
                ["exchRate"] = "0",
                ["taxInclusive"] = true,
                ["saleReturnSourceType"] = "NONE",
                ["invoiceAgentId"] = erpCustomerCode,
                ["payMoney"] = linePay,
                ["_status"] = "Insert",
                ["saleReturnDetails"] = materialList
            };
            JObject requestObj = new JObject { ["data"] = dataObj };
            string requestStr = JsonConvert.SerializeObject(requestObj);
            JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团推送报文:" + requestStr);

            Dictionary<string, string> requestParam = new Dictionary<string, string>();
            string responseStr = string.Empty;
            string url = interfaceUrl.ToString() + "?access_token=" + accessToken;
            bool isScceuss = HttpHelper.DoPostApi(url, requestParam, requestStr, ref responseStr, "application/json");
            JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团接口调用结果" + isScceuss + "返回报文:" + responseStr);

            // --------- 4) 根据返回结果落库 + 调用审核---------

            if (isScceuss)
            {
                string code, message, erpCid;
                bool parsed = BizCommonHelper.TryParseCommonErpResponse(responseStr, out code, out message, out erpCid);
                if (parsed && code == "200")
                {
                    AddSyncSql(sqlArrary, tableName, erpKey, dyObject["Id"].ToString(), erpCid, "同步成功");

                    // 调用审核接口
                    //BizCommonHelper.DoSyncDataAudit(this.Context, dyObject, accessToken, formId);

                    result = new OperateResult()
                    {
                        SuccessStatus = true,
                        Message = "同步成功",
                        MessageType = MessageType.Normal,
                        PKValue = 0,
                    };
                }
                else
                {
                    string failMsg = string.IsNullOrEmpty(message) ? responseStr : message;
                    AddSyncSql(sqlArrary, tableName, erpKey, dyObject["Id"].ToString(), string.Empty, "同步失败：" + failMsg);
                    result = new OperateResult()
                    {
                        SuccessStatus = false,
                        Message = "同步失败：" + failMsg,
                        MessageType = MessageType.FatalError,
                        PKValue = 0,
                    };
                }
            }
            else
            {
                AddSyncSql(sqlArrary, tableName, erpKey, dyObject["Id"].ToString(), string.Empty, "同步失败：" + responseStr);
                result = new OperateResult()
                {
                    SuccessStatus = false,
                    Message = "同步失败：" + responseStr,
                    MessageType = MessageType.Warning,
                    PKValue = 0,
                };
            }
            return result;
        }

        /// <summary>
        /// 按单条明细拆单：<c>saleReturnDetails</c> 仅一行；表头 <c>JD015</c> 用金蝶明细内码；<c>payMoney</c> 取当前明细价税合计。
        /// </summary>
        private static JObject BuildSalesReturnSplitRequest(DynamicObject dyObject, DynamicObject entryLine, JObject orgMap, Dictionary<string, string> baseUnitMapping, Dictionary<string, string> customerMapping, JObject taxMap)
        {
            string lineId = entryLine["Id"]?.ToString();
            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["SaleOrgId"]);
            var erpOrgCode = orgMap[orgNumber]?.Value<string>();
            var cusCode = KDTypeUtil.GetDynamicObjectNumber(dyObject["RetcustId"]);
            string erpCustomerCode = customerMapping.ContainsKey(cusCode) ? customerMapping[cusCode] : string.Empty;

            string materialId = KDTypeUtil.GetDynamicObjectNumber(entryLine["MaterialId"]);
            var baseUnitCode = KDTypeUtil.GetDynamicObjectNumber(entryLine["BaseunitId"]);
            var erpUntiCode = baseUnitMapping.ContainsKey(baseUnitCode) ? baseUnitMapping[baseUnitCode] : baseUnitCode;
            decimal linePay = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entryLine["AllAmount"]), 2);

            JObject body = new JObject
            {
                ["productId"] = "C030_" + materialId,
                ["qty"] = KDTypeUtil.ToDecimal(entryLine["RealQty"]),
                ["oriTaxUnitPrice"] = KDTypeUtil.ToDecimal(entryLine["TaxPrice"]),
                ["oriSum"] = KDTypeUtil.ToDecimal(entryLine["AllAmount"]),
                ["taxId"] = taxMap[KDTypeUtil.ToDouble(entryLine["FTAXRATE"]).ToString()].ToString(),
                ["unitExchangeType"] = "0",
                ["unitExchangeTypePrice"] = "0",
                ["stockOrgId"] = erpOrgCode,
                ["iProductAuxUnitId"] = erpUntiCode,
                ["iProductUnitId"] = erpUntiCode,
                ["masterUnitId"] = erpUntiCode,
                ["invExchRate"] = "1",
                ["subQty"] = KDTypeUtil.ToDecimal(entryLine["RealQty"]),
                ["invPriceExchRate"] = "1",
                ["priceQty"] = KDTypeUtil.ToDecimal(entryLine["RealQty"]),
                ["oriUnitPrice"] = KDTypeUtil.ToDecimal(entryLine["Price"]),
                ["oriMoney"] = KDTypeUtil.ToDecimal(entryLine["Amount"]),
                ["oriTax"] = KDTypeUtil.ToDecimal(entryLine["TaxAmount"]),
                ["natTaxUnitPrice"] = KDTypeUtil.ToDecimal(entryLine["TaxPrice"]),
                ["natUnitPrice"] = KDTypeUtil.ToDecimal(entryLine["Price"]),
                ["natSum"] = KDTypeUtil.ToDecimal(entryLine["AllAmount"]),
                ["natMoney"] = KDTypeUtil.ToDecimal(entryLine["Amount"]),
                ["natTax"] = KDTypeUtil.ToDecimal(entryLine["TaxAmount"]),
                ["saleReturnDetailDefineCharacter"] = new JObject
                {
                    ["JD016"] = lineId
                },
                ["_status"] = "Insert"
            };
            JArray materialList = new JArray { body };
            return new JObject
            {
                ["salereturnDefineCharacter"] = new JObject
                {
                    ["JD006"] = dyObject["ReturnReason"]?.ToString(),
                    ["JD015"] = lineId
                },
                ["salesOrgId"] = erpOrgCode,
                ["code"] = dyObject["BILLNO"]?.ToString() + "_" + lineId,
                ["vouchdate"] = KDTypeUtil.ToDateTime(dyObject["Date"]).ToString("yyyy-MM-dd"),
                ["transactionTypeId"] = "RET001",
                ["agentId"] = erpCustomerCode,
                ["settlementOrgId"] = erpOrgCode,
                ["currency"] = "CNY",
                ["exchangeRateType"] = "01",
                ["natCurrency"] = "CNY",
                ["exchRate"] = "0",
                ["taxInclusive"] = true,
                ["saleReturnSourceType"] = "NONE",
                ["invoiceAgentId"] = erpCustomerCode,
                ["payMoney"] = linePay,
                ["_status"] = "Insert",
                ["saleReturnDetails"] = materialList
            };
        }
        private void GetTableAndKey(string currentFormId, out string tableName, out string erpKey)
        {


            tableName = string.Empty;
            erpKey = "FID";
            string tableMappingStr = KDTypeUtil.GetConfigKey(this.Context, "TableMapping").ToString();
            JObject tableMap = JsonConvert.DeserializeObject<JObject>(tableMappingStr);
            if (tableMap != null && !string.IsNullOrWhiteSpace(tableMap[currentFormId].Value<string>()))
            {
                tableName = tableMap[currentFormId].ToString();
            }

            string erpKeyMappingStr = KDTypeUtil.GetConfigKey(this.Context, "ErpKeyMapping").ToString();
            JObject erpKeyMap = JsonConvert.DeserializeObject<JObject>(erpKeyMappingStr);
            if (erpKeyMap != null && !string.IsNullOrWhiteSpace(erpKeyMap[currentFormId].Value<string>()))
            {
                erpKey = erpKeyMap[currentFormId].ToString();
            }

            if (string.IsNullOrEmpty(tableName))
            {
                // 回退：如果配置缺失至少保证字段名一致，便于定位问题
                tableName = "T_SAL_RETURNSTOCK";
            }
        }


        private static void AddSyncSql(IList<string> sqlArrary, string tableName, string erpKey, string pkValue, string erpContractId, string returnMsg)
        {
            sqlArrary?.Add(string.Format(
                @"update {0} set {1} = '{2}',FErpRetrunMsg='{3}',FErpSyncDateTime=GETDATE() where FID='{4}'",
                tableName,
                erpKey,
                SqlEscape(erpContractId),
                SqlEscape(returnMsg),
                SqlEscape(pkValue)));
        }

        private static string SqlEscape(string value)
        {
            return (value ?? string.Empty).Replace("'", "''");
        }
    }
}
