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
    [Description("应付单同步集团用友操作插件"), HotUpdate]
    public class PayableSyncYouyouOperationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "应付单";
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
            IList<string> sqlArrary = new List<string>();
            #endregion
            IOperationResult result = new OperationResult();
            #region 定义操作结果公共部分
            this.OperationResult.IsShowMessage = true;
            #endregion
            #region 参数校验
            string errorMsg = string.Empty;
            errorMsg = BizCommonHelper.CheckParams(this.Context, "PayableErpUrl", out interfaceUrl);
            if (!string.IsNullOrEmpty(errorMsg))
            {
                // 兼容可能存在的其它配置Key（如你们后续修正了拼写）
                errorMsg = BizCommonHelper.CheckParams(this.Context, "PayableErpUrl", out interfaceUrl);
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
            var baseUnitMapping = KDTypeUtil.GetNumMapping(this.Context, "计量单位");
            var supplierMapping = KDTypeUtil.GetNumMapping(this.Context, "供应商");
            var purchasDeptMapping = KDTypeUtil.GetNumMapping(this.Context, "部门");

            DynamicObject[] Bills = BizCommonHelper.GetBillData(this.Context, e.DataEntitys, formId);

            foreach (DynamicObject dy in Bills)
            {
                string erpId = KDTypeUtil.ToString(dy["FErpPayableID"]);
                string AccountType = KDTypeUtil.ToString(dy["FSetAccountType"]);
                if ("3".Equals(AccountType))
                {
                    if (string.IsNullOrWhiteSpace(erpId))
                    {
                        var syncResult = this.SyncData(orgMap, accessToken, interfaceUrl, dy, baseUnitMapping, supplierMapping, taxMap, purchasDeptMapping, ref sqlArrary);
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
                else
                {
                    result.OperateResult.Add(new OperateResult()
                    {
                        SuccessStatus = false,
                        Message = "立账类型不为财务应付,无需同步集团！",
                        MessageType = MessageType.Warning,
                        PKValue = 0,
                    });

                }


            }
            this.OperationResult.MergeResult(result);
            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);
        }

        public OperateResult SyncData(JObject orgMap, string accessToken, string interfaceUrl, DynamicObject dyObject, Dictionary<string, string> baseUnitMapping, Dictionary<string, string> supplierMapping, JObject taxMap, Dictionary<string, string> purchasDeptMapping, ref IList<string> sqlArrary)
        {
            var result = new OperateResult();
            string currentFormId = this.BusinessInfo.GetForm().Id;
            JArray orderList = new JArray();

            DynamicObjectCollection entitys = dyObject["AP_PAYABLEENTRY"] as DynamicObjectCollection;

            #region 表头数据取值
            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["PURCHASEORGID"]);
            var subscribedate = KDTypeUtil.ToDateTime(dyObject["Date"]).ToString("yyyy-MM-dd");
            var supCode = KDTypeUtil.GetDynamicObjectNumber(dyObject["SUPPLIERID"]);
            var deparmentCode = KDTypeUtil.GetDynamicObjectFNumber(dyObject["PURCHASEDEPTID"]);
            var erpOrgCode = orgMap[orgNumber]?.Value<string>();

            string erpSupplierCode = string.Empty;
            string erpDeparemtCode = string.Empty;
            if (supplierMapping.ContainsKey(supCode))
            {
                erpSupplierCode = supplierMapping[supCode];
            }
            if (purchasDeptMapping.ContainsKey(deparmentCode))
            {
                erpDeparemtCode = purchasDeptMapping[deparmentCode];
            }
            #endregion
            foreach (DynamicObject entity in entitys)
            {
                string materialId = KDTypeUtil.GetDynamicObjectNumber(entity["MATERIALID"]);


                JObject body = new JObject
                {
                    ["product"] = "C030_" + materialId,
                    ["purUOM"] = baseUnitMapping.ContainsKey(KDTypeUtil.GetDynamicObjectNumber(entity["PRICEUNITID"])) ? baseUnitMapping[KDTypeUtil.GetDynamicObjectNumber(entity["PRICEUNITID"])] : string.Empty,
                    ["subQty"] = KDTypeUtil.ToDouble(entity["PriceQty"]).ToString(),
                    ["oriTaxUnitPrice"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["TaxPrice"]), 2),
                    ["oriSum"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["FALLAMOUNTFOR_D"]), 2),
                    ["taxRate"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["EntryTaxRate"]), 2),
                    ["oriTax"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["FTAXAMOUNTFOR_D"]), 2),
                    ["unit"] = baseUnitMapping.ContainsKey(KDTypeUtil.GetDynamicObjectNumber(entity["PRICEUNITID"])) ? baseUnitMapping[KDTypeUtil.GetDynamicObjectNumber(entity["PRICEUNITID"])] : string.Empty,
                    ["oriUnitPrice"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["FPrice"]), 2),
                    ["oriMoney"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["FNoTaxAmountFor_D"]), 2),
                    ["taxitems_code"] = taxMap[KDTypeUtil.ToDouble(entity["EntryTaxRate"]).ToString()],
                    ["natUnitPrice"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["FPrice"]), 2),
                    ["natTaxUnitPrice"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["TaxPrice"]), 2),
                    ["natMoney"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["FNoTaxAmountFor_D"]), 2),
                    ["natSum"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["FALLAMOUNTFOR_D"]), 2),
                    ["natTax"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["FNoTaxAmountFor_D"]), 2),
                    ["qty"] = KDTypeUtil.ToDouble(entity["PriceQty"]).ToString(),
                    ["invExchRate"] = "1",
                    ["priceQty"] = KDTypeUtil.ToDouble(entity["PriceQty"]).ToString(),
                    ["invPriceExchRate"] = "1",
                    ["priceUOM"] = baseUnitMapping.ContainsKey(KDTypeUtil.GetDynamicObjectNumber(entity["PRICEUNITID"])) ? baseUnitMapping[KDTypeUtil.GetDynamicObjectNumber(entity["PRICEUNITID"])] : string.Empty,
                    ["inOrg"] = erpOrgCode,
                    ["accountOrg"] = erpOrgCode,
                    ["unitExchangeType"] = "0",
                    ["unitExchangeTypePrice"] = "0",
                    ["demandOrg"] = erpOrgCode,
                    ["costedMoney"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["FALLAMOUNTFOR_D"]), 2),
                    ["purInvoicesDefineCharacter"] = new JObject
                    {
                        ["JD016"] = entity["Id"]?.ToString(),
                        ["JD017"] = dyObject["Id"]?.ToString(),
                        ["JD018"] = entity["Id"]?.ToString()
                    },
                    ["_status"] = "Insert"
                };
                orderList.Add(body);


            }
            JObject dataObj = new JObject
            {
                ["purInvoiceDefineCharacter"] = new JObject
                {
                    ["JD015"] = dyObject["Id"]?.ToString()
                },
                ["inInvoiceOrg"] = erpOrgCode,
                ["org"] = erpOrgCode,
                ["code"] = KDTypeUtil.ToString(dyObject["BillNo"]),
                ["vouchdate"] = subscribedate,
                ["bustype"] = "A50001",
                ["department"] = erpDeparemtCode,
                ["vendor"] = erpSupplierCode,
                ["invoiceVendor"] = erpSupplierCode,
                ["bdInvoiceTypeCode"] = KDTypeUtil.ToString(dyObject["FInvoiceType"]),
                ["currency"] = "CNY",
                ["exchRate"] = "1",
                ["exchRateType"] = "01",
                ["natCurrency"] = "CNY",
                ["isBeginning"] = false,
                ["_status"] = "Insert",
                ["purInvoices"] = orderList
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
            string tableName, erpKey;
            GetTableAndKey(currentFormId, out tableName, out erpKey);

            if (isScceuss)
            {
                string code, message, erpCid;
                bool parsed = BizCommonHelper.TryParseCommonErpResponse(responseStr, out code, out message, out erpCid);
                if (parsed && code == "200")
                {
                    AddSyncSql(sqlArrary, tableName, erpKey, dyObject["Id"].ToString(), erpCid, "同步成功");

                    // 调用审核接口
                    //BizCommonHelper.DoSyncDataAudit(this.Context, dyObject, accessToken, currentFormId);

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
                tableName = "T_AP_PAYABLE";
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
