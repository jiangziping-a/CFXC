using Kingdee.BOS;
using Kingdee.BOS.App.Core;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NH.CTCF.Kingde.Integration.Erp.Helper;
using NH.CTCF.Kingde.Integration.Erp.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Operation
{
    [Description("通用反审核删除集团插件"), HotUpdate]
    public class CommonCanelSyncOpreationPlug : AbstractOperationServicePlugIn
    {
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            e.FieldKeys.Add("FErpRetrunMsg");
            e.FieldKeys.Add("FErpOutBillId");
            e.FieldKeys.Add("FErpReceID");
            e.FieldKeys.Add("FErpSalesRetrunID");
        }

        /// <summary>
        /// 操作结束(事务)
        /// </summary>
        /// <param name="e"></param>
        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            string formId = this.BusinessInfo.GetForm().Id;//获取FromId 
            IList<string> sqlArrary = new List<string>();
            #region 相关参数获取
            string accessToken = BizCommonHelper.GetAssessToken(this.Context);
            var fromMapping = KDTypeUtil.GetConfigKey(this.Context, "FromTypeMapping").ToString();
            JObject fromMap = JsonConvert.DeserializeObject<JObject>(fromMapping);
            var tableMapping = KDTypeUtil.GetConfigKey(this.Context, "TableMapping").ToString();
            JObject tableMap = JsonConvert.DeserializeObject<JObject>(tableMapping);
            var erpKeyMapping = KDTypeUtil.GetConfigKey(this.Context, "ErpKeyMapping").ToString();
            JObject erpKeyMap = JsonConvert.DeserializeObject<JObject>(erpKeyMapping);
            var EntityKeyMapping = KDTypeUtil.GetConfigKey(this.Context, "EntityKeyMapping").ToString();
            JObject entityKeyMap = JsonConvert.DeserializeObject<JObject>(EntityKeyMapping);

            var erpSplitMapping = KDTypeUtil.GetConfigKey(this.Context, "ErpSplitMapping").ToString();
            JObject erpSplitMap = JsonConvert.DeserializeObject<JObject>(erpSplitMapping);

            string tableName = tableMap[formId].ToString();//表名
            string erpKey = erpKeyMap[formId].ToString();//集团对应单据主键字段名
            string entityKey = entityKeyMap[formId].ToString();//单据明细标识对应关系
            string erpBillType = fromMap[formId].ToString();//集团对单据类型编码
            var needSplit = false;
            needSplit = Convert.ToBoolean(erpSplitMap[formId].ToString());

            string unAuditUrl = KDTypeUtil.GetConfigKey(this.Context, "ErpUnAuditUrl").ToString();
            string deleteUrl = KDTypeUtil.GetConfigKey(this.Context, "ErpDelUrl").ToString();

            DynamicObject[] Bills = BizCommonHelper.GetBillData(this.Context, e.DataEntitys, formId);
            #endregion
            foreach (DynamicObject dy in Bills)
            {
                string errorMsg = string.Empty;
                string syncMsg = KDTypeUtil.ToString(dy["FErpRetrunMsg"]);
                string billId = KDTypeUtil.ToString(dy["Id"]);
                string BILLNO = string.Empty;
                if (dy.Contains("BILLNO"))
                {
                    BILLNO = KDTypeUtil.ToString(dy["BILLNO"]);
                }
                else
                {
                    BILLNO = KDTypeUtil.ToString(dy["Number"]);
                }
                if ("同步成功".Equals(syncMsg))
                {
                    string erpOutBillId = string.Empty;
                    if (dy.Contains(erpKey))
                    {
                        erpOutBillId = KDTypeUtil.ToString(dy[erpKey]);
                    }
                    var erpIds = new List<string>();
                    if (!erpOutBillId.Contains(',') && !needSplit)
                    {
                        erpIds.Add(billId);
                    }
                    else
                    {
                        DynamicObjectCollection entitys = dy[entityKey] as DynamicObjectCollection;
                        foreach (var entityDy in entitys)
                        {
                            erpIds.Add(entityDy["Id"]?.ToString());
                        }
                    }
                    bool isSucess = true;
                    foreach (string srcId in erpIds)
                    {
                        if (!SyncData(BILLNO, unAuditUrl, deleteUrl, accessToken, erpBillType, srcId, ref errorMsg))
                        {
                            isSucess = false;
                            break;
                        }
                    }
                    if (isSucess)
                    {
                        string sql = string.Format(@" update {0} set {1}='',FErpRetrunMsg='',FErpSyncDateTime=null where fid={2}", tableName, erpKey, billId);
                        sqlArrary.Add(sql);
                    }
                    else
                    {
                        throw new KDException("500", errorMsg);
                    }
                }
            }
            if (sqlArrary.Count > 0)
            {
                new DBService().ExecuteBatch(this.Context, (List<string>)sqlArrary);
            }
        }

        /// <summary>
        /// 集团反审核并删除；<paramref name="srcid"/> 与同步推送时对方用于定位单据的标识一致（可为金蝶主键、分单明细行Id或集团返回的id，视对接约定）。
        /// </summary>
        public static bool SyncData(string BILLNO, string unAuditUrl, string deleteUrl, string accessToken, string erpBillType, string srcid, ref string errorMsg)
        {
            bool isSucess = true;
            string canclAuditUrl = unAuditUrl.ToString() + "?access_token=" + accessToken;
            string deltUrl = deleteUrl.ToString() + "?access_token=" + accessToken;
            Dictionary<string, string> requestParam = new Dictionary<string, string>();


            string pattern = @"\b0[Ee][-+]?8\b";
            DeleteDto deleteDto = new DeleteDto();
            deleteDto.data = new DeleteData() { srcbilltype = erpBillType, srcid = srcid };
            string delStr = JsonConvert.SerializeObject(deleteDto);
            JCLocalLog.WriteLog(erpBillType, BILLNO + ":调用集团删除接口送报文:" + delStr);
            string delResponse = string.Empty;
            bool delResult = HttpHelper.DoPostApi(deltUrl, requestParam, delStr, ref delResponse, "application/json");
            JCLocalLog.WriteLog(erpBillType, BILLNO + "调用集团删除接口结果：" + delResult + "返回报文:" + delResponse);
            delResponse = Regex.Replace(delResponse, pattern, "0");
            BusCommonResultDto delDto = JsonConvert.DeserializeObject<BusCommonResultDto>(delResponse);
            if (delDto.code != 200)
            {
                isSucess = false;
                errorMsg = delDto.msg;
            }
            //CancelDto cdto = new CancelDto();
            //cdto.data = new CancelData() { srcbilltype = erpBillType, srcid = srcid, isaudit = false };
            //string cancelStr = JsonConvert.SerializeObject(cdto);
            //JCLocalLog.WriteLog(erpBillType, BILLNO + ":调用集团反审核接口送报文:" + cancelStr);
            //string cancelResponse = string.Empty;
            //bool cancelResult = HttpHelper.DoPostApi(canclAuditUrl, requestParam, cancelStr, ref cancelResponse, "application/json");
            //JCLocalLog.WriteLog(erpBillType, BILLNO + "调用集团反审核接口结果：" + cancelResult + "返回报文:" + cancelResponse);
            //if (cancelResult)
            //{
            //    string pattern = @"\b0[Ee][-+]?8\b";
            //    cancelResponse = Regex.Replace(cancelResponse, pattern, "0");
            //    BusCommonResultDto cancelDto = JsonConvert.DeserializeObject<BusCommonResultDto>(cancelResponse);
            //    if (cancelDto.code == 200)
            //    {
            //        DeleteDto deleteDto = new DeleteDto();
            //        deleteDto.data = new DeleteData() { srcbilltype = erpBillType, srcid = srcid };
            //        string delStr = JsonConvert.SerializeObject(deleteDto);
            //        JCLocalLog.WriteLog(erpBillType, BILLNO + ":调用集团删除接口送报文:" + delStr);
            //        string delResponse = string.Empty;
            //        bool delResult = HttpHelper.DoPostApi(deltUrl, requestParam, delStr, ref delResponse, "application/json");
            //        JCLocalLog.WriteLog(erpBillType, BILLNO + "调用集团删除接口结果：" + delResult + "返回报文:" + delResponse);
            //        delResponse = Regex.Replace(delResponse, pattern, "0");
            //        BusCommonResultDto delDto = JsonConvert.DeserializeObject<BusCommonResultDto>(delResponse);
            //        if (delDto.code != 200)
            //        {
            //            isSucess = false;
            //            errorMsg = delDto.msg;
            //        }
            //    }
            //    else
            //    {
            //        isSucess = false;
            //        errorMsg = cancelDto.msg;
            //    }
            //}
            return isSucess;
        }
    }
}
