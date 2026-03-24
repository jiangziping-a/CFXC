using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Model
{
    public class CancelDto
    {
        public CancelData data { get; set; }
    }
    public class CancelData
    {
        public string srcbilltype { get; set; }
        public string srcid { get; set; }
        public bool isaudit { get; set; }
    }
}
