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

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.MaterielService
{
    /// <summary>
    /// 实现DataConversionInter方法
    /// 方法解释参考接口
    /// </summary>
    public class MaterielSynService : DataConversionInter
    {
        private string msg;

        public string Msg { get => msg; set => msg = value; }

        /// <summary>
        /// 获取参数信息
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        public string getContext(object o)
        {
            return IsCommonHelper.getJsonSerializ(o);
        }

        /// <summary>
        /// 物料信息数据转换
        /// </summary>

        public JObject GetJObject(Context ctx, DynamicObject table, long fid = 0)
        {
            //获取fid
     //       if (fid == 0)
     //       {
     //           if (table.Contains("id"))
     //           {
     //               fid = table["id"] == null ? 0 : long.Parse(table["id"].ToString());
     //
     //           }
     //           else if (table.Contains("FMATERIALID"))
     //           {
     //               fid = table["FMATERIALID"] == null ? 0 : long.Parse(table["FMATERIALID"].ToString());
     //           }
     //
     //           if (fid == 0)
     //           {
     //               //Msg = "Fid为空可能未保存";
     //               return null;
     //           }
     //       }
     //       //根据id查询表单信息
     //       var formMeta = MetaDataServiceHelper.Load(ctx, "BD_MATERIAL") as FormMetadata;
     //       DynamicObject Bill = BusinessDataServiceHelper.LoadSingle(ctx, fid, formMeta.BusinessInfo, null);
     //       //判断必填字段是否填写
     //       IList<string> list = new List<string>();
     //       list.Add("Name");
     //       list.Add("Number");
     //       list.Add("FWhetherCollect");
     //       list.Add("FAcpMaterielGroup");
     //       list.Add("UseOrgId");
     //       //list.Add("FUnitId_CMK_INFO");
     //       list.Add("MaterialPurchase");
     //       list.Add("Specification");
     //       string copyMsg = this.Msg;
     //       this.Msg = IsCommonHelper.DynamicExistsList(Bill, list, this.Msg);
     //       if (!copyMsg.EqualsIgnoreCase(this.Msg))
     //       {
     //           return null;
     //       }
     //
     // //      DynamicObjectCollection MaterialCMK = Bill["MaterialCMK"] as DynamicObjectCollection;
     // //      DynamicObject FComBrandId_CMK = null;
     // //      //品牌号
     // //      if (MaterialCMK.Count > 0)
     // //      {
     // //          FComBrandId_CMK = MaterialCMK[0]["FComBrandId_CMK"] as DynamicObject;
     // //      }
     // //      if (MaterialCMK.Count == 0 || FComBrandId_CMK == null)
     // //      {
     // //          this.msg += "品牌为空";
     // //          return null;
     // //      }
     //
     //       //报文组装
     //       JObject RouteArg = CTUtil.MakeSynHeadData(ServiceIdConst.MATERIEL_DATA_IMPORT);
     //       //JObject RequestArg = MakeBaseData(Bill, FComBrandId_CMK);
     //       JObject RequestArg = MakeBaseData(ctx,Bill);
     //       if (RequestArg.IsNullOrEmptyOrWhiteSpace()) {
     //           return null;
     //       }
     //       JObject Obj = new JObject();
     //       JObject ServiceArg = new JObject();
     //       JObject DataArg = new JObject();
     //       JObject dataArg = new JObject();
     //       dataArg.Add("data", RequestArg);
     //       DataArg.Add("Request", dataArg);
     //       ServiceArg.Add("Route", RouteArg);
     //       ServiceArg.Add("Data", DataArg);
     //       Obj.Add("Service", ServiceArg);
     //       return Obj;


            //判断必填字段是否填写
            IList<string> list = new List<string>();
            list.Add("Name");
            list.Add("Number");
            list.Add("FWhetherCollect");
            list.Add("FAcpMaterielGroup");
            list.Add("UseOrgId");
            //list.Add("FUnitId_CMK_INFO");
            list.Add("MaterialPurchase");
            list.Add("Specification");
            this.Msg = "";
            string copyMsg = this.Msg;
            this.Msg = IsCommonHelper.DynamicExistsList(table, list, this.Msg);
            if (!copyMsg.EqualsIgnoreCase(this.Msg))
            {
                return null;
            }
            JObject RequestArg = MakeBaseData(ctx, table);
            if (RequestArg.IsNullOrEmptyOrWhiteSpace())
            {
                return null;
            }

         
            return RequestArg;
        }

        public string getMsg()
        {
            return this.Msg;
        }

        /// <summary>
        /// 反写sql语句
        /// </summary>
        /// <param name="dic">反写字段</param>
        /// <returns></returns>
        public string getWriteBackSqlString(Dictionary<string, string> dic)
        {
            string failure_reson = dic["reson"];
            string syn_state = dic["state"];
            string billNo = dic["id"];
            //反写字段更新sql语句
            string sql = String.Format(@"update T_BD_MATERIAL set FFAILURE_REASON = '{0}',FSYN_TIME='{1}',FSYN_STATE='{2}' where FMATERIALID='{3}'",
               failure_reson, DateTime.Now, syn_state, billNo
               );
            return sql;
        }




        private JObject MakeBaseData(Context ctx,DynamicObject Bill)
        {
            //字段准备
            string matCompany = string.Empty;  //编制公司编号
            string matCategory = string.Empty;  //数采物料分类编号
            string matCode = string.Empty; //企业物料编号
            string matUnit = string.Empty; //计量单位
            int matIfPlat = 0;  //是否集采物料（不是传0，是传1）
            string matName = string.Empty;
            string matMaterial = string.Empty; //物料牌号
            //取值
            string matSpec = Bill["Specification"] == null ? "" : Convert.ToString(Bill["Specification"]);  //规格型号
            //matMaterial = Bill["Specification"] == null ? "" : Convert.ToString(Bill["Specification"]);  //规格型号
 
        //    string matBrand = FComBrandId_CMK["Name"].ToString();   品牌名
        //    matMaterial = FComBrandId_CMK["Number"].ToString();品牌编号
            matName = Convert.ToString(Bill["Name"]);    //物料名称
            matCode = Convert.ToString(Bill["Number"]);    //企业物料编码
                                                           //FWhetherCollect
            matIfPlat = Convert.ToInt16(Bill["FWhetherCollect"]);  //是否集采物料（不是传0，是传1）

            matCategory = Convert.ToString((Bill["FAcpMaterielGroup"] as DynamicObject)["Number"]);  //数采物料分类名称
            //matCompany = Convert.ToString((Bill["UseOrgId"] as DynamicObject)["Number"]); //基本信息
            //matUnit = Convert.ToString((Bill["FUnitId_CMK_INFO"] as DynamicObject)["Name"]);  //数采计量单位
            matUnit = Convert.ToString(((Bill["MaterialPurchase"] as DynamicObjectCollection)[0]["PurchasePriceUnitId"] as DynamicObject)["Name"]);  //计量单位
            DynamicObject OrgDy = new SingleByFieldHelper().ORGRELATByNumber(ctx, Convert.ToString((Bill["UseOrgId"] as DynamicObject)["Number"]));
            
            if (OrgDy.IsNullOrEmpty()) { 
                this.msg += "暂无查出数采组织对应编码：【"+ Convert.ToString((Bill["UseOrgId"] as DynamicObject)["Number"]) + "】";
                return null;
            }
            matCompany = OrgDy["Number"].ToString();  //数采平台组织编码
            JObject BaseData = new JObject();
            BaseData.Add("matName", matName);
            BaseData.Add("matCategory", matCategory);
            BaseData.Add("matCompany", matCompany);
            BaseData.Add("matCode", matCode);
            BaseData.Add("matUnit", matUnit);
            BaseData.Add("matIfPlat", matIfPlat);
            BaseData.Add("matSpec", matSpec);
        //    BaseData.Add("matBrand", matBrand);
           BaseData.Add("matMaterial", matMaterial);
            return BaseData;

        }

    }
}
