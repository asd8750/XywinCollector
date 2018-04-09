using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Reflection;
using System.Text;
using CollectorCore.Repository;

namespace CollectorCore
{
    /// <summary>
    /// The DerivedClassInfo class hold information about specific loaded application
    /// classes that have been derived from a set of standard base classes desiganted in the
    /// configuration XML file.
    /// </summary>
    public class DerivedClassInfo
    {
        public string Name { get; protected set; }  // Name of this class
        public string ParentName { get; protected set; } // Name of the immediate parent this class has been directly derived from.
        public string BaseName { get; protected set; }  // Name base class that this class has decended from
        public string ProviderName { get; protected set; }  // Provider name associated with, if relevant
        public int ID { get; protected internal set; }  // The id value of this class
        public Type ClassType { get; protected set; }  // The CLR type of this class

        internal DerivedClassInfo(string baseName, string name, string parentName, string providerName, int id, Type classType)
        {
            this.BaseName = baseName;  // Populate this object
            this.ParentName = parentName;
            this.Name = name;
            this.ProviderName = providerName;
            this.ID = id;
            this.ClassType = classType;
        }
    }

    
    /// <summary>
    /// The ModuleManager contains the methods that create and manage the list of DerivedClassInfo objects.
    /// It also examines all loaded modules and searches for any derived classes our the configured base classes.
    /// </summary>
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
            LoadReferencedAssemblys(Assembly.GetExecutingAssembly().FullName); // Load any 
 
            foreach (ConfigModule cnfPrv in _MC.DefinedProviders.Values)
            {
                LoadReferencedAssemblys(cnfPrv.ModAssembly.FullName);
            }
        }


        private void LoadReferencedAssemblys(string asmName)
        {
            if (!LoadedAssemblies.ContainsKey(asmName))
            {
                Assembly asmbly = Assembly.Load(asmName);
                LoadedAssemblies.Add(asmName, asmbly);
                foreach (AssemblyName refAsmName in asmbly.GetReferencedAssemblies())
                {
                    if (!LoadedAssemblies.ContainsKey(refAsmName.FullName))
                    {
                       LoadReferencedAssemblys(refAsmName.FullName);
                    }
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
                    Type parentType = null; // Place to hold a parent class type
                    Type baseType = myType;
                    while ((baseType = baseType.BaseType) != null)
                    {
                        if (parentType == null) parentType = baseType; // Remember the class type of our immediate parent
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
                                        (parentType == null) ? "" : parentType.Name,
                                        providerName,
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
                                        (parentType == null) ? "" : parentType.Name,
                                        providerName,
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
                        {
                            var codeList = RepCache.GetInventoryCodelists(ldmBaseName, dci.Name).FirstOrDefault();
                            if (codeList == null)
                            {
                                codeList = RepCache.CreateInventoryCodeList(ldmBaseName, dci.Name);
                                dci.ID = codeList.ItemCode;
                            }
                        }
                    }
            }
        }


        /// <summary>
        /// Get the Module ID value from the CodeList table ItemCode for this module
        /// </summary>
        /// <param name="baseClassName">Base class name of the parent class</param>
        /// <param name="className">Class name of this module</param>
        /// <returns>ID for this module</returns>
        //private int GetModuleID(string baseClassName, string className)
        //{
        //    //  Look for an existing CodeList for this module
        //    //
        //    var codeList = RepCache.GetInventoryCodelists(baseClassName, className).FirstOrDefault();

        //    if (codeList == null)
        //        codeList = RepCache.CreateInventoryCodeList(baseClassName, className);

        //    return codeList.ItemCode;  // Return the item code
        //}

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
        }
        
    }
}
