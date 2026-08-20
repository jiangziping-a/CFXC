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
    [Description("生产订单同步集团用友操作插件"), HotUpdate]
    public class ProductionOrderSyncYouyouOperationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "生产订单";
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
            IList<string> sqlArrary = new List<string>();
            #endregion
            IOperationResult result = new OperationResult();
            #region 定义操作结果公共部分
            this.OperationResult.IsShowMessage = true;
            #endregion
            #region 参数校验
            string errorMsg = string.Empty;
            errorMsg = BizCommonHelper.CheckParams(this.Context, "ProductionOrderErpUrl", out interfaceUrl);
            if (!string.IsNullOrEmpty(errorMsg))
            {
                // 兼容可能存在的其它配置Key（如你们后续修正了拼写）
                errorMsg = BizCommonHelper.CheckParams(this.Context, "ProductionOrderErpUrl", out interfaceUrl);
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
            var baseUnitMapping = KDTypeUtil.GetNumMapping(this.Context, "计量单位");

            DynamicObject[] Bills = BizCommonHelper.GetBillData(this.Context, e.DataEntitys, formId);

            foreach (DynamicObject dy in Bills)
            {
                string erpId = KDTypeUtil.ToString(dy["FErpProductionOrderID"]);
                if (string.IsNullOrWhiteSpace(erpId))
                {
                    var syncResult = this.SyncData(orgMap, accessToken, interfaceUrl, dy, baseUnitMapping, ducDept, ref sqlArrary);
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

        private OperateResult SyncData(JObject orgMap, string accessToken, string interfaceUrl, DynamicObject dyObject, Dictionary<string, string> baseUnitMapping, JObject ducDept, ref IList<string> sqlArrary)
        {
            var result = new OperateResult();
            string currentFormId = this.BusinessInfo.GetForm().Id;
            JArray orderList = new JArray();

            DynamicObjectCollection entitys = dyObject["TreeEntity"] as DynamicObjectCollection;
            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["PrdOrgId"]);
            var erpOrgCode = orgMap[orgNumber]?.Value<string>();
            if (string.IsNullOrWhiteSpace(erpOrgCode))
            {
                return new OperateResult()
                {
                    SuccessStatus = false,
                    Message = string.Format("未能获编码为【{0}】对应的集团公司编码,请检查参数是否配置正确!", orgNumber),
                    MessageType = MessageType.FatalError,
                    PKValue = 0,
                };
            }
            var ductionDept = ducDept[orgNumber]?.Value<string>();
            if (string.IsNullOrWhiteSpace(ductionDept))
            {
                return new OperateResult()
                {
                    SuccessStatus = false,
                    Message = string.Format("未能获编码为【{0}】的公司对应的生产部门,请检查参数是否配置正确!", orgNumber),
                    MessageType = MessageType.FatalError,
                    PKValue = 0,
                };
            }
            foreach (DynamicObject entity in entitys)
            {
                string materialId = KDTypeUtil.GetDynamicObjectNumber(entity["MaterialId"]);
                JObject body = new JObject
                {
                    ["productCode"] = "C030_" + materialId,
                    ["quantity"] = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["Qty"]), 2),
                    ["productionUnitId"] = baseUnitMapping[KDTypeUtil.GetDynamicObjectNumber(entity["BaseUnitId"])],
                    ["startDate"] = KDTypeUtil.ToDateTime(entity["PlanStartDate"]).ToString("yyyy-MM-dd"),
                    ["finishDate"] = KDTypeUtil.ToDateTime(entity["PlanFinishDate"]).ToString("yyyy-MM-dd"),
                    ["orgId"] = erpOrgCode,
                    ["bomSelect"] = "1",
                    ["materialApplyFlag"] = false,
                    ["completedFlag"] = false,
                    ["productDefineDts"] = new JObject
                    {
                        ["JD016"] = entity["Id"]?.ToString(),
                    },
                    ["_status"] = "Insert"
                };
                orderList.Add(body);
            }
            JObject dataObj = new JObject
            {
                ["defineDts"] = new JObject
                {
                    ["JD010"] = "01",
                    ["JD015"] = dyObject["Id"]?.ToString()
                },
                ["orgCode"] = erpOrgCode,
                ["code"] = KDTypeUtil.ToString(dyObject["BillNo"]),
                ["vouchdate"] = KDTypeUtil.ToDateTime(dyObject["Date"]).ToString("yyyy-MM-dd"),
                ["transTypeId"] = "PO-001",
                ["productionDepartmentId"] = ductionDept,
                ["_status"] = "Insert",
                ["orderProduct"] = orderList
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
                bool parsed = BizCommonHelper.TryParseCommonErpResponse_producation(responseStr, out code, out message, out erpCid);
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
                tableName = "T_PRD_MO";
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
