using Kingdee.BOS;
using Kingdee.BOS.BusinessEntity.CloudPlatform;
using Kingdee.BOS.BusinessEntity.YunZhiJia;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Core.SqlBuilder;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Orm.Metadata.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using Newtonsoft.Json.Linq;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Consts;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Inter;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Factory
{

    #region <描述>
    /**
     * 主要方法:reSingleSynSql(DataConversionInter service, Context ctx, DynamicObject dy,string url)
     * 通过实现的DataConversion接口获取数据转换后的string数据调用第三方接口，
     * 根据返回信息填充好sql语句返回
     */
    #endregion
    public class LCCommonFactory
    {
        /// <summary>
        /// 是否调用成功
        /// </summary>
        public bool isSuccess = false;
        /// <summary>
        /// 报文
        /// </summary>
        public string msg = "";

        public bool IsSuccess { get => isSuccess; set => isSuccess = value; }
        public string Msg { get => msg.Replace("'", "").Replace("\"", "").Trim(); set => msg = value; }

        /// <summary>
        /// 单个页面信息参数调用第三方接口
        /// </summary>
        /// <param name="service">实现DataConversionInter的实现类</param>
        /// <param name="ctx">Kingdee.Bos上下文本</param>
        /// <param name="dy">表信息</param>
        /// <param name="url">调用接口地址</param>
        /// <param name="pkIdProprotie">主键如果主键不为id可手动填充，如果为id可忽略</param>
        /// <returns>返回更新我方的sql语句</returns>
        public string reSingleSynSql(DataConversionInter service, Context ctx, DynamicObject dy, string url, string pkIdProprotie = "")
        {
            string sql = string.Empty;
            //调用第三方接口
            requestSingleBillPost(service, ctx, dy, url);
            //唯一标识
            if (pkIdProprotie.IsNullOrEmptyOrWhiteSpace())
            {
                if (dy.Contains("id"))
                {
                    var fid = dy["id"];
                    if (!fid.IsNullOrEmptyOrWhiteSpace())
                    {
                        sql = ReSql(Convert.ToString(fid), service);
                    }
                }
            }
            else
            {
                if (dy.Contains(pkIdProprotie))
                {
                    var pkValue = dy[pkIdProprotie];
                    if (!pkValue.IsNullOrEmptyOrWhiteSpace())
                    {
                        sql = ReSql(Convert.ToString(pkValue), service);
                    }
                }
            }
            return sql;
        }





        /// <summary>
        /// 根据实现的DataConversionInter
        /// 接口中的数据转换的string数据调用第三方接口赋值到本类的属性上
        /// </summary>
        /// <param name="service"></param>
        /// <param name="ctx"></param>
        /// <param name="dy"></param>
        private void requestSingleBillPost(DataConversionInter service, Context ctx, DynamicObject dy, string url)
        {

            //数据转换（将我们的数据转换为对方需要的参数数据）
            JObject info = service.GetJObject(ctx, dy);
            if (info != null)
            {
                //获取请求参数
                string context = service.getContext(info);
                LocalLog.WriteLog("单据：", "请求url：" + url, @"推送数据报文\");
                LocalLog.WriteLog("单据：", "请求报文：" + context, @"推送数据报文\");
                //发起请求
                Dictionary<string, string> resultMap = WebServicesHelper.PostRequest(url, context, ctx);
                //将返回值赋值到属性
                AssignThis(resultMap);
            }
            this.Msg += service.getMsg();

        }

        public IList<string> reSynSql(DataConversionInter service, Context ctx, DynamicObject[] dys, string url, string formId, string serviceIdConst)
        {
            //调用第三方接口
            return requestSingleBillPosts(service, ctx, dys, url, formId, serviceIdConst);

        }




        /// <summary>
        /// 根据实现的DataConversionInter
        /// 接口中的数据转换的string数据调用第三方接口赋值到本类的属性上
        /// </summary>
        /// <param name="service"></param>
        /// <param name="ctx"></param>
        /// <param name="dy"></param>
        private IList<string> requestSingleBillPosts(DataConversionInter service, Context ctx, DynamicObject[] dys, string url, string fromId, string serviceIdConst)
        {
            Object[] ids = new object[dys.Length];
            IList<string> numbers = new List<string>();
            int i = 0;
            long fid = 0;
            string ByNumber = string.Empty;
            foreach (DynamicObject dy in dys)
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
            FormMetadata formMeta = MetaDataServiceHelper.Load(ctx, fromId) as FormMetadata;

            DynamicObject[] Bills = BusinessDataServiceHelper.Load(ctx, ids, formMeta.BusinessInfo.GetDynamicObjectType());
            IList<string> sqls = new List<string>();
            //数据转换（将我们的数据转换为对方需要的参数数据）
            IList<JObject> RequestArgList = new List<JObject>();
            foreach (DynamicObject Bill in Bills)
            {
                if (Bill.Contains("ID"))
                {
                    ByNumber = "ID";
                }
                else if (Bill.Contains("FID"))
                {
                    ByNumber = "FID";
                }
                
                JObject RequestArg = service.GetJObject(ctx, Bill);
                if (RequestArg == null)
                {
                    this.msg = service.getMsg();
                    string sql = ReSql(Convert.ToString(Bill[ByNumber]), service);
                    sqls.Add(sql);
                    this.msg = string.Empty;
                    continue;
                }
                numbers.Add(Bill[ByNumber].ToString());
                RequestArgList.Add(RequestArg);
            }

            if (RequestArgList.Count <= 0) {
                return sqls;
            }
            //报文组装
            JObject RouteArg = CTUtil.MakeSynHeadData(serviceIdConst);
            JObject Obj = new JObject();
            JObject ServiceArg = new JObject();
            JObject DataArg = new JObject();
            JObject dataArg = new JObject();
            dataArg.Add("data", JArray.FromObject(RequestArgList));
            DataArg.Add("Request", dataArg);
            ServiceArg.Add("Route", RouteArg);
            ServiceArg.Add("Data", DataArg);
            Obj.Add("Service", ServiceArg);
            //获取请求参数
            string context = service.getContext(Obj);
            LocalLog.WriteLog("单据：", "请求报文：" + context, @"推送数据报文\");
            //发起请求
            Dictionary<string, object> resultMap = WebServicesHelper.PostRequestBacth(url, context, ctx);

            //将返回值赋值到属性
            //AssignThis(resultMap);
            string code = resultMap["code"].ToString();
            if (code.Equals("0"))
            {
                //全部数据成功
                this.IsSuccess = true;
                foreach (string number in numbers)
                {
                    sqls.Add(ReSql(number, service, "", true));
                }
            }
            else
            {
                //存在失败数据
                if (resultMap.ContainsKey("data"))
                {
                    if ((resultMap["data"] as IList)[0].ToString().Contains("}"))
                    {
                        //部分数据失败
                        IList parmas = resultMap["data"] as IList;
                        foreach (JObject param in parmas)
                        {
                            sqls.Add(ReSql(param["code"].ToString(), service, param["message"].ToString(), false));
                            numbers.Remove(param["code"].ToString());
                        }
                    }
                    else
                    {
                        //只有一条数据失败
                        JObject param = resultMap["data"] as JObject;
                            sqls.Add(ReSql(param["code"].ToString(), service, param["message"].ToString(), false));
                            numbers.Remove(param["code"].ToString());
                    }

                    foreach (string number in numbers)
                    {
                        sqls.Add(ReSql(number, service, "批量访问接口失败", false));
                    }
                }
                else
                {
                    //全部数据失败
                    foreach (string number in numbers)
                    {
                        sqls.Add(ReSql(number, service, resultMap["meassge"].ToString(), false));
                    }
                }
            }
            return sqls;
        }


        /// <summary>
        /// 属性赋值
        /// </summary>
        /// <param name="resultMap"></param>
        private void AssignThis(Dictionary<string, string> resultMap)
        {
            //返回是否成功和报文赋值
            string code = resultMap["code"];
            if (code.Equals("0"))
            {
                this.IsSuccess = true;
            }
            else
            {

                this.Msg = resultMap["meassge"];
            }
        }

        /// <summary>
        ///  反写sql语句：根据数据的唯一标识更新数据是否同步成功
        ///  ，如若失败填写失败原因
        ///  Dictonary中值表示可参考接口DataConversionInter.cs中反写sql方法上注释信息
        /// </summary>
        /// <param name="id">唯一标识</param>
        /// <param name="service">实现DataConverInter接口参数</param>
        /// <returns>反写的sql语句</returns>
        private string ReSql(string id, DataConversionInter service)
        {
            return ReSql(id, service, this.msg, this.IsSuccess);
        }
        /// <summary>
        ///  反写sql语句：根据数据的唯一标识更新数据是否同步成功
        ///  ，如若失败填写失败原因
        ///  Dictonary中值表示可参考接口DataConversionInter.cs中反写sql方法上注释信息
        /// </summary>
        /// <param name="id">唯一标识</param>
        /// <param name="service">实现DataConverInter接口参数</param>
        /// <returns>反写的sql语句</returns>
        private string ReSql(string id, DataConversionInter service, string message, bool isSucc)
        {
            Dictionary<string, string> dic = new Dictionary<string, string>();
            //唯一标识
            dic.Add("id", id);
            //失败原因
            dic.Add("reson", message);
            //判断是否同步成功 A:表示同步成功，B:表示同步失败
            if (isSucc)
            {
                dic.Add("state", "A");
            }
            else
            {
                dic.Add("state", "B");
            }
            return service.getWriteBackSqlString(dic);
        }
    }
}
