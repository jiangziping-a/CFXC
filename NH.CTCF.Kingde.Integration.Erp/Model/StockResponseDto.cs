using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Model
{
    public class StockResponseDto
    {
        public string code { get; set; }
        public bool success { get; set; }
        public int level { get; set; }
        public StockReturnData data { get; set; }
        public string message { get; set; }
    }
    public class StockReturnData
    {
        public int count { get; set; }
        public int successCount { get; set; }
        public int failCount { get; set; }
        public object messages { get; set; }
        public List<StockEorrInfo> infos { get; set; }
        public string displayCode { get; set; }
    }
    public class StockEorrInfo
    {
        public bool created { get; set; }
        public string sourceUnique { get; set; }
        public string targetUnique { get; set; }
        public string id { get; set; }
    }
}
