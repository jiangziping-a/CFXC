using Kingdee.BOS;
using Kingdee.BOS.App.Data;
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

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.PurchaseReturnService
{
    public class PurchaseReturnSynService : DataConversionInter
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
            //   if (fid == 0)
            //   {
            //       fid = table["id"] == null ? 0 : long.Parse(table["id"].ToString());
            //       if (fid == 0)
            //       {
            //           //Msg = "Fid为空可能未保存";
            //           return null;
            //       }
            //   }
            //   //通过fid查询完整单据信息
            //   var formMeta = MetaDataServiceHelper.Load(ctx, "PUR_MRB") as FormMetadata;
            //   DynamicObject Bill = BusinessDataServiceHelper.LoadSingle(ctx, fid, formMeta.BusinessInfo, null);
            DynamicObject Bill = table;
            DynamicObjectCollection poorderEntry = Bill["PUR_MRBENTRY"] as DynamicObjectCollection;//明细信息
            if (IsRequired("base", Bill))
            {
                return null;
            }
            //查询源单编码
            //string sql = string.Format(@"select FSRCBILLNO from T_STK_INSTOCK a
            //                left join
            //                T_STK_INSTOCKENTRY b
            //                on
            //                a.FID=b.FID
            //                where a.FBILLNO='{0}'", Convert.ToString(Bill["F_QLRH_hebh"]));
            //DynamicObjectCollection fsrcNumbers = DBUtils.ExecuteDynamicObject(ctx, sql);
            //String orderNo = Bill["ORDERNO"].ToString();
            //组装报文
            //string srcNumber = Convert.ToString(((DynamicObject)fsrcNumbers[0])["FSRCBILLNO"]);
            List<JObject> details = new List<JObject>();
            foreach (DynamicObject entry in poorderEntry)
            {
                //判断明细信息必填字段是否为空
                if (IsRequired("details", entry))
                {
                    return null;
                }
                //明细信息请求体参数
                // JObject purDetailArg = MakeDetailData(entry, srcNumber, ((DynamicObject)Bill["SupplierId"])["Name"].ToString());
                JObject purDetailArg = MakeDetailData(entry, ((DynamicObject)Bill["SupplierId"])["Name"].ToString());
                details.Add(purDetailArg);
            }
            JObject RouteArg, RequestArg;

            //请求头参数
            RouteArg = CTUtil.MakeSynHeadData(ServiceIdConst.PURCHASERECEIPT_DATA_IMPORT);
            //表单信息参数
            RequestArg = MakeBaseData(ctx, Bill, details);
            if (RequestArg.IsNullOrEmptyOrWhiteSpace())
            {
                return null;
            }
            //    JObject Obj = new JObject();
            //    JObject ServiceArg = new JObject();
            //    JObject DataArg = new JObject();
            //    DataArg.Add("Request", RequestArg);
            //    ServiceArg.Add("Route", RouteArg);
            //    ServiceArg.Add("Data", DataArg);
            //    Obj.Add("Service", ServiceArg);
            return RequestArg;
        }





        public string getWriteBackSqlString(Dictionary<string, string> dic)
        {
            string failure_reson = dic["reson"];
            string syn_state = dic["state"];
            string billNo = dic["id"];
            string sql = String.Format(@"update t_PUR_MRB set F_RHDN_FAILURE_REASON = '{0}',FSYN_TYPE = '{1}',F_RHDN_SYN_TIME='{2}',F_RHDN_SYN_STATE='{3}' where FID='{4}'",
                    failure_reson, "同步采购退料单", DateTime.Now, syn_state, billNo
                    );
            return sql;
        }


        /// <summary>
        /// 基本信息请求参数组装
        /// </summary>
        /// <param name="entry">每一条明细信息</param>
        /// <param name="code">合同编号</param>
        /// <returns>返回一个组装好的JObject</returns>
        private JObject MakeDetailData(DynamicObject entry, string supplierName)
        {
            //明细 receiptDetail
            //企业物料编号,物料名称,计量单位,到货编号,供应商名称,数据来源
            string matCode, matName, matUnit, arrivalCode, vendorName, dataSources;
            // 数量,单价,金额,税率,税额,含税单价,含税金额
            Double receiptQuantity, receiptPrice, receiptAmount, taxRate, taxValue, taxInprice, taxInvalue;


            matCode = ((DynamicObject)entry["MaterialId"])["Number"].ToString();
            matName = ((DynamicObject)entry["MaterialId"])["Name"].ToString();
            matUnit = Convert.ToString(((DynamicObject)entry["PRICEUNITID"])["Name"]);
            dataSources = Convert.ToString(entry["Id"]);
            arrivalCode = Convert.ToString(entry["ORDERNO"]);  //到货编码
            receiptPrice = Convert.ToDouble(entry["Price"]) * -1;
            receiptQuantity = Convert.ToDouble(entry["RMREALQTY"]);
            receiptAmount = Convert.ToDouble(entry["Amount"]) * -1;
            taxRate = Convert.ToDouble(entry["TaxRate"]);
            taxValue = Convert.ToDouble(entry["TaxAmount"]) * -1;
            taxInprice = Convert.ToDouble(entry["TAXPRICE"]) * -1;
            taxInvalue = Convert.ToDouble(entry["ALLAMOUNT"]);
            vendorName = supplierName;
            //请求http参数------------
            JObject purDetailArg = new JObject();
            purDetailArg.Add("matCode", matCode);
            purDetailArg.Add("matName", matName);
            purDetailArg.Add("matUnit", matUnit);
            purDetailArg.Add("dataSources", dataSources);
            purDetailArg.Add("arrivalCode", arrivalCode);
            purDetailArg.Add("orderCode", arrivalCode);
            purDetailArg.Add("receiptPrice", receiptPrice);
            purDetailArg.Add("receiptQuantity", receiptQuantity);
            purDetailArg.Add("receiptAmount", receiptAmount);
            purDetailArg.Add("taxRate", taxRate);
            purDetailArg.Add("taxValue", taxValue);
            purDetailArg.Add("taxInprice", taxInprice);
            purDetailArg.Add("taxInvalue", taxInvalue);
            purDetailArg.Add("vendorName", vendorName);
            return purDetailArg;
        }



        /// <summary>
        /// 表单信息请求参数组装
        /// </summary>
        /// <param name="Bill">表单信息</param>
        /// <param name="Details">明细信息</param>
        /// <returns>返回一个组装好的JObject</returns>
        private JObject MakeBaseData(Context ctx, DynamicObject Bill, IList<JObject> Details)
        {
            //入库编号,入库编号
            string receiptCode, matCompany;
            //创建日期,最后修改时间
            string receiptCreatedate, receiptLastchgdate;
            //最后修改时间如果为空填写创建时间
            receiptCreatedate = Convert.ToDateTime(Bill["CreateDate"]).ToString("yyyy-MM-dd HH:mm:ss");
            //最后修改时间如果为空填写创建时间
            if (Bill["ModifyDate"] == null)
            {
                receiptLastchgdate = Convert.ToDateTime(Bill["CreateDate"]).ToString("yyyy-MM-dd HH:mm:ss");
            }
            else
            {
                receiptLastchgdate = Convert.ToDateTime(Bill["ModifyDate"]).ToString("yyyy-MM-dd HH:mm:ss");
            }

            receiptCode = Bill["BillNo"].ToString();
            //matCompany = ((DynamicObject)Bill["StockOrgId"])["Number"].ToString();
            DynamicObject OrgDy = new SingleByFieldHelper().ORGRELATByNumber(ctx, ((DynamicObject)Bill["PURCHASEORGID"])["Number"].ToString());

            if (OrgDy.IsNullOrEmpty())
            {
                this.msg += "暂无查出数采组织对应编码：【" + Convert.ToString((Bill["PURCHASEORGID"] as DynamicObject)["Number"]) + "】";
                return null;
            }
            matCompany = OrgDy["Number"].ToString();  //数采平台组织编码
            JObject RequestArg = new JObject();
            RequestArg.Add("receiptCode", receiptCode);
            RequestArg.Add("receiptCreatedate", receiptCreatedate);
            RequestArg.Add("receiptLastchgdate", receiptLastchgdate);
            RequestArg.Add("matCompany", matCompany);
            //RequestArg.Add("vendorCode", vendorCode); 供应商编号
            RequestArg.Add("receiptDetail", JArray.FromObject(Details));  //明细列表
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
                    list.Add("PUR_MRBENTRY");
                    //list.Add("ORDERNO");
                    break;
                case "details":
                    //判断明细信息必填字段是否为空
                    list.Add("MaterialId");
                    list.Add("PRICEUNITID");
                    list.Add("Id");
                    list.Add("Price");
                    list.Add("Amount");
                    list.Add("TaxRate");
                    list.Add("RMREALQTY");
                    list.Add("ORDERNO");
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
