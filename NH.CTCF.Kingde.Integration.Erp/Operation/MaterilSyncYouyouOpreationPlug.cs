using Kingdee.BOS.App.Core;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.DynamicForm;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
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
    [Description("物料基础资料同步集团用友操作插件"), HotUpdate]
    public class MaterilSyncYouyouOpreationPlug : AbstractOperationServicePlugIn
    {
        public static string MateDataName = "物料基础资料";
        /// <summary>
        /// 添加使用字段
        /// </summary>
        /// <param name="e"></param>
        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            e.FieldKeys.Add("Number"); //物料编码
            e.FieldKeys.Add("FErpMaterilID"); //集团物料ID
            e.FieldKeys.Add("CreateOrgId");//创建组织
            e.FieldKeys.Add("UseOrgId");//使用组织
            e.FieldKeys.Add("Name");//名称
            e.FieldKeys.Add("Specification");//规则型号
            e.FieldKeys.Add("MaterialGroup");//物料分组
            //e.FieldKeys.Add("BaseUnitId");//计量单位
            //e.FieldKeys.Add("PurchaseUnitID");//采购单位
            //e.FieldKeys.Add("PurchasePriceUnitId");//采购计价单位
            //e.FieldKeys.Add("StoreUnitID");//库存单位
            //e.FieldKeys.Add("ProduceUnitId");//生产单位
            //e.FieldKeys.Add("SaleUnitId");//销售单位
            //e.FieldKeys.Add("SalePriceUnitId");//销售计价单位
            e.FieldKeys.Add("MaterialBase");//基本信息分组
            //e.FieldKeys.Add("MaterialStock");//库存信息分组
            //e.FieldKeys.Add("MaterialSale");//销售信息分组
            //e.FieldKeys.Add("MaterialPurchase");//采购信息分组
            //e.FieldKeys.Add("MaterialProduce");//生产信息分组
        }
        /// <summary>
        /// 操作事务结束后(事务也结束)
        /// </summary>
        /// <param name="e"></param>
        public override void AfterExecuteOperationTransaction(AfterExecuteOperationTransaction e)
        {
            base.AfterExecuteOperationTransaction(e);
            DBService dbService = new DBService();
            IOperationResult result = new OperationResult();
            #region 定义操作结果公共部分
            this.OperationResult.IsShowMessage = true;
            #endregion
            //获取接口地址
            object MaterilUrl = KDTypeUtil.GetConfigKey(this.Context, "MaterilErpUrl");
            if (MaterilUrl == null)
            {
                //未配置接口地址，直接记录日志结束程序
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团失败:未配置集团物料接口地址,请检查【用户参数设置】中是否存在编码为【MaterilErpUrl】的参数值!");
                result.OperateResult.Add(new OperateResult()
                {
                    SuccessStatus = false,
                    Message = "同步集团失败:未配置集团物料接口地址,请检查【用户参数设置】中是否存在编码为【MaterilErpUrl】的参数值!",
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
            var BaseUnitMapping = KDTypeUtil.GetNumMapping(this.Context, "计量单位");
            var MaterilGroupMapping = KDTypeUtil.GetNumMapping(this.Context, "物料分类");
            IList<string> sqlArrary = new List<string>();
            Object[] ids = new object[e.DataEntitys.Length];
            int i = 0;
            long fid = 0;
            foreach (DynamicObject dy in e.DataEntitys)
            {
                //获取fid
                if (dy.Contains("id"))
                {
                    fid = dy["id"] == null ? 0 : long.Parse(dy["id"].ToString());

                }
                else if (dy.Contains("FMATERIALID"))
                {
                    fid = dy["FMATERIALID"] == null ? 0 : long.Parse(dy["FMATERIALID"].ToString());
                }
                ids[i] = fid;
                i++;
            }
            //根据id查询表单信息
            FormMetadata formMeta = MetaDataServiceHelper.Load(this.Context, "BD_MATERIAL") as FormMetadata;
            DynamicObject[] Bills = BusinessDataServiceHelper.Load(this.Context, ids, formMeta.BusinessInfo.GetDynamicObjectType());
            foreach (DynamicObject Bill in Bills)
            {
                string dataOpraitonType = "新增";
                var createOrgId = KDTypeUtil.GetDynamicObjectid(Bill["CreateOrgId"]);//创建组织ID
                var orgNumber = KDTypeUtil.GetDynamicObjectNumber(Bill["UseOrgId"]);//使用组织编码
                var orgId = KDTypeUtil.GetDynamicObjectid(Bill["UseOrgId"]);//使用组织ID
                var name = Bill["Name"] == null ? string.Empty : Bill["Name"].ToString();//物料名称
                var number = Bill["Number"] == null ? string.Empty : Bill["Number"].ToString();//物料编码
                // 被分配组织物料：创建组织≠使用组织，不向集团同步（避免标准分配在使用组织侧触发同步）
                if (!string.IsNullOrWhiteSpace(createOrgId)
                    && !string.IsNullOrWhiteSpace(orgId)
                    && !createOrgId.Equals(orgId))
                {
                    JCLocalLog.WriteLog(MateDataName,
                        string.Format("{0}跳过同步集团:被分配组织物料,编码={1},创建组织Id={2},使用组织Id={3}",
                            MateDataName, number, createOrgId, orgId));
                    result.OperateResult.Add(new OperateResult()
                    {
                        SuccessStatus = true,
                        Message = string.Format("物料【{0}】为被分配组织数据，跳过同步集团", number),
                        MessageType = MessageType.Normal,
                        PKValue = 0,
                    });
                    continue;
                }
                var erpId = Bill["FErpMaterilID"] == null ? string.Empty : Bill["FErpMaterilID"].ToString();//集团物料ID
                if (!string.IsNullOrEmpty(erpId))
                {
                    dataOpraitonType = "更新";
                }
                var Specification = Bill["Specification"].ToString();//规格型号 
                var groupNumber = KDTypeUtil.GetDynamicObjectNumber(Bill["MaterialGroup"]);//物料分类编码 
                var BaseUnitId = KDTypeUtil.GetDynamicObjectNumber(((Bill["MaterialBase"] as DynamicObjectCollection)[0]["BaseUnitId"] as DynamicObject));//计量单位编码 
                MaterilSyncData syncData = new MaterilSyncData();
                syncData.orgCode = orgMap[orgNumber].ToString();
                syncData.code = orgMap[orgNumber].ToString() + "_" + number;
                #region 使用组织
                List<MaterilOrgCodes> useOrgs = new List<MaterilOrgCodes>();
                MaterilOrgCodes orgData = new MaterilOrgCodes();
                orgData.orgCode = orgMap[orgNumber].ToString();
                useOrgs.Add(orgData);
                #endregion
                syncData.productOrges = useOrgs;
                #region 物料名称
                Multilingual materilName = new Multilingual();
                materilName.simplifiedName = name;
                #endregion
                syncData.name = materilName;
                #region 规格说明
                Multilingual specifi = new Multilingual();
                specifi.simplifiedName = Specification;
                #endregion
                syncData.modelDescription = specifi;
                #region 物料标签
                MaterilTag tag = new MaterilTag();
                tag.tagName = name;
                #endregion
                //syncData.productTags = tag;
                #region 物料详情
                MaterilData mdData = new MaterilData();
                if (BaseUnitMapping.ContainsKey(BaseUnitId))
                {
                    string unitValue = BaseUnitMapping[BaseUnitId];
                    if (!string.IsNullOrEmpty(unitValue))
                    {
                        mdData.purchaseUnitCode = unitValue;
                        mdData.produceUnitCode = unitValue;
                        mdData.purchasePriceUnitCode = unitValue;
                        mdData.stockUnitCode = unitValue;
                        mdData.batchPriceUnitCode = unitValue;
                        mdData.batchUnitCode = unitValue;
                        mdData.inspectionUnitCode = unitValue;
                        mdData.onlineUnitCode = unitValue;
                        mdData.offlineUnitCode = unitValue;
                        mdData.requireUnitCode = unitValue;
                        syncData.unitCode = unitValue;//主计量单位
                    }
                }
                mdData.displayPrice = true;
                mdData.businessAttribute = "1,2,3,7";
                mdData.saleChannel = "1,2,3";
                #endregion
                syncData.detail = mdData;
                syncData.transTypeCode = "SYCSR002";
                //if (MaterilGroupMapping.ContainsKey(orgId))
                //{
                //    var groupMapping = MaterilGroupMapping[orgId];
                //    string groupValue = groupMapping.Where(dict => dict.ContainsKey(groupNumber)).Select(dict => dict[groupNumber]).FirstOrDefault();
                //    if (!string.IsNullOrEmpty(groupValue))
                //    {
                //        syncData.manageClassCode = groupValue;
                //    }
                //}
                // syncData.useSku = 0;
                syncData.manageClassCode = orgMap[orgNumber].ToString() + "_" + groupNumber;
                syncData.realProductAttribute = 1;
                syncData.realProductAttributeType = 1;
                syncData.deliveryMethod = "1,2,3";
                syncData.unitUseType = 2;
                syncData.enableAssistUnit = false;
                //传参autoGenerateRangeData boolean 否 否 true：自动生成组织数据，false：不自动生成组织数据。不填默认是：false。 示例：false 默认值：false；
                syncData.autoGenerateRangeData = true;
                syncData.stopstatus = true;
                MaterilRequestDto requestDto = new MaterilRequestDto();
                requestDto.data = syncData;
                string requestStr = JsonConvert.SerializeObject(requestDto);
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团推送报文:" + requestStr);
                Dictionary<string, string> requestParam = new Dictionary<string, string>();
                string responseStr = string.Empty;
                string url = MaterilUrl.ToString() + "?access_token=" + accessToken;
                bool isScceuss = HttpHelper.DoPostApi(url, requestParam, requestStr, ref responseStr, "application/json");
                JCLocalLog.WriteLog(MateDataName, MateDataName + "同步集团接口调用结果" + isScceuss + "返回报文:" + responseStr);
                if (isScceuss)
                {
                    try
                    {
                        MaterilResponseDto atDto = JsonConvert.DeserializeObject<MaterilResponseDto>(responseStr);
                        if (atDto.code.Equals("200"))
                        {

                            string sql = String.Format(@"update T_BD_MATERIAL set FErpMaterilID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FMATERIALID='{2}'",
                                                     atDto.data?.id, dataOpraitonType + "成功", Bill["Id"].ToString());
                            sqlArrary.Add(sql);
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
                            string sql = String.Format(@"update T_BD_MATERIAL set FErpMaterilID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FMATERIALID='{2}'",
                                                    string.Empty, dataOpraitonType + "失败：" + atDto.message, Bill["Id"].ToString());
                            sqlArrary.Add(sql);
                            result.OperateResult.Add(new OperateResult()
                            {
                                SuccessStatus = false,
                                Message = dataOpraitonType + "失败：" + atDto.message,
                                MessageType = MessageType.FatalError,
                                PKValue = 0,
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        string sql = String.Format(@"update T_BD_MATERIAL set FErpMaterilID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FMATERIALID='{2}'",
                                                   string.Empty, dataOpraitonType + "失败：" + ex.Message, Bill["Id"].ToString());
                        sqlArrary.Add(sql);
                        result.OperateResult.Add(new OperateResult()
                        {
                            SuccessStatus = false,
                            Message = dataOpraitonType + "失败：" + ex.Message,
                            MessageType = MessageType.FatalError,
                            PKValue = 0,
                        });
                    }
                }
                else
                {
                    string sql = String.Format(@"update T_BD_MATERIAL set FErpMaterilID = '{0}',FErpRetrunMsg='{1}',FErpSyncDateTime=GETDATE() where FMATERIALID='{2}'",
                                                   string.Empty, dataOpraitonType + "失败：" + responseStr, Bill["Id"].ToString());
                    sqlArrary.Add(sql);
                    result.OperateResult.Add(new OperateResult()
                    {
                        SuccessStatus = false,
                        Message = dataOpraitonType + "失败：" + responseStr,
                        MessageType = MessageType.FatalError,
                        PKValue = 0,
                    });
                }
            }
            //更新数据
            dbService.ExecuteBatch(this.Context, (List<string>)sqlArrary);
        }

    }
}
