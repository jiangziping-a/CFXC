using Kingdee.BOS.Contracts;
using Kingdee.BOS.Core;
using Kingdee.BOS.JSON;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using Kingdee.BOS.App.Data;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using Kingdee.BOS;
using static Kingdee.BOS.Core.Warn.Enums.WarnEnums;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Factory;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.MaterielService;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.PayService;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.ServiceHelper;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using System.Collections;
using Kingdee.BOS.Core.DynamicForm.PlugIn.ControlModel;

namespace RB.CTCF.Kingdee.K3Cloud.Task
{
    [Description("回写发票号定时任务"), HotUpdate]
    public class WriteInvoiceTask : IScheduleService
    {
        /// <summary>
        /// 用浪潮系统的接口，将发票号码回写至财务应付单。
        /// 定时任务获取数据范围：查询财务应付单【同步状态】为“同步成功”、【发票号】为空的财务应付单
        /// </summary>
        /// <param name="ctx"></param>
        /// <param name="schedule"></param>
        public void Run(Context ctx, Schedule schedule)
        {
            //查询同步状态为成功，并且发票号为空的数据
            DynamicObject[] Bills = getBillSuccessAndInvoiceIsNull(ctx);
            List<string> sqlList = new List<string>();
            DataConversionInter service = new GetPayablesService();
            IList<string> entryIds = new List<string>();
            foreach (DynamicObject Bill in Bills)
            {

                JObject contextJObject = service.GetJObject(ctx, null, long.Parse(Bill["id"].ToString()));
                ctx.CurrentOrganizationInfo = new OrganizationInfo();
                ctx.CurrentOrganizationInfo.ID = long.Parse(Bill["PURCHASEORGID_Id"].ToString());
                //测试参数
                //CTUtil.setRequestContext(contextJObject, "matCompany", "101");
                //CTUtil.setRequestContext(contextJObject, "isdCode", "19283928322");
                LocalLog.WriteLog("反写发票号：", "请求参数：" + contextJObject, @"发票定时任务\");
                string context = service.getContext(contextJObject);
                string res = WebServicesHelper.PostHttpRequest(UrlConst.GETCONTRACT_URL, context, ctx);
                JSONObject Array = JsonConvert.DeserializeObject<JSONObject>(res);
                LocalLog.WriteLog("反写发票号：", "返回参数：" + Array, @"发票定时任务\");
                if (WebServicesHelper.RequestIsSuccess(Array))
                {
                    //存储物料编码和id
                    Dictionary<string, string> dic = DicMaterielAndEntryId(Bill);
                    //解析报文
                    JObject obj = (JsonConvert.DeserializeObject(Array["Service"].ToString())) as JObject;
                    JObject Data = obj["Data"] as JObject;
                    JObject response = Data["Response"] as JObject;
                    if (!response["data"].IsNullOrEmptyOrWhiteSpace())
                    {
                        if ((response["data"] as IList)[0].ToString().Contains("}"))
                        {
                            IList Datas = response["data"] as IList;
                            //发票编号
                            foreach (JObject data in Datas)
                            {
                                respProcessingData(ctx, data, entryIds, sqlList, dic, Bill);
                            }
                        }
                        else
                        {
                            respProcessingData(ctx, response["data"] as JObject, entryIds, sqlList, dic, Bill);
                        }
                    }
                }
            }

            DBUtils.ExecuteBatch(ctx, sqlList, 1);
        }







        public void respProcessingData(Context ctx, JObject data, IList<string> entryIds, List<string> sqlList, Dictionary<string, string> dic, DynamicObject Bill)
        {
            string code = data["invCode"] == null ? "" : data["invCode"].GetString();
            if (code.IsNullOrEmptyOrWhiteSpace())
            {
                return;
            }
            //发票编号不为空存在对应物料发票号不为空的情况
            if ((data["invDetail"] as IList)[0].ToString().Contains("}"))
            {
                IList Datas = data["invDetail"] as IList;
                //发票编号
                foreach (JObject invdetail in Datas)
                {
                    string materNumber = invdetail["matCode"].ToString();//物料编号
                    IList<string> res = getEntryIdByMaterielNumber(dic, materNumber);
                    if (res.Count > 0)
                    {
                        foreach (string entryId in res)
                        {
                            entryIds.Add(entryId);
                        }
                    }
                }
            }
            else
            {
                JObject invDetail = data["invDetail"] as JObject;
                string materNumber = invDetail["matCode"].ToString();//物料编号
                IList<string> res = getEntryIdByMaterielNumber(dic, materNumber);
                if (res.Count > 0)
                {
                    foreach (string entryId in res)
                    {
                        entryIds.Add(entryId);
                    }
                }

            }

            //如果entryids为空则跳过
            if (entryIds.IsNullOrEmptyOrWhiteSpace())
            {
                return;
            }
            //分录id用逗号隔开
            if (entryIds.Count > 0)
            {
                string filterIds = entryIds.Distinct().Aggregate((x, y) => x + "," + y);
                //更新发票号
                string sql = string.Format("update T_AP_Incomingentry set Finvoice='{0}' where FENTRYID in ({1})", code, filterIds);
                //更新是否开发票
                string sql_1 = string.Format("update T_AP_PAYABLE set FWhetherInvoice='1' where Fid in ({0})", Bill["id"].ToString());
                sqlList.Add(sql);
                sqlList.Add(sql_1);
                LocalLog.WriteLog("反写发票号：", "返回sql：" + sql + "和" + sql_1, @"定时任务\");
            }


        }

        private DynamicObject[] getBillSuccessAndInvoiceIsNull(Context ctx)
        {
            //应付单
            var formMeta = MetaDataServiceHelper.Load(ctx, "AP_Payable") as FormMetadata;
            OQLFilter filter = new OQLFilter();
            OQLFilterItem filterItem = new OQLFilterItem()
            {
                //采购入库信息
                EntityKey = "FIncomingentry",
                //入库编码不为空且发票号为空
                FilterString = string.Format("FIncomingNumber !='' or FIncomingNumber is not null and Finvoice is null or Finvoice=''")
            };
            OQLFilterHeadEntityItem filterItem1 = new OQLFilterHeadEntityItem()
            {
                //立账类型为对账,同步状态为成功
                // and FDOCUMENTSTATUS='C'  单据状态为审核
                FilterString = string.Format("FSETACCOUNTTYPE=3 and F_RHDN_SYN_STATE='A'")
            };

            filter.Add(filterItem);
            filter.Add(filterItem1);
            DynamicObject[] objs = BusinessDataServiceHelper.Load(ctx, formMeta.BusinessInfo, null, filter);
            return objs;
        }

        private Dictionary<string, string> DicMaterielAndEntryId(DynamicObject Bill)
        {
            //获取本单据中所有FEntryId
            DynamicObjectCollection entrys = Bill["AP_PAYABLEENTRY"] as DynamicObjectCollection;
            //存储物料编码和id
            Dictionary<string, string> dic = new Dictionary<string, string>();
            foreach (DynamicObject entry in entrys)
            {
                dic.Add(entry["id"].ToString(), (entry["MATERIALID"] as DynamicObject)["Number"].ToString());
            }
            return dic;
        }
        //根据物料编码返回entryId
        private IList<string> getEntryIdByMaterielNumber(Dictionary<string, string> dic, string key)
        {
            IList<string> entryIds = new List<string>();
            foreach (var item in dic)
            {
                if (item.Value.EqualsIgnoreCase(key))
                {
                    entryIds.Add(item.Key);
                };
            }
            return entryIds;
        }
    }
}
