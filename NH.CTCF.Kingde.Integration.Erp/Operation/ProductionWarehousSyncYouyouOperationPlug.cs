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
    [Description("生产入库单同步集团用友操作插件"), HotUpdate]
    public class ProductionWarehousSyncYouyouOperationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "生产入库";
        public override void AfterExecuteOperationTransaction(AfterExecuteOperationTransaction e)
        {
            base.AfterExecuteOperationTransaction(e);
            DBService dbService = new DBService();
            string formId = this.BusinessInfo.GetForm().Id;
            #region 同步所需关键参数
            string interfaceUrl = string.Empty;
            string orgMappingStr = KDTypeUtil.GetConfigKey(this.Context, "ErpOrgMapping").ToString();
            string productionDeptStr = KDTypeUtil.GetConfigKey(this.Context, "ErpductionDeptMapping").ToString();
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
            errorMsg = BizCommonHelper.CheckParams(this.Context, "ProductionWarehousErpUrl", out interfaceUrl);
            if (!string.IsNullOrEmpty(errorMsg))
            {
                // 兼容可能存在的其它配置Key（如你们后续修正了拼写）
                errorMsg = BizCommonHelper.CheckParams(this.Context, "ProductionWarehousErpUrl", out interfaceUrl);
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
            JObject ducDept = JsonConvert.DeserializeObject<JObject>(productionDeptStr);
            JObject fromMap = JsonConvert.DeserializeObject<JObject>(KDTypeUtil.GetConfigKey(this.Context, "FromTypeMapping").ToString());
            string erpBillType = fromMap[formId].ToString();
            var baseUnitMapping = KDTypeUtil.GetNumMapping(this.Context, "计量单位");
            var personMapping = KDTypeUtil.GetNumMapping(this.Context, "员工");
            var deptMapping = KDTypeUtil.GetNumMapping(this.Context, "部门");

            DynamicObject[] Bills = BizCommonHelper.GetBillData(this.Context, e.DataEntitys, formId);

            foreach (DynamicObject dy in Bills)
            {
                string erpId = KDTypeUtil.ToString(dy["FErpProductWareId"]);

                if (string.IsNullOrWhiteSpace(erpId))
                {
                    var syncResult = this.SyncData(formId, orgMap, accessToken, interfaceUrl, unAuditUrl, deleteUrl, erpBillType, dy, baseUnitMapping, personMapping, deptMapping, ducDept, ref sqlArrary);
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

        private OperateResult SyncData(string formId, JObject orgMap, string accessToken, string interfaceUrl, string unAuditUrl, string deleteUrl, string erpBillType, DynamicObject dyObject, Dictionary<string, string> baseUnitMapping, Dictionary<string, string> personMapping, Dictionary<string, string> deptMapping, JObject ducDept, ref IList<string> sqlArrary)
        {
            var result = new OperateResult();
            string billNo = KDTypeUtil.ToString(dyObject["BILLNO"]);
            string fid = dyObject["Id"].ToString();
            string tableName, erpKey;
            GetTableAndKey(formId, out tableName, out erpKey);
            var staffId = KDTypeUtil.GetDynamicObjectid(dyObject["FSTOCKERID"]);
            string deparemtCode = string.Empty;
            var pesonDept = new Dictionary<string, string>();
            if (!string.IsNullOrWhiteSpace(staffId))
            {
                pesonDept = KDTypeUtil.GetWareHousPesonDeptMsg(this.Context, staffId);
                if (pesonDept != null && pesonDept.ContainsKey("Dnumber"))
                {
                    var xkDeparemtCode = pesonDept["Dnumber"];
                    deparemtCode = deptMapping.ContainsKey(xkDeparemtCode) ? deptMapping[xkDeparemtCode] : string.Empty;
                }
            }
            DynamicObjectCollection entitys = dyObject["Entity"] as DynamicObjectCollection;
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
                JObject dataObj = BuildSalesReturnSplitRequest(dyObject, entryLine, orgMap, baseUnitMapping, pesonDept, personMapping, ducDept, deparemtCode);
                string requestStr = JsonConvert.SerializeObject(dataObj);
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
                bool parsed = BizCommonHelper.TryParseCommonErpResponse_producation(responseStr, out code, out message, out erpCid);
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
        /// 按单条明细拆单：<c>saleReturnDetails</c> 仅一行；表头 <c>JD015</c> 用金蝶明细内码；<c>payMoney</c> 取当前明细价税合计。
        /// </summary>
        private static JObject BuildSalesReturnSplitRequest(DynamicObject dyObject, DynamicObject entryLine, JObject orgMap, Dictionary<string, string> baseUnitMapping, Dictionary<string, string> deptMapping, Dictionary<string, string> personMapping, JObject ducDept, string deparemtCode)
        {
            string lineId = entryLine["Id"]?.ToString();
            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["StockOrgId"]);
            var erpOrgCode = orgMap[orgNumber]?.Value<string>();
            var deptCode = ducDept[orgNumber]?.Value<string>();
            var personCode = KDTypeUtil.GetDynamicObjectNumber(dyObject["FSTOCKERID"]);
            string erpPersonCode = personMapping.ContainsKey(personCode) ? personMapping[personCode] : string.Empty;

            string materialId = KDTypeUtil.GetDynamicObjectNumber(entryLine["MaterialId"]);
            var baseUnitCode = KDTypeUtil.GetDynamicObjectNumber(entryLine["BaseUnitId"]);
            var erpUntiCode = baseUnitMapping.ContainsKey(baseUnitCode) ? baseUnitMapping[baseUnitCode] : baseUnitCode;

            JObject body = new JObject
            {
                ["product"] = "C030_" + materialId,
                ["stockUnitId"] = erpUntiCode,
                ["qty"] = KDTypeUtil.ToDecimal(entryLine["RealQty"]),
                ["unit"] = erpUntiCode,
                ["invExchRate"] = "1",
                ["storeProRecordsDefineCharacter"] = new JObject
                {
                    ["JD016"] = lineId
                },
                ["_status"] = "Insert"
            };
            JArray materialList = new JArray { body };
            JObject dataObj = new JObject
            {
                ["storeProRecordDefineCharacter"] = new JObject
                {
                    ["JD015"] = lineId
                },
                ["org"] = erpOrgCode,
                ["code"] = dyObject["BILLNO"]?.ToString() + "_" + lineId,
                ["vouchdate"] = KDTypeUtil.ToDateTime(dyObject["Date"]).ToString("yyyy-MM-dd"),
                ["bustype"] = "A18001",
                ["department"] = deparemtCode,
                ["operator"] = erpPersonCode,
                ["stockMgr"] = erpPersonCode,
                ["warehouse"] = BizCommonHelper.BuildErpWarehouseCode(erpOrgCode, KDTypeUtil.GetDynamicObjectNumber(entryLine["StockId"])),
                ["factoryOrg"] = erpOrgCode,
                ["_status"] = "Insert",
                ["storeProRecords"] = materialList
            };
            JObject requestObj = new JObject { ["data"] = dataObj };
            return requestObj;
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
                tableName = "T_PRD_INSTOCK";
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
