using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace CollectorCore
{
    public enum DebugSetting
    {
        Off = 0,
        Disable = 0,
        On = 1,
        Enable = 1,
        Low = 1,
        Medium = 5,
        High = 10
    }


    /// <summary>
    /// ParseTasks -- Parse the XML defnitions of the tasks
    /// </summary>
    public partial class ParseConfig
    {
        public List<ConfigTask> ParseTasks(XElement xController,
                                           Dictionary<string, TaskSchedule> schedules,
                                           string defaultContainer,
                                           Dictionary<string, List<TaskPhase>> phaseLists)
        {
            List<ConfigTask> taskList = new List<ConfigTask>();

            //
            //  Single statement macro functions
            //
            string AttrNullNotNull(XElement xEle, string aName, string defValue) => (xEle.Attribute(aName) != null ? xEle.Attribute(aName).Value : defValue);

            string GetXmlAttr(XElement xEle, string aName, string defVal) => AttrNullNotNull(xEle, aName, defVal);

            string GetDefValue(XElement xEleDef, XElement xEle, string aName, string defVal) => GetXmlAttr(xEle, aName, GetXmlAttr(xEleDef, aName, defVal));

            //  Prliminary check for the Tasks directive
            //
            XElement xqTasks = xController.Element("tasks");
            if (xqTasks == null) return taskList;
            if (!xqTasks.Elements("task").Any()) return taskList;

            //  Check for any global Task settings
            //
            _mc.MaxConcurrentTasks = Int32.Parse(GetXmlAttr(xqTasks, "maxConcurrentTasks", "0"));  // Check for a thread limit on max concurrent tasks
            _mc.MaxConcurrentTaskUnits = Int32.Parse(GetXmlAttr(xqTasks, "maxConcurrentTaskUnits", "0"));  // Check for a thread limit on max concurrent tasks


            //  Parse the individual Task directives now
            //
            taskList = (xqTasks.Elements("task")
                               .Select
                               (
                                   (wtsk, idx) => new ConfigTask(){
                                       Name = GetXmlAttr(wtsk,
                                           "name",
                                           string.Format("TSK_{0:000}", idx)),

                                       DebugLevel = ParseTaskDebugLevel(wtsk.Attribute("debug")),

                                       Enabled = (GetXmlAttr(wtsk, "enabled", "true").ToLower() == "true"),

                                       Index = idx,

                                       InfoListName = GetXmlAttr(wtsk, "infoList", "").Trim(),

                                       QueryList = GetXmlAttr(wtsk, "queryGroup", "")
                                           .Split(new char[]{ ',' }).ToList(),

                                       RequestPath = GetSelectedQueue(GetXmlAttr(wtsk, "requestPath", _mc.MConfig.QueueNameDefault)),

                                       TaskWorkList = (wtsk.Elements("work").Select
                                                           (
                                                               (wrk, widx) => new ConfigTaskWork(){
                                                                   Name = GetXmlAttr(wrk,
                                                                       "name",
                                                                       string.Format("{1}-T{0:000}",
                                                                           widx,
                                                                           GetXmlAttr(wtsk, "name", string.Format("TSK_{0:000}-T{1:000}", idx, widx)))
                                                                   ),

                                                                   Enabled = (GetXmlAttr(wrk, "enabled", "true").ToLower() == "true"),

                                                                   InfoListName = GetDefValue(wtsk, wrk, "infoList", string.Empty),

                                                                   Phases = ParseTaskPhaseList(phaseLists,
                                                                       wrk.Attribute("phaseList"),
                                                                       wrk.Attribute("phase")),

                                                                   QueryList = GetDefValue(wtsk, wrk, "queryGroup", "")
                                                                       .Split(new char[]{ ',' }).ToList(),

                                                                   Schedule =
                                                                       !string.IsNullOrEmpty(GetXmlAttr(wrk, "schedule", null))
                                                                           ? schedules[wrk.Attribute("schedule").Value]
                                                                           : null,

                                                                   RequestPath = GetSelectedQueue(GetDefValue(wtsk, wrk, "requestPath", _mc.MConfig.QueueNameDefault))
                                                               })).ToList()
                                   })).ToList();

            return taskList;
        }


        //
        //  Parse the list of phases to use
        //
        private List<TaskPhase> ParseTaskPhaseList(Dictionary<string, List<TaskPhase>> phaseLists, XAttribute phaseListAttr, XAttribute phaseNameAttr)
        {
            List<TaskPhase> phasesSelected = new List<TaskPhase>();
            TaskPhase phaseToAdd;

            if ((phaseListAttr != null) && (phaseLists.ContainsKey(phaseListAttr.Value)))
                phasesSelected = phaseLists[phaseListAttr.Value];

            if (phaseNameAttr != null)
            {
                if (Enum.TryParse<TaskPhase>(phaseNameAttr.Value, true, out phaseToAdd))
                {
                    if (!phasesSelected.Exists(x => x == phaseToAdd))
                    {
                        phasesSelected.Add(phaseToAdd);
                        phasesSelected.Sort();
                    }
                }
            }



            return phasesSelected;
        }


        //
        //  Parse work queue selected
        //
        private TQueueControllerBase GetSelectedQueue(string wrkQName)
        {
            TQueueControllerBase wrkQCtrlr;
            if (string.IsNullOrEmpty(wrkQName))
                wrkQName = _mc.MConfig.QueueNameDefault;
            if (!_mc.DefinedQueueControllers.TryGetValue(wrkQName, out wrkQCtrlr))
                throw new ApplicationException(string.Format("Unknown queue name '{0}' in tesk config", wrkQName));

            return wrkQCtrlr;
        }


        //
        //  Parse the Debug flag - Either enum names or a positive integer
        //
        private int ParseTaskDebugLevel(XAttribute debugLevelXml)
        {
            int debugLevel = (int) DebugSetting.Off;

            DebugSetting debugLevelSetting = DebugSetting.Off;

            if (debugLevelXml != null)
                if (!int.TryParse(debugLevelXml.Value, out debugLevel))
                {
                    if (!Enum.TryParse<DebugSetting>(debugLevelXml.Value, true, out debugLevelSetting))
                        debugLevel = (int) debugLevelSetting;
                }
            return debugLevel;
        }

    }
}
