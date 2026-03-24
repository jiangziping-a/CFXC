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
using NH.CTCF.Kingdee.K3Cloud.Models;
using NH.CTCF.Kingdee.K3Cloud.Tools;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace NH.CTCF.Kingdee.K3Cloud.WebApi.ServicesStub
{
   public class PunchesPlug : AbstractWebApiBusinessService
    {
        //Context ctx = null;
        IDynamicFormView view = null;
        public Context Context;
        public HttpContext req;
        public bool Validate = true;
        public string Msg;
        public string AppId = "227440_219oT+to1loaSa1u1d5BTy8FQg6b0CoG";//请求参数的时候，注意对参数进行 HttpUtility.UrlEncode(AppId)。防止特殊字符串无法获取、
        public string AppSecret = "aaed8e7cf32740c48146217e270bd73b";
        public string DBId = "62739c4a3ba1da";
        public string UserName = "陈同宝";
        public PunchesPlug(KDServiceContext context)
            : base(context)
        {
            //ctx = this.KDContext.Session.AppContext;
            req = this.KDContext.WebContext.Context;
            this.Validate = LoginHelper.LogIn(context, DBId, UserName, AppId, AppSecret, ref this.Msg, ref this.Context);
        }
        public string ExecuteServce(string Json)
        {
            try
            {
                TDData getParms = JsonConvert.DeserializeObject<TDData>(Json);

                view = CreateView(this.Context, getParms.FormId);
                CommonSession.GetCurrent(this.Context.UserToken).SessionManager.GetOrAdd(view.PageId, view.GetType().Name, view);
                PrintExportInfo pExInfo = new PrintExportInfo();
                pExInfo.PageId = view.PageId;
                pExInfo.FormId = view.BillBusinessInfo.GetForm().Id;
                pExInfo.BillIds = getParms.billds;
                pExInfo.TemplateIds = getParms.tempIds;
                pExInfo.FileType = ExportFileType.PDF;
                pExInfo.ExportType = ExportType.ByPage;
                string temppath = "D:\\" + getParms.FilePath + "\\";
                string filePath = Path.Combine(temppath, getParms.FileName + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".PDF");
                pExInfo.FilePath = filePath;
                Export(pExInfo, view);
                TDBackData back = new TDBackData()
                {
                    State = true,
                    FilePath = temppath,
                    FileName = getParms.FileName + ".PDF",
                    Message = "成功！"
                };
                return JsonConvert.SerializeObject(back);
            }
            catch (Exception ex)
            { 
                TDBackData back = new TDBackData()
                {
                    State = false,
                    FilePath = "",
                    FileName = "",
                    Message = ex.Message
                };
                return JsonConvert.SerializeObject(back);
            }
        }
        private void Export(PrintExportInfo pExInfo,IDynamicFormView view)
        {
            if (view is IListViewService)
            {
                ListView list=(ListView)view;
                list.ExportNotePrint(pExInfo);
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
            provider.Add(typeof(IDynamicFormModelService),GetListModel(param));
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
        private IListFilterModelService GetListFilterModel()
        {
            Type type = TypesContainer.GetOrRegister("Kingdee.BOS.Model.ListFilter.ListFilterModel,Kingdee.BOS.Model");
            return (IListFilterModelService)Activator.CreateInstance(type);
        }

    }
}
