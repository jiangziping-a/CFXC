using Kingdee.BOS.App.Core;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NH.CTCF.Kingde.Integration.Erp.AccessToken;
using NH.CTCF.Kingde.Integration.Erp.Helper;
using NH.CTCF.Kingde.Integration.Erp.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Operation
{
    [Description("仓库基础资料同步集团用友操作插件"), HotUpdate]
    public class StockSyncYouyouOpreationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "仓库基础资料";
        /// <summary>
        /// 添加所需要用到的字段
        /// </summary>
        /// <param name="e"></param>
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            e.FieldKeys.Add("Number"); //仓库编码
            e.FieldKeys.Add("FErpStockID"); //集团仓库ID
            e.FieldKeys.Add("UseOrgId");//使用组织
            e.FieldKeys.Add("Name");//仓库名称
        }
        /// <summary>
        /// 操作完成之后调用接口规则调用接口报错导致影响本系统操作体验
        /// </summary>
        /// <param name="e"></param>
        public override void AfterExecuteOperationTransaction(AfterExecuteOperationTransaction e)
        {
            base.AfterExecuteOperationTransaction(e);
            IOperationResult result = new OperationResult();
            #region 定义操作结果公共部分
            this.OperationResult.IsShowMessage = true;
            #endregion
            DBService dbService = new DBService();
            //获取接口地址
            object StockUrl = KDTypeUtil.GetConfigKey(this.Context, "StockErpUrl");
            if (StockUrl == null)
            {
                //未配置接口地址，直接记录日志结束程序
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团失败:未配置集团仓库接口地址,请检查【用户参数设置】中是否存在编码为【StockErpUrl】的参数值!");
                result.OperateResult.Add(new OperateResult()
                {
                    SuccessStatus = false,
                    Message = "同步集团失败:未配置集团仓库接口地址,请检查【用户参数设置】中是否存在编码为【StockErpUrl】的参数值!",
                    MessageType = MessageType.Normal,
                    PKValue = 0,
                });
                this.OperationResult.MergeResult(result);
                return;
            }
            //获取组织映射关系
            var OrgMappingConfig = KDTypeUtil.GetConfigKey(this.Context, "ErpOrgMapping").ToString();
            if (string.IsNullOrEmpty(OrgMappingConfig))
            {
                //未配置组织映射关系，直接记录日志结束程序
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团失败:未配置集团组织映射关系,请检查【用户参数设置】中是否存在编码为【ErpOrgMapping】的参数值!");
                result.OperateResult.Add(new OperateResult()
                {
                    SuccessStatus = false,
                    Message = "同步集团失败:未配置集团组织映射关系,请检查【用户参数设置】中是否存在编码为【ErpOrgMapping】的参数值!",
                    MessageType = MessageType.Normal,
                    PKValue = 0,
                });
                this.OperationResult.MergeResult(result);
                return;
            }
            JObject orgMap = JsonConvert.DeserializeObject<JObject>(OrgMappingConfig);
            //获取Token参数
            ErpTokenInfo ErpTokenConfig = JsonConvert.DeserializeObject<ErpTokenInfo>(KDTypeUtil.GetConfigKey(this.Context, "ErpTokenParams").ToString());
            if (ErpTokenConfig == null)
            {
                //未配置集团接口Token参数，直接记录日志结束程序
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团失败:未配置集团接口Token参数,请检查【用户参数设置】中是否存在编码为【ErpTokenParams】的参数值!");
                result.OperateResult.Add(new OperateResult()
                {
                    SuccessStatus = false,
                    Message = "同步集团失败:未配置集团接口Token参数,请检查【用户参数设置】中是否存在编码为【ErpTokenParams】的参数值!",
                    MessageType = MessageType.Normal,
                    PKValue = 0,
                });
                this.OperationResult.MergeResult(result);
                return;
            }
            string accessToken = HttpHelper.GetAccessToken(this.Context, ErpTokenConfig.AppKey, ErpTokenConfig.appSecret);
            if (string.IsNullOrEmpty(accessToken))
            {
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团失败:获取token失败!");
                result.OperateResult.Add(new OperateResult()
                {
                    SuccessStatus = false,
                    Message = "同步集团失败:获取token失败!",
                    MessageType = MessageType.Normal,
                    PKValue = 0,
                });
                this.OperationResult.MergeResult(result);
                return;
            }
            IList<string> sqlArrary = new List<string>();
            foreach (DynamicObject Bill in e.DataEntitys)
            {
                string dataOpraitonType = "新增";
                StockRequestDto requestDto = new StockRequestDto();
                List<StockData> listStock = new List<StockData>();
                StockData sd = new StockData();
                StorckName stName = new StorckName();
                StockType type = new StockType();
                var orgNumber = KDTypeUtil.GetDynamicObjectNumber(Bill["UseOrgId"]);
                sd.org___code = orgMap[orgNumber].ToString();
                sd.code = Bill["Number"].ToString();
                stName.zh_CN = Bill["Name"].ToString();
                sd.name = stName;
                type.JD013 = "01";
                sd.defineCharacter = type;
                sd.iUsed = "enable";
                sd.sourceUnique = Bill["Id"].ToString();
                if (!string.IsNullOrEmpty(Bill["FErpStockID"].ToString()))
                {
                    sd._status = "Update";
                    dataOpraitonType = "更新";
                }
                else
                {
                    sd._status = "Insert";
                }
                listStock.Add(sd);

                requestDto.data = listStock;
                string requestStr = JsonConvert.SerializeObject(requestDto);
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团推送报文:" + requestStr);
                Dictionary<string, string> requestParam = new Dictionary<string, string>();
                string responseStr = string.Empty;
                string url = StockUrl.ToString() + "?access_token=" + accessToken;
                bool isScceuss = HttpHelper.DoPostApi(url, requestParam, requestStr, ref responseStr, "application/json");
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团接口调用结果" + isScceuss + "返回报文:" + responseStr);
                if (isScceuss)
                {
                    try
                    {
                        StockResponseDto atDto = JsonConvert.DeserializeObject<StockResponseDto>(responseStr);
                        if (atDto.code.Equals("200"))
                        {
                            var infos = atDto.data?.infos;
                            if (infos.Count > 0)
                            {
                                foreach (var info in infos)
                                {
                                    string sql = String.Format(@"update t_BD_Stock set FErpStockID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE()  where FSTOCKID='{2}'",
                                                    info.targetUnique, dataOpraitonType + "成功", info.sourceUnique);
                                    sqlArrary.Add(sql);
                                }
                            }
                            result.OperateResult.Add(new OperateResult()
                            {
                                SuccessStatus = true,
                                Message = dataOpraitonType + "成功",
                                MessageType = MessageType.Normal,
                                PKValue = 0,
                            });
                        }
                        else
                        {
                            string sql = String.Format(@"update t_BD_Stock set FErpStockID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE()  where FSTOCKID='{2}'",
                                                    string.Empty, dataOpraitonType + "失败：" + atDto.message, Bill["Id"].ToString());
                            sqlArrary.Add(sql);
                            result.OperateResult.Add(new OperateResult()
                            {
                                SuccessStatus = false,
                                Message = dataOpraitonType + "失败：" + atDto.message,
                                MessageType = MessageType.Normal,
                                PKValue = 0,
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        string sql = String.Format(@"update t_BD_Stock set FErpStockID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE()  where FSTOCKID='{2}'",
                                                   string.Empty, dataOpraitonType + "失败：" + ex.Message, Bill["Id"].ToString());
                        sqlArrary.Add(sql);
                        result.OperateResult.Add(new OperateResult()
                        {
                            SuccessStatus = false,
                            Message = dataOpraitonType + "失败：" + ex.Message,
                            MessageType = MessageType.Normal,
                            PKValue = 0,
                        });
                    }
                }
                else
                {
                    string sql = String.Format(@"update t_BD_Stock set FErpStockID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FSTOCKID='{2}'",
                                                   string.Empty, dataOpraitonType + "失败：" + responseStr, Bill["Id"].ToString());
                    sqlArrary.Add(sql);
                    result.OperateResult.Add(new OperateResult()
                    {
                        SuccessStatus = false,
                        Message = dataOpraitonType + "失败：" + responseStr,
                        MessageType = MessageType.Normal,
                        PKValue = 0,
                    });

                }
                this.OperationResult.MergeResult(result);
            }
            //更新数据
            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);


        }
    }
}
