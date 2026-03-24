using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Model
{
    /// <summary>
    /// 仓库同步请求实体对象
    /// </summary>
    public class StockRequestDto
    {
        public List<StockData> data { get; set; }
    }
    public class StockData
    {
        /// <summary>
        /// 所属组织
        /// </summary>
        public string org___code { get; set; }
        /// <summary>
        /// 仓库编码
        /// </summary>
        public string code { get; set; }
        /// <summary>
        /// 仓库名称
        /// </summary>
        public StorckName name { get; set; }
        /// <summary>
        /// 负责部门
        /// </summary>
        public string department___code { get; set; }
        /// <summary>
        /// 负责人
        /// </summary>
        public string operator___code { get; set; }
        /// <summary>
        /// 是否货位
        /// </summary>
        public bool isGoodsPosition { get; set; }
        /// <summary>
        /// 是否序列号严格管理
        /// </summary>
        public bool iSerialManage { get; set; }
        /// <summary>
        /// 是否委外仓
        /// </summary>
        public bool isSubcontractW { get; set; }
        /// <summary>
        /// 是否倒冲仓
        /// </summary>
        public bool isInvertedScour { get; set; }
        /// <summary>
        /// 是否废品仓
        /// </summary>
        public bool isWasteWarehouse { get; set; }
        /// <summary>
        /// 是否寄售仓
        /// </summary>
        public bool isConsignment { get; set; }
        /// <summary>
        /// 仓库类型
        /// </summary>
        public StockType defineCharacter { get; set; }
        /// <summary>
        /// 联系人
        /// </summary>
        public string linkman { get; set; }
        /// <summary>
        /// 联系电话 
        /// </summary>
        public string phone { get; set; }
        /// <summary>
        /// 是否MRP仓
        /// </summary>
        public bool bMRP { get; set; }
        /// <summary>
        /// 是否电商仓库
        /// </summary>
        public bool eStore { get; set; }
        /// <summary>
        /// 是否门店仓
        /// </summary>
        public bool wStore { get; set; }
        /// <summary>
        /// 是否WMS仓
        /// </summary>
        public bool bWMS { get; set; }
        /// <summary>
        /// 是否车销仓
        /// </summary>
        public bool isCarSales { get; set; }
        /// <summary>
        /// 是否计算成本
        /// </summary>
        public bool countCost { get; set; }
        /// <summary>
        /// 状态, enable:启用、disable:停用
        /// </summary>
        public string iUsed { get; set; }
        /// <summary>
        /// 来源系统id
        /// </summary>
        public string sourceUnique { get; set; }
        /// <summary>
        /// 操作标识, Insert:新增、Update:更新    示例: Insert
        /// </summary>
        public string _status { get; set; }

    }
    public class StorckName
    {
        /// <summary>
        /// 名称
        /// </summary>
        public string zh_CN { get; set; }
    }
    public class StockType
    {
        /// <summary>
        /// 集团仓库分类
        /// </summary>
        public string JD013 { get; set; }
    }

}
