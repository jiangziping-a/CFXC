using Kingdee.BOS.App.Data;
using Kingdee.BOS.ServiceHelper.FileServer;
using Kingdee.BOS.Core.DynamicForm.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm;
using Kingdee.BOS.Orm.DataEntity;
using Kingdee.BOS.ServiceHelper;
using Kingdee.BOS.Util;
using Newtonsoft.Json;
using RB.CTCF.Kingdee.K3Cloud.ctcf.Utils;
using RB.CTCF.Kingdee.K3Cloud.Tool;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Net;
using System.Web;
using System.Security.Policy;
using Kingdee.BOS.Core.Validation;

namespace RB.CTCF.Kingdee.K3Cloud.Form.certificate
{
    public class PzAttacCont
    {
        public long id { get; set; }
        public List<AttacInfo> files { get; set; }
    }
    public class AttacInfo
    {
        public string filename { get; set; }
        public string filesize { get; set; }
        public string data { get; set; }

    }

    [HotUpdate, Description("凭证附件推送")]
    public class CertiAttactOp : AbstractOperationServicePlugIn
    {
        public static void fzdata(byte[] Attachmen, string fileName, List<AttacInfo> listatacInfo)
        {
            if (Attachmen != null && Attachmen.Count() > 0)
            {
                //string inputString = Encoding.ASCII.GetString(Attachmen);
                //Attachmen = Encoding.UTF8.GetBytes(inputString);
                AttacInfo atcInfo = new AttacInfo();
                atcInfo.filename = fileName;
                atcInfo.data = Convert.ToBase64String(Attachmen);
                atcInfo.filesize = Attachmen.Length.ToString();
                listatacInfo.Add(atcInfo);
 
            }
        }
        public override void EndOperationTransaction(EndOperationTransactionArgs e)
        {
            base.EndOperationTransaction(e);
            DynamicObject[] Bills = e.DataEntitys;
            string ServerUrl = CTUtil.GetCloudUrl(this.Context);
            XinHanConfigInfo XHConfig = JsonConvert.DeserializeObject<XinHanConfigInfo>(CTUtil.GetConfigKey(this.Context, "XinHanUserInfo").ToString());
            //获取凭证接口
            string ConfigKeyAudit = CTUtil.GetConfigKey(this.Context, "VoucherAttacPushXingHan").ToString();
            string PostUrl = ServerUrl + ConfigKeyAudit;
            List<string> sqls = new List<string>();
            foreach (DynamicObject Bill in Bills)
            {
                //查看热部署是否启用
                LocalLog.WriteLog("凭证附件绑定", "版本:V1.4", "凭证附件绑定");
                List<AttacInfo> listatacInfo = new List<AttacInfo>();
                string sql = string.Format(@"select * from T_BAS_ATTACHMENT where FBILLTYPE='GL_VOUCHER' and FINTERID={0}"
, Bill.GetPrimaryKeyValue().ToString());
                LocalLog.WriteLog("凭证附件绑定", "sql:" + sql, "凭证附件绑定");
                DynamicObjectCollection attacs = DBUtils.ExecuteDynamicObject(this.Context, sql);
                if (attacs.Count == 0)
                {
                    sqls.Add(string.Format(@"update T_GL_VOUCHER set FISXINPZ='{1}',FXINPZMESSAGE='{2}',FXINPZDATE='{3}' where FVOUCHERID={0}",
                        Bill.GetPrimaryKeyValue(), "0", "请上传相关附件信息", DateTime.Now));
                    continue;
                }
                foreach (var attac in attacs)
                {
                    //数据库存储方式
                    string Storetype = attac["FFILESTORAGE"].ToString();
                    switch (Storetype)
                    {
                        case "0"://数据库文件
                                 //文件名：
                            string fileName = attac["FATTACHMENTNAME"].ToString();
                            //文件内容:十六进制
                            byte[] Attachmen = attac["FATTACHMENT"] == null ? null : (byte[])attac["FATTACHMENT"];
                            fzdata(Attachmen, fileName, listatacInfo);
                            break;
                        case "1"://文件服务器方式
                            string FileID = attac["FFILEID"].ToString();//具体文件编号
                            string strSQL = string.Format("SELECT a.FFILENAME from  t_BAS_FileServerFileinfo  a  WHERE FFILEID='{0}'", FileID);
                            LocalLog.WriteLog("凭证附件绑定", "fileIdsql:" + strSQL, "凭证附件绑定");
                            DynamicObjectCollection Files = DBServiceHelper.ExecuteDynamicObject(this.Context, strSQL);
                            if (Files != null && Files.Count > 0)
                            {
                                DynamicObject FileObj = Files[0];
                                string FileName = FileObj["FFILENAME"] == null ? "" : FileObj["FFILENAME"].ToString();//文件名
                                string url = FileServerHelper.GetAppSiteOuterNetUrl(this.Context, HttpContext.Current.Request);
                                LocalLog.WriteLog("凭证附件绑定", "url:" + url, "凭证附件绑定");
                                //FileID T_BAS_ATTACHMENT 附件明细表查得，
                                string fileurl = string.Format("{0}FileUpLoadServices/download.aspx?fileId={1}&token={2}", url, FileID, this.Context.UserToken);
                                LocalLog.WriteLog("凭证附件绑定", "fileurl:" + fileurl, "凭证附件绑定");
                                byte[] FileBytes = GetFileBytes(fileurl);
                                if (FileBytes != null && FileBytes.Count() > 0)
                                {
                                    fzdata(FileBytes, FileName, listatacInfo);
                                }
                            }
                            break;
                    }
                }
                if (listatacInfo.Count > 0)
                {
                    PzAttacCont PostDa = new PzAttacCont();
                    PostDa.id = Bill["FXINHANID"].ToString().Trim().IsNullOrEmpty() ? 0L : Convert.ToInt64(Bill["FXINHANID"]);
                    foreach (var file in listatacInfo){
                        string AccessToken = CTUtil.GetAccessToken(ServerUrl, XHConfig.AppId, XHConfig.AppSecuret, XHConfig.UserId, this.Context, XHConfig.DBId);
                        List<AttacInfo> infoFile = new List<AttacInfo>();
                        infoFile.Add(file);
                        PostDa.files = infoFile;
                        Dictionary<string, string> Headers = new Dictionary<string, string>();
                        Headers.Add("accessToken", AccessToken);
                        string PostJson = JsonConvert.SerializeObject(PostDa);
                        LocalLog.WriteLog("凭证附件绑定", "请求参数:" + PostJson, "凭证附件绑定");
                        string strResult = WebServicesHelper.Post(PostUrl, PostJson, Headers);
                        LocalLog.WriteLog("凭证附件绑定", "返回数据:" + strResult, "凭证附件绑定");
                        XinHanResult Response = JsonConvert.DeserializeObject<XinHanResult>(strResult);
                        string isOk;
                        if (Response.status)
                        {
                            isOk = "1";
                        }
                        else
                        {
                            //失败
                            isOk = "0";
                            long billId = Convert.ToInt64(Bill["id"]);
                            sqls.Add(string.Format(@"update T_GL_VOUCHER set FISXINPZ='{1}',FXINPZMESSAGE='{2}',FXINPZDATE='{3}' where FVOUCHERID={0}", Bill.GetPrimaryKeyValue(), isOk, Response.message, DateTime.Now));
                            var ere = new ValidationErrorInfo(

    "", // 出错的字段Key，可以空

    Convert.ToString(billId), // 数据包内码，必填，后续操作会据此内码避开此数据包

    0, // 出错的数据包在全部数据包中的顺序

    0, // 出错的数据行在全部数据行中的顺序，如果校验基于单据头，此为0

    "凭证附件推送星瀚返回失败：", // 错误编码，可以任意设定一个字符，主要用于追查错误来源

    string.Format("单据编号【{0}】，" + Response.message, Bill["BillNo"]), // 错误的详细提示信息

    "单据合法性检查", // 错误的简明提示信息

    ErrorLevel.FatalError // 错误级别：警告、错误

    );
                            break;
                        }
                        string updateUrlSql = string.Format(@"update T_GL_VOUCHER set FISXINPZ='{1}',FXINPZMESSAGE='{2}',FXINPZDATE='{3}' where FVOUCHERID={0}", Bill.GetPrimaryKeyValue(), isOk, Response.message, DateTime.Now);
                        sqls.Add(updateUrlSql);
                        
                    }
                    
                }
                else
                {
                    sqls.Add(string.Format(@"update T_GL_VOUCHER set FISXINPZ='{1}',FXINPZMESSAGE='{2}',FXINPZDATE='{3}' where FVOUCHERID={0}",
                           Bill.GetPrimaryKeyValue(), "0", "未查询到附件相关数据", DateTime.Now));
                }


            }
            if (sqls.Count > 0)
            {
                DBUtils.ExecuteBatch(this.Context, sqls, sqls.Count + 1);
            }



        }

        /// <summary>
        /// 通过文件URL获取文件转为二进制
        /// </summary>
        /// <param name="SrcUrl"></param>
        /// <returns></returns>
        public static byte[] GetFileBytes(string SrcUrl)
        {
            try
            {
                WebClient client = new WebClient();
                byte[] buffer = client.DownloadData(SrcUrl);
                //string res = Encoding.GetEncoding("GB2312").GetString(buffer);
                return buffer;
            }
            catch (Exception ex)
            {
                return null;
            }
        }
    }
}
