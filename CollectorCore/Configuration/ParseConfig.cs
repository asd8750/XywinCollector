using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CollectorCore
{
    public partial class ParseConfig
    {
        private MonitorControl _mc; // Monitor control structure reference

        public ParseConfig(MonitorControl mc)
        {
            _mc = mc;
        }
    }
}
