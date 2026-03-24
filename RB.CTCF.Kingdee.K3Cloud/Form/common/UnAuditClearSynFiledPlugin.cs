using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Core.Metadata.EntityElement;
using Kingdee.BOS.Core.Validation;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace RB.CTCF.Kingdee.K3Cloud.Form.common
{
    [Description("反审核清空同步字段"), HotUpdate]
    public class UnAuditClearSynFiledPlugin : AbstractOperationServicePlugIn
    {
        public IList<string> listFiled = new List<string>();

        public override void OnPreparePropertys(PreparePropertysEventArgs e)
        {
            base.OnPreparePropertys(e);
            listFiled.Add("FFAILURE_REASON");
            listFiled.Add("FSYN_STATE");
            listFiled.Add("FSYN_TYPE");
            listFiled.Add("FSYN_TIME");
            listFiled.Add("F_RHDN_FAILURE_REASON");
            listFiled.Add("F_RHDN_SYN_TYPE");
            listFiled.Add("F_RHDN_SYN_TIME");
            listFiled.Add("F_QOVL_RHDN_SYN_STATE");
            listFiled.Add("F_RHDN_SYN_STATE");
            listFiled.Add("F_FAILURE_REASON");

            foreach (string filed in listFiled)
            {
                e.FieldKeys.Add(filed);
            }
            e.FieldKeys.Add("Finvoice");//发票号
            e.FieldKeys.Add("FSetAccountType"); //立账类型
        }

        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            string FormId = this.BusinessInfo.GetForm().Id;
            DynamicObject[] Bills = e.DataEntitys;
            IList<DynamicObject> re = new List<DynamicObject>();
            foreach (DynamicObject bill in Bills)
            {

                if (FormId.EqualsIgnoreCase("AP_Payable"))
                {
                    //当此数据为财务应付单
                    if (Convert.ToInt16(bill["FSetAccountType"]) == 3)
                    {
                        foreach (string filed in listFiled)
                        {
                            clearFiled(bill, filed);
                        }
                        //明细
                        DynamicObjectCollection dynamics = bill["AP_PAYABLEENTRY"] as DynamicObjectCollection;
                        foreach (DynamicObject dy in dynamics)
                        {
                            DynamicObjectCollection FInvoicenumbers = dy["FIncomingentry"] as DynamicObjectCollection;
                            foreach (DynamicObject x in FInvoicenumbers)
                            {
                                x["Finvoice"] = "";
                            }

                        }
                    }
                    else {
                        continue;
                    }
                    
                }
                else {
                    foreach (string filed in listFiled)
                    {
                        clearFiled(bill, filed);
                    }
                }
                re.Add(bill);
                DynamicObject[] value = re.ToArray();
                BusinessDataServiceHelper.Save(this.Context, value);

            }
        }

            public void clearFiled(DynamicObject bill, string filed)
            {
                if (bill.Contains(filed))
                {
                    bill[filed] = null;
                }
            }
        }
    }
