using Kingdee.BOS;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using Newtonsoft.Json.Linq;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Kingdee.BOS.Core.Warn.Enums.WarnEnums;

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.PurchaseOrderService
{
    /// <summary>
    /// 实现DataConversionInter方法
    /// 方法解释参考接口
    /// </summary>
    public class PurchaseOrderSynService : DataConversionInter
    {
        private string msg;

        public string Msg { get => msg; set => msg = value; }

        public string getMsg()
        {
            return this.Msg;
        }
        public string getContext(object o)
        {
            return IsCommonHelper.getJsonSerializ(o);
        }

        public JObject GetJObject(Context ctx, DynamicObject table, long fid = 0)
        {
            //获取fid
            //    if (fid == 0)
            //    {
            //        fid = table["id"] == null ? 0 : long.Parse(table["id"].ToString());
            //        if (fid == 0)
            //        {
            //            //Msg = "Fid为空可能未保存";
            //            return null;
            //        }
            //    }
            //    //通过fid查询完整单据信息
            //    var formMeta = MetaDataServiceHelper.Load(ctx, "PUR_PurchaseOrder") as FormMetadata;
            //    DynamicObject Bill = BusinessDataServiceHelper.LoadSingle(ctx, fid, formMeta.BusinessInfo, null);
            DynamicObject Bill = table;
            DynamicObjectCollection poorderEntry = Bill["POOrderEntry"] as DynamicObjectCollection;//明细信息
            if (IsRequired("base", Bill))
            {
                return null;
            }
            //组装报文
            List<JObject> details = new List<JObject>();
            foreach (DynamicObject entry in poorderEntry)
            {
                //判断明细信息必填字段是否为空
                if (IsRequired("details", entry))
                {
                    return null;
                }
                //明细信息请求体参数
                JObject purDetailArg = MakeDetailData(ctx,entry, Bill["PurchaseOrgId_id"].ToString());
                details.Add(purDetailArg);
            }
            JObject RouteArg, RequestArg;

            //请求头参数
            RouteArg = CTUtil.MakeSynHeadData(ServiceIdConst.PURCHASEORDER_DATA_IMPORT);
            //表单信息参数
            RequestArg = MakeBaseData(ctx, Bill, details);
            if (RequestArg.IsNullOrEmptyOrWhiteSpace()) { 
                return null;
            }
            
         //   JObject Obj = new JObject();
         //   JObject ServiceArg = new JObject();
         //   JObject DataArg = new JObject();
         //   DataArg.Add("Request", RequestArg);
         //   ServiceArg.Add("Route", RouteArg);
         //   ServiceArg.Add("Data", DataArg);
         //   Obj.Add("Service",ServiceArg);
            return RequestArg;
        }





        public string getWriteBackSqlString(Dictionary<string, string> dic)
        {
            string failure_reson = dic["reson"];
            string syn_state = dic["state"];
            string billNo = dic["id"];
            string sql = String.Format(@"update T_PUR_POORDER set F_FAILURE_REASON = '{0}',FSYN_TYPE = '{1}',F_RHDN_SYN_TIME='{2}',F_RHDN_SYN_STATE='{3}' where FID='{4}'",
                    failure_reson, "同步采购订单", DateTime.Now, syn_state, billNo
                    );
            return sql;
        }


        /// <summary>
        /// 基本信息请求参数组装
        /// </summary>
        /// <param name="entry">每一条明细信息</param>
        /// <param name="code">合同编号</param>
        /// <returns>返回一个组装好的JObject</returns>
        private JObject MakeDetailData(Context ctx,DynamicObject entry,string orgId)
        {
            //明细
            //企业物料编号,物料名称,计量单位,合同编号,数据来源,物料分类编码
            string matCode, matName, matUnit, contrCode, dataSources, matCategory;
            // 数量,单价,金额,税率,税额,含税单价,含税金额
            Double orderQuantity, orderPrice, orderAmount, taxRate, taxValue, taxInprice, taxInvalue;

            string matPlatcode = string.Empty;
            
            matCode = ((DynamicObject)entry["MaterialId"])["Number"].ToString();
            Object FAcpMaterielGroup =((DynamicObject)entry["MaterialId"])["FAcpMaterielGroup"];
            if (FAcpMaterielGroup == null)
            {
                matCategory = "";
            }
            else {
                matCategory = ((DynamicObject)FAcpMaterielGroup)["Number"].ToString();
            }
            matName = ((DynamicObject)entry["MaterialId"])["Name"].ToString();
            matUnit = Convert.ToString(((DynamicObject)entry["PriceUnitId"])["Name"]);
            dataSources = Convert.ToString(entry["Id"]);
            contrCode = Convert.ToString(entry["FlcontractNumber"]);  //浪潮合同号
            if (contrCode.IsNullOrEmptyOrWhiteSpace()) {
                contrCode = "0";
            }
            orderPrice = Convert.ToDouble(entry["Price"]);
            orderQuantity = Convert.ToDouble(entry["Qty"]);
            orderAmount = Convert.ToDouble(entry["Amount"]);
            taxRate = Convert.ToDouble(entry["TaxRate"]);
            taxValue = Convert.ToDouble(entry["TaxAmount"]);
            taxInprice = Convert.ToDouble(entry["TaxPrice"]);
            taxInvalue = Convert.ToDouble(entry["AllAmount"]);
            if (!(contrCode.IsNullOrEmptyOrWhiteSpace()||contrCode.Trim().EqualsIgnoreCase("0"))) {
                matPlatcode = CTUtil.getRhdMaterielNumberByContract(ctx, contrCode, orgId, entry["MaterialId_id"].ToString());

            }
            JObject purDetailArg = new JObject();
            purDetailArg.Add("matCode",matCode);
            purDetailArg.Add("matCategory", matCategory);
            purDetailArg.Add("matPlatcode", matPlatcode);
            purDetailArg.Add("matName", matName);
            purDetailArg.Add("matUnit", matUnit);
            purDetailArg.Add("dataSources", dataSources);
            purDetailArg.Add("contrCode", contrCode);
            purDetailArg.Add("orderPrice", orderPrice);
            purDetailArg.Add("orderQuantity", orderQuantity);
            purDetailArg.Add("orderAmount", orderAmount);
            purDetailArg.Add("taxRate", taxRate);
            purDetailArg.Add("taxValue", taxValue);
            purDetailArg.Add("taxInprice", taxInprice);
            purDetailArg.Add("taxInvalue", taxInvalue);
            return purDetailArg;
        }


        /// <summary>
        /// 表单信息请求参数组装
        /// </summary>
        /// <param name="Bill">表单信息</param>
        /// <param name="Details">明细信息</param>
        /// <returns>返回一个组装好的JObject</returns>
        private JObject MakeBaseData(Context ctx,DynamicObject Bill, List<JObject> Details)
        {
            //订单编号,采购公司,供应商名称
            string orderCode, matCompany, vendorName, vendorCode;
            //创建日期,最后修改时间
            string orderCreatedate, orderLastchgdate;
            orderCreatedate = Convert.ToDateTime(Bill["CreateDate"]).ToString("yyyy-MM-dd HH:mm:ss");
            //最后修改时间如果为空填写创建时间
            if (Bill["ModifyDate"] == null)
            {
                orderLastchgdate = Convert.ToDateTime(Bill["CreateDate"]).ToString("yyyy-MM-dd HH:mm:ss");
            }
            else
            {
                orderLastchgdate = Convert.ToDateTime(Bill["ModifyDate"]).ToString("yyyy-MM-dd HH:mm:ss");
            }
            orderCode = Bill["BillNo"].ToString();
            vendorName = ((DynamicObject)Bill["SupplierId"])["Name"].ToString();
            vendorCode = ((DynamicObject)Bill["SupplierId"])["Number"].ToString();
            //matCompany = ((DynamicObject)Bill["PurchaseOrgId"])["Number"].ToString();
            DynamicObject OrgDy = new SingleByFieldHelper().ORGRELATByNumber(ctx, ((DynamicObject)Bill["PurchaseOrgId"])["Number"].ToString());

            if (OrgDy.IsNullOrEmpty())
            {
                this.msg += "暂无查出数采组织对应编码：【" + ((DynamicObject)Bill["PurchaseOrgId"])["Number"].ToString() + "】";
                return null;
            }
            matCompany = OrgDy["Number"].ToString();  //数采平台组织编码
            JObject RequestArg = new JObject();
            RequestArg.Add("orderCode", orderCode);
            RequestArg.Add("vendorCode", vendorCode);
            RequestArg.Add("orderCreatedate", orderCreatedate);
            RequestArg.Add("orderLastchgdate", orderLastchgdate);
            RequestArg.Add("matCompany", matCompany);
            RequestArg.Add("vendorName", vendorName);
            RequestArg.Add("orderDetail", JArray.FromObject(Details));  //明细列表
            return RequestArg;
        }

        /// <summary>
        /// 判断必填字段是否填写
        /// </summary>
        /// <param name="Bill">name为base判断头信息，details判断明细信息</param>
        private bool IsRequired(String name, DynamicObject Bill)
        {
            bool isPass;
            IList<string> list = new List<string>();
            switch (name)
            {
                case "base":
                    list.Add("CreateDate");
                    list.Add("BillNo");
                    list.Add("SupplierId");
                    list.Add("POOrderEntry");
                    break;
                case "details":
                    //判断明细信息必填字段是否为空
                    list.Add("MaterialId");
                    list.Add("PriceUnitId");
                    list.Add("Id");
                    list.Add("Price");
                    list.Add("Amount");
                    list.Add("TaxRate");
                    list.Add("Qty");
                    break;

            }
            this.Msg = "";
            string copyMsg = this.Msg;
            this.Msg = IsCommonHelper.DynamicExistsList(Bill, list, this.Msg);
            if (copyMsg.EqualsIgnoreCase(this.Msg))
            {
                isPass = false;
            }
            else
            {
                isPass = true;
            }
            return isPass;
           
        }

    }
}
