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

    public class PluginXML : PluginBase
    {
        // ==================================================================================================================
        //  
        //  Constructors
        //
        // ==================================================================================================================

        public PluginXML(MonitorControl mc, XElement plgCnfg) : base()
        {
            MC = mc;                            // Save the MonitorControl object reference
            if (plgCnfg != null)
                base.RegisterPlugin(plgCnfg);   // Parse any supplied XML
        }

        public PluginXML()
        { }
    }


}
