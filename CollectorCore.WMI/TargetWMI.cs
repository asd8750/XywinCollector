using System;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Data;
using System.Text;
using System.Xml;
using System.Xml.Serialization;

using AlgerSoftwareDesigns.AlgerLib;


namespace CollectorCore.WMI
{
    public sealed class TargetWMI : TargetBase
    {
        public ManagementScope wmiScope = null;

        //public override bool IsOpen { get; protected set; }

        //
        //  Methods
        //
        protected override bool OpenImplSpecific()
        {
            if (Credential == null)
                Credential = new ALCredential(ALCredentialType.ADPassThrough); // Ensure a valid credential
            wmiScope = ALWmi.BuildWMIConnection(Name,
                                                Credential); // Get a WMI connection object
            // Now issue a trial query to verify connection
            //
            using (ManagementObjectCollection qryResults = ALWmi.QueryWMI(wmiScope,
                                                                          "select * from Win32_CurrentTime"))
            {
                foreach (ManagementObject mo in qryResults)
                    ;
            }
            return true;
        }

        public override void Close()
        {
            wmiScope = null;
            IsOpen = false;
        }


        public override TQueueTaskCompletionStatus ExecuteTargetRequest(TargetRequest tReq)
        {
            try
            {
                LastException = null;
                using (ManagementObjectCollection qryResults = ALWmi.QueryWMI(wmiScope,
                    tReq.QSrcText))
                {
                    tReq.ResultSignature = GenerateResultSignature(qryResults);
                    tReq.ResultTable = LoadTable(tReq,
                        qryResults);
                    return TQueueTaskCompletionStatus.Success;
                }
            }
            catch (Exception ex)
            {
                IsOpen = false;
                LastException = tReq.CaughtException = new ApplicationException(string.Format("TargetWMI Exception: {0} - {1}", Name, tReq.QSrcText), ex);
                tReq.CaughtException = ex;

                return TQueueTaskCompletionStatus.Failure;
            }
        }


        private ResultSignature GenerateResultSignature(ManagementObjectCollection wmiResults)
        {
            ResultSignature qrySig = new ResultSignature();

            //  Step 1 - Determine the query result signature
            //
            foreach (ManagementObject mo in wmiResults)
            {
                foreach (PropertyData pd in mo.Properties)
                {
                    string cName = pd.Name;
                    if (pd.Type == CimType.Reference)
                    {
                        string refValue = (string) pd.Value;
                        int posColon = refValue.IndexOf(':');
                        int posEqual = refValue.IndexOf('=');
                        if ((posColon < 0) || (posColon > posEqual))
                            cName = refValue.Substring(0,
                                                       posEqual);
                        else
                            cName = refValue.Substring(posColon + 1,
                                                       posEqual - posColon - 1);
                    }
                    ResultSignatureCol newCol = new ResultSignatureCol(name: cName, // Column name
                                                                       label: cName, // Alternate label if system column
                                                                       srcDataSpec: string.Format("{0}{1}",
                                                                                                  pd.Type.ToString(),
                                                                                                  (pd.IsArray) ? "[]" : ""), // Source data spec
                                                                       persistDataSpec: "",
                                                                       srcDataType: "", 
                                                                       clrTypeName: "", 
                                                                       ordinal: 0, // Ordinal - leave zero, AddColumn will setit
                                                                       maxLength: 0, 
                                                                       precision: 0, 
                                                                       scale: 0, 
                                                                       isArray: pd.IsArray); // IsArray?

                    newCol.SrcDataType = newCol.SrcDataSpec;
                    newCol.PersistDataSpec = GetWmiPersistSpec(newCol);
                    newCol.ClrDataType = GetWmiClrType(newCol);

                    qrySig.AddColumn(newCol);
                }
                break; // only process the first result
            }

            return qrySig;
        }

        private DataTable LoadTable(TargetRequest tReq, ManagementObjectCollection wmiResults)
        {
            //  Create the output DataTable
            //
            DataTable qryTab = new DataTable("wmi");
            foreach (ResultSignatureCol rCol in tReq.ResultSignature.Columns)
            {
                if (Type.GetType(rCol.ClrDataType) != null)
                {
                    qryTab.Columns.Add(rCol.Name,
                                       Type.GetType(rCol.ClrDataType));
                    if (rCol.ClrDataType == "String")
                        qryTab.Columns[rCol.Name].MaxLength = 1;
                }
            }

            //  Now populate the table with returned data
            //
            foreach (ManagementObject mo in wmiResults)
            {
                DataRow dr = qryTab.NewRow();
                foreach (PropertyData pd in mo.Properties)
                {
                    string cName = pd.Name;
                    object cValue = pd.Value;
                    if (pd.Type == CimType.Reference)
                    {
                        string refValue = (string) pd.Value;
                        int posColon = refValue.IndexOf(':');
                        int posEqual = refValue.IndexOf('=');
                        if ((posColon < 0) || (posColon > posEqual))
                        {
                            cName = refValue.Substring(0,
                                                       posEqual);
                        }
                        else
                        {
                            cName = refValue.Substring(posColon + 1,
                                                       posEqual - posColon - 1);
                        }
                        refValue = refValue.Substring(posEqual + 1);

                        refValue = refValue.Replace("\\\\",
                                                    "\\");
                        while (refValue.Substring(0,
                                                  1) == "\"")
                        {
                            refValue = refValue.Substring(1,
                                                          refValue.Length - 2);
                            cValue = refValue;
                        }
                    }
                    if (cValue != null)
                    {
                        if (tReq.ResultSignature[cName] == null)
                            continue;
                        if (tReq.ResultSignature[cName].IsArray)
                        {
                            StringBuilder sbXml = new StringBuilder();
                            XmlSerializer x = new XmlSerializer(Type.GetType(cValue.GetType().FullName));

                            using (TextWriter twXml = new StringWriter(sbXml))
                                using (var xmlWriter = XmlWriter.Create(twXml))
                                {
                                    XmlSerializerNamespaces namespaceSerializer = new XmlSerializerNamespaces();
                                    namespaceSerializer.Add("",
                                                            "");
                                    x.Serialize(xmlWriter,
                                                cValue,
                                                namespaceSerializer);
                                }
                            dr[cName] = sbXml.ToString();
                        }
                        else
                            switch (tReq.ResultSignature[cName].ClrDataType)
                            {
                                case "System.Boolean":
                                    dr[cName] = (bool) cValue;
                                    break;

                                case "System.Char":
                                    dr[cName] = (char) cValue;
                                    break;

                                case "System.DateTime":
                                    dr[cName] = (DateTime) ManagementDateTimeConverter.ToDateTime((string) cValue);
                                    break;

                                case "System.Object":
                                    dr[cName] = null;
                                    break;

                                case "System.Single":
                                    dr[cName] = (Single) cValue;
                                    break;

                                case "System.Double":
                                    dr[cName] = (Double) cValue;
                                    break;

                                case "System.Int16":
                                    dr[cName] = (Int16) cValue;
                                    break;

                                case "System.Int32":
                                    dr[cName] = (Int32) cValue;
                                    break;

                                case "System.Int64":
                                    dr[cName] = (Int64) cValue;
                                    break;

                                case "System.SByte":
                                    dr[cName] = (SByte) cValue;
                                    break;

                                case "System.String":
                                    if (((string) cValue).Length > tReq.ResultSignature[cName].MaxLength)
                                    {
                                        tReq.ResultSignature[cName].MaxLength = ((string) cValue).Length;
                                        qryTab.Columns[cName].MaxLength = ((string) cValue).Length;
                                    }
                                    dr[cName] = (String) cValue;
                                    break;

                                case "System.UInt16":
                                    dr[cName] = (UInt16) cValue;
                                    break;

                                case "System.UInt32":
                                    dr[cName] = (UInt32) cValue;
                                    break;

                                case "System.UInt64":
                                    dr[cName] = (UInt64) cValue;
                                    break;

                                case "System.Byte":
                                    dr[cName] = (Byte) cValue;
                                    break;

                                default:
                                    throw new ApplicationException(string.Format("Unhandled WMI ClrType: {0}",
                                                                                 tReq.ResultSignature[cName].ClrDataType));
                            }
                    }

                }   
                qryTab.Rows.Add(dr);
            }

            //  Fix up any changed max string lengths so the SQL persist data spec matches
            //
            foreach (ResultSignatureCol rCol in tReq.ResultSignature.Columns)
            {
                if (rCol.PersistDataSpec == "VARCHAR(1)")
                    rCol.PersistDataSpec = string.Format("VARCHAR({0})",
                                                         rCol.MaxLength);
            }

            return qryTab;
        }

        //  
        //  WMI decode helper methods
        //
        public string GetWmiPersistSpec(ResultSignatureCol rCol)
        {
            if (rCol.IsArray)
                return "XML";

            switch (rCol.SrcDataType)
            {
                case "Boolean":
                    return "BIT";

                case "Char16":
                    rCol.MaxLength = 1;
                    return "VARCHAR(1)";

                case "DateTime":
                    return "DATETIME";

                case "Decimal":
                    rCol.Precision = 29;
                    rCol.Scale = 4;
                    return "DECIMAL(29,4)";

                case "Object":
                    return "VARBINARY(1)";

                case "Real32":
                    return "REAL";

                case "Real64":
                    return "FLOAT(53)";

                case "Reference":
                    return "VARCHAR(1)";

                case "SInt8":
                    return "TINYINT";

                case "SInt16":
                    return "SMALLINT";

                case "SInt32":
                    return "INT";

                case "SInt64":
                    return "BIGINT";

                case "String":
                    rCol.MaxLength = 1;
                    return "VARCHAR(1)";

                case "UInt16":
                    return "INT";

                case "UInt32":
                    return "BIGINT";

                case "UInt64":
                    rCol.Precision = 20;
                    return "DECIMAL(20)";

                case "UInt8":
                    return "SMALLINT";

                default:
                    throw new ApplicationException(string.Format("Unhandled WMI SQLType: {0}",
                                                                 rCol.SrcDataType));
            }
        }


        public string GetWmiClrType(ResultSignatureCol rCol)
        {
            
            if (rCol.IsArray)
                return "System.String";

            switch (rCol.SrcDataType)
            {
                case "Boolean":
                    return "System.Boolean";

                case "Char16":
                    return "System.Char";

                case "DateTime":
                    return "System.DateTime";

                case "Object":
                    return "System.object";

                case "Real32":
                    return "System.Single";

                case "Real64":
                    return "System.Double";

                case "Reference":
                    return "System.String";

                case "SInt8":
                    return "System.SByte";

                case "SInt16":
                    return "System.Int16";

                case "SInt32":
                    return "System.Int32";

                case "SInt64":
                    return "System.Int64";

                case "String":
                    return "System.String";

                case "UInt16":
                    return "System.UInt16";

                case "UInt32":
                    return "System.UInt32";

                case "UInt64":
                    return "System.UInt64";

                case "UInt8":
                    return "System.Byte";

                default:
                    throw new ApplicationException(string.Format("Unhandled CimType: {0}",
                                                                 rCol.SrcDataType));
            }
        }


        //  Constructors
        //
        public TargetWMI(string name, ALCredential credential, int maxOpenAttempts)
            : base(name,
                   credential,
                   maxOpenAttempts)
        {
            if (credential == null)
                Credential = new ALCredential(ALCredentialType.ADPassThrough);
        }

        public TargetWMI() 
        { }
    }
}
