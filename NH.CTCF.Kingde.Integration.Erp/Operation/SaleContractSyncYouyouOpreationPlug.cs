using Kingdee.BOS.App.Core;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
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
    [Description("销售合同同步集团用友操作插件"), HotUpdate]
    public class SaleContractSyncYouyouOpreationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "销售合同";
        /// <summary>
        /// 添加字段
        /// </summary>
        /// <param name="e"></param>
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            #region 增加同步信息所需字段
            e.FieldKeys.Add("FSALEORGID");//销售组织
            e.FieldKeys.Add("FDate");//日期
            e.FieldKeys.Add("FValiStartDate");//有效起始日期
            e.FieldKeys.Add("FCUSTID");//客户
            e.FieldKeys.Add("FSETTLECURRID");//结算币别
            e.FieldKeys.Add("FCRMContractEntry");//合同子表 
            e.FieldKeys.Add("FCRMContractEntry.MaterialId");//物料
            e.FieldKeys.Add("FCRMContractEntry.Qty");//销售数量
            e.FieldKeys.Add("FCRMContractEntry.FPRICEUNITID");//计价单位
            e.FieldKeys.Add("FCRMContractEntry.UnitId");//销售单位 
            e.FieldKeys.Add("FCRMContractEntry.BaseUnitId");//主计量单位 
            e.FieldKeys.Add("FCRMContractEntry.TaxPrice");//含税单价
            e.FieldKeys.Add("FCRMContractEntry.AllAmount");//含税金额 
            e.FieldKeys.Add("FCRMContractEntry.FTAXRATE");//税率
            e.FieldKeys.Add("FCRMContractEntry.FTAXAMOUNT");//税额
            e.FieldKeys.Add("FCRMContractEntry.Price");//无税单价
            e.FieldKeys.Add("FCRMContractEntry.FPRICEUNITQTY");//计价数量  
            e.FieldKeys.Add("FCRMContractEntry.FAMOUNT");//无税金额
            e.FieldKeys.Add("FCRMContractEntry.Amount_LC");//本币无税金额
            e.FieldKeys.Add("FErContractID");//集团合同ID
            #endregion
        }
        /// <summary>
        /// 操作完成后调用接口
        /// </summary>
        /// <param name="e"></param>
        public override void AfterExecuteOperationTransaction(AfterExecuteOperationTransaction e)
        {
            DBService dbService = new DBService();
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
            errorMsg = BizCommonHelper.CheckParams(this.Context, "SaleConcratErpUrl", out interfaceUrl);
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
            Object[] ids = new object[e.DataEntitys.Length];
            int i = 0;
            long fid = 0;
            foreach (DynamicObject dy in e.DataEntitys)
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
            FormMetadata formMeta = MetaDataServiceHelper.Load(this.Context, "CRM_Contract") as FormMetadata;
            DynamicObject[] Bills = BusinessDataServiceHelper.Load(this.Context, ids, formMeta.BusinessInfo.GetDynamicObjectType());
            foreach (DynamicObject dy in Bills)
            {
                string erpId = KDTypeUtil.ToString(dy["FErContractID"]);
                if (string.IsNullOrWhiteSpace(erpId))
                {
                    var syncResult = this.SyncData(orgMap, accessToken, interfaceUrl, dy, BaseUnitMapping, CustomerMapping, taxMap, ref sqlArrary);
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
        /// 同步实现
        /// </summary>
        /// <param name="orgMap"></param>
        /// <param name="accessToken"></param>
        /// <param name="interfaceUrl"></param>
        /// <param name="dyObject"></param>
        /// <returns></returns>
        private OperateResult SyncData(JObject orgMap, string accessToken, string interfaceUrl, DynamicObject dyObject, Dictionary<string, List<Dictionary<string, string>>> BaseUnitMapping, Dictionary<string, List<Dictionary<string, string>>> CustomerMapping, JObject TaxMap, ref IList<string> sqlArrary)
        {
            var result = new OperateResult();
            var bill = new SaleBill();
            #region 主表数据处理
            var orgNumber = KDTypeUtil.GetDynamicObjectNumber(dyObject["FSALEORGID"]);//销售组织编码
            var orgId = KDTypeUtil.GetDynamicObjectid(dyObject["FSALEORGID"]);//销售组织Id
            var erpOrgCode = orgMap[orgNumber].ToString();//集团对应组织编码  
            bill.salesOrgId = erpOrgCode;
            bill.transactionTypeId = "SCT-001";
            bill.contractCtrlType = "2";
            bill.code = dyObject["BILLNO"]?.ToString();
            bill.name = dyObject["FName"]?.ToString();
            bill.contractStatus = 0L;
            bill.vouchdate = KDTypeUtil.ToDateTime(dyObject["FDate"]).ToString("yyyy-MM-dd");
            bill.planEffectiveDate = KDTypeUtil.ToDateTime(dyObject["FValiStartDate"]).ToString("yyyy-MM-dd");
            bill.currency = "CNY";
            bill.natCurrency = "CNY";
            bill.exchangeRateType = "01";
            bill.exchRate = 1L;
            var billId = new SaleBillId() { JD015 = dyObject["Id"].ToString() };
            bill.salesContractDefineCharacter = billId;
            bill._status = "Insert";
            var cusNum = KDTypeUtil.GetDynamicObjectNumber(dyObject["FBDCUSTID"]);
            if (CustomerMapping.ContainsKey(orgId))
            {
                var cusMapping = CustomerMapping[orgId];
                string erpCusCode = cusMapping.Where(dict => dict.ContainsKey(cusNum)).Select(dict => dict[cusNum]).FirstOrDefault();
                bill.agentId = erpCusCode;
                bill.invoiceAgentId = erpCusCode;
            }
            #endregion
            DynamicObjectCollection entitys = dyObject["FCRMContractEntry"] as DynamicObjectCollection;
            List<SaleEntitys> childList = new List<SaleEntitys>();
            #region 子表数据处理
            foreach (DynamicObject entity in entitys)
            {
                SaleEntitys child = new SaleEntitys();
                child.productId = erpOrgCode + "_" + KDTypeUtil.GetDynamicObjectNumber(entity["MaterialId"]);
                child.subQty = KDTypeUtil.ToDecimal(entity["Qty"]);
                child.qty = KDTypeUtil.ToDecimal(entity["FPRICEUNITQTY"]);
                child.priceQty = KDTypeUtil.ToDecimal(entity["FPRICEUNITQTY"]);
                var priceUnit = KDTypeUtil.GetDynamicObjectNumber(entity["FPRICEUNITID"]);//计价单位  
                var saleUnit = KDTypeUtil.GetDynamicObjectNumber(entity["UnitId"]);//销售单位
                var baseUnit = KDTypeUtil.GetDynamicObjectNumber(entity["BaseUnitId"]);//主计量单位 
                if (BaseUnitMapping.ContainsKey(orgId))
                {
                    var unitMapping = BaseUnitMapping[orgId];
                    child.cqtUnitId = unitMapping.Where(dict => dict.ContainsKey(priceUnit)).Select(dict => dict[priceUnit]).FirstOrDefault();
                    child.saleunitId = unitMapping.Where(dict => dict.ContainsKey(saleUnit)).Select(dict => dict[saleUnit]).FirstOrDefault();
                    child.masterUnitId = unitMapping.Where(dict => dict.ContainsKey(baseUnit)).Select(dict => dict[baseUnit]).FirstOrDefault();
                }
                string rate = KDTypeUtil.ToString(entity["FTAXRATE"]);
                var rateDouble = KDTypeUtil.ToDouble(entity["FTAXRATE"]).ToString(); ;
                child.taxcCodeId = TaxMap[rateDouble].ToString();
                child.taxRate = KDTypeUtil.ToDecimal(entity["FTAXRATE"]);
                child.oriTaxUnitPrice = KDTypeUtil.ToDecimal(entity["TaxPrice"]);
                child.natTaxUnitPrice = KDTypeUtil.ToDecimal(entity["TaxPrice"]);
                child.oriSum = KDTypeUtil.ToDecimal(entity["AllAmount"]);
                child.natSum = KDTypeUtil.ToDecimal(entity["AllAmount"]);

                child.oriTax = KDTypeUtil.ToDecimal(entity["FTAXAMOUNT"]);
                child.natTax = KDTypeUtil.ToDecimal(entity["FTAXAMOUNT"]);
                child.invPriceExchRate = 1L;
                child.oriUnitPrice = KDTypeUtil.ToDecimal(entity["Price"]);
                child.oriMoney = KDTypeUtil.ToDecimal(entity["FAMOUNT"]);
                child.invExchRate = 1L;
                child.natMoney = KDTypeUtil.ToDecimal(entity["Amount_LC"]);
                child.natUnitPrice = KDTypeUtil.ToDecimal(entity["Price"]);
                child.finOrgId = erpOrgCode;
                child._status = "Insert";
                child.contractObjectDefineCharacter = new SaleEntityId() { JD016 = entity["Id"].ToString() };
                childList.Add(child);

            }
            bill.childs = childList;
            #endregion
            SaleConcratRequestDto requestDto = new SaleConcratRequestDto();
            requestDto.data = bill;
            string requestStr = JsonConvert.SerializeObject(requestDto);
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
                        string sql = String.Format(@"update T_CRM_CONTRACT set FErContractID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
                                                    erpCid, "同步成功", dyObject["Id"].ToString());
                        sqlArrary.Add(sql);
                        //调用审核接口
                        this.DoSyncDataAudit(dyObject, accessToken);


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
                        string sql = String.Format(@"update T_CRM_CONTRACT set FErContractID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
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
                    string sql = String.Format(@"update T_CRM_CONTRACT set FErContractID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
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
                string sql = String.Format(@"update T_CRM_CONTRACT set FErContractID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FID='{2}'",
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

        /// <summary>
        /// 调用集团审核接口
        /// </summary>
        /// <param name="Bills"></param>
        /// <param name="token"></param>
        private void DoSyncDataAudit(DynamicObject Bills, string token)
        {
            string unAuditUrl = KDTypeUtil.GetConfigKey(this.Context, "ErpUnAuditUrl").ToString();
            string canclAuditUrl = unAuditUrl.ToString() + "?access_token=" + token;
            string formId = this.BusinessInfo.GetForm().Id;//获取FromId
            string accessToken = BizCommonHelper.GetAssessToken(this.Context);
            var fromMapping = KDTypeUtil.GetConfigKey(this.Context, "FromTypeMapping").ToString();
            JObject fromMap = JsonConvert.DeserializeObject<JObject>(fromMapping);
            var tableMapping = KDTypeUtil.GetConfigKey(this.Context, "TableMapping").ToString();
            JObject tableMap = JsonConvert.DeserializeObject<JObject>(tableMapping);
            var erpKeyMapping = KDTypeUtil.GetConfigKey(this.Context, "ErpKeyMapping").ToString();
            JObject erpKeyMap = JsonConvert.DeserializeObject<JObject>(erpKeyMapping);
            Dictionary<string, string> requestParam = new Dictionary<string, string>();
            string tableName = tableMap[formId].ToString();//表名
            string erpKey = erpKeyMap[formId].ToString();//集团对应单据主键字段名
            string erpBillType = fromMap[formId].ToString();//集团对单据类型编码

            string billId = KDTypeUtil.ToString(Bills["Id"]);
            string BILLNO = KDTypeUtil.ToString(Bills["BILLNO"]);

            CancelDto cdto = new CancelDto();
            cdto.data = new CancelData() { srcbilltype = erpBillType, srcid = billId, isaudit = true };

            string cancelStr = JsonConvert.SerializeObject(cdto);
            JCLocalLog.WriteLog(erpBillType, BILLNO + ":调用集团审核接口送报文:" + cancelStr);
            string cancelResponse = string.Empty;
            bool cancelResult = HttpHelper.DoPostApi(canclAuditUrl, requestParam, cancelStr, ref cancelResponse, "application/json");
            JCLocalLog.WriteLog(erpBillType, BILLNO + "调用集团审核接口结果：" + cancelResult + "返回报文:" + cancelResponse);

        }


    }
}
