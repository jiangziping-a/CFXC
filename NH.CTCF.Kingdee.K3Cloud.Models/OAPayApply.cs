using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NH.CTCF.Kingdee.K3Cloud.Models
{
   public class OAPayApply
    {
        public OAPayApply()
        {
            formValues = new formValues();
        }
        public string docSubject;
        public string fdTemplateId;
        public string docCreator;
        //public string docSubject;
        //public string docSubject;
        public formValues formValues;
    }

    public class formValues
    {
        public string fd_erp_id;
        public string fd_erp_no;
        public string fd_purchaser;//采购员
        public string fd_type;
        public string fd_purpose;
        public string fd_org;
        public string fd_payment;
        public string fd_amount;
        public string fd_currency;
        public string fd_remaks;
        public string fd_contractno;
        public string accountname;
        //public string fd_remaks;
    }
}
