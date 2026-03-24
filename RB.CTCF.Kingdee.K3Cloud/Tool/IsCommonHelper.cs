using Kingdee.BOS.Core;
using Kingdee.BOS.Core.Validation;
using Kingdee.BOS.JSON;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Kingdee.BOS.Core.Bill;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using System.Security.Cryptography;
using Kingdee.BOS.App.Core;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Core.Metadata.FormElement;

namespace RB.CTCF.Kingdee.K3Cloud.Tool
{
    public class IsCommonHelper
    {
        #region 获取验证错误信息
        /// <summary>
        /// 获取错误信息
        /// </summary>
        /// <param name="row"></param>
        /// <returns></returns>
        public static ValidationErrorInfo getValidationErrorInfo(ExtendedDataEntity row, string msg)
        {
            return new ValidationErrorInfo(

                        string.Empty, // 出错的字段Key，可以空

                        Convert.ToString(row.DataEntity[0]), // 数据包内码，必填，后续操作会据此内码  避开此数据包

                        row.DataEntityIndex, // 出错的数据包在全部数据包中的顺序

                        row.RowIndex, // 出错的数据行在全部数据行中的顺序，如果校验基于单据头，此为0

                        row.DataEntity["Id"].ToString(), // 错误编码，可以任意设定一个字符，主要用于追查错误来源

                        msg, // 错误的详细提示信息

                        "操作终止", // 错误的简明提示信息

                        ErrorLevel.FatalError // 错误级别：警告、错误
                    );
        }
        #endregion


        #region Json序列化
        /// <summary>
        /// Json序列化
        /// </summary>
        /// <param name="list"></param>
        /// <returns></returns>
        public static string getJsonSerializ(object o)
        {
            JsonSerializerSettings Settings = new JsonSerializerSettings()
            {
                NullValueHandling = NullValueHandling.Ignore,
            };
            JSONArray Jarray = new JSONArray();
            Jarray.Add(o);
            string context = JsonConvert.SerializeObject(Jarray, Formatting.Indented, Settings);
            return context;
        }

        #endregion
        #region 创建表单对象
        /// <summary>
        /// 创建新建表单Form对象
        /// </summary>
        /// <param name="ctx"></param>
        /// <param name="targetBillFormId"></param>
        /// <param name="targetBillFormMetaData"></param>
        /// <param name="targetForm"></param>
        /// <returns></returns>
        public static Object CreateNewFormObject(Context ctx, string targetBillFormId, FormMetadata targetBillFormMetaData, bool isHavingSource = false, long lbillID = 0)
        {
            IResourceServiceProvider provider = targetBillFormMetaData.BusinessInfo.GetForm().GetFormServiceProvider();
            BillOpenParameter param = new BillOpenParameter(targetBillFormId, null);
            param.SetCustomParameter("formID", targetBillFormMetaData);
            param.SetCustomParameter("status", lbillID == 0 ? "ADDNEW" : "EDIT");
            param.SetCustomParameter("ShowConfirmDialogWhenChangeOrg", false);
            if (isHavingSource)
            {//有源单数据组装数据不使用插件
                param.SetCustomParameter("PlugIns", new List<AbstractDynamicFormPlugIn>());
            }
            else
            {
                param.SetCustomParameter("PlugIns", targetBillFormMetaData.BusinessInfo.GetForm().CreateFormPlugIns());
            }
            param.Context = ctx;
            param.FormMetaData = targetBillFormMetaData;
            param.LayoutId = param.FormMetaData.GetLayoutInfo().Id;

            if (lbillID != 0)
            {
                param.PkValue = lbillID;
                param.InitStatus = OperationStatus.EDIT;
            }
            param.Status = lbillID == 0 ? OperationStatus.ADDNEW : OperationStatus.EDIT;

            object bv = provider.GetService(typeof(IDynamicFormView));
            (bv as IBillViewService).Initialize(param, provider);
            (bv as IBillView).OpenParameter.Status = lbillID == 0 ? OperationStatus.ADDNEW : OperationStatus.EDIT;

            if (lbillID == 0)
            {
                (bv as IBillView).CreateNewModelData();

            }
            else
            {
                (bv as IBillView).Model.Load(lbillID);
            }

            return bv;
        }
        #endregion


        #region
        /// <summary>
        /// 查询Dynmaic中是否存在某字段
        /// </summary>
        /// <param name="Bill"></param>
        /// <param name="list"></param>
        /// <param name="msg"></param>
        /// <returns></returns>
        public static string DynamicExistsList(DynamicObject Bill, IList<string> list, string msg)
        {
            foreach (string FiledName in list)
            {
                var filedN = Bill[FiledName];
                if (filedN.IsNullOrEmptyOrWhiteSpace())
                {
                    msg = FiledName + "为空,";
                    return msg;
                }
            }
            return msg;
        }

        public static bool DynamicExistsList(DynamicObject Bill, IList<string> list)
        {
            foreach (string FiledName in list)
            {
                var filedN = Bill[FiledName];
                if (filedN.IsNullOrEmptyOrWhiteSpace())
                {
                    return false;
                }
            }
            return true;
        }
        #endregion


        /// <summary>
        /// MD5加密
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public static string MD5Hash(string input)
        {
            //using (MD5 md5 = MD5.Create())
            //{
            //    byte[] inputBytes = Encoding.UTF8.GetBytes(input);
            //    byte[] hashBytes = md5.ComputeHash(inputBytes);
            //    StringBuilder sb = new StringBuilder();
            //    foreach (byte b in hashBytes)
            //    {
            //        sb.Append(b.ToString("X2")); // 转换为大写十六进制
            //    }
            //    return sb.ToString();
            //}
            MD5CryptoServiceProvider md5 = new MD5CryptoServiceProvider();
            string t2 = BitConverter.ToString(md5.ComputeHash(UTF8Encoding.Default.GetBytes(input)));
            t2 = t2.Replace("-", "");
            return t2;
        }

        //取列表中第一个
        public static DynamicObject SingleByFilter(Context ctx, BusinessInfo businessInfo, string filter)
        {
            OQLFilter filterItems = OQLFilter.CreateHeadEntityFilter(filter);
            DynamicObject[] objs = BusinessDataServiceHelper.Load(ctx, businessInfo, null, filterItems);
            if (objs.Length > 0)
            {
                return objs[0];
            }
            return null;
        }

        /// <summary>
        /// 给JObject对象填充null值
        /// </summary>
        /// <param name="jobject"></param>
        public static void JObjectFillNull(JObject jobject, IList<string> keys)
        {
            foreach (string key in keys)
            {
                if (jobject.Property(key) == null)
                {
                    jobject[key] = string.Empty;
                }
            }
        }


        public static void RefreFieldOrm(IList<string> fields, IBillView view) {
            foreach (string key in fields) {
                view.InvokeFieldUpdateService(key, 0);
            }
        
        }
    }
}
