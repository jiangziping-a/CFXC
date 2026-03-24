using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Model
{
    public class DeleteDto
    {
        public DeleteData data { get; set; }
    }
    public class DeleteData
    {
        public string srcbilltype { get; set; }
        public string srcid { get; set; }
    }
}
