using Kingdee.BOS;
using Kingdee.BOS.Core;
using Kingdee.BOS.Core.CommonFilter;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.List;
using Kingdee.BOS.Core.List.PlugIn;
using Kingdee.BOS.Core.ListFilter;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Core.Metadata.FormElement;
using Kingdee.BOS.Core.NotePrint;
using Kingdee.BOS.ServiceFacade.KDServiceFx;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Web.Core;
using Kingdee.BOS.Web.List;
using Kingdee.BOS.WebApi.ServicesStub;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingdee.K3Cloud.ServerPlug
{
   public class PunchesPlug : AbstractWebApiBusinessService
    {
        Context ctx = null;
        IDynamicFormView view = null;
        public PunchesPlug(KDServiceContext context)
            : base(context)
        {
            ctx = this.KDContext.Session.AppContext;
        }
        public bool ExecuteServce(string Json)
        {
            object Data= JsonConvert.DeserializeObject<object>(Json);
            string Ids = Convert.ToString(Data);
            string FormId = Convert.ToString(Data);
            string tempId = Convert.ToString(Data);
            string _fileId = Convert.ToString(Data);

            view = CreateView(ctx, FormId);
            CommonSession.GetCurrent(ctx.UserToken).SessionManager.GetOrAdd(view.PageId, view.GetType().Name, view);
            List<string> billds = new List<string>() { Ids };//单据内码
            List<string> tempIds = new List<string>() { tempId };//套打模板标识
            PrintExportInfo pExInfo = new PrintExportInfo();
            pExInfo.PageId = view.PageId;
            pExInfo.FormId = view.BillBusinessInfo.GetForm().Id;
            pExInfo.BillIds = billds;
            pExInfo.TemplateIds = tempIds;
            pExInfo.FileType = ExportFileType.PDF;
            pExInfo.ExportType = ExportType.ByPage;
            string temppath = "D:\\";
            string filePath = Path.Combine(temppath, _fileId + ".PDF");
            pExInfo.FilePath = filePath;
            Export(pExInfo,view);
            return true; 
        }
        private void Export(PrintExportInfo pExInfo,IDynamicFormView view)
        {
            if (view is IListViewService)
            {
                ListView list=(ListView)view;
                list.ExportNotePrint(pExInfo);
            }
        }
        public IDynamicFormView CreateView(Context ctx,string formId)
        {
            FormMetadata _metadata = (FormMetadata)MetaDataServiceHelper.Load(ctx,formId);
            var OpenParameter = CreateOpenParameter(OperationStatus.VIEW,ctx,formId,_metadata);
            var Provider = GetListServiceProvider(OpenParameter);
            string importViewClass = "Kingdee.BOS.Web.List.ListView,Kingdee.BOS.Web";
            Type type = Type.GetType(importViewClass);
            IListViewService View = (IListViewService)Activator.CreateInstance(type);
            ((IListViewService)View).Initialize(OpenParameter,Provider);
            ((IListViewService)View).LoadData();
            return (IDynamicFormView)View;
        }
        private ListOpenParameter CreateOpenParameter(OperationStatus status,Context ctx,string formId,FormMetadata _metadata)
        {
            ListOpenParameter openPara = new ListOpenParameter(formId,_metadata.GetLayoutInfo().Id);
            Form form = _metadata.BusinessInfo.GetForm();
            openPara = new ListOpenParameter(formId,string.Empty);
            openPara.Context = ctx;
            openPara.ServiceName = form.FormServiceName;
            openPara.PageId = Guid.NewGuid().ToString();
            openPara.FormMetaData = _metadata;
            openPara.LayoutId = _metadata.GetLayoutInfo().Id;
            openPara.ListFormMetaData = (FormMetadata)FormMetaDataCache.GetCachedFormMetaData(ctx,FormIdConst.BOS_List);
            openPara.SetCustomParameter(FormConst.PlugIns,form.CreateListPlugIns());
            openPara.SetCustomParameter("filterschemeid","");
            openPara.SetCustomParameter("listfilterparameter",new ListRegularFilterParameter());
            openPara.SetCustomParameter("ShowConfirmDialogWhenChangeOrg",false);
            openPara.SetCustomParameter("SessionManager",CommonSession.GetCurrent(ctx.UserToken).SessionManager);
            return openPara; 
        }
        private IResourceServiceProvider GetListServiceProvider(DynamicFormOpenParameter param)
        {
            FormServiceProvider provider = new FormServiceProvider();
            provider.Add(typeof(IDynamicFormView),CreateListView(param));
            provider.Add(typeof(DynamicFormViewPlugInProxy), new ListViewPlugInProxy());
            provider.Add(typeof(DynamicFormModelPlugInProxy),new ListModelPlugInProxy());
            provider.Add(typeof(IDynamicFormModelService),GetListFilterModel());
            provider.Add(typeof(IListFilterModelService),GetListFilterModel());
            var type = TypesContainer.GetOrRegister(@"Kingdee.BOS.Business.DynamicForm.DefaultValue.DefaultValueCalculator,
                Kingdee.Bos.Business.DynamicForm");
            provider.Add(typeof(IDefaultValueCalculator),Activator.CreateInstance(type));
            type = TypesContainer.GetOrRegister("Kingdee.BOS.Business.DynamicForm.DBModel.DBModelService,Kingdee.BOS.Business.DynamicForm");
            provider.Add(typeof(IDBModelService), Activator.CreateInstance(type));
            return provider;
        }
        private IDynamicFormView CreateListView(DynamicFormOpenParameter param)
        {
            Form form = param.FormMetaData.BusinessInfo.GetForm();
            if (form.FormGroups!=null && form.FormGroups.Count>0)
            {
                return new TreeListView();
            }
            else 
            {
                return new ListView();
            }
        }
        private IDynamicFormModelService GetListModel(DynamicFormOpenParameter param)
        {
            Form form = param.FormMetaData.BusinessInfo.GetForm();
            if (form.FormGroups != null && form.FormGroups.Count > 0)
            {
                var type = TypesContainer.GetOrRegister("Kingdee.BOS.Model.List.TreeListModel,Kingdee.BOS.Model");
                return (IDynamicFormModelService)Activator.CreateInstance(type);
            }
            else
            {
                var type = TypesContainer.GetOrRegister("Kingdee.BOS.Model.List.ListModel,Kingdee.BOS.Model");
                return (IDynamicFormModelService)Activator.CreateInstance(type);
            }
        }
        private IListFilterModelService GetListFilterModel()
        {
            Type type = TypesContainer.GetOrRegister("Kingdee.BOS.Model.ListFilter.ListFilterModel,Kingdee.BOS.Model");
            return (IListFilterModelService)Activator.CreateInstance(type);
        }

    }
}
