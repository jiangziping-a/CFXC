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
    [Description("采购入库单同步集团用友操作插件"), HotUpdate]
    public class PurchaseReceSyncYouyouOpreationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "采购入库";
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
            errorMsg = BizCommonHelper.CheckParams(this.Context, "PurchaseReceErpUrl", out interfaceUrl);
            if (!string.IsNullOrEmpty(errorMsg))
            {
                // 兼容可能存在的其它配置Key（如你们后续修正了拼写）
                errorMsg = BizCommonHelper.CheckParams(this.Context, "PurchaseReceErpUrl", out interfaceUrl);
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

            DynamicObject[] Bills = BizCommonHelper.GetBillData(this.Context, e.DataEntitys, formId);

            foreach (DynamicObject dy in Bills)
            {
                string erpId = KDTypeUtil.ToString(dy["FErpPurchaseReceId"]);
                var isSync = KDTypeUtil.ToBool(dy["FErpNeedSync"]);
                if (isSync)
                {
                    if (string.IsNullOrWhiteSpace(erpId))
                    {
                        var syncResult = this.SyncData(formId, orgMap, accessToken, interfaceUrl, unAuditUrl, deleteUrl, erpBillType, dy, baseUnitMapping, supplierMapping, taxMap, ref sqlArrary);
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
            OperationResult.MergeResult(result);
            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);

        }
        private OperateResult SyncData(string formId, JObject orgMap, string accessToken, string interfaceUrl, string unAuditUrl, string deleteUrl, string erpBillType, DynamicObject dyObject, Dictionary<string, string> baseUnitMapping, Dictionary<string, string> supplierMapping, JObject taxMap, ref IList<string> sqlArrary)
        {
            var result = new OperateResult();
            string billNo = KDTypeUtil.ToString(dyObject["BillNo"]);
            string fid = dyObject["Id"].ToString();
            string tableName, erpKey;
            GetTableAndKey(formId, out tableName, out erpKey);

            DynamicObjectCollection entitys = dyObject["InStockEntry"] as DynamicObjectCollection;
            if (entitys == null || entitys.Count == 0)
            {
                AddSyncSql(sqlArrary, tableName, erpKey, fid, string.Empty, "同步失败：无明细行");
                return new OperateResult()
                {
                    SuccessStatus = false,
                    Message = "同步失败：无明细行",
                    MessageType = MessageType.Warning,
                    PKValue = 0,
                };
            }

            var successErpIds = new List<string>();
            string url = interfaceUrl.ToString() + "?access_token=" + accessToken;
            Dictionary<string, string> requestParam = new Dictionary<string, string>();
            string lastFailMessage = string.Empty;
            bool anyHttpFail = false;

            foreach (DynamicObject entryLine in entitys)
            {
                JObject requestObj = BuildPurchaseReceSplitRequest(dyObject, entryLine, orgMap, baseUnitMapping, supplierMapping, taxMap);
                string requestStr = JsonConvert.SerializeObject(requestObj);
                JCLocalLog.WriteLog(MateDataName, MateDataName + "拆单同步推送报文(明细Id=" + entryLine["Id"] + "):" + requestStr);
                string responseStr = string.Empty;
                bool isScceuss = HttpHelper.DoPostApi(url, requestParam, requestStr, ref responseStr, "application/json");
                JCLocalLog.WriteLog(MateDataName, MateDataName + "拆单同步接口调用结果" + isScceuss + "返回报文:" + responseStr);
                if (!isScceuss)
                {
                    anyHttpFail = true;
                    lastFailMessage = responseStr;
                    break;
                }
                string code, message, erpCid;
                bool parsed = BizCommonHelper.TryParseCommonErpResponse(responseStr, out code, out message, out erpCid);
                if (parsed && code == "200" && !string.IsNullOrWhiteSpace(erpCid))
                {
                    successErpIds.Add(erpCid);
                    //BizCommonHelper.DoSyncDataAudit(this.Context, dyObject, accessToken, formId, entryLine["Id"].ToString());
                }
                else
                {
                    lastFailMessage = string.IsNullOrEmpty(message) ? responseStr : message;
                    if (parsed && code == "200" && string.IsNullOrWhiteSpace(erpCid))
                    {
                        lastFailMessage = "集团返回成功但未解析到data.id";
                    }
                    break;
                }
            }

            if (successErpIds.Count == entitys.Count && !anyHttpFail && string.IsNullOrEmpty(lastFailMessage))
            {
                string joined = string.Join(",", successErpIds);
                AddSyncSql(sqlArrary, tableName, erpKey, fid, joined, "同步成功");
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
                foreach (string erpRid in successErpIds)
                {
                    string rollbackErr = string.Empty;
                    if (!CommonCanelSyncOpreationPlug.SyncData(billNo, unAuditUrl, deleteUrl, accessToken, erpBillType, erpRid, ref rollbackErr))
                    {
                        JCLocalLog.WriteLog(MateDataName, MateDataName + "拆单失败回滚集团单据失败,erpId=" + erpRid + "," + rollbackErr);
                    }
                }
                string failDetail = anyHttpFail ? ("HTTP/网络失败：" + lastFailMessage) : ("同步失败：" + lastFailMessage);
                AddSyncSql(sqlArrary, tableName, erpKey, fid, string.Empty, failDetail);
                result = new OperateResult()
                {
                    SuccessStatus = false,
                    Message = failDetail,
                    MessageType = MessageType.Warning,
                    PKValue = 0,
                };
            }

            return result;
        }

        /// <summary>
        /// 按单条明细拆单：purInRecords 仅一行；仓库取当前明细；对方主表自定义字符与明细 JD 均用金蝶明细行内码。
        /// </summary>
        private static JObject BuildPurchaseReceSplitRequest(DynamicObject dyObject, DynamicObject entryLine, JObject orgMap, Dictionary<string, string> baseUnitMapping, Dictionary<string, string> supplierMapping, JObject taxMap)
        {
            string lineId = entryLine["Id"]?.ToString();
            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["PurchaseOrgId"]);
            var subscribedate = KDTypeUtil.ToDateTime(dyObject["Date"]).ToString("yyyy-MM-dd");
            var supCode = KDTypeUtil.GetDynamicObjectNumber(dyObject["SupplierId"]);
            var erpOrgCode = orgMap[orgNumber]?.Value<string>();
            string erpSupplierCode = supplierMapping.ContainsKey(supCode) ? supplierMapping[supCode] : string.Empty;

            string materialId = KDTypeUtil.GetDynamicObjectNumber(entryLine["MaterialId"]);
            string baseUnitNum = KDTypeUtil.GetDynamicObjectNumber(entryLine["BaseUnitID"]);
            JObject body = new JObject
            {
                ["rowno"] = KDTypeUtil.ToInt64(entryLine["SEQ"]),
                ["product"] = "C030_" + materialId,
                ["invExchRate"] = "1",
                ["unitExchangeType"] = "0",
                ["stockUnitId"] = baseUnitMapping[baseUnitNum],
                ["unitExchangeTypePrice"] = "0",
                ["invPriceExchRate"] = "1",
                ["priceUOM"] = baseUnitMapping[baseUnitNum],
                ["taxitems"] = taxMap[KDTypeUtil.ToDouble(entryLine["TaxRate"]).ToString()],
                ["autoCalcCost"] = false,
                ["qty"] = KDTypeUtil.ToDecimal(entryLine["RealQty"]),
                ["purInRecordsDefineCharacter"] = new JObject
                {
                    ["JD016"] = lineId
                },
                ["_status"] = "Insert"
            };
            JArray orderList = new JArray { body };
            JObject dataObj = new JObject
            {
                ["purInRecordDefineCharacter"] = new JObject
                {
                    //["JD006"] = lineId,
                    ["JD015"] = lineId
                },
                ["org"] = erpOrgCode,
                ["code"] = KDTypeUtil.ToString(dyObject["BillNo"]) + "_" + lineId,
                ["purchaseOrg"] = erpOrgCode,
                ["accountOrg"] = erpOrgCode,
                ["inInvoiceOrg"] = erpOrgCode,
                ["vouchdate"] = subscribedate,
                ["bustype"] = "A15001",
                ["warehouse"] = BizCommonHelper.BuildErpWarehouseCode(erpOrgCode, KDTypeUtil.GetDynamicObjectNumber(entryLine["StockId"])),
                ["currency"] = "CNY",
                ["natCurrency"] = "CNY",
                ["exchRate"] = "1",
                ["exchRateType"] = "01",
                ["vendor"] = erpSupplierCode,
                ["_status"] = "Insert",
                ["purInRecords"] = orderList
            };
            return new JObject { ["data"] = dataObj };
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
                tableName = "t_STK_InStock";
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
