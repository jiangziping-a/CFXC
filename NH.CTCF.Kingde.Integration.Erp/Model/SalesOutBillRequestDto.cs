using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NH.CTCF.Kingde.Integration.Erp.Model
{
    public class SalesOutBillRequestDto
    {
        public SalesOutBill data { get; set; }
    }
    public class SalesOutBill
    {
        public string org { get; set; }
        public string code { get; set; }
        public string vouchdate { get; set; }
        public string bustype { get; set; }
        public string cust { get; set; }
        public string warehouse { get; set; }
        public string receiveAccountingBasis { get; set; }
        public string salesoutAccountingMethod { get; set; }
        public string accountOrg { get; set; }
        public string salesOrg { get; set; }
        public string invoiceOrg { get; set; }
        public string srcBillType { get; set; }
        public string natCurrency { get; set; }
        public string currency { get; set; }
        public SaleOutBillId salesOutDefineCharacter { get; set; }
        public string _status { get; set; }
        public List<SalesOutBillEntity> details { get; set; }

    }
    public class SaleOutBillId
    {
        public string JD015 { get; set; }
    }
    public class SalesOutBillEntity
    {
        public string product { get; set; }
        public string stockUnit { get; set; }
        public string natCurrency { get; set; }
        public string qty { get; set; }
        public string taxRate { get; set; }
        public string invExchRate { get; set; }
        public string oriSum { get; set; }
        public string priceUOM { get; set; }
        public string invPriceExchRate { get; set; }
        public bool taxUnitPriceTag { get; set; }
        public string unitExchangeType { get; set; }
        public string taxId { get; set; }
        public SaleOutEntityId salesOutsDefineCharacter { get; set; }
        public string source { get; set; }
        public string _status { get; set; }
    }
    public class SaleOutEntityId
    {
        public string JD016 { get; set; }
        public string JD017 { get; set; }
        public string JD018 { get; set; }
    }
}
