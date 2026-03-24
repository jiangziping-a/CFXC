using Kingdee.BOS;
using Kingdee.BOS.Core;
using Kingdee.BOS.Core.Validation;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.Form.payables.validators
{
    public class SynDataValidator : AbstractValidator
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
                string BillNo = entity.BillNo;
                //当此数据为财务应付单
                if (Convert.ToInt16(entity["FSetAccountType"]) == 3)
                {
                    //校验数据是否提交
                    string status = Convert.ToString(entity["DOCUMENTSTATUS"]);
                    //数据不是在审核中或则已审核
                    if (!(status == "B" || status == "C"))
                    {
                        //没有提交提示错误信息
                        //throw new Exception("非提交状态数据不允许同步(单据编号)：" + entity["BillNo"]);
                        ValidationErrorInfo ValidationErrorInfo = IsCommonHelper.getValidationErrorInfo(entity, BillNo + "非提交状态数据不允许同步(单据编号)【" + entity["BillNo"] + "】。");
                        validateContext.AddError(entity, ValidationErrorInfo);
                    }
                }
                else {
                    ValidationErrorInfo ValidationErrorInfo = IsCommonHelper.getValidationErrorInfo(entity,
                        BillNo + "(单据编号)【" + entity["BillNo"] + "】。不为财务应付单，不允许同步");
                    validateContext.AddError(entity, ValidationErrorInfo);
                }
            }
            
        }
    }
}
