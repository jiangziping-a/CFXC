using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Kingdee.BOS.Core.Bill;
using Kingdee.BOS.ServiceHelper;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using Newtonsoft.Json.Linq;
using Kingdee.BOS.JSON;
using Newtonsoft.Json;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.ContractService;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter;
using System.Collections;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Orm;
using Kingdee.BOS.Core.Metadata.Util;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.App;
using Kingdee.BOS.Contracts;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Core;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using Kingdee.BOS;

namespace RB.CTCF.Kingdee.K3Cloud.Task
{
    public class ReFelshDataPurchase : IScheduleService
    {
        public SingleByFieldHelper helper = new SingleByFieldHelper();
        DataConversionInter service = new ContractGetService();
        string orgNumber = null;
        string contractLastDateString = null;
        long orgid = 0;
        DynamicObject FMATERILID = null;


        public void Run(Context ctx, Schedule schedule)
        {
            //获取参数
            if (!schedule.Parameters.IsNullOrEmptyOrWhiteSpace())
            {
                this.contractLastDateString = schedule.Parameters;
            }

            //获取所有公司单据数据
            DynamicObject[] dys = getOrgElate(ctx);

            //所有采购价目表分目录id（FENTRYID）
            List<string> entryids = new List<string>();
            //可以在循环外处理的sql语句
            List<string> sqlArray = new List<string>();
            //合同编号
            IList<string> contractNumbers = new List<string>();
            foreach (DynamicObject bill in dys)
            {
                orgNumber = (bill["FUSEORGID"] as DynamicObject)["Number"].ToString();
                orgid = long.Parse(bill["FUSEORGID_id"].ToString());
                ctx.CurrentOrganizationInfo = new OrganizationInfo();
                ctx.CurrentOrganizationInfo.ID = orgid;
                string VeConfig = CTUtil.GetConfigKey(ctx, "ShuCaiGetPriceList").ToString();
                JObject VeJo = JsonConvert.DeserializeObject<JObject>(VeConfig);
                String readStatus =  VeJo["readStatus"].ToString();
                string[] ves = VeJo["ves"].ToString().Split(',');
                //发起请求获取数据
                foreach (string ve in ves) {
                    JSONObject Array = requestContract(ctx, bill,ve,readStatus);
                    LocalLog.WriteLog("采购价目表：", "请求税号：" + ve, @"价目表定时任务\");
                    if (WebServicesHelper.RequestIsSuccess(Array))
                    {
                        LocalLog.WriteLog("采购价目表：", "返回数据：" + Array, @"价目表定时任务\");
                        //如果请求成功
                        JObject obj = (JsonConvert.DeserializeObject(Array["Service"].ToString())) as JObject;
                        JObject Data = obj["Data"] as JObject;
                        JObject response = Data["Response"] as JObject;
                        if (response.Property("data") == null)
                        {
                            continue;
                        }
                        //遍历每一条数据
                        if ((response["data"] as IList)[0].ToString().Contains("}"))
                        {
                            IList Datas = response["data"] as IList;
                            foreach (JObject data in Datas)
                            {
                                respProcessingData(ctx, data, entryids, sqlArray, contractNumbers);
                            }
                        }
                        else
                        {
                            respProcessingData(ctx, response["data"] as JObject, entryids, sqlArray, contractNumbers);
                        }

                        if (sqlArray.Count > 0)
                        {
                            DBUtils.ExecuteBatch(ctx, sqlArray, 1);
                        }
                        DynamicObject OrgDy = new SingleByFieldHelper().ORGRELATByNumber(ctx, orgNumber);
                        string matCompany = OrgDy["Number"].ToString();  //数采平台组织编码
                        if (contractNumbers.Count > 0)
                        {
                            updateContract(contractNumbers, matCompany, ctx);
                        }
                    }
                }
                //JSONObject Array = requestContract(ctx, bill)
            }
        }


        /// <summary>
        /// 更新合同数据
        /// </summary>
        /// <param name="contractNumbers"></param>
        /// <param name="matCompany"></param>
        public void updateContract(IList<string> contractNumbers, string matCompany, Context ctx)
        {
            //报文组装
            JObject RouteArg = CTUtil.MakeSynHeadData(ServiceIdConst.CONTRACT_STATUS_UPDATE);
            JObject RequestArg = new JObject();
            string contrCode = contractNumbers.Aggregate((x, y) => x + "," + y);
            LocalLog.WriteLog("采购价目表：", "更新合同号：" + contrCode, @"价目表定时任务\");
            RequestArg.Add("contrCode", contrCode);
            RequestArg.Add("matCompany", matCompany);
            //是否读取
            RequestArg.Add("readStatus", 1);   //0否 1是
            JObject Obj = new JObject();
            JObject ServiceArg = new JObject();
            JObject DataArg = new JObject();
            DataArg.Add("Request", RequestArg);
            ServiceArg.Add("Route", RouteArg);
            ServiceArg.Add("Data", DataArg);
            Obj.Add("Service", ServiceArg);
            string context = IsCommonHelper.getJsonSerializ(Obj);
            WebServicesHelper.PostRequest(UrlConst.UPDATECONTRACT_URL, context, ctx);

        }



        public bool respProcessingData(Context ctx, JObject data, List<string> entryids, List<string> sqlArray, IList<string> contractNumbers)
        {
            //处理供应商
            if (!ProcessingSupplier(ctx, data, sqlArray))
            {
                return false;
            }

            //判断是否存在该采购价目表
            DynamicObject ContractPrince = helper.PurchasePriceListByNumber(ctx, data["contrCode"].ToString(), orgNumber);

            long contractFid = ContractPrince == null ? 0 : long.Parse(ContractPrince["id"].ToString());
            //存在则加载表，不存在则创建表
            DynamicObject Bill = insertNewDataByLc(ctx, data, false, contractFid, entryids);
            if (Bill.IsNullOrEmptyOrWhiteSpace())
            {
                return false;
            }
            //分录id用逗号隔开
            string filterIds = entryids.Aggregate((x, y) => x + "," + y);
            string billId = Bill["id"].ToString();
            //获取除参与本次数据以外的相同数据
            DynamicObjectCollection princeEntryDynamics = selectPrinceEntryId(ctx, billId, data["SupplierId_id"].ToString(), data["MaterielId_id"].ToString(), filterIds);
            //将查询的数据设置为失效
            foreach (DynamicObject princeEntryDynamic in princeEntryDynamics)
            {
                //更新禁用行为是
                string _sql1 = String.Format(@"/*dialect*/update T_PUR_PRICELISTENTRY set FDISABLESTATUS='{0}' where FENTRYID='{1}'",
            "A", princeEntryDynamic["FENTRYID"].ToString());
                sqlArray.Add(_sql1);
            }
            contractNumbers.Add(data["contrCode"].ToString());

            return true;
        }

        //根据表中number信息获取合同数据
        public JSONObject requestContract(Context ctx, DynamicObject bill)
        {
            JObject contextJObject = service.GetJObject(ctx, bill);
            if (!contractLastDateString.IsNullOrEmptyOrWhiteSpace())
            {
                //更改请求参数
                CTUtil.setRequestContext(contextJObject, "DateTime", contractLastDateString);
            }
            string requestContext = service.getContext(contextJObject);
            string res = WebServicesHelper.PostHttpRequest(UrlConst.GETCONTRACT_URL, requestContext, ctx);
            JSONObject Array = JsonConvert.DeserializeObject<JSONObject>(res);
            return Array;
        }
        //根据表中number信息获取合同数据
        public JSONObject requestContract(Context ctx, DynamicObject bill,string ve,string readstatus)
        {
            JObject contextJObject = service.GetJObject(ctx, bill);
            if (!contractLastDateString.IsNullOrEmptyOrWhiteSpace())
            {
                //更改请求参数
                CTUtil.setRequestContext(contextJObject, "DateTime", contractLastDateString);
            }
            CTUtil.setRequestContext(contextJObject, "readStatus", readstatus);
            CTUtil.setRequestContext(contextJObject, "vendorOrgcode", ve);
            string requestContext = service.getContext(contextJObject);
            string res = WebServicesHelper.PostHttpRequest(UrlConst.GETCONTRACT_URL, requestContext, ctx);
            JSONObject Array = JsonConvert.DeserializeObject<JSONObject>(res);
            return Array;
        }


        //新增供应商
        public DynamicObject addNewSupplier(Context ctx, JObject jobject, List<string> sqlArray, bool isHavingSource = false, long lbillID = 0)
        {
            //获取表元数据服务
            IMetaDataService service = ServiceHelper.GetService<IMetaDataService>();
            //获取空表信息
            FormMetadata formMetadata = (FormMetadata)service.Load(ctx, "BD_Supplier");
            //创建一个新表对象
            IBillView bv = IsCommonHelper.CreateNewFormObject(ctx, formMetadata.BusinessInfo.GetForm().Id, formMetadata, isHavingSource, lbillID) as IBillView;
            //获取表中的数据对象模型
            DynamicObject Bill = bv.Model.DataObject;
            //TODO设置值
            Bill["Fsrcnumber"] = jobject["vendorCode"].ToString();  //供应商编号
            Bill["Name"] = jobject["vendorName"].ToString();  //供应商名称
            Bill["F_RHDN_SYN_TIME"] = DateTime.Now;  //供应商名称
            Bill["F_RHDN_SYN_STATE"] = "A";  //供应商名称
            object maternumber = Bill["Number"];
            if (maternumber.IsNullOrEmptyOrWhiteSpace())
            {
                Bill["Number"] = Convert.ToString(jobject["vendorOrgcode"]);  //供应商编码
            }

            Bill["UseOrgId_id"] = 1;
            Bill["CreateOrgId_id"] = 1;//默认新增到顶层组织下 
            DynamicObject auditor = null;
            if (!jobject["contrChecker"].IsNullOrEmptyOrWhiteSpace())
            {
                auditor = helper.UserByName(ctx, jobject["contrChecker"].ToString());
            }
            if (!auditor.IsNullOrEmpty())
            {
                Bill["AuditorId_id"] = auditor["id"].ToString();  //审核人
            }
            else
            {
                LocalLog.WriteLog("采购价目表：", "处理数据：" + jobject.ToString(), @"价目表定时任务\未查询到审核人数据\");
                LocalLog.WriteLog("采购价目表：", "未查询到审核人：[contrChecker],星空用户查无此人或不存在该字段", @"价目表定时任务\未查询到审核人数据\");
            }
            Bill["DocumentStatus"] = "C"; //数据为已审核
            DynamicObjectCollection banks = Bill["SupplierBank"] as DynamicObjectCollection;
            DynamicObjectCollection supplierBase = Bill["SupplierBase"] as DynamicObjectCollection;
            DynamicObjectCollection finances = Bill["SupplierFinance"] as DynamicObjectCollection;
            supplierBase[0]["SOCIALCRECODE"] = Convert.ToString(jobject["vendorOrgcode"]);
            banks[0]["CurrencyId_id"] = 1L;
            finances[0]["PayCurrencyId_id"] = 1L;
            //保存
            BusinessDataServiceHelper.Save(ctx, Bill);
            return Bill;
        }


        #region 生成采购价目表信息
        /// <summary>
        /// 从接口获取数据生成表，返回生成表
        /// </summary>
        /// <param name="ctx"></param>
        /// <returns></returns>
        public DynamicObject insertNewDataByLc(Context ctx, JObject jobject, bool isHavingSource = false, long lbillID = 0, List<string> entryIds = null)
        {
            //获取表元数据服务
            IMetaDataService service = ServiceHelper.GetService<IMetaDataService>();
            //获取空表信息
            FormMetadata formMetadata = (FormMetadata)service.Load(ctx, "PUR_PriceCategory");
            //创建一个新表对象
            IBillView bv;
            try
            {
                bv = IsCommonHelper.CreateNewFormObject(ctx, formMetadata.BusinessInfo.GetForm().Id, formMetadata, isHavingSource, lbillID) as IBillView;
            }
            catch (Exception ex)
            {
                LocalLog.WriteLog("采购价目表：", "创建价目表错误数据：" + jobject.ToString(), @"价目表定时任务\错误数据\");
                LocalLog.WriteLog("采购价目表：", "报错原因" + ex.Message, @"价目表定时任务\错误数据\");
                return null;
            }
            //获取表中的数据对象模型
            DynamicObject Bill = bv.Model.DataObject;

            //为了防止取数为空处理
            List<string> strings = new List<string>();
            strings.Add("contrName");
            strings.Add("contrCode");
            strings.Add("contrMethod");
            strings.Add("contrQdrq");
            strings.Add("contrCreatedate");
            strings.Add("contrLastchgdate");
            strings.Add("payMethod");
            strings.Add("contrChecker");
            strings.Add("contrQdr");
            strings.Add("contrDfqdr");
            strings.Add("matUnit");
            strings.Add("reqDate");
            strings.Add("matPlatcode");
            strings.Add("contrQuantity");
            strings.Add("contrPrice");
            strings.Add("taxRate");
            strings.Add("contrAmount");
            strings.Add("taxInprice");
            strings.Add("taxInvalue");
            strings.Add("unloadAddress");
            strings.Add("taxValue");
            strings.Add("contrStartdate");
            strings.Add("contrEnddate");
            strings.Add("dataSources");
            strings.Add("contrQuantity");
            IsCommonHelper.JObjectFillNull(jobject, strings);
            //对数据进行赋值
            Bill["Name"] = jobject["contrName"].ToString();  //合同名称     
            Bill["Number"] = jobject["contrCode"].ToString();  //合同编号
            Bill["FlcontractNumber"] = jobject["contrCode"].ToString();  //合同编号
            Bill["FcontrMethod"] = jobject["contrMethod"].ToString();  //类型名称
            Bill["CreateOrgId_id"] = long.Parse(jobject["FUseOrgId_id"].ToString());  //采购组织
            //Bill["CreateOrgId_id"] = orgid;  //采购组织
            Bill["UseOrgId_id"] = long.Parse(jobject["FUseOrgId_id"].ToString());
            Bill["SupplierId_id"] = long.Parse(jobject["SupplierId_id"].ToString());  //供应商
            if (!jobject["contrQdrq"].ToString().IsEmpty())
            {
                Bill["FcontrQdrq"] = DateTime.ParseExact(jobject["contrQdrq"].ToString(), "yyyyMMdd", null);//签订日期
            }
            Bill["F_QOVL_CreateTime"] = Convert.ToString(jobject["contrCreatedate"]);  //创建日期
 
            //Bill["ModifyDate"] = Convert.ToString(jobject["contrLastchgdate"]); //修改日期
            Bill["CreateDate"] = DateTime.ParseExact(jobject["contrCreatedate"].ToString(), "yyyyMMdd", null);  //创建日期
            Bill["ModifyDate"] = DateTime.ParseExact(jobject["contrLastchgdate"].ToString(), "yyyy-MM-dd HH:mm:ss", null);
            Bill["F_QOVL_MoDifyTime"] = Convert.ToString(jobject["contrLastchgdate"]); //修改日期
            Bill["FpayMethod"] = Convert.ToString(jobject["payMethod"]); //付款方式
            Bill["FcontrQdrName"] = jobject["contrChecker"].ToString();  //签订人
            Bill["FcontrCheckerName"] = jobject["contrQdr"].ToString();  //审核人 
            Bill["FcontrDfqdrName"] = jobject["contrDfqdr"].ToString();  //对方签订人 
            Bill["IsIncludedTax"] = false;   //含税
            Bill["DocumentStatus"] = "C";  //单据状态
            Bill["CurrencyID_id"] = 1L;   //币别


            //明细信息
            DynamicObjectCollection pricelistEntry = Bill["PriceListEntry"] as DynamicObjectCollection;
            //添加明细信息
            DynamicObject UnitId = helper.UnitByName(ctx, jobject["matUnit"].ToString());
            string reqDate = jobject["reqDate"].IsNullOrEmptyOrWhiteSpace() ? "" : jobject["reqDate"].ToString();
            DynamicObject entry = new DynamicObject(pricelistEntry.DynamicCollectionItemPropertyType)
            {

                ["DisableStatus"] = "B",
                ["RowAuditStatus"] = "A", //行审核状态


            };
            entry["MaterialId_id"] = long.Parse(jobject["MaterielId_id"].ToString());  //物料
            entry["MaterialId"] = FMATERILID;  //物料
            KeyAssignment(entry, "FmatPlatcode", jobject, "matPlatcode");//平台物料编号
            KeyAssignment(entry, "FmatSpec", jobject, "matSpec");//数采规格型号
            KeyAssignment(entry, "FmatUnit", jobject, "matUnit");//数采计价单位
            KeyAssignment(entry, "Fquantity", jobject, "contrQuantity");//数采合同数量
            KeyAssignment(entry, "Price", jobject, "contrPrice");//数采合同数量
            KeyAssignment(entry, "TaxRate", jobject, "taxRate");//税率
            KeyAssignment(entry, "FcontrAmount", jobject, "contrAmount");//数采不含税金额
            KeyAssignment(entry, "TaxPrice", jobject, "taxInprice");//含税单价
            KeyAssignment(entry, "FtaxInvalue", jobject, "taxInvalue");//数采含税金额
            KeyAssignment(entry, "FunloadAddress", jobject, "unloadAddress");//数采交货地点
            KeyAssignment(entry, "FtaxValue", jobject, "taxValue");//数采税额
            entry["F_QOVL_afteredittime"] = Convert.ToString(jobject["contrLastchgdate"]); //修改日期
            if (!jobject["contrStartdate"].ToString().IsEmpty())
            {
                entry["EffectiveDate"] = Convert.ToDateTime(DateTime.ParseExact(jobject["contrStartdate"].ToString(), "yyyyMMdd", null));
                //entry["EffectiveDate"] = DateTime.ParseExact(jobject["contrStartdate"].ToString(), "yyyyMMdd", null);//价格执行开始时间
            }
            if (!jobject["contrEnddate"].ToString().IsEmpty())
            {
                entry["ExpiryDate"] = Convert.ToDateTime(DateTime.ParseExact(jobject["contrEnddate"].ToString(), "yyyyMMdd", null));
                //entry["ExpiryDate"] = DateTime.ParseExact(jobject["contrEnddate"].ToString(), "yyyyMMdd", null);//价格执行结束时间
            }
            KeyAssignment(entry, "SrcBillNo", jobject, "dataSources");//数据来源
            entry["FmatIfPlat"] = Convert.ToString(jobject["matIfPlat"]).EqualsIgnoreCase("是") ? "1" : "0";   //是否采集

            if (lbillID == 0)
            {
                pricelistEntry.Clear();
            }
            if (!reqDate.IsNullOrEmptyOrWhiteSpace())
            {
                entry["FreqDate"] = reqDate; //  交货期
            }
            if (UnitId != null)
            {
                entry["UnitId_id"] = long.Parse(UnitId["id"].ToString()); //计价单位
            }

            pricelistEntry.Add(entry);
            //更新字段信息
            //IsCommonHelper.RefreFieldOrm(strings, bv);
            //生成价目表
            try
            {
                Bill["ApproveDate"] = DateTime.Now;  //审核日期
                BusinessDataServiceHelper.Save(ctx, Bill);
            }
            catch (Exception ex)
            {

                LocalLog.WriteLog("采购价目表：", "保存价目表错误数据：" + jobject.ToString(), @"价目表定时任务\错误数据\");
                LocalLog.WriteLog("采购价目表：", "报错原因：" + ex.Message, @"价目表定时任务\错误数据\");
                return null;
            }

            if (entryIds != null)
            {
                entryIds.Add(entry["id"].ToString());
            }
            return Bill;

        }
        #endregion

        #region 根据供应商id，物料id，和需要过滤的id查询是否存在除本条数据以外的生效数据
        public DynamicObjectCollection selectPrinceEntryId(Context ctx, string princeId, string supplierId, string materielId, string filterId)
        {
            //用当前采购价目表当中的物料编号和供应商去查询是否存在相同并且生效的数据存在则改为不生效
            string sql = String.Format(@"/*dialect*/
                                      --采购价目表
                                       select a.FID,b.FENTRYID,b.FMATERIALID,a.FSUPPLIERID from T_PUR_PRICELIST a
right join T_PUR_PRICELISTENTRY b
on a.FID = b.FID
where a.FUSEORGID={0} and a.FSUPPLIERID={1} and b.FMATERIALID={2} and b.FENTRYID not in({3})  and b.FDISABLESTATUS='B';",
                                                      orgid, supplierId, materielId, filterId);
            //查询出数据
            return DBUtils.ExecuteDynamicObject(ctx, sql);
        }
        #endregion

        //处理供应商
        private bool ProcessingSupplier(Context ctx, JObject data, List<string> sqlArray)
        {
            data.Add("FUseOrgId_id", orgid);
            ctx.CurrentOrganizationInfo.ID = 1;

            //根据税号查询供应商
            DynamicObject supplier = helper.supplierByVendorOrgcode(ctx, data["vendorOrgcode"].ToString());
            if (data.Property("matCode") == null)
            {
                LocalLog.WriteLog("采购价目表：", "处理数据：" + data.ToString(), @"价目表定时任务\错误数据\");
                LocalLog.WriteLog("采购价目表：", "不存在matCode物料编码字段", @"价目表定时任务\错误数据\");
                return false;
            }
            FMATERILID = helper.MaterielByNumber(ctx, data["matCode"].ToString());
            if (FMATERILID.IsNullOrEmpty())
            {
                //顶层组织不存在该物料时尝试获取顶层组织下物料
                ctx.CurrentOrganizationInfo.ID = orgid;
                FMATERILID = helper.MaterielByNumber(ctx, data["matCode"].ToString());
                if (FMATERILID.IsNullOrEmpty())
                {
                    LocalLog.WriteLog("采购价目表：", "处理数据：" + data.ToString(), @"价目表定时任务\错误数据\");
                    LocalLog.WriteLog("采购价目表：", "处理供应商时未查询物料编码为" + data["matCode"].ToString() + "数据", @"价目表定时任务\错误数据\");
                    return false;
                }
                ctx.CurrentOrganizationInfo.ID = 1;
            }
            data.Add("MaterielId_id", FMATERILID["id"].ToString());
            long supplierId;
            if (supplier == null)
            {
                //顶层组织不存在时新增供应商
                supplierId = 0;

            }
            else
            {
                //顶层组织存在时修改顶层组织供应商信息
                supplierId = long.Parse(supplier["id"].ToString());

            }
            data.Add("SupplierId_id", supplierId);
            //当前组织保存供应商
            addNewSupplier(ctx, data, sqlArray, false, supplierId);
            ctx.CurrentOrganizationInfo.ID = orgid;
            return true;

        }



        //根据编码获取组织信息
        private static DynamicObject[] getOrgElate(Context ctx, string FNumber = null)
        {
            //var formMeta = MetaDataServiceHelper.Load(ctx, "RHDN_ORG_RELAT") as FormMetadata;
            FormMetadata formMeta;
            try
            {
                formMeta = MetaDataServiceHelper.Load(ctx, "QOVL_ORG_RELAT") as FormMetadata;
            }
            catch (Exception)
            {
                formMeta = MetaDataServiceHelper.Load(ctx, "RHDN_ORG_RELAT") as FormMetadata;

            }
            OQLFilter filterItems = null;
            if (FNumber != null)
            {
                string filterNumber = string.Format("FNumber='{0}'", FNumber);
                filterItems = OQLFilter.CreateHeadEntityFilter(filterNumber);
            }
            DynamicObject[] objs = BusinessDataServiceHelper.Load(ctx, formMeta.BusinessInfo, null, filterItems);
            return objs;
        }


        private static string GetOpMsg(IOperationResult result)
        {
            string Msg = string.Empty;
            if (result.ValidationErrors != null && result.ValidationErrors.Count > 0)
            {
                int i = 1;
                foreach (var item in result.ValidationErrors)
                {
                    Msg += i + "[" + item.DisplayToFieldKey + "]" + item.Message;
                    i++;
                }
            }
            else if (result.OperateResult != null && result.OperateResult.Any())
            {
                foreach (var item in result.OperateResult)
                {
                    if (!item.SuccessStatus)
                    {
                        Msg += item.Message;
                    }
                }
            }
            else if (!string.IsNullOrWhiteSpace(result.InteractionContext.SimpleMessage))
            {
                Msg += result.InteractionContext.SimpleMessage;
            }
            return Msg;
        }

        private static void KeyAssignment(DynamicObject entry, string entrykey, JObject jo, string jokey)
        {
            if (!(jo[jokey].IsNullOrEmptyOrWhiteSpace() || jo[jokey].ToString().IsNullOrEmptyOrWhiteSpace()
                ))
            {
                if (jo[jokey].ToString().Trim().EqualsIgnoreCase("0E-8") || jo[jokey].ToString().Trim().EqualsIgnoreCase("0"))
                {
                    entry[entrykey] = 0;
                }
                else
                {
                    entry[entrykey] = jo[jokey].ToString();
                }
            }
        }

    }
}
