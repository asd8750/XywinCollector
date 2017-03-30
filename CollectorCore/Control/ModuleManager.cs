using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Reflection;
using System.Text;
using CollectorCore.Repository;

namespace CollectorCore
{
    public class DerivedClassInfo
    {
        public string BaseName { get; protected set; }
        public string Name { get; protected set; }
        public int ID { get; protected internal set; }
        public Type ClassType { get; protected set; }

        internal DerivedClassInfo(string baseName, string name, int id, Type classType)
        {
            this.BaseName = baseName;
            this.Name = name;
            this.ID = id;
            this.ClassType = classType;
        }
    }

    public class ModuleManager 
    {
        // =================================================================== 
        //
        //  Properties
        //
        // ===================================================================
        //
        private readonly MonitorControl _MC = null;
        private List<string> ValidBaseClassNames = new List<string>();
        private SortedDictionary<string, Assembly> LoadedAssemblies = new SortedDictionary<string, Assembly>(StringComparer.CurrentCultureIgnoreCase);

        // =================================================================== 
        //
        //  Methods
        //
        // ===================================================================
        public Type GetDerivedClassType(string baseClassName, string providerName)
        {
            if (_MC.DefinedDerivedProviderClasses.ContainsKey(baseClassName))
                if (_MC.DefinedDerivedProviderClasses[baseClassName].ContainsKey(providerName))
                    return _MC.DefinedDerivedProviderClasses[baseClassName][providerName].ClassType;
            throw new ApplicationException(string.Format("No derived class for {0} - provider {1}", baseClassName, providerName));
        }


        //  Load all referenced assemblys so we can reflect on their classes and types
        //
        private void LoadAllReferencedAssemblys()
        {
            LoadReferencedAssemblys(Assembly.GetExecutingAssembly(), Assembly.GetExecutingAssembly().FullName); // Load any 

            foreach (ConfigModule cnfPrv in _MC.DefinedProviders.Values)
            {
                LoadReferencedAssemblys(cnfPrv.ModAssembly, cnfPrv.ModAssembly.FullName);
            }
        }


        private void LoadReferencedAssemblys(Assembly modAsm, string asmName)
        {
            if (!LoadedAssemblies.ContainsKey(asmName))
            {
                try
                {
                    //Assembly asmbly = Assembly.Load(modAsm.GetName())     .Load(asmName);
                    LoadedAssemblies.Add(asmName, modAsm);
                    foreach (AssemblyName refAsmName in modAsm.GetReferencedAssemblies())
                    {
                        if (!LoadedAssemblies.ContainsKey(refAsmName.FullName))
                        {
                            LoadReferencedAssemblys(modAsm, refAsmName.FullName);
                        }
                    }
                }
                catch(System.IO.FileNotFoundException ex)
                {
                    ;
                }
            }
        }


        //
        //  Search all configured modules for classes derived from a class in the ValidBaseClassNames list
        //
        private void SearchAssemblyForDerivedClasses()
        {
            Assembly myAssembly;
            string providerName;

            foreach (ConfigModule cnfPrv in _MC.DefinedProviders.Values)
            {
                myAssembly = cnfPrv.ModAssembly;
                providerName = cnfPrv.ProviderName;

                foreach (Type myType in myAssembly.GetTypes())
                {
                    Type baseType = myType;
                    while ((baseType = baseType.BaseType) != null)
                    {
                        if (ValidBaseClassNames.Any(x => string.Compare(x, baseType.Name, StringComparison.InvariantCultureIgnoreCase) == 0))
                        {
                            //  Keep a list of all derived classes
                            //
                            if (!_MC.DefinedDerivedClasses.ContainsKey(baseType.Name))
                                _MC.DefinedDerivedClasses.Add(baseType.Name, new Dictionary<string, DerivedClassInfo>(StringComparer.CurrentCultureIgnoreCase));
                            if (!_MC.DefinedDerivedClasses[baseType.Name].ContainsKey(myType.Name))
                            {
                                _MC.DefinedDerivedClasses[baseType.Name].Add(myType.Name,
                                    new DerivedClassInfo(
                                        baseType.Name,
                                        myType.Name,
                                        0,
                                        myType)
                                    );
                            }

                            //  Add classes derived for data/query provider usage
                            //
                            if (!_MC.DefinedDerivedProviderClasses.ContainsKey(baseType.Name))
                                _MC.DefinedDerivedProviderClasses.Add(baseType.Name, new Dictionary<string, DerivedClassInfo>(StringComparer.CurrentCultureIgnoreCase));
                            if (!_MC.DefinedDerivedProviderClasses[baseType.Name].ContainsKey(providerName))
                            {
                                _MC.DefinedDerivedProviderClasses[baseType.Name].Add(providerName,
                                    new DerivedClassInfo(
                                        baseType.Name,
                                        myType.Name,
                                        0,
                                        myType)
                                    );
                            }
                            break;
                        }
                    }
                }
            }
        }


        public void DiscoverNewDerivedClasses()
        {
            foreach (string ldmBaseName in ValidBaseClassNames)
            {
                if (_MC.DefinedDerivedProviderClasses.ContainsKey(ldmBaseName))
                    foreach (DerivedClassInfo dci in _MC.DefinedDerivedProviderClasses[ldmBaseName].Values)
                    {
                        if (dci.ID == 0)
                            dci.ID = GetModuleID(ldmBaseName, dci.Name);
                    }
            }
        }


        /// <summary>
        /// Get the Module ID value from the CodeList table ItemCode for this module
        /// </summary>
        /// <param name="baseClassName">Base class name of the parent class</param>
        /// <param name="className">Class name of this module</param>
        /// <returns>ID for this module</returns>
        private int GetModuleID(string baseClassName, string className)
        {
            //  Look for an existing CodeList for this module
            //
            var cls = RepCache.LoadInventoryCodelists(baseClassName, className, "Module");

            Inventory_CodeList code = null;
            if (cls != null)
                foreach (Inventory_CodeList cl in cls)
                {
                    if (code != null) throw new ApplicationException("Duplicate CodeList fouond");
                    code = cl;
                }

            //  If none found, create one
            //
            if (code == null)
            {
                int nextCode = ((from cl in RepCache.LoadInventoryCodelists(baseClassName, "", "Module")
                             select (int?)cl.ItemCode).Max() ?? 0) + 1;
                code = new Inventory_CodeList{
                    GroupName = "Module",
                    TypeName = baseClassName,
                    ItemName = className,
                    ItemCode = nextCode
                }; // Create and store the new module codelist record
                RepCache.InsertOnSubmit(code, true);
            }
            return code.ItemCode;
        }

        // =================================================================== 
        //
        //  Constructors
        //
        // =================================================================== 
        //
        public ModuleManager(MonitorControl mc, List<string> validBaseClassNames )
        {
            _MC = mc;
            ValidBaseClassNames = validBaseClassNames;

            LoadAllReferencedAssemblys();
            SearchAssemblyForDerivedClasses();
            //DiscoverNewDerivedClasses();
        }

        public ModuleManager()
        { }
    }
}
