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
using Kingdee.BOS.Core.SqlBuilder;
using Kingdee.BOS.FileServer.Core;
using Kingdee.BOS.FileServer.Core.Object;
using Kingdee.BOS.JSON;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Orm.Metadata.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using Kingdee.BOS.Web.Core;
using Kingdee.BOS.Web.List;
using NH.CTCF.Kingdee.K3Cloud.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace NH.CTCF.Kingdee.K3Cloud.ServerPlug
{
    public class Export2Excel 
    {
        
        IDynamicFormView view = null;
        /// <summary>
        /// 
        /// </summary>
        /// <param name="ctx">上下文</param>
        /// <param name="billIds">单据ID集合</param>
        /// <param name="FormId">FormId</param>
        /// <param name="TempId">模板ID</param>
        /// <param name="_FileName">文件名</param>
        /// <returns></returns>
        public TDBackData NotePrintExport(Context ctx, string[] billIds,string FormId,string TempId,string _FileName)
        {
            view = CreateView(ctx, FormId);
            CommonSession.GetCurrent(ctx.UserToken).SessionManager.GetOrAdd(view.PageId, view.GetType().Name, view);
            PrintExportInfo pExInfo = new PrintExportInfo();
            List<String> listTempId = new List<string>();
            for (int i = 0; i < billIds.Length; i++)
            {
                listTempId.Add(TempId);
            }
            pExInfo.PageId = view.PageId;
            pExInfo.FormId = FormId;
            pExInfo.BillIds = billIds.ToList();//单据内码
            pExInfo.TemplateIds = listTempId;//套打模板ID
            pExInfo.FileType = ExportFileType.PDF;//文件格式
            pExInfo.ExportType = ExportType.ByPage;//导出格式
            string fileName = _FileName + "--" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".PDF";
            string temppath = PathUtils.GetPhysicalPath(KeyConst.TEMPFILEPATH, fileName);
            //string filePath = Path.Combine(temppath, fileName);
            pExInfo.FilePath = temppath;//文件输出路径

            return Export(pExInfo,ctx, fileName, temppath);
        }

        private TDBackData Export(PrintExportInfo pExInfo, Context ctx,string fileName,string filePath)
        {
            try
            {
                if (view is IListViewService)
                {
                    ListView list = (ListView)view;
                    list.ExportNotePrint(pExInfo);
                }

                TDBackData back = new TDBackData()
                {
                    State = true,
                    FilePath = filePath,
                    FileName = fileName,
                    Message = "成功！"
                };
                return back;
            }
            catch(Exception ex)
            {
                TDBackData back = new TDBackData()
                {
                    State = false,
                    FilePath = "",
                    FileName = "",
                    Message = ex.Message
                };
                return back;
            }
            //string fileName = PathUtils.GetValidFileName("" + _fileId + ".PDF");
            //if (this.View is IListViewService)
            //{
            //    ListView list = (ListView)this.View;
            //    list.ExportNotePrint(pExInfo);
            //}

            //string tempFilePath = HttpContext.Current.Server.MapPath(KeyConst.TEMPFILEPATH);
            //string filePath = Path.Combine(tempFilePath, fileName); //用GUID做文件名，防止同名冲突。

            //IUpDownloadService service = FileServiceContainer.GetUpDownloadService();
            //TFileInfo tFile = new TFileInfo()
            //{
            //    fileId文件编码可由 T_BAS_ATTACHMENT 附件明细表查得，此处直接拿上面上传文件的编码来做示例。
            //    FileId = fileName,
            //    CTX = ctx,
            //    FilePath = filePath //应用服务器保存文件的路径。
            //};
            //FileDownloadResult downloadResult = service.DownloadSaveLocal(tFile);
            //return downloadResult;
            //DynamicFormShowParameter param = new DynamicFormShow
            //param.FormId = "BOS_FileDownLoad";
            //param.OpenStyle.ShowType = ShowType.Modal;
            //param.CustomParams.Add("IsExportData", "true");
            //param.CustomParams.Add("url", outServicePath);
            //this.View.ShowForm(param);

        }
        public IDynamicFormView CreateView(Context ctx, string formId)
        {
            FormMetadata _metadata = (FormMetadata)MetaDataServiceHelper.Load(ctx, formId);
            var OpenParameter = CreateOpenParameter(OperationStatus.VIEW, ctx, formId, _metadata);
            var Provider = GetListServiceProvider(OpenParameter);
            string importViewClass = "Kingdee.BOS.Web.List.ListView,Kingdee.BOS.Web";
            Type type = Type.GetType(importViewClass);
            ListView View = (ListView)Activator.CreateInstance(type);
            View.Initialize(OpenParameter, Provider);
            View.LoadData();
            return (IDynamicFormView)View;
        }
        private ListOpenParameter CreateOpenParameter(OperationStatus status, Context ctx, string formId, FormMetadata _metadata)
        {
            ListOpenParameter openPara = new ListOpenParameter(formId, _metadata.GetLayoutInfo().Id);
            Form form = _metadata.BusinessInfo.GetForm();
            openPara = new ListOpenParameter(formId, string.Empty);
            openPara.Context = ctx;
            openPara.ServiceName = form.FormServiceName;
            openPara.PageId = Guid.NewGuid().ToString();
            openPara.FormMetaData = _metadata;
            openPara.LayoutId = _metadata.GetLayoutInfo().Id;
            openPara.ListFormMetaData = (FormMetadata)FormMetaDataCache.GetCachedFormMetaData(ctx, FormIdConst.BOS_List);
            openPara.SetCustomParameter(FormConst.PlugIns, form.CreateListPlugIns());
            openPara.SetCustomParameter("filterschemeid", "");
            openPara.SetCustomParameter("listfilterparameter", new ListRegularFilterParameter());
            openPara.SetCustomParameter("ShowConfirmDialogWhenChangeOrg", false);
            openPara.SetCustomParameter("SessionManager", CommonSession.GetCurrent(ctx.UserToken).SessionManager);
            return openPara;
        }

        private IResourceServiceProvider GetListServiceProvider(DynamicFormOpenParameter param)
        {
            FormServiceProvider provider = new FormServiceProvider();
            provider.Add(typeof(IDynamicFormView), CreateListView(param));
            provider.Add(typeof(DynamicFormViewPlugInProxy), new ListViewPlugInProxy());
            provider.Add(typeof(DynamicFormModelPlugInProxy), new ListModelPlugInProxy());
            provider.Add(typeof(IDynamicFormModelService), GetListModel(param));
            provider.Add(typeof(IListFilterModelService), GetListFilterModel());
            var type = TypesContainer.GetOrRegister(@"Kingdee.BOS.Business.DynamicForm.DefaultValue.DefaultValueCalculator,
                Kingdee.Bos.Business.DynamicForm");
            provider.Add(typeof(IDefaultValueCalculator), Activator.CreateInstance(type));
            type = TypesContainer.GetOrRegister("Kingdee.BOS.Business.DynamicForm.DBModel.DBModelService,Kingdee.BOS.Business.DynamicForm");
            provider.Add(typeof(IDBModelService), Activator.CreateInstance(type));
            return provider;
        }
        private IDynamicFormView CreateListView(DynamicFormOpenParameter param)
        {
            Form form = param.FormMetaData.BusinessInfo.GetForm();
            if (form.FormGroups != null && form.FormGroups.Count > 0)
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
                var type= TypesContainer.GetOrRegister("Kingdee.BOS.Model.List.ListModel,Kingdee.BOS.Model");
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
