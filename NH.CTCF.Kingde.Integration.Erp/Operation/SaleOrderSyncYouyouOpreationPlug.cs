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
    [Description("销售订单同步集团用友操作插件"), HotUpdate]
    public class SaleOrderSyncYouyouOpreationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "销售订单";
        public override void AfterExecuteOperationTransaction(AfterExecuteOperationTransaction e)
        {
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
            errorMsg = BizCommonHelper.CheckParams(this.Context, "SalerOrderERPUrl", out interfaceUrl);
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
                    var sfsb = KDTypeUtil.ToString(dy["F_QLRH_Text_re5"]);
                    if (!string.IsNullOrWhiteSpace(sfsb) && "是".Equals(sfsb))//判断是否需要上报
                    {
                        var syncResult = this.SyncData(formId, orgMap, accessToken, interfaceUrl, dy, BaseUnitMapping, CustomerMapping, taxMap, ref sqlArrary);
                        result.OperateResult.Add(syncResult);
                    }
                    else
                    {
                        result.OperateResult.Add(new OperateResult()
                        {
                            SuccessStatus = false,
                            Message = "该数据无需上报集团！",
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
        /// 同步实现
        /// </summary>
        /// <param name="orgMap"></param>
        /// <param name="accessToken"></param>
        /// <param name="interfaceUrl"></param>
        /// <param name="dy"></param>
        /// <param name="baseUnitMapping"></param>
        /// <param name="customerMapping"></param>
        /// <param name="taxMap"></param>
        /// <param name="sqlArrary"></param>
        /// <returns></returns>
        private OperateResult SyncData(string formId, JObject orgMap, string accessToken, string interfaceUrl, DynamicObject dyObject, Dictionary<string, List<Dictionary<string, string>>> baseUnitMapping, Dictionary<string, List<Dictionary<string, string>>> customerMapping, JObject taxMap, ref IList<string> sqlArrary)
        {
            var result = new OperateResult();

            var bill = new OrderBill();

            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["SaleOrgId"]);//销售组织编码
            var orgId = KDTypeUtil.GetDynamicObjectid(dyObject["SaleOrgId"]);//销售组织Id
            var erpOrgCode = orgMap[orgNumber].ToString();//集团对应组织编码  

            bill.SalesOrgId = erpOrgCode;
            bill.SettlementOrgId = erpOrgCode;
            bill.TransactionTypeId = "SO002";
            bill.Code = dyObject["BILLNO"]?.ToString();
            bill.VouchDate = KDTypeUtil.ToDateTime(dyObject["Date"]).ToString("yyyy-MM-dd");

            var cusNum = KDTypeUtil.GetDynamicObjectNumber(dyObject["CustId"]);
            if (customerMapping.ContainsKey(orgId))
            {
                var cusMapping = customerMapping[orgId];
                string erpCusCode = cusMapping.Where(dict => dict.ContainsKey(cusNum)).Select(dict => dict[cusNum]).FirstOrDefault();
                bill.AgentId = erpCusCode;
                bill.InvoiceAgentId = erpCusCode;
            }
            bill.OrderPricesCurrency = "CNY";
            bill.OrderPricesNatCurrency = "CNY";
            bill.OrderPricesTaxInclusive = true;
            bill.OrderPricesExchRate = 0;
            bill.OrderPricesExchangeRateType = "01";
            bill.Status = "Insert";

            var billIds = new OrderBillId();
            billIds.BillId = dyObject["Id"].ToString();
            bill.OrderDefineCharacter = billIds;
            //财务信息中获取表头金额 
            DynamicObjectCollection fiinances = dyObject["SaleOrderFinance"] as DynamicObjectCollection;
            if (fiinances.Count > 0)
            {
                DynamicObject finnace = fiinances[0];
                bill.PayMoney = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(finnace["BillAllAmount"]), 2);
                bill.OrderPricesOrderPayMoneyDomesticTaxfree = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(finnace["BillAmount"]), 2);
            }
            else
            {
                bill.PayMoney = decimal.Zero;
                bill.OrderPricesOrderPayMoneyDomesticTaxfree = decimal.Zero;
            }
            DynamicObjectCollection entitys = dyObject["SaleOrderEntry"] as DynamicObjectCollection;
            List<OrderDetail> childList = new List<OrderDetail>();
            foreach (var entity in entitys)
            {
                var orderEntity = new OrderDetail();
                orderEntity.ProductId = erpOrgCode + "_" + KDTypeUtil.GetDynamicObjectNumber(entity["MaterialId"]);
                orderEntity.SubQty = KDTypeUtil.ToDouble(entity["Qty"]).ToString();
                orderEntity.Qty = KDTypeUtil.ToDouble(entity["Qty"]).ToString();
                orderEntity.StockOrgId = erpOrgCode;
                orderEntity.OriTaxUnitPrice = KDTypeUtil.ToDouble(entity["TaxPrice"]).ToString(); //KDTypeUtil.ToDecimal(entity["TaxPrice"]);
                orderEntity.OriSum = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["AllAmount"]), 2);
                orderEntity.OriSum = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["AllAmount"]), 2);
                var rateDouble = KDTypeUtil.ToDouble(entity["TaxRate"]).ToString();
                orderEntity.TaxId = taxMap[rateDouble].ToString();
                orderEntity.OrderDetailPricesOriTax = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["TaxAmount"]), 2);
                orderEntity.ConsignTime = KDTypeUtil.ToDateTime(entity["DeliveryDate"]).ToString("yyyy-MM-dd");

                var saleUnit = KDTypeUtil.GetDynamicObjectNumber(entity["UnitId"]);//销售单位 
                var baseUnit = KDTypeUtil.GetDynamicObjectNumber(entity["BaseUnitId"]);//主计量单位 
                if (baseUnitMapping.ContainsKey(orgId))
                {
                    var unitMapping = baseUnitMapping[orgId];
                    orderEntity.IProductAuxUnitId = unitMapping.Where(dict => dict.ContainsKey(saleUnit)).Select(dict => dict[saleUnit]).FirstOrDefault();
                    orderEntity.MasterUnitId = unitMapping.Where(dict => dict.ContainsKey(baseUnit)).Select(dict => dict[baseUnit]).FirstOrDefault();
                }

                var entityIds = new OrderDetailDefine();
                entityIds.BillId = dyObject["Id"].ToString();
                entityIds.EntityId = entity["Id"].ToString();
                entityIds.MxId = entity["Id"].ToString();
                orderEntity.OrderDetailDefineCharacter = entityIds;

                orderEntity.OrderDetailPricesNatSum = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["AllAmount"]), 2);
                orderEntity.OrderDetailPricesNatMoney = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["Amount"]), 2);
                orderEntity.InvExchRate = 1;
                orderEntity.UnitExchangeTypePrice = 0;
                orderEntity.OrderDetailPricesNatUnitPrice = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["Price"]), 2);
                orderEntity.InvPriceExchRate = 1;
                orderEntity.OrderDetailPricesOriMoney = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["Amount"]), 2);
                orderEntity.PriceQty = KDTypeUtil.ToDouble(entity["Qty"]).ToString();
                orderEntity.IProductUnitId = orderEntity.MasterUnitId;
                orderEntity.OrderDetailPricesnatTaxUnitPrice = KDTypeUtil.ToDouble(entity["TaxPrice"]).ToString();
                orderEntity.OrderProductType = "SALE";
                orderEntity.SettlementOrgId = erpOrgCode;
                orderEntity.OrderDetailPricesNatTax = orderEntity.OrderDetailPricesOriTax;
                orderEntity.UnitExchangeType = 0;
                orderEntity.OrderDetailPricesOriUnitPrice = BizCommonHelper.TruncateDecimal(KDTypeUtil.ToDecimal(entity["Price"]), 2);
                orderEntity.Status = "Insert";

                childList.Add(orderEntity);
            }
            bill.OrderDetails = childList;
            SalerOrderRequestDto orderRequest = new SalerOrderRequestDto();
            orderRequest.data = bill;
            string requestStr = JsonConvert.SerializeObject(orderRequest);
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
                    // BusCommonResultDto atDto = JsonConvert.DeserializeObject<BusCommonResultDto>(responseStr);
                    if (code == "200")
                    {
                        JToken data = obj["data"];
                        string erpCid = data["id"]?.Value<string>();
                        string sql = String.Format(@"update T_SAL_ORDER set FErpOrderId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                                                    erpCid, "同步成功", dyObject["Id"].ToString());
                        sqlArrary.Add(sql);
                        //调用审核接口
                        BizCommonHelper.DoSyncDataAudit(this.Context, dyObject, accessToken, formId);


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
                        string sql = String.Format(@"update T_SAL_ORDER set FErpOrderId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                                                    string.Empty, "同步失败：" + message, dyObject["Id"].ToString());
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
                    string sql = String.Format(@"update T_SAL_ORDER set FErpOrderId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                                                   string.Empty, "同步失败：" + ex.Message, dyObject["Id"].ToString());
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
                string sql = String.Format(@"update T_SAL_ORDER set FErpOrderId = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                                               string.Empty, "同步失败：" + responseStr, dyObject["Id"].ToString());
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
    }
}
