using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Cache;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.Util;
using Newtonsoft.Json.Linq;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using RB.CTCF.Kingdee.K3Cloud.Form.certificate;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Xml.Linq;

namespace RB.CTCF.Kingdee.K3Cloud.ctcf.Inter.CertificateService
{

    public class CertificateService
    {
        public string getContext(object o)
        {
            return IsCommonHelper.getJsonSerializ(o);
        }

        public CertificateInfo GetJObject(Context ctx, DynamicObject table, JObject NamesConfig, List<string> sqls, JObject PpzConfig, JObject UnitConfig)
        {
            CertificateInfo certificateInfo = new CertificateInfo();
            object fxinhanid = table["FXINHANID"];
            if (fxinhanid != null) {
                certificateInfo.Id = table["FXINHANID"].ToString().Trim().IsNullOrEmpty() ? 0L : Convert.ToInt64(table["FXINHANID"]);
            }
            //数据组装
            certificateInfo.description = table["id"].ToString(); //单据ID
            certificateInfo.period_number = table["PERIOD"].ToString();
            certificateInfo.org_number = geStringNumberByDy("ACCBOOKORGID", table);
            long orgId = getLongByDy("ACCBOOKORGID_ID", table); //核算组织ID
            certificateInfo.booktype_number = geStringNumberByDy("AccountBookID", table);
            certificateInfo.bizdate = Convert.ToDateTime(table["BUSDATE"]).ToString("yyyy-MM-dd"); //业务日期
            certificateInfo.bookeddate = Convert.ToDateTime(table["Date"]).ToString("yyyy-MM-dd"); //记账日期
            certificateInfo.booktype_number = geStringFiledByDy("AccountBookID", "BOOKTYPE", table);   //1为主账簿 0为副账簿
            certificateInfo.billno = table["VOUCHERGROUPNO"].ToString(); //凭证号
            if (certificateInfo.billno.Length < 5)
            {
                certificateInfo.billno = certificateInfo.billno.PadLeft(5, '0');
            }
            //certificateInfo.billstatus = table["DocumentStatus"].ToString(); //单据编号
            string pzzmumber = geStringNumberByDy("VOUCHERGROUPID", table); //凭证类型编码

            if (PpzConfig.Property(pzzmumber) == null)
            {
                certificateInfo.vouchertype_number = pzzmumber;
            }
            else {
                certificateInfo.vouchertype_number = PpzConfig[pzzmumber].ToString();
            }
            //certificateInfo.vouchertype_number = "01";
            certificateInfo.createtime = DateTime.ParseExact(table["FCreateDate"].ToString(), "yyyy-MM-dd HH:mm:ss", null).ToString(); //创建时间
            certificateInfo.attachment = Convert.ToInt32(table["ATTACHMENTS"]); //附件数


            //获取分录
            DynamicObjectCollection entrys = table["GL_VOUCHERENTRY"] as DynamicObjectCollection;
            List<Entrie> Entries = new List<Entrie>();
            foreach (DynamicObject entry in entrys)
            {
                Entrie entrie = new Entrie();
                // entrie.id = getLongByDy("Id", entry);  分录体ID
                entrie.debitori = getDecimalByDy("DEBIT", entry);  //借方金额
                entrie.creditori = getDecimalByDy("FCREDIT", entry); //贷方金额
                entrie.localrate = getDecimalByDy("EXCHANGERATE", entry); //汇率
                entrie.price = getDecimalByDy("Price", entry); //单价
                entrie.quantity = Convert.ToInt32(entry["Qty"]); //数量
                entrie.edescription = entry["FEXPLANATION"] == null ? "" : entry["FEXPLANATION"].ToString(); //摘要
                entrie.currency_number = geStringFiledByDy("FCURRENCYID", "Code", entry); //币别
                var unitnumber = geStringNumberByDy("UnitId", entry);
                if (UnitConfig.Property(unitnumber) == null)
                {
                    entrie.measureunit_number = unitnumber;
                }
                else {
                    entrie.measureunit_number = UnitConfig[unitnumber].ToString();
                }
                //entrie.currency_number = "01";
                string accountNumber = geStringNumberByDy("FACCOUNTID", entry);
                if (accountNumber.Contains("."))
                {
                    accountNumber = accountNumber.Replace(".", "");
                }
                entrie.account_number = accountNumber; //科目编码
                if (entrie.account_number.IsNullOrEmpty())
                {
                    continue;
                }
                JObject jFromIdName = new JObject();
                string account_id = entry["FACCOUNTID_ID"].ToString(); //科目编码
                //查询维度名称
                string sql = string.Format(@"select v_me.FNAME,acentry.FDATAFIELDNAME from T_BD_ACCOUNT ac 
left join T_BD_ACCOUNTFLEXENTRY acentry on ac.FACCTID = acentry.FACCTID 
left join T_BD_FLEXITEMPROPERTY flex
on acentry.FFLEXITEMPROPERTYID=flex.FID
left join (select v_meta.FID,v_meta_l.FNAME,v_meta.fnumber from V_META_BASEDATATYPE v_meta 
left join V_META_BASEDATATYPE_L v_meta_l on v_meta.FID=v_meta_l.FID) v_me
on upper(v_me.FID) = upper(flex.FVALUESOURCE)
where acentry.FFLEXITEMPROPERTYID is not null and FNAME is not null and ac.FACCTID={0}", account_id);
                DynamicObjectCollection dys = DBUtils.ExecuteDynamicObject(ctx, sql);
                //维度名称
                List<string> names = new List<string>();
                JObject wdJo = new JObject();
                foreach (DynamicObject dy in dys)
                {
                    jFromIdName.Add(dy["FDATAFIELDNAME"].ToString(), dy["FNAME"].ToString());
                    names.Add(dy["FNAME"].ToString());
                }
                //根据维度名称和核算组织id查询【星瀚维度编码基础资料】
                if (names.Count > 0)
                {
                    loadXingHanWDNumbers(names, wdJo, orgId, ctx);
                }
                entrie.businessnum = geStringNumberByDy("BUSNO", entry); //业务编号
                entrie.debitlocal = entrie.debitori; //借方
                entrie.creditlocal = entrie.creditori; //贷方
                //根据分录id查询现金名称和星瀚编码 c.FLOCALEID=2052"为本地语言
                string sql_1 = string.Format(@"
select b.FNUMBER,c.FNAME,b.FXINGHANNUMBER,c.FLOCALEID,FAMOUNTFOR as FCFAMOUNTFOR,FITEMID as 主表项目ID,
FSUBITEMID,FCURRENCYID,FAMOUNT as FCFAMOUNT from t_gl_cashflowbal a
left join T_GL_CASHFLOW b on a.FITEMID=b.FID or FSUBITEMID = b.FID
left join T_GL_CASHFLOW_L c on c.FID=b.FID
where FVCHOPPOENTRYID='{0}'
and FDOCUMENTSTATUS='C'  and c.FLOCALEID=2052", getLongByDy("Id", entry));
                DynamicObjectCollection xjDys = DBUtils.ExecuteDynamicObject(ctx, sql_1);
                JObject maincfitem_numbers = new JObject();
                if (xjDys != null && xjDys.Count > 0)
                {
                    foreach (DynamicObject xjDy in xjDys)
                    {
                        string zbxm_Id = xjDy["主表项目ID"].ToString();
                        string subitem_Id = xjDy["FSUBITEMID"].ToString();
                        string name = xjDy["FNAME"].ToString(); //名称
                        string number = xjDy["FNUMBER"].ToString(); //编码
                        string XingHanNumber = xjDy["FXINGHANNUMBER"].ToString(); //编码
                        if (XingHanNumber.IsNullOrEmpty())
                        {
                            XingHanNumber = number;
                            //                            string msg =string.Format($@"单据编号：【{table["Number"].ToString()}】,主表项目：【{name}】
                            //；不存在属性星瀚编码为空请维护");
                            //                            sqls.Add(PushCertificate.getUpSql(certificateInfo.Id, msg, false, 0L));
                            //                            return null;
                        }
                        JObject XingHanNumberJo = new JObject();
                        XingHanNumberJo.Add("number", XingHanNumber);
                        maincfitem_numbers.Add(name, XingHanNumberJo);
                        if (!zbxm_Id.Equals("0"))
                        {
                            //主表项目参数
                            entrie.maincfitem_number = XingHanNumber;
                            entrie.maincfamount = getDecimalByDy("FCFAMOUNTFOR", xjDy);
                            break;
                        }
                        else if (!subitem_Id.Equals("0"))
                        {
                            //补充资料
                            entrie.suppcfitem_number = XingHanNumber;
                            entrie.suppcfamount = getDecimalByDy("FCFAMOUNTFOR", xjDy);
                        }
                    }
                }
                //额外主表维度
                string kh = geStringNumberByDy("F_QOVL_swhbkh", entry);
                string gys = geStringNumberByDy("F_QOVL_swhbgys", entry);
                if (kh != string.Empty || gys != string.Empty) {
                    loadXingHanWDNumbers(names, wdJo, orgId,ctx);
                    loadMasterWD(kh,gys,wdJo,NamesConfig,entrie, maincfitem_numbers);
                }
                
                if (maincfitem_numbers.Count > 0) {
                    entrie.maincfassgrp = maincfitem_numbers;
                }
                //维度
                DynamicObject item = entry["DetailID"] as DynamicObject;
                if (item != null)
                {
                    JObject ascptName = new JObject();
                    foreach (var propertie in item.DynamicObjectType.Properties)
                    {
                        string ascepGetNumber = "Number";
                        if (propertie.Name.Contains("Id"))
                        {
                            continue;
                        }
                        DynamicObject ve = item[propertie.Name] as DynamicObject;
                        if (ve == null)
                        {
                            continue;
                        }
                        JObject ascptNumber = new JObject();
                        string name = ve.DynamicObjectType.Name;
                        if (name.EqualsIgnoreCase("BaseEmpinfo"))
                        {
                            ascepGetNumber = "FStaffNumber";
                            //continue;
                        }
                        string getKey = jFromIdName["F" + propertie.Name.ToUpper()].ToString();
                        if (ve.Contains(ascepGetNumber))
                        {
                            string key = getKey + "." + ve[ascepGetNumber].ToString();
                            if (wdJo.Property(key) != null)
                            {
                                ascptNumber.Add("number", wdJo[key].ToString());
                            }
                            else
                            {
                                ascptNumber.Add("number", ve[ascepGetNumber].ToString());
                            }
                        }
                        else if (ve.Contains("FNumber"))
                        {
                            string key = getKey + "." + ve["FNumber"].ToString();
                            if (wdJo.Property(key) != null)
                            {
                                ascptNumber.Add("number", wdJo[key].ToString());
                            }
                            else
                            {
                                ascptNumber.Add("number", ve["FNumber"].ToString());
                            }

                        }
                        else
                        {
                            string msg = string.Format($@"单据编号：【{table["Number"].ToString()}】,中存在维度：【{ve}】
；不存在属性{ascepGetNumber}");
                            sqls.Add(PushCertificate.getUpSql(certificateInfo.Id, msg, false, string.Empty));
                            return null;
                        }
                        if (jFromIdName.Property("F" + propertie.Name.ToUpper()) == null)
                        {
                            string msg = string.Format($@"单据编号：【{table["Number"].ToString()}】,中存在维度：【{ve}】
；不存在属性【{getKey}】或则未设置名称");
                            sqls.Add(PushCertificate.getUpSql(certificateInfo.Id, msg, false, string.Empty));
                            return null;
                        }
                        if (NamesConfig.Property(getKey) != null)
                        {
                            getKey = NamesConfig[getKey].ToString();
                        }
                        ascptName.Add(getKey, ascptNumber);
                    }

                    entrie.assgrp = ascptName;
                }
                Entries.Add(entrie);
            }
            certificateInfo.entries = Entries;
            return certificateInfo;
        }
        public static void loadMasterWD(string kh,string gys,JObject wdJo,JObject NamesConfig,Entrie entrie,JObject maincfitem_numbers) {
            if (kh != string.Empty)
            {
                string key = "客户" + "." + kh;
                string XingHanNumber;
                string XingHanName;
                if (wdJo.Property(key) != null)
                {
                    XingHanNumber = wdJo[key].ToString();
                }
                else
                {
                    XingHanNumber = kh;
                }
                if (NamesConfig.Property("客户") != null)
                {
                    XingHanName = NamesConfig["客户"].ToString();
                }
                else
                {
                    XingHanName = "客户";
                }
                JObject XingHanNumberJo = new JObject();
                XingHanNumberJo.Add("number", XingHanNumber);
                JObject re = entrie.maincfassgrp;
                maincfitem_numbers.Add(XingHanName, XingHanNumberJo);
            }
            else if (gys != string.Empty)
            {
                string key = "供应商" + "." + gys;
                string XingHanNumber;
                string XingHanName;
                if (wdJo.Property(key) != null)
                {
                    XingHanNumber = wdJo[key].ToString();
                }
                else
                {
                    XingHanNumber = gys;
                }
                if (NamesConfig.Property("供应商") != null)
                {
                    XingHanName = NamesConfig["供应商"].ToString();
                }
                else
                {
                    XingHanName = "供应商";
                }
                JObject XingHanNumberJo = new JObject();
                XingHanNumberJo.Add("number", XingHanNumber);
                maincfitem_numbers.Add(XingHanName, XingHanNumberJo);
            }

        }

        public static void loadXingHanWDNumbers(List<string> names, JObject wdJo,long orgId,Context ctx) {
            names.Add("客户");
            names.Add("供应商");
            string whereNames = string.Join("','", names);
            string sql_2 = string.Format(@"select FXINGHANNUMBER,FXINGHANNAME,FERPNUMBER from T_BD_DeXingHanNo where 
FFORBIDSTATUS = 'A' and
FDOCUMENTSTATUS ='C' and
FUSEORGID={0} and
FXINGHANNAME in ('{1}')", orgId, whereNames);
            DynamicObjectCollection XingHanNumDyns = DBUtils.ExecuteDynamicObject(ctx, sql_2);
            foreach (var XingHanNumDy in XingHanNumDyns)
            {
                string XingHanNumber = XingHanNumDy["FXINGHANNUMBER"].ToString();
                string erpName = XingHanNumDy["FXINGHANNAME"].ToString();
                string erpNumber = XingHanNumDy["FERPNUMBER"].ToString();
                string key = erpName + "." + erpNumber;
                if (wdJo.Property(key) == null) {
                    wdJo.Add(key, XingHanNumber);
                }
            }
        }

        public Decimal getDecimalByDy(string name, DynamicObject table)
        {
            if (table == null || table[name] == null)
            {
                return Decimal.Zero;
            }
            return Convert.ToDecimal(table[name]);
        }
        public long getLongByDy(string name, DynamicObject table)
        {
            if (table == null || table[name] == null)
            {
                return 0L;
            }
            return Convert.ToInt64(table[name]);
        }
        public string geStringNumberByDy(string name, DynamicObject table)
        {
            return geStringFiledByDy(name, "Number", table);
        }
        public string geStringFiledByDy(string name, String Field, DynamicObject table)
        {
            if (table == null)
            {
                return "";
            }
            return table[name] as DynamicObject == null ? "" : (table[name] as DynamicObject)[Field].ToString();
        }
        public string getMsg()
        {
            throw new NotImplementedException();
        }

        public string getWriteBackSqlString(Dictionary<string, string> dic)
        {
            throw new NotImplementedException();
        }
    }
    public class CertificateInfo
    {
        /// <summary>
        /// id
        /// </summary>
        public long Id { get; set; }
        /// <summary>
        /// 核算组织.编码
        /// </summary>
        public string org_number { get; set; }
        /// <summary>
        /// 账簿类型.编码  
        /// </summary>
        public string booktype_number { get; set; }
        /// <summary>
        /// 期间.编码  
        /// </summary>
        public string period_number { get; set; }
        /// <summary>
        /// 凭证号 
        /// </summary>
        public string billno { get; set; }
        /// <summary>
        /// 状态 
        /// </summary>
        public string billstatus { get; set; }
        /// <summary>
        /// 凭证类型.编码！ 
        /// </summary>
        public string vouchertype_number { get; set; }
        /// <summary>
        /// 序时簿摘要！
        /// </summary>
        public string vdescription { get; set; }
        /// <summary>
        /// 参考消息
        /// </summary>
        public string description { get; set; }
        /// <summary>
        ///  创建人.工号
        /// </summary>
        public string creator_number { get; set; }
        /// <summary>
        ///  业务日期
        /// </summary>
        public string bizdate { get; set; }
        /// <summary>
        ///  创建日期
        /// </summary>
        public string createtime { get; set; }
        /// <summary>
        ///  记账日期
        /// </summary>
        public string bookeddate { get; set; }
        /// <summary>
        ///  附件数
        /// </summary>
        public int attachment { get; set; }
        /// <summary>
        ///  分录
        /// </summary>
        public List<Entrie> entries { get; set; }

    }
    public class Entrie
    {
        /// <summary>
        ///  分录id
        /// </summary>
        public long id { get; set; }
        /// <summary>
        ///  原币借方
        /// </summary>
        public Decimal debitori { get; set; }
        /// <summary>
        ///  原币贷方
        /// </summary>
        public Decimal creditori { get; set; }
        /// <summary>
        ///  汇率
        /// </summary>
        public Decimal localrate { get; set; }
        /// <summary>
        ///  借方
        /// </summary>
        public Decimal debitlocal { get; set; }
        /// <summary>
        ///  贷方
        /// </summary>
        public Decimal creditlocal { get; set; }
        /// <summary>
        ///  单价
        /// </summary>
        public Decimal price { get; set; }

        /// <summary>
        ///  数量
        /// </summary>
        public Decimal quantity { get; set; }
        /// <summary>
        ///  主表项目金额
        /// </summary>
        public Decimal maincfamount { get; set; }
        /// <summary>
        ///  补充资料金额
        /// </summary>
        public Decimal suppcfamount { get; set; }
        /// <summary>
        ///  摘要
        /// </summary>
        public string edescription { get; set; }
        /// <summary>
        ///  到期日
        /// </summary>
        public string expiredate { get; set; }
        /// <summary>
        ///  业务编码
        /// </summary>
        public string businessnum { get; set; }
        /// <summary>
        ///   币别.货币代码 
        /// </summary>
        public string currency_number { get; set; }
        /// <summary>
        ///   计量单位.编码 
        /// </summary>
        public string measureunit_number { get; set; }
        /// <summary>
        ///   主表项目.编码 
        /// </summary>
        public string maincfitem_number { get; set; }
        public JObject maincfassgrp { get; set; }
        /// <summary>
        ///   补充资料.编码
        /// </summary>
        public string suppcfitem_number { get; set; }
        /// <summary>
        ///   科目.编码
        /// </summary>
        public string account_number { get; set; }
        //主表核算维度(maincfassgrp) 分录体.核算维度(assgrp)
        public JObject assgrp { get; set; }

    }
}
