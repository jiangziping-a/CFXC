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
            var BaseUnitMapping = KDTypeUtil.GetNumMapping(this.Context, "计量单位");
            var CustomerMapping = KDTypeUtil.GetNumMapping(this.Context, "客户");
            DynamicObject[] Bills = BizCommonHelper.GetBillData(this.Context, e.DataEntitys, formId);
            foreach (DynamicObject dy in Bills)
            {
                string erpId = KDTypeUtil.ToString(dy["FErpOrderID"]);
                if (string.IsNullOrWhiteSpace(erpId))
                {
                    var syncResult = this.SyncData(formId, orgMap, accessToken, interfaceUrl, dy, BaseUnitMapping, CustomerMapping, taxMap, ref sqlArrary);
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
        private OperateResult SyncData(string formId, JObject orgMap, string accessToken, string interfaceUrl, DynamicObject dy, Dictionary<string, List<Dictionary<string, string>>> baseUnitMapping, Dictionary<string, List<Dictionary<string, string>>> customerMapping, JObject taxMap, ref IList<string> sqlArrary)
        {
            var result = new OperateResult();
            var requestObj = this.MarkRequestObject(dy, orgMap, customerMapping, baseUnitMapping, taxMap);
            string requestStr = JsonConvert.SerializeObject(requestObj);
            JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团推送报文:" + requestStr);
            Dictionary<string, string> requestParam = new Dictionary<string, string>();
            string responseStr = string.Empty;
            string url = interfaceUrl.ToString() + "?access_token=" + accessToken;
            bool isScceuss = HttpHelper.DoPostApi(url, requestParam, requestStr, ref responseStr, "application/json");
            JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团接口调用结果" + isScceuss + "返回报文:" + responseStr);
            #region 返回结果处理
            if (isScceuss)
            {
                try
                {
                    JObject obj = JObject.Parse(responseStr);
                    string code = obj["code"]?.Value<string>();
                    string message = obj["message"]?.Value<string>();
                    if (code == "200")
                    {
                        JToken data = obj["data"];
                        string erpCid = data["id"]?.Value<string>();
                        string sql = String.Format(@"update T_SAL_OUTSTOCK set FErpOutBillId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                                                    erpCid, "同步成功", dy["Id"].ToString());
                        sqlArrary.Add(sql);
                        //调用审核接口
                        BizCommonHelper.DoSyncDataAudit(this.Context, dy, accessToken, formId);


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
                        string sql = String.Format(@"update T_SAL_OUTSTOCK set FErpOutBillId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                                                    string.Empty, "同步失败：" + message, dy["Id"].ToString());
                        sqlArrary.Add(sql);
                        result = new OperateResult()
                        {
                            SuccessStatus = false,
                            Message = "同步失败：" + message,
                            MessageType = MessageType.Warning,
                            PKValue = 0,
                        };
                    }
                }
                catch (Exception ex)
                {
                    string sql = String.Format(@"update T_SAL_OUTSTOCK set FErpOutBillId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                                                   string.Empty, "同步失败：" + ex.Message, dy["Id"].ToString());
                    sqlArrary.Add(sql);
                    result = new OperateResult()
                    {
                        SuccessStatus = false,
                        Message = "同步失败：" + ex.Message,
                        MessageType = MessageType.Warning,
                        PKValue = 0,
                    };
                }
            }
            else
            {
                string sql = String.Format(@"update T_SAL_OUTSTOCK set FErpOutBillId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                                               string.Empty, "同步失败：" + responseStr, dy["Id"].ToString());
                sqlArrary.Add(sql);
                result = new OperateResult()
                {
                    SuccessStatus = false,
                    Message = "同步失败：" + responseStr,
                    MessageType = MessageType.Warning,
                    PKValue = 0,
                };
            }
            #endregion
            return result;
        }
        /// <summary>
        /// 封装请求对象
        /// </summary>
        /// <returns></returns>
        private SalesOutBillRequestDto MarkRequestObject(DynamicObject dyObject, JObject orgMap, Dictionary<string, List<Dictionary<string, string>>> customerMapping, Dictionary<string, List<Dictionary<string, string>>> baseUnitMapping, JObject taxMap)
        {
            SalesOutBillRequestDto dto = new SalesOutBillRequestDto();

            var bill = new SalesOutBill();

            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["SaleOrgId"]);//销售组织编码
            var orgId = KDTypeUtil.GetDynamicObjectid(dyObject["SaleOrgId"]);//销售组织Id
            var erpOrgCode = orgMap[orgNumber].ToString();//集团对应组织编码

            bill.org = erpOrgCode;
            bill.code = dyObject["BILLNO"]?.ToString();
            bill.vouchdate = KDTypeUtil.ToDateTime(dyObject["Date"]).ToString("yyyy-MM-dd");

            var cusNum = KDTypeUtil.GetDynamicObjectNumber(dyObject["CustomerID"]);
            if (customerMapping.ContainsKey(orgId))
            {
                var cusMapping = customerMapping[orgId];
                string erpCusCode = cusMapping.Where(dict => dict.ContainsKey(cusNum)).Select(dict => dict[cusNum]).FirstOrDefault();
                bill.cust = erpCusCode;
            }
            bill.receiveAccountingBasis = "st_salesout";
            bill.salesoutAccountingMethod = "invoiceConfirm";
            bill.accountOrg = erpOrgCode;
            bill.salesOrg = erpOrgCode;
            bill.invoiceOrg = erpOrgCode;
            bill.srcBillType = "2";
            bill.natCurrency = "CNY";
            bill.currency = "CNY";
            SaleOutBillId billId = new SaleOutBillId() { JD015 = dyObject["Id"].ToString() };
            bill.salesOutDefineCharacter = billId;
            bill._status = "Insert";

            List<SalesOutBillEntity> datils = new List<SalesOutBillEntity>();
            DynamicObjectCollection entitys = dyObject["SAL_OUTSTOCKENTRY"] as DynamicObjectCollection;
            foreach (var entity in entitys)
            {
                var billEntity = new SalesOutBillEntity();
                billEntity.product = erpOrgCode + "_" + KDTypeUtil.GetDynamicObjectNumber(entity["MaterialId"]);

                var baseUnit = KDTypeUtil.GetDynamicObjectNumber(entity["BaseUnitId"]);//主计量单位   
                if (baseUnitMapping.ContainsKey(orgId))
                {
                    var unitMapping = baseUnitMapping[orgId];
                    billEntity.stockUnit = unitMapping.Where(dict => dict.ContainsKey(baseUnit)).Select(dict => dict[baseUnit]).FirstOrDefault();
                    billEntity.priceUOM = unitMapping.Where(dict => dict.ContainsKey(baseUnit)).Select(dict => dict[baseUnit]).FirstOrDefault();
                }
                billEntity.qty = KDTypeUtil.ToDouble(entity["Qty"]).ToString();
                var rateDouble = KDTypeUtil.ToDouble(entity["TaxRate"]).ToString();
                billEntity.taxRate = rateDouble;
                billEntity.taxId = taxMap[rateDouble].ToString();
                billEntity.invExchRate = "1";
                billEntity.oriSum = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["AllAmount_LC"]), 2).ToString();
                billEntity.invPriceExchRate = "1";
                billEntity.taxUnitPriceTag = true;
                billEntity.unitExchangeType = "0";
                var entityIds = new SaleOutEntityId() { JD016 = entity["Id"].ToString(), JD017 = dyObject["Id"].ToString(), JD018 = entity["Id"].ToString() };
                billEntity.salesOutsDefineCharacter = entityIds;
                billEntity.source = "2";
                billEntity._status = "Insert";
                datils.Add(billEntity);
            }
            bill.details = datils;
            dto.data = bill;
            return dto;
        }
    }
}
