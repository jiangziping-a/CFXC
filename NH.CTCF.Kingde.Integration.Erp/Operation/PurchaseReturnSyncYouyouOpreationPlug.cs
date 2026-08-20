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
    [Description("采购退料单同步集团用友操作插件"), HotUpdate]
    public class PurchaseReturnSyncYouyouOpreationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "采购退料";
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
            errorMsg = BizCommonHelper.CheckParams(this.Context, "PurchaseOrderErpUrl", out interfaceUrl);
            if (!string.IsNullOrEmpty(errorMsg))
            {
                // 兼容可能存在的其它配置Key（如你们后续修正了拼写）
                errorMsg = BizCommonHelper.CheckParams(this.Context, "PurchaseOrderErpUrl", out interfaceUrl);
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
            var supplierMapping = KDTypeUtil.GetNumMapping(this.Context, "供应商");
            var purchasDeptMapping = KDTypeUtil.GetNumMapping(this.Context, "部门");
            var purchaseUserMapping = KDTypeUtil.GetNumMapping(this.Context, "员工");

            DynamicObject[] Bills = BizCommonHelper.GetBillData(this.Context, e.DataEntitys, formId);
            foreach (DynamicObject dy in Bills)
            {
                string erpId = KDTypeUtil.ToString(dy["FErpPurchaseReturnId"]);
                var isSync = KDTypeUtil.ToBool(dy["FErpNeedSync"]);
                if (isSync)
                {
                    if (string.IsNullOrWhiteSpace(erpId))
                    {
                        var syncResult = this.SyncData(orgMap, accessToken, interfaceUrl, dy, baseUnitMapping, supplierMapping, taxMap, purchasDeptMapping, purchaseUserMapping, ref sqlArrary);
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
                        Message = "该数据无需同步集团！",
                        MessageType = MessageType.Warning,
                        PKValue = 0,
                    });

                }
            }
            this.OperationResult.MergeResult(result);
            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);
        }
        private OperateResult SyncData(JObject orgMap, string accessToken, string interfaceUrl, DynamicObject dyObject, Dictionary<string, string> baseUnitMapping, Dictionary<string, string> supplierMapping, JObject taxMap, Dictionary<string, string> deptMapping, Dictionary<string, string> userMapping, ref IList<string> sqlArrary)
        {
            var result = new OperateResult();
            string formId = this.BusinessInfo.GetForm().Id;
            string billNo = KDTypeUtil.ToString(dyObject["BillNo"]);

            JArray orderList = new JArray();

            string tableName, erpKey;
            GetTableAndKey(formId, out tableName, out erpKey);

            DynamicObjectCollection entitys = dyObject["PUR_MRBENTRY"] as DynamicObjectCollection;

            #region 表头数据取值
            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["PURCHASEORGID"]);
            var subscribedate = KDTypeUtil.ToDateTime(dyObject["Date"]).ToString("yyyy-MM-dd");
            var deptCode = KDTypeUtil.GetDynamicObjectNumber(dyObject["PURCHASEDEPTID"]);
            var userCode = KDTypeUtil.GetDynamicObjectNumber(dyObject["PURCHASERID"]);
            var supCode = KDTypeUtil.GetDynamicObjectNumber(dyObject["SUPPLIERID"]);

            var erpOrgCode = orgMap[orgNumber]?.Value<string>();

            string purPersonId = string.Empty;
            string deptId = string.Empty;
            string erpSupplierCode = string.Empty;
            if (deptMapping.ContainsKey(deptCode))
            {
                deptId = deptMapping[deptCode];
            }
            if (userMapping.ContainsKey(userCode))
            {
                purPersonId = userMapping[userCode];
            }
            if (supplierMapping.ContainsKey(supCode))
            {
                erpSupplierCode = supplierMapping[supCode];
            }
            #endregion

            foreach (DynamicObject entity in entitys)
            {
                string materialId = KDTypeUtil.GetDynamicObjectNumber(entity["MATERIALID"]);

                // contractMaterialList 明细必填字段    
                JObject body = new JObject
                {
                    ["product_cCode"] = "C030_" + materialId,
                    ["subQty"] = KDTypeUtil.ToDecimal(entity["RMREALQTY"]),
                    ["inInvoiceOrg_code"] = erpOrgCode,
                    ["oriTaxUnitPrice"] = KDTypeUtil.ToDecimal(entity["TAXPRICE"]) * -1,
                    ["natTaxUnitPrice"] = KDTypeUtil.ToDecimal(entity["TAXPRICE"]) * -1,
                    ["taxitems_code"] = taxMap[KDTypeUtil.ToDouble(entity["TaxRate"]).ToString()],
                    ["oriSum"] = KDTypeUtil.ToDecimal(entity["ALLAMOUNT"]) * -1,
                    ["oriTax"] = KDTypeUtil.ToDecimal(entity["TAXAMOUNT"]) * -1,
                    ["inOrg_code"] = erpOrgCode,
                    ["invExchRate"] = "1",
                    ["purchaseOrdersDefineCharacter"] = new JObject
                    {
                        ["JD016"] = entity["Id"]?.ToString(),
                        ["JD017"] = dyObject["Id"]?.ToString(),
                        ["JD018"] = entity["Id"]?.ToString()
                    },
                    ["natMoney"] = KDTypeUtil.ToDecimal(entity["Amount"]) * -1,
                    ["natSum"] = KDTypeUtil.ToDecimal(entity["ALLAMOUNT"]) * -1,
                    ["natTax"] = KDTypeUtil.ToDecimal(entity["TAXAMOUNT"]) * -1,
                    ["natUnitPrice"] = KDTypeUtil.ToDecimal(entity["Price"]) * -1,
                    ["oriMoney"] = KDTypeUtil.ToDecimal(entity["Amount"]) * -1,
                    ["oriUnitPrice"] = KDTypeUtil.ToDecimal(entity["Price"]) * -1,
                    ["priceQty"] = KDTypeUtil.ToDecimal(entity["PRICEUNITQTY"]),
                    ["priceUOM_Code"] = baseUnitMapping[KDTypeUtil.GetDynamicObjectNumber(entity["BaseUnitId"])],
                    ["purUOM_Code"] = baseUnitMapping[KDTypeUtil.GetDynamicObjectNumber(entity["BaseUnitId"])],
                    ["qty"] = KDTypeUtil.ToDecimal(entity["RMREALQTY"]),
                    ["unitExchangeTypePrice"] = "0",
                    ["unitExchangeType"] = "0",
                    ["invPriceExchRate"] = "1",
                    ["unit_code"] = baseUnitMapping[KDTypeUtil.GetDynamicObjectNumber(entity["BaseUnitId"])],
                    ["_status"] = "Insert"
                };
                orderList.Add(body);


            }
            JObject dataObj = new JObject
            {
                ["purchaseOrderDefineCharacter"] = new JObject
                {
                    ["JD009"] = false,
                    ["JD015"] = dyObject["Id"]?.ToString()
                },
                ["org_code"] = erpOrgCode,
                ["code"] = KDTypeUtil.ToString(dyObject["BillNo"]),
                ["vouchdate"] = subscribedate,
                ["bustype_code"] = "A20001",
                ["vendor_code"] = erpSupplierCode,
                ["invoiceVendor_code"] = erpSupplierCode,
                ["operator"] = purPersonId,
                ["department"] = deptId,
                ["currency_code"] = "CNY",
                ["natCurrency_code"] = "CNY",
                ["exchRate"] = "1",
                ["exchRateType"] = "01",
                ["_status"] = "Insert",
                ["purchaseOrders"] = orderList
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
                tableName = "t_PUR_MRB";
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
