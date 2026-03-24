using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Core.Metadata.QueryElement;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Tool
{
    /// <summary>
    /// 查询单条数据方法：orgNumber使用组织编码，为确保数据唯一性
    /// </summary>
    public class SingleByFieldHelper
    {
        //组织查询
        public DynamicObject OrganizationByNumber(Context ctx, string number)
        {
            return CommonByFilterString(ctx, "ORG_Organizations", string.Format("FNumber='{0}'", number));
        }
        //供应商查询
        public DynamicObject SupplierByNumber(Context ctx, string number)
        {
            return CommonByFilterString(ctx, "BD_Supplier", string.Format("FNumber='{0}'", number));
        }
        //物料查询
        public DynamicObject MaterielByNumber(Context ctx, string number)
        {

            return CommonByFilterString(ctx, "BD_MATERIAL", string.Format("FNumber='{0}'", number));
        }
        //用户查询
        public DynamicObject UserByName(Context ctx, string name)
        {
            return CommonByFilterString(ctx, "BOS_User", string.Format("FName='{0}'", name));
        }
        //计价单位查询
        public DynamicObject UnitByName(Context ctx, string name)
        {
            return CommonByFilterString(ctx, "BD_UNIT", string.Format("FName='{0}'", name));
        }

        //根据统一社会信用查询供应商
        public DynamicObject supplierByVendorOrgcode(Context ctx, string code)
        {
            string sql = string.Format("select a.FSUPPLIERID as id from T_BD_SUPPLIER a left join T_BD_SUPPLIERBASE b on a.FSUPPLIERID=b.FSUPPLIERID\r\nwhere b.FSOCIALCRECODE='{0}' and FUSEORGID=1 and FCREATEORGID=1", code);
         //   var formMeta = MetaDataServiceHelper.Load(ctx, "BD_Supplier") as FormMetadata;
         //   OQLFilter filter = new OQLFilter();
         //   OQLFilterItem filterItem = new OQLFilterItem()
         //   {
         //       EntityKey = "FBaseInfo",
         //       FilterString = string.Format("FSOCIALCRECODE = '{0}' ", code)
         //   };
         //   OQLFilterHeadEntityItem filterItem1 = new OQLFilterHeadEntityItem()
         //   {
         //       FilterString = string.Format("FDOCUMENTSTATUS='C' and FUseOrgId.FNumber='100' and FCreateOrgId.FNumber='100'")
         //   };
         //   filter.Add(filterItem);
         //   filter.Add(filterItem1);
           // DynamicObject[] objs = BusinessDataServiceHelper.Load(ctx, formMeta.BusinessInfo, null, filter);
            DynamicObjectCollection objs = DBUtils.ExecuteDynamicObject(ctx, sql);
            if (objs != null && objs.Count > 0)
            {
                return objs[0];
            }
            return null;
        }

        //采购价目表查询
        public DynamicObject PurchasePriceListByNumber(Context ctx, string number, string orgNumber)
        {
            return CommonByFilterString(ctx, "PUR_PriceCategory", string.Format("FNumber='{0}' and FCreateOrgId.FNumber={1}", number, orgNumber));
        }

        //根据物料 供应商 采购组织 查询采购价目表查询
        public DynamicObject PurchasePriceListByNumber(Context ctx, string MaterielNumber, string SupplierNumber, string orgNumber)
        {
            var formMeta = MetaDataServiceHelper.Load(ctx, "PUR_PriceCategory") as FormMetadata;
            OQLFilter filter = new OQLFilter();
            OQLFilterItem filterItem = new OQLFilterItem()
            {
                EntityKey = "FPriceListEntry",
                FilterString = string.Format(" FMaterialId.FNumber = '{0}' and FDisableStatus='B' ", MaterielNumber)
            };
            OQLFilterHeadEntityItem filterItem1 = new OQLFilterHeadEntityItem()
            {
                FilterString = string.Format(" FSupplierId.FNumber = '{0}' and FCreateOrgId.FNumber = {1}", SupplierNumber, orgNumber)
            };
            filter.Add(filterItem);
            filter.Add(filterItem1);
            DynamicObject[] objs = BusinessDataServiceHelper.Load(ctx, formMeta.BusinessInfo, null, filter);
            if (objs != null && objs.Length > 0)
            {
                return objs[0];
            }
            return null;
        }

        //根据组织编码查询对方组织编码
        public DynamicObject ORGRELATByNumber(Context ctx, string number)
        {
            try {
                return CommonByFilterString(ctx, "QOVL_ORG_RELAT", string.Format("FUseOrgId.FNumber='{0}'", number));
            }catch (Exception) { return CommonByFilterString(ctx, "RHDN_ORG_RELAT", string.Format("FUseOrgId.FNumber='{0}'", number)); }
            //return CommonByFilterString(ctx, "RHDN_ORG_RELAT", string.Format("FUseOrgId.FNumber='{0}'", number));
        }



        public DynamicObject CommonByFilterString(Context ctx, string tableName, string Headfilter)
        {
            var formMeta = MetaDataServiceHelper.Load(ctx, tableName) as FormMetadata;
            return IsCommonHelper.SingleByFilter(ctx, formMeta.BusinessInfo, Headfilter);

        }
    }
}
