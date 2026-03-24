using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.AccessToken
{
    public class AccessTokenDto
    {
        public string code { get; set; }
        public string message { get; set; }
        public TokenData data { get; set; }
    }
    public class TokenData
    {
        public string access_token { get; set; }
        public int expire { get; set; }
    }
}
