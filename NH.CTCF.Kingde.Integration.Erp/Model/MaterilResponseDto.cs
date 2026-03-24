using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Model
{
    public class MaterilResponseDto
    {
        public string code { get; set; }
        public string message { get; set; }
        public ErpMaterilData data { get; set; }
    }
    public class ErpMaterilData
    {
        public long id { get; set; }
    }
}
