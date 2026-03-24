using Kingdee.BOS;
using Kingdee.BOS.Orm.DataEntity;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Inter
{
    #region <描述>
    /**
     * 调用接口所需要的参数报文和回写sql语句
     * 实现GetJObject方法    每张表单数据不一，所以数据转换内容不一
     * 实现getContext方法    调用接口参数报文  LCCommonFactory中将GetJObject所组装的数据序列化为string类型后调用第三方接口
     *                          可参考IsCommonHelper中的getJsonSerializ方法(Json序列化程序设置)
     *  实现getWriteBackSqlString     根据调用数据获取反写的sql语句
     */
    #endregion
    public interface DataConversionInter
    {

        /// <summary>
        /// 数据转换方法
        /// </summary>
        /// <param name="ctx">Bos上下文信息</param>
        /// <param name="table">表信息</param>
        /// <param name="fid">表的fid可不填</param>
        /// <returns>使用JObject封装数据进行返回</returns>
         JObject GetJObject(Context ctx, DynamicObject table, long fid = 0);
        /// <summary>
        /// 获取http的参数报文方法
        /// </summary>
        /// <param name="o">封装信息</param>
        /// <returns>返回string类型报文</returns>
        string getContext(object o);


        /// <summary>
        /// 获取反写sql语句方法
        /// </summary>
        /// <param name="dic"> 根据LCCommonFactory中定义
        ///     dic包含：
        ///             reson:错误原因
        ///             id 唯一标识
        ///             state 同步是否成功：A标识成功，B标识失败,C表示未同步
        /// </param>
        /// <returns>返回反写sql语句</returns>
        string getWriteBackSqlString(Dictionary<string, string> dic);

        /// <summary>
        /// 错误信息
        /// </summary>
        /// <returns></returns>
        string getMsg();
    }
}
