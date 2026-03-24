using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NH.CTCF.Kingdee.K3Cloud.Tools
{
   public  class OAFlowConfig: BaseConfigHelper
    {
        public OAFlowConfig() : base(AppDomain.CurrentDomain.BaseDirectory + "Config\\OAConfig.config")
        {
            this.OAIp = _OAIp();
            this.BomTempId = _BomTempId();
            this.OAUserName = _OAUserName();
            this.OAPassword = _OAPassword();
            this.OAAppName = _OAAppName();

            this.ERPAppId = _ERPAppId();
            this.ERPAppSecret = _ERPAppSecret();
            this.ERPDBId = _ERPDBId();
            this.templateCode = _templateCode();
            this.OABOMTempId = _OABOMTempId();
            this.OADeilTempId = _OADeilTempId();
            this.OAECNTempId = _OAECNTempId();
            this.OADeilEntryTempId = _OADeilEntryTempId();
            this.OAECNEntryTempId = _OAECNEntryTempId();
            
        }
        public string OAIp;//付款申请单模板ID
        public string BomTempId;//采购申请单模板ID
        public string OAUserName;//
        public string OAPassword;
        public string OAAppName;

        public string ERPAppId;//
        public string ERPAppSecret;
        public string ERPDBId;
        public string templateCode;
        public string OABOMTempId;
        public string OADeilTempId;
        public string OADeilEntryTempId;
        public string OAECNTempId;
        public string OAECNEntryTempId;
       

        private string _ERPAppId()
        {
            return this.GetAppSettings("ERPAppId");
        }
        private string _templateCode()
        {
            return this.GetAppSettings("templateCode");
        }
        private string _OABOMTempId()
        {
            return this.GetAppSettings("OABOMTempId");
        }
        private string _OADeilTempId()
        {
            return this.GetAppSettings("OADeilTempId");
        }
        private string _OADeilEntryTempId()
        {
            return this.GetAppSettings("OADeilEntryTempId");
        }
        private string _OAECNTempId()
        {
            return this.GetAppSettings("OAECNTempId");
        }
        private string _OAECNEntryTempId()
        {
            return this.GetAppSettings("OAECNEntryTempId");
        }
       
        private string _ERPAppSecret()
        {
            return this.GetAppSettings("ERPAppSecret");
        }

        private string _ERPDBId()
        {
            return this.GetAppSettings("ERPDBId");
        }

        private string _OAUserName()
        {
            return this.GetAppSettings("OAUserName");
        }

        private string _OAAppName()
        {
            return this.GetAppSettings("OAAppName");
        }

        private string _OAPassword()
        {
            return this.GetAppSettings("OAPassword");
        }

        private string _BomTempId()
        {
            return this.GetAppSettings("TempId");
        }

        private string _OAIp()
        {
            return this.GetAppSettings("IP");
        }
    }
}
