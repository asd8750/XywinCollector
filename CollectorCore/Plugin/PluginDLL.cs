using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Xml.Linq;

using AlgerSoftwareDesigns.AlgerLib;

using MonitorLib.Repository;

namespace MonitorLib
{

    public class PluginDLL : PluginBase
    {

        // ==================================================================================================================
        //  
        //  Constructors
        //
        // ==================================================================================================================

        public PluginDLL(MonitorControl mc, XElement plgCnfg) : base(mc, plgCnfg)
        {
            if (plgCnfg == null)
            {
                string sXmlFile = string.Format("{0}.{1}.xml",
                    this.GetType().Assembly.GetName().Name,
                    this.GetType().Name);

                using (Stream strmQry = this.GetType().Assembly.GetManifestResourceStream(sXmlFile))
                {
                    if (strmQry != null)
                        using (StreamReader strdStr = new StreamReader(strmQry))
                        {
                            PlgConfigXml = XElement.Load(strdStr);
                            base.RegisterPlugin(PlgConfigXml); // Parse the configuration XML now
                        }
                    else
                    {
                        throw new ApplicationException(
                            string.Format("Cannot find plugin XML configuration resource:{0}.xml",
                                this.GetType().Name));
                    }
                }
            }
        }

        public PluginDLL()
        { }
    }


}
