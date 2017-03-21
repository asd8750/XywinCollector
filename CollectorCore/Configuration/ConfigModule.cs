using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace CollectorCore
{
    public class ConfigModule
    {
        public string Name { get; set; }
        public string ProviderName { get; set; }
        public string Path { get; set; }
        public bool Enabled { get; set; }
        public Assembly ModAssembly { get; set; }
    }
}
