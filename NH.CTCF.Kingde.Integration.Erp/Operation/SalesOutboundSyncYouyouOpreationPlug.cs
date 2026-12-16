using Kingdee.BOS.App.Core;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NH.CTCF.Kingde.Integration.Erp.Helper;
using NH.CTCF.Kingde.Integration.Erp.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Operation
{
    [Description("销售出库单同步集团用友操作插件"), HotUpdate]
    public class SalesOutboundSyncYouyouOpreationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "销售出库单";
        public override void AfterExecuteOperationTransaction(AfterExecuteOperationTransaction e)
        {
            base.AfterExecuteOperationTransaction(e);
            DBService dbService = new DBService();
            #region 同步所需关键参数
            string formId = this.BusinessInfo.GetForm().Id;//获取FromId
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
            errorMsg = BizCommonHelper.CheckParams(this.Context, "SalesOutERPUrl", out interfaceUrl);
            if (!string.IsNullOrEmpty(errorMsg))
            {
                //未配置接口地址，直接记录日志结束程序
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
            var BaseUnitMapping = KDTypeUtil.GetNumMapping(this.Context, "计量单位");
            var CustomerMapping = KDTypeUtil.GetNumMapping(this.Context, "客户");
            DynamicObject[] Bills = BizCommonHelper.GetBillData(this.Context, e.DataEntitys, formId);
            foreach (DynamicObject dy in Bills)
            {
                string erpId = KDTypeUtil.ToString(dy["FErpOutBillId"]);
                if (string.IsNullOrWhiteSpace(erpId))
                {
                    var syncResult = this.SyncData(formId, orgMap, accessToken, interfaceUrl, unAuditUrl, deleteUrl, erpBillType, dy, BaseUnitMapping, CustomerMapping, taxMap, ref sqlArrary);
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
            //更新数据
            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);
        }
        /// <summary>
        /// 同步数据实现
        /// </summary>
        /// <param name="formId"></param>
        /// <param name="orgMap"></param>
        /// <param name="accessToken"></param>
        /// <param name="interfaceUrl"></param>
        /// <param name="dy"></param>
        /// <param name="baseUnitMapping"></param>
        /// <param name="customerMapping"></param>
        /// <param name="taxMap"></param>
        /// <param name="sqlArrary"></param>
        /// <returns></returns>
        private OperateResult SyncData(string formId, JObject orgMap, string accessToken, string interfaceUrl, string unAuditUrl, string deleteUrl, string erpBillType, DynamicObject dy, Dictionary<string, string> baseUnitMapping, Dictionary<string, string> customerMapping, JObject taxMap, ref IList<string> sqlArrary)
        {
            var result = new OperateResult();
            string billNo = KDTypeUtil.ToString(dy["BILLNO"]);
            string fid = dy["Id"].ToString();
            var successErpIds = new List<string>();
            DynamicObjectCollection entitys = dy["SAL_OUTSTOCKENTRY"] as DynamicObjectCollection;
            if (entitys == null || entitys.Count == 0)
            {
                string sqlEmpty = String.Format(@"update T_SAL_OUTSTOCK set FErpOutBillId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                    string.Empty, "同步失败：无明细行", fid);
                sqlArrary.Add(sqlEmpty);
                return new OperateResult()
                {
                    SuccessStatus = false,
                    Message = "同步失败：无明细行",
                    MessageType = MessageType.Warning,
                    PKValue = 0,
                };
            }
            string url = interfaceUrl.ToString() + "?access_token=" + accessToken;
            Dictionary<string, string> requestParam = new Dictionary<string, string>();
            string lastFailMessage = string.Empty;
            bool anyHttpFail = false;
            foreach (DynamicObject entryLine in entitys)
            {
                var requestObj = this.MarkRequestObject(dy, orgMap, customerMapping, baseUnitMapping, taxMap, entryLine);
                string requestStr = JsonConvert.SerializeObject(requestObj);
                JCLocalLog.WriteLog(MateDataName, MateDataName + "拆单同步推送报文(明细Id=" + entryLine["Id"] + "):" + requestStr);
                string responseStr = string.Empty;
                bool isScceuss = HttpHelper.DoPostApi(url, requestParam, requestStr, ref responseStr, "application/json");
                JCLocalLog.WriteLog(MateDataName, MateDataName + "拆单同步接口调用结果" + isScceuss + "返回报文:" + responseStr);
                if (!isScceuss)
                {
                    anyHttpFail = true;
                    if (!string.IsNullOrWhiteSpace(responseStr) && responseStr.Contains("code"))
                    {
                        JObject obj = JObject.Parse(responseStr);
                        string message = obj["message"]?.Value<string>();
                        lastFailMessage = message;
                    }
                    else
                    {
                        lastFailMessage = responseStr;
                    }
                    break;
                }
                try
                {
                    JObject obj = JObject.Parse(responseStr);
                    string code = obj["code"]?.Value<string>();
                    string message = obj["message"]?.Value<string>();
                    if (code == "200")
                    {
                        JToken data = obj["data"];
                        string erpCid = data["code"]?.Value<string>();
                        if (string.IsNullOrWhiteSpace(erpCid))
                        {
                            lastFailMessage = "集团返回成功但未解析到data.id";
                            break;
                        }
                        successErpIds.Add(erpCid);
                        //BizCommonHelper.DoSyncDataAudit(this.Context, dy, accessToken, formId, erpCid);
                    }
                    else
                    {
                        lastFailMessage = message;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    lastFailMessage = ex.Message;
                    break;
                }
            }
            if (successErpIds.Count == entitys.Count && !anyHttpFail && string.IsNullOrEmpty(lastFailMessage))
            {
                string joined = string.Join(",", successErpIds);
                string sql = String.Format(@"update T_SAL_OUTSTOCK set FErpOutBillId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                    joined, "同步成功", fid);
                sqlArrary.Add(sql);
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
                string sql = String.Format(@"update T_SAL_OUTSTOCK set FErpOutBillId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                    string.Empty, failDetail, fid);
                sqlArrary.Add(sql);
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
        /// 封装请求对象
        /// </summary>
        /// <returns></returns>
        /// <summary>
        /// 按单条明细拆单封装请求：对方主表及明细关联标识均使用金蝶明细行内码；仓库取当前明细仓库。
        /// </summary>
        private SalesOutBillRequestDto MarkRequestObject(DynamicObject dyObject, JObject orgMap, Dictionary<string, string> customerMapping, Dictionary<string, string> baseUnitMapping, JObject taxMap, DynamicObject entryLine)
        {
            SalesOutBillRequestDto dto = new SalesOutBillRequestDto();
            var bill = new SalesOutBill();
            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["SaleOrgId"]);
            var erpOrgCode = orgMap[orgNumber].ToString();
            string lineId = entryLine["Id"].ToString();

            bill.org = erpOrgCode;
            bill.code = dyObject["BILLNO"]?.ToString() + "_" + lineId;
            bill.vouchdate = KDTypeUtil.ToDateTime(dyObject["Date"]).ToString("yyyy-MM-dd");

            var cusNum = KDTypeUtil.GetDynamicObjectNumber(dyObject["CustomerID"]);
            if (customerMapping.ContainsKey(cusNum))
            {
                bill.cust = customerMapping[cusNum];
            }
            bill.receiveAccountingBasis = "st_salesout";
            bill.salesoutAccountingMethod = "invoiceConfirm";
            bill.accountOrg = erpOrgCode;
            bill.salesOrg = erpOrgCode;
            bill.invoiceOrg = erpOrgCode;
            bill.srcBillType = "2";
            bill.natCurrency = "CNY";
            bill.currency = "CNY";
            bill.bustype = "A30001";
            bill.salesOutDefineCharacter = new SaleOutBillId() { JD015 = lineId };
            bill._status = "Insert";
            var materialName = KDTypeUtil.GetDynamicObjectName(entryLine["MaterialId"]);
            /** 增加成品叶片物料特殊业务仓库值传递默认值处理  **/
            if (!string.IsNullOrWhiteSpace(materialName) && "可发货叶片".Equals(materialName))
            {
                bill.warehouse = BizCommonHelper.BuildErpWarehouseCode(erpOrgCode, "CK004");
            }
            else
            {
                bill.warehouse = BizCommonHelper.BuildErpWarehouseCode(erpOrgCode, KDTypeUtil.GetDynamicObjectNumber(entryLine["StockID"]));
            }
            /** 增加成品叶片物料特殊业务仓库值传递默认值处理  **/
            var billEntity = new SalesOutBillEntity();
            billEntity.product = erpOrgCode + "_" + KDTypeUtil.GetDynamicObjectNumber(entryLine["MaterialId"]);
            var baseUnit = KDTypeUtil.GetDynamicObjectNumber(entryLine["BaseUnitId"]);
            if (baseUnitMapping.ContainsKey(baseUnit))
            {
                billEntity.stockUnit = baseUnitMapping[baseUnit];
                billEntity.priceUOM = baseUnitMapping[baseUnit];
            }
            billEntity.qty = KDTypeUtil.ToDouble(entryLine["RealQty"]).ToString();
            var rateDouble = KDTypeUtil.ToDouble(entryLine["TaxRate"]).ToString();
            billEntity.taxRate = "1";
            billEntity.taxId = taxMap[rateDouble].ToString();
            billEntity.invExchRate = "1";
            billEntity.oriSum = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entryLine["AllAmount_LC"]), 2).ToString();
            billEntity.invPriceExchRate = "1";
            billEntity.taxUnitPriceTag = true;
            billEntity.unitExchangeType = "0";
            billEntity.salesOutsDefineCharacter = new SaleOutEntityId() { JD016 = lineId, JD017 = lineId, JD018 = lineId };
            billEntity.source = "2";
            billEntity._status = "Insert";
            bill.details = new List<SalesOutBillEntity> { billEntity };
            dto.data = bill;
            return dto;
        }
    }
}
