using Kingdee.BOS;
using Kingdee.BOS.Core;
using Kingdee.BOS.Core.Bill;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Core.Metadata.FormElement;
using Kingdee.BOS.Orm;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingdee.K3Cloud.ServerPlug
{
   public class BOMBak
    {
        public void SetBOMBak(Context ctx,List<string> BomIds,string Date)
        { 
            FormMetadata BomMate = MetaDataServiceHelper.GetFormMetaData(ctx, "ENG_BOM");
            DynamicObject[] BomObjects = BusinessDataServiceHelper.Load(ctx, BomIds.ToArray(), BomMate.BusinessInfo.GetDynamicObjectType());
            foreach (DynamicObject BomObject in BomObjects)
            {
                //DynamicObject NewBomObject = Copy(BomObject);
                //标准宽度
                string Number= Convert.ToString(BomObject["Number"])+"-"+ Date;
                IOperationResult saveBomResult = SetNewBom(ctx, BomObject, Number);
                if (saveBomResult.IsSuccess)
                {

                    IEnumerable<DynamicObject> NewBOMIngs = saveBomResult.SuccessDataEnity;
                    //foreach (DynamicObject NewBOMIng in NewBOMIngs)
                    //{
                    //    BillRow["FNewBomID_Id"] = NewBOMIng["Id"];
                    //    BillRow["FNewBomID"] = NewBOMIng;
                    //}
                }
                else
                {
                    throw new Exception(saveBomResult.ValidationErrors[0].Message);
                }
            } 
        }

        public DynamicObject Copy(DynamicObject OldObject, DynamicObject New_Object, string Number)
        {
            DynamicObject NewObject = new DynamicObject(New_Object.DynamicObjectType);
            //将原物料数据全部转移至新物料
            //NewMaterial = FMaterial;
            foreach (var propertie in OldObject.DynamicObjectType.Properties)
            {
                try
                {
                    string strPro = propertie.Name;
                    if (propertie.IsReadOnly)
                    {
                        if (propertie.PropertyType.Name == "LocalDynamicObjectCollection" || propertie.PropertyType.Name == "DynamicObjectCollection")
                        {
                            foreach (DynamicObject row in (DynamicObjectCollection)OldObject[strPro])
                            {

                                ((DynamicObjectCollection)NewObject[strPro]).Add(setNewRow(row));
                            }
                        }
                        continue;
                    }
                    else
                    {
                        if (propertie.PropertyType.Name == "LocalDynamicObjectCollection" || propertie.PropertyType.Name == "DynamicObjectCollection")
                        {
                            foreach (DynamicObject row in (DynamicObjectCollection)OldObject[strPro])
                            {
                                ((DynamicObjectCollection)NewObject[strPro]).Add(setNewRow(row));
                            }
                        }
                        else
                        {
                            switch (strPro)
                            {
                                case "Id":
                                case "msterID":
                                    NewObject[strPro] = 0;
                                    break;
                                case "DocumentStatus":
                                    NewObject[strPro] = "C";
                                    break;
                                case "Number":
                                    NewObject[strPro] = Number;
                                    break;
                                case "ModifyDate":
                                case "ApproveDate":
                                    NewObject[strPro] = DateTime.Now;
                                    break;
                                default:
                                    NewObject[strPro] = OldObject[strPro];
                                    break;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    throw ex;
                }
            }
            return NewObject;
        }
        public DynamicObject setNewRow(DynamicObject OldRow)
        {
            DynamicObject newRow = new DynamicObject(OldRow.DynamicObjectType);
            foreach (var RowPropertie in OldRow.DynamicObjectType.Properties)
            {
                string strPro = RowPropertie.Name;
                if (RowPropertie.PropertyType.Name == "LocalDynamicObjectCollection" || RowPropertie.PropertyType.Name == "DynamicObjectCollection")
                {
                    foreach (DynamicObject row in (DynamicObjectCollection)newRow[strPro])
                    {

                        ((DynamicObjectCollection)newRow[strPro]).Add(setNewRow(row));
                    }
                }
                else
                {
                    switch (strPro)
                    {
                        case "Id":
                        case "msterID":
                            newRow[strPro] = 0;
                            break;
                        case "DocumentStatus":
                            newRow[strPro] = "A";
                            break;
                        case "PkId":
                            newRow[strPro] = 0;
                            break;
                        default:
                            newRow[strPro] = OldRow[strPro];
                            break;
                    }
                }
            }
            return newRow;

        }
        public IOperationResult SetNewBom(Context ctx,DynamicObject Bom,string Number)
        {
            try
            {

                //// 构建一个IBillView实例，通过此实例，可以方便的填写属性
                IBillView billView = this.CreateMaterialView(ctx, "PAEZ_BOMBak");
                //// 新建一个空白单据
                ((IBillViewService)billView).LoadData();
                //// 触发插件的OnLoad事件：
                //// 组织控制基类插件，在OnLoad事件中，对主业务组织改变是否提示选项进行初始化。
                //// 如果不触发OnLoad事件，会导致主业务组织赋值不成功
                DynamicFormViewPlugInProxy eventProxy = billView.GetService<DynamicFormViewPlugInProxy>();
                eventProxy.FireOnLoad();
                //// 填写各单据字段属性
                //this.FillInStockData(billView, dynamicObjects[0], bill, rowNo, this.Context, selectedRowsInfo[0].EntryPrimaryKeyValue);
                OperateOption saveOption = OperateOption.Create();

                // 忽略全部需要交互性质的提示，直接保存；
                //saveOption.SetIgnoreWarning(true);

                //设置FormId
                Form form = billView.BillBusinessInfo.GetForm();
                if (form.FormIdDynamicProperty != null)
                {
                    form.FormIdDynamicProperty.SetValue(billView.Model.DataObject, form.Id);
                }
                //billView.Model.DataObject = Bom;
                billView.Model.DataObject= Copy(Bom, billView.Model.DataObject,  Number);


                // 调用保存操作
        IOperationResult saveResult = BusinessDataServiceHelper.Save(
                             ctx,
                             billView.BillBusinessInfo,
                             billView.Model.DataObject,
                             saveOption,
                             "Save");
                return saveResult;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        private IBillView CreateMaterialView(Context ctx, string FFormId)
        {
            // 读取元数据
            FormMetadata meta = MetaDataServiceHelper.Load(ctx, FFormId) as FormMetadata;
            Form form = meta.BusinessInfo.GetForm();
            // 创建用于引入数据的单据view
            Type type = Type.GetType("Kingdee.BOS.Web.Import.ImportBillView,Kingdee.BOS.Web");
            var billView = (IDynamicFormViewService)Activator.CreateInstance(type);
            // 开始初始化billView：
            // 创建视图加载参数对象，指定各种参数，如FormId, 视图(LayoutId)等
            BillOpenParameter openParam = CreateOpenParameter(meta, ctx);
            // 动态领域模型服务提供类，通过此类，构建MVC实例
            var provider = form.GetFormServiceProvider();
            billView.Initialize(openParam, provider);
            return billView as IBillView;
        }
        private BillOpenParameter CreateOpenParameter(FormMetadata meta, Context ctx)
        {
            Form form = meta.BusinessInfo.GetForm();
            // 指定FormId, LayoutId
            BillOpenParameter openParam = new BillOpenParameter(form.Id, meta.GetLayoutInfo().Id);
            // 数据库上下文
            openParam.Context = ctx;
            // 本单据模型使用的MVC框架
            openParam.ServiceName = form.FormServiceName;
            // 随机产生一个不重复的PageId，作为视图的标识
            openParam.PageId = Guid.NewGuid().ToString();
            // 元数据
            openParam.FormMetaData = meta;
            // 界面状态：新增 (修改、查看)
            openParam.Status = OperationStatus.ADDNEW;
            // 单据主键：本案例演示新建物料，不需要设置主键
            openParam.PkValue = null;
            // 界面创建目的：普通无特殊目的 （为工作流、为下推、为复制等）
            openParam.CreateFrom = CreateFrom.Default;
            // 基础资料分组维度：基础资料允许添加多个分组字段，每个分组字段会有一个分组维度
            // 具体分组维度Id，请参阅 form.FormGroups 属性
            //openParam.GroupId = "";
            //// 基础资料分组：如果需要为新建的基础资料指定所在分组，请设置此属性
            //openParam.ParentId = 0;
            // 单据类型
            //openParam.DefaultBillTypeId = "";
            //// 业务流程
            //openParam.DefaultBusinessFlowId = "";
            // 主业务组织改变时，不用弹出提示界面
            openParam.SetCustomParameter("ShowConfirmDialogWhenChangeOrg", false);
            // 插件
            List<AbstractDynamicFormPlugIn> plugs = form.CreateFormPlugIns();
            openParam.SetCustomParameter(FormConst.PlugIns, plugs);
            PreOpenFormEventArgs args = new PreOpenFormEventArgs(ctx, openParam);
            foreach (var plug in plugs)
            {// 触发插件PreOpenForm事件，供插件确认是否允许打开界面
                plug.PreOpenForm(args);
            }
            if (args.Cancel == true)
            {// 插件不允许打开界面
                // 本案例不理会插件的诉求，继续....
            }
            // 返回
            return openParam;
        }
    }
}
