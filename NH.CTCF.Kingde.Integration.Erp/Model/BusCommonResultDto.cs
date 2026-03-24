using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Model
{
    public class BusCommonResultDto
    {
        public long code { get; set; }
        public string msg { get; set; }
        public object data { get; set; }
    }
}
