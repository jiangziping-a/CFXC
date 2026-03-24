using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Kingdee.BOS;
using Kingdee.BOS.Core;
//服务端
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
//校验器
using Kingdee.BOS.Core.Validation;
using System.ComponentModel;
using Kingdee.BOS.Util;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.App.Data;

namespace NH.CTCF.Kingdee.K3Cloud.ServerPlug
{
    [Description("执行至开工时校验器")]
    [HotUpdate]

    //继承操作服务插件
    public class MOToStartServerPlug : AbstractOperationServicePlugIn
    {
        //OnPreparePropertys 数据加载前，确保需要的属性被加载
        //因为需要读取采购员信息,先必须加载
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            //采购员FPurchaserId
            e.FieldKeys.Add("Qty");
            e.FieldKeys.Add("MaterialId");
            e.FieldKeys.Add("Qty");
            e.FieldKeys.Add("Qty");
        }

        //OnAddValidators操作执行前，加载操作校验器
        public override void OnAddValidators(AddValidatorsEventArgs e)
        {
            base.OnAddValidators(e);
            TestValidator validator = new TestValidator();
            //是否需要校验,true需要
            validator.AlwaysValidate = true;

            //校验单据体FPOOrderEntry
            validator.EntityKey = "FTreeEntity";

            //加载校验器
            e.Validators.Add(validator);
        }

        public class data
        {
            public string MaterialNo;
            public string MaterialName;
            public string Lot;
            public int CS;
            public int Index;
            public string Specification;
        }
        //自定义校验器.派生:AbstractValidator
        private class TestValidator : AbstractValidator
        {
            //重写方法
            //数组ExtendedDataEntity,传递全部的信息
            public override void Validate(ExtendedDataEntity[] dataEntities, ValidateContext validateContext, Context ctx)
            {   //for循环,读取数据
                foreach (ExtendedDataEntity obj in dataEntities)
                {
                    //    int Qty = (Int32)obj.DataEntity["Qty"];
                    //if (Qty!=1)
                    //{
                    //    //报错wobua 
                    //    //validateContext.AddError(obj.DataEntity,
                    //    //    new ValidationErrorInfo
                    //    //    ("",//出错的字段Key，可以空
                    //    //    obj.DataEntity["Id"].ToString(),// 数据包内码，必填，后续操作会据此内码避开此数据包
                    //    //    obj.DataEntityIndex, // 出错的数据包在全部数据包中的顺序
                    //    //    obj.RowIndex,// 出错的数据行在全部数据行中的顺序，如果校验基于单据头，此为0
                    //    //    "001",//错误编码，可以任意设定一个字符，主要用于追查错误来源
                    //    //    "单据编号" + obj.BillNo + "第" + obj.RowIndex + "行数量不为1！",// 错误的详细提示信息
                    //    //    "审核:" + obj.BillNo,// 错误的简明提示信息
                    //    //    ErrorLevel.Error// 错误级别：警告、错误...
                    //    //    ));
                    //} 
                    DynamicObject Material = (DynamicObject)obj.DataEntity["MaterialId"];
                    if (Material != null)
                    {
                        DynamicObjectCollection KCEntrys = Material["MaterialStock"] as DynamicObjectCollection;
                        foreach (DynamicObject KCRow in KCEntrys)
                        {
                            if (Convert.ToBoolean(KCRow["IsBatchManage"]))
                            {
                                string Lot = (string)obj.DataEntity["Lot_Text"];
                                string sql = string.Format(@"/*dialect*/select * from T_PRD_MO Mo
                                                    left join T_PRD_MOENTRY MoE on Mo.fid=MoE.fid 
                                                    where MoE.fentryid not in ('{0}') and moe.flot_text='{1}' and MoE.fmaterialid='{2}'", obj.DataEntity["Id"].ToString(), Lot, Convert.ToString(Material["Id"]));
                                DynamicObjectCollection Dt = DBUtils.ExecuteDynamicObject(this.Context, sql);
                                if (Dt.Count > 0)
                                {
                                    int rowindex = obj.RowIndex + 1;
                                    //报错
                                    validateContext.AddError(obj.DataEntity,
                                        new ValidationErrorInfo
                                        ("",//出错的字段Key，可以空
                                        obj.DataEntity["Id"].ToString(),// 数据包内码，必填，后续操作会据此内码避开此数据包
                                        obj.DataEntityIndex, // 出错的数据包在全部数据包中的顺序
                                        obj.RowIndex,// 出错的数据行在全部数据行中的顺序，如果校验基于单据头，此为0
                                        "001",//错误编码，可以任意设定一个字符，主要用于追查错误来源
                                        "单据编号" + obj.BillNo + "第" + rowindex + "行，物料:" + Convert.ToString(Material["Name"]) + ",规格:" + Convert.ToString(Material["Specification"]) + "的批号：" + Lot + "  已重复，请重新录入批号！",// 错误的详细提示信息
                                        "审核:" + obj.BillNo,// 错误的简明提示信息
                                        ErrorLevel.Error// 错误级别：警告、错误...
                                        ));
                                }
                            }
                        }
                    }
                }
            }
        }


    }
}
