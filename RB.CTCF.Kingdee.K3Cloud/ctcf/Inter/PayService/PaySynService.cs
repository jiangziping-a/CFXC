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

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.PayService
{
    public class PaySynService : DataConversionInter
    {
        private string msg;

        public string Msg { get => msg; set => msg = value; }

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
            //   var formMeta = MetaDataServiceHelper.Load(ctx, "AP_Payable") as FormMetadata;
            //   DynamicObject Bill = BusinessDataServiceHelper.LoadSingle(ctx, fid, formMeta.BusinessInfo, null);
            DynamicObject Bill = table;
            DynamicObjectCollection poorderEntry = Bill["AP_PAYABLEENTRY"] as DynamicObjectCollection;//明细信息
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
                JObject purDetailArg = MakeDetailData(entry, Convert.ToString(Bill["AP_PAYABLEENTRY"]));
                details.Add(purDetailArg);
            }
            JObject RouteArg = null, RequestArg = null;

            //请求头参数
            RouteArg = CTUtil.MakeSynHeadData(ServiceIdConst.PAYABLE_RECONCILIATION_DATA_IMPORT);
            //表单信息参数
            RequestArg = MakeBaseData(ctx, Bill, details);
            if (RequestArg.IsNullOrEmptyOrWhiteSpace()) { 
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

        public string getMsg()
        {
            return msg;
        }

        public string getWriteBackSqlString(Dictionary<string, string> dic)
        {
            string failure_reson = dic["reson"];
            string syn_state = dic["state"];
            string billNo = dic["id"];
            string sql = String.Format(@"update T_AP_PAYABLE set F_RHDN_FAILURE_REASON = '{0}',F_RHDN_SYN_TYPE = '{1}',F_RHDN_SYN_TIME='{2}',F_RHDN_SYN_STATE='{3}' where FID='{4}'",
                    failure_reson, "同步财务应付单", DateTime.Now, syn_state, billNo
                    );
            return sql;
        }




                /// <summary>
        /// 基本信息请求参数组装
        /// </summary>
        /// <param name="entry">每一条明细信息</param>
        /// <param name="code">合同编号</param>
        /// <returns>返回一个组装好的JObject</returns>
        private JObject MakeDetailData(DynamicObject entry, string code)
        {
            //明细
            //企业物料编号,物料名称,计量单位,到货编号,数据来源
            string matCode, matName, matUnit, arrivalCode, dataSources;
            // 数量,            单价,      金额,     税率,    税额,     含税单价,   含税金额
            Double isdQuantity, isdPrice, isdAmount, taxRate, taxValue, taxInprice, taxInvalue;
            matCode = ((DynamicObject)entry["MATERIALID"])["Number"].ToString();        //物料编号
            matName = ((DynamicObject)entry["MATERIALID"])["Name"].ToString();          //物料名称
            matUnit = Convert.ToString(((DynamicObject)entry["PRICEUNITID"])["Name"]);  //计价单位
            dataSources = Convert.ToString(entry["Id"]); 
            arrivalCode = entry["F_QLRH_RKDH"].IsNullOrEmptyOrWhiteSpace()? "" : entry["F_QLRH_RKDH"].ToString();  //入库单号
            isdPrice = Convert.ToDouble(entry["FPrice"]);              //单价 
            isdQuantity = Convert.ToDouble(entry["PriceQty"]);         //计价数量
            //isdAmount = Convert.ToDouble(entry["FPAYMENTAMOUNT"]);    //已结算金额
            isdAmount = Convert.ToDouble(entry["FNoTaxAmountFor_D"]);    //不含税金额
            taxRate = Convert.ToDouble(entry["EntryTaxRate"]);  //税率
            taxValue = Convert.ToDouble(entry["FTAXAMOUNTFOR_D"]);  //税额
            taxInprice = Convert.ToDouble(entry["TaxPrice"]);       //含税单价
            taxInvalue = Convert.ToDouble(entry["FALLAMOUNTFOR_D"]); //价税合计
            //请求http参数------------
            JObject purDetailArg = new JObject();
            purDetailArg.Add("matCode",matCode);
            purDetailArg.Add("matName", matName);
            purDetailArg.Add("matUnit", matUnit);
            purDetailArg.Add("dataSources", dataSources);
            purDetailArg.Add("arrivalCode", arrivalCode);
            purDetailArg.Add("isdQuantity", isdQuantity);
            purDetailArg.Add("isdPrice", isdPrice);
            purDetailArg.Add("isdAmount", isdAmount);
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
            //    发票结算编号,采购公司编号,供应商名称
            string isdCode, matCompany, vendorName;
            //创建日期,最后修改日期
            string isdCreatedate, isdLastchgdate;
            string matIfInv;  //是否开票（0未开，1已开）
            isdCreatedate = Convert.ToDateTime(Bill["CreateDate"]).ToString("yyyy-MM-dd HH:mm:ss"); ;
            //最后修改时间如果为空填写创建时间
            if (Bill["ModifyDate"] == null)
            {
                isdLastchgdate = Convert.ToDateTime(Bill["CreateDate"]).ToString("yyyy-MM-dd HH:mm:ss");
            }
            else
            {
                isdLastchgdate = Convert.ToDateTime(Bill["ModifyDate"]).ToString("yyyy-MM-dd HH:mm:ss"); ;
            }


            isdCode = Bill["BillNo"].ToString();//发票结算编号
           // matCompany = ((DynamicObject)Bill["PURCHASEORGID"])["Number"].ToString();//采购公司编号
            DynamicObject OrgDy = new SingleByFieldHelper().ORGRELATByNumber(ctx, ((DynamicObject)Bill["PURCHASEORGID"])["Number"].ToString());

            if (OrgDy.IsNullOrEmpty())
            {
                this.msg += "暂无查出数采组织对应编码：【" + Convert.ToString((Bill["PURCHASEORGID"] as DynamicObject)["Number"]) + "】";
                return null;
            }
            matCompany = OrgDy["Number"].ToString();  //数采平台组织编码

            vendorName = ((DynamicObject)Bill["SupplierId"])["Name"].ToString();//供应商名称
            matIfInv = Bill["FWhetherInvoice"].ToString();
            JObject RequestArg = new JObject();
            RequestArg.Add("isdCode", isdCode);
            RequestArg.Add("matCompany", matCompany);
            RequestArg.Add("vendorName", vendorName);
            RequestArg.Add("isdCreatedate", isdCreatedate);
            RequestArg.Add("isdLastchgdate", isdLastchgdate);
            RequestArg.Add("matIfInv", matIfInv);
            RequestArg.Add("isdDetail", JArray.FromObject(Details));  //明细列表
            return RequestArg;
        }




        /// <summary>
        /// 判断必填字段是否填写
        /// </summary>
        /// <param name="Bill">name为base判断头信息，details判断明细信息</param>
        private bool IsRequired(String name, DynamicObject Bill)
        {
            bool isPass = false;
            IList<string> list = new List<string>();
            switch (name)
            {
                case "base":
                    list.Add("CreateDate");
                    list.Add("BillNo");
                    list.Add("SupplierId");
                    list.Add("PURCHASEORGID");
                    list.Add("FWhetherInvoice");
                    break;
                case "details":
                    //判断明细信息必填字段是否为空
                    list.Add("MATERIALID");
                    list.Add("PRICEUNITID");
                    //list.Add("F_QLRH_RKDH");
                    list.Add("Id");
                    list.Add("FPrice");
                    list.Add("PriceQty");
                    list.Add("FPAYMENTAMOUNT");
                    list.Add("EntryTaxRate");
                    list.Add("FTAXAMOUNTFOR_D");
                    list.Add("TaxPrice");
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
