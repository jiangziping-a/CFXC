using Kingdee.BOS;
using Kingdee.BOS.Core;
using Kingdee.BOS.Core.Validation;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Form.payables.validators
{
    public class AduitValidator : AbstractValidator
    {

        public override void InitializeConfiguration(ValidateContext validateContext, Context ctx)
        {
            base.InitializeConfiguration(validateContext, ctx);
            if (validateContext.BusinessInfo != null)
            {
                EntityKey = validateContext.BusinessInfo.GetEntity(0).Key;
            }
        }

        public override void Validate(ExtendedDataEntity[] dataEntities, ValidateContext validateContext, Context ctx)
        {
            if (dataEntities == null || dataEntities.Length <= 0)
            {
                return;
            }
            foreach (ExtendedDataEntity entity in dataEntities)
            {
                {
                    //当此数据为财务应付单
                    if (Convert.ToInt16(entity["FSetAccountType"]) == 3)
                    {


                        //判断 同步状态为成功，发票号字段为空，提示未开票的财务应付单不允许审核
                        string SynState = Convert.ToString(entity["F_RHDN_syn_state"]);
                        string BillNo = entity.BillNo;
                        if (SynState == "A")
                        {
                            //明细
                            DynamicObjectCollection dynamics = entity["AP_PAYABLEENTRY"] as DynamicObjectCollection;
                            foreach (DynamicObject dy in dynamics) {
                                DynamicObjectCollection FInvoicenumbers = dy["FIncomingentry"] as DynamicObjectCollection;
                                foreach (DynamicObject x in FInvoicenumbers) {
                                    string FInvoicenumber = Convert.ToString(x["Finvoice"]);
                                    if (StringUtils.IsEmpty(FInvoicenumber))
                                    {
                                        ValidationErrorInfo ValidationErrorInfo = IsCommonHelper.getValidationErrorInfo(entity,
                                            BillNo + "未开票的财务应付单不允许审核(单据编号)【" + entity["BillNo"] + "】。");
                                        validateContext.AddError(entity, ValidationErrorInfo);
                                    }
                                }
                            }
                        }
                        else
                        {
                            ValidationErrorInfo ValidationErrorInfo = IsCommonHelper.getValidationErrorInfo(entity,
                               BillNo + "未同步或同步失败不允许审核(单据编号)：" + entity["BillNo"] + "】。");
                            validateContext.AddError(entity, ValidationErrorInfo);
                        }
                    }

                }
            }
        }
    }
}
