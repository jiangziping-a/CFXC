using Kingdee.BOS;
using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.Metadata;
using Kingdee.BOS.Core.Metadata.FieldElement;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;

namespace NH.CTCF.Kingde.Integration.Erp.Helper
{
    public class KDTypeUtil
    {
        private static Dictionary<string, string> VehicleTypeMap = null;

        private KDTypeUtil()
        {
        }

        public static string ToString(object objValue)
        {
            try
            {
                return System.Convert.ToString(objValue);
            }
            catch
            {
                return "";
            }
        }
        public static double ToDouble(object objValue)
        {
            try
            {
                return System.Convert.ToDouble(objValue);
            }
            catch
            {
                return 0;
            }
        }
        public static decimal ToDecimal(object objValue)
        {
            try
            {
                return System.Convert.ToDecimal(objValue);
            }
            catch
            {
                return 0;
            }
        }
        public static decimal ToDecimal(object objValue, int decimals)
        {
            try
            {
                return Math.Round(ToDecimal(objValue), decimals, MidpointRounding.AwayFromZero);
            }
            catch
            {
                return 0;
            }
        }

        public static decimal ToAmount(object objValue)
        {
            decimal result = ToDecimal(objValue);
            return Math.Round(result, 2);
        }
        public static int ToInt(object objValue)
        {
            try
            {
                return System.Convert.ToInt32(objValue);
            }
            catch
            {
                return 0;
            }
        }


        public static Int64 ToInt64(object objValue)
        {
            try
            {
                return System.Convert.ToInt64(objValue);
            }
            catch
            {
                return 0;
            }
        }

        public static byte ToByte(object objValue)
        {
            try
            {
                return System.Convert.ToByte(objValue);
            }
            catch
            {
                return 0;
            }
        }
        public static DateTime ToDateTime(object objValue)
        {
            try
            {
                if (DateTime.Parse(objValue.ToString()) < DateTime.Parse("1900-1-1"))
                    //return DateTime.Now;
                    return DateTime.Parse("1900-1-1");
                else
                    return DateTime.Parse(objValue.ToString());
            }
            catch
            {
                //return DateTime.Now;
                return DateTime.Parse("1900-1-1");
            }
        }
        public static bool ToBool(object objValue)
        {
            try
            {
                return Convert.ToBoolean(objValue);
            }
            catch
            {
                return false;
            }
        }



        /// <summary>
        /// 取DynamicObject 的 id
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        public static string GetDynamicObjectid(object o)
        {
            try
            {
                if (o == null)
                {
                    return "";
                }
                return (o as DynamicObject)["id"] + "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// 取DynamicObject 的 Number（一般基础资料编码）
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        public static string GetDynamicObjectNumber(object o)
        {
            try
            {
                if (o == null)
                {
                    return "";
                }
                return (o as DynamicObject)["Number"] + "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// 取DynamicObject 的 Name（一般基础资料名称）
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        public static string GetDynamicObjectName(object o)
        {
            try
            {
                if (o == null)
                {
                    return "";
                }
                return (o as DynamicObject)["Name"] + "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// 取DynamicObject 的 FNumber（辅助资料编码）
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        public static string GetDynamicObjectFNumber(object o)
        {
            try
            {
                if (o == null)
                {
                    return "";
                }
                return (o as DynamicObject)["FNumber"] + "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// 取DynamicObject 的 FDataValue(辅助资料名称)
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        public static string GetDynamicObjectFDataValue(object o)
        {
            try
            {
                if (o == null)
                {
                    return "";
                }
                return (o as DynamicObject)["FDataValue"] + "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// 取DynamicObject 的 Contact(供应商联系人名称)
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        public static string GetDynamicObjectContact(object o)
        {
            try
            {
                if (o == null)
                {
                    return "";
                }
                return (o as DynamicObject)["Contact"] + "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// 取DynamicObject 的 FStaffNumber(员工编号) 
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        public static string GetDynamicObjectFStaffNumber(object o)
        {
            try
            {
                if (o == null)
                {
                    return "";
                }
                return (o as DynamicObject)["FStaffNumber"] + "";
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// 取DynamicObject 的 UserAccount(用户账号) 
        /// </summary>
        /// <param name="o"></param>
        /// <returns></returns>
        public static string GetDynamicObjectUserAccount(object o)
        {
            try
            {
                if (o == null)
                {
                    return "";
                }
                return (o as DynamicObject)["UserAccount"] + "";
            }
            catch
            {
                return "";
            }
        }

        public static string GetEnumText(BusinessInfo businessInfo, string Field, string enumValue)
        {
            //获取字段
            Field field = businessInfo.GetField(Field);
            //转为ComboField
            ComboField comboField = field as ComboField;
            //获取下拉列表字段绑定的枚举
            var enumObj = (EnumObject)comboField.EnumObject;
            if (null == enumObj) throw new Exception("未找到枚举字段：" + field);
            //根据枚举值获取枚举项，然后拿枚举项的枚举名称
            var enumItemName = enumObj.Items.FirstOrDefault(p => p.Value.Equals(enumValue)).Caption.ToString();
            return enumItemName;
        }

        /// <summary>
        /// 反序列化
        /// </summary>
        /// <param name="strJson"></param>
        /// <returns></returns>
        public static List<T> JsonToListObj<T>(string strJson)
        {
            try
            {

                return JsonConvert.DeserializeObject<List<T>>(strJson);
            }
            catch (Exception)
            {
                return null;
            }
        }
        /// <summary>
        /// 反序列化
        /// </summary>
        /// <param name="strJson"></param>
        /// <returns></returns>
        public static T JsonToObj<T>(string strJson)
        {
            return JsonConvert.DeserializeObject<T>(strJson);
        }
        /// <summary>
        /// 通过上下文 和参数Key 获取用户参数表信息
        /// </summary>
        /// <param name="Ctx"></param>
        /// <param name="Key"></param>
        /// <returns></returns>
        public static object GetConfigKey(Context Ctx, string Key)
        {
            string strSQL = string.Format("/*dialect*/SELECT FConfigValue FROM C_Configure WHERE FNUMBER='{0}'", Key);

            object Obj = GetSingle(Ctx, strSQL);
            if (Obj == null)
            {
                return "";
            }
            else
            {
                return GetSingle(Ctx, strSQL);
            }

        }
        public static object GetSingle(Context Context, string strSql)
        {
            DataTable dt = GetDataTable(Context, strSql);
            if (dt != null && dt.Rows.Count > 0)
            {
                return dt.Rows[0][0];
            }
            else
            {
                return null;
            }
        }
        public static DataTable GetDataTable(Context Context, string strSql)
        {
            DataSet Ds = DBServiceHelper.ExecuteDataSet(Context, strSql);
            if (Ds.Tables.Count > 0)
            {
                return Ds.Tables[0];
            }
            else
            {
                return null;
            }
        }
        /// <summary>
        /// 根据基础资料类型获取基础资料编码隐射关系
        /// </summary>
        /// <param name="typeName"></param>
        /// <returns></returns>
        public static Dictionary<string, string> GetNumMapping(Context ctx, string typeName)
        {
            // 不再按组织ID分组：直接输出 XKNumber -> YouyouNumber。
            // 若出现重复K（XKNumber重复），则跳过后续重复项（不覆盖既有值）。
            string sql = string.Format(@"select ma.FXingkongNumber as XKNumber,ma.FYouyouNumber as YouyouNumber from F_JT_NumberMapping ma where ma.FDocType='{0}' order by ma.FUseOrgId", typeName);
            Dictionary<string, string> dict = new Dictionary<string, string>();
            DynamicObjectCollection dys = DBUtils.ExecuteDynamicObject(ctx, sql);
            if (dys == null || dys.Count == 0)
            {
                return dict;
            }

            foreach (var r in dys)
            {
                string xkNumber = r["XKNumber"] == null ? string.Empty : r["XKNumber"].ToString();
                string youyouNumber = r["YouyouNumber"] == null ? string.Empty : r["YouyouNumber"].ToString();
                if (string.IsNullOrWhiteSpace(xkNumber))
                {
                    continue;
                }

                if (!dict.ContainsKey(xkNumber))
                {
                    dict.Add(xkNumber, youyouNumber);
                }
            }
            return dict;
        }

        public static Dictionary<string, string> GetPesonDeptMsg(Context ctx, string mastId)
        {
            Dictionary<string, string> dict = new Dictionary<string, string>();
            string sql = string.Format(@"SELECT EMP.FNUMBER AS PNUMBER,EMPL.FNAME AS PNAME,DEP.FNUMBER AS DNUMBER,DEPL.FNAME AS DNAME FROM T_BD_STAFF STA
                                         LEFT JOIN T_HR_EMPINFO EMP ON EMP.FID = STA.FEMPINFOID LEFT JOIN T_HR_EMPINFO_L EMPL ON EMP.FID =EMPL.FID 
                                        LEFT JOIN T_BD_DEPARTMENT DEP ON DEP.FDEPTID=STA.FDEPTID LEFT JOIN T_BD_DEPARTMENT_L DEPL ON DEP.FDEPTID=DEPL.FDEPTID
                                         WHERE STA.FMASTERID={0}", mastId);
            DynamicObjectCollection dys = DBUtils.ExecuteDynamicObject(ctx, sql);
            if (dys == null || dys.Count == 0)
            {
                return dict;
            }
            foreach (var r in dys)
            {
                string PNUM = r["PNUMBER"] == null ? string.Empty : r["PNUMBER"].ToString();
                string DNUM = r["DNUMBER"] == null ? string.Empty : r["DNUMBER"].ToString();
                string PNAM = r["PNAME"] == null ? string.Empty : r["PNAME"].ToString();
                string DNAM = r["DNAME"] == null ? string.Empty : r["DNAME"].ToString();
                dict.Add("Pnumber", PNUM);
                dict.Add("Dnumber", DNUM);
                dict.Add("Pname", PNAM);
                dict.Add("Dname", DNAM);
            }
            return dict;
        }

        /// <summary>
        /// 获取仓库员对应部门
        /// </summary>
        /// <param name="ctx"></param>
        /// <param name="mastId"></param>
        /// <returns></returns>
        public static Dictionary<string, string> GetWareHousPesonDeptMsg(Context ctx, string mastId)
        {
            Dictionary<string, string> dict = new Dictionary<string, string>();
            string sql = string.Format(@"SELECT DEP.FNUMBER AS DNUMBER,DEPL.FNAME AS DNAME FROM V_BD_WAREHOUSEWORKERS STA
                                        LEFT JOIN T_BD_DEPARTMENT DEP ON DEP.FDEPTID=STA.FDEPTID LEFT JOIN T_BD_DEPARTMENT_L DEPL ON DEP.FDEPTID=DEPL.FDEPTID
                                         WHERE STA.FMASTERID={0}", mastId);
            DynamicObjectCollection dys = DBUtils.ExecuteDynamicObject(ctx, sql);
            if (dys == null || dys.Count == 0)
            {
                return dict;
            }
            foreach (var r in dys)
            {
                string DNUM = r["DNUMBER"] == null ? string.Empty : r["DNUMBER"].ToString();
                string DNAM = r["DNAME"] == null ? string.Empty : r["DNAME"].ToString();
                dict.Add("Dnumber", DNUM);
                dict.Add("Dname", DNAM);
            }
            return dict;
        }
    }
}
