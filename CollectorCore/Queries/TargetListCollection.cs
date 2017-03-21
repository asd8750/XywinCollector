using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CollectorCore
{

    //public class TargetListCollection
    //{
    //    private MonitorControl _mc;
    //    private string _site;

    //    //public Dictionary<string, string> TargetLists = new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase);

    //    //  Constructor
    //    //
    //    public TargetListCollection(MonitorControl mc)
    //    {
    //        _mc = mc;
    //        _site = mc.Site;
    //    }

    //    //
    //    //  Methods
    //    //
    //    static public TargetList CreateTargetList(string listName, string trgtPath)
    //    {
    //        return null;
    //    }


    //    public TargetList FetchTargetList(string targetListName, /* TargetQueryBase trgtQuery, */ TaskPhase phase, List<string> nestList = null)
    //    {
    //        if (nestList == null) nestList = new List<string>();

    //        if (targetListName.Substring(0,
    //            1) == "{")
    //        {
    //            MatchCollection tm = Regex.Matches(targetListName,
    //                @"^\{(?:([^:}]+?)(?:(\:|(?=(\}|$)))))+?\}$",
    //                RegexOptions.IgnoreCase);

    //            //  Compound InfoListName name -- Requires results of the earlier Regex.Match
    //            //
    //            if (tm.Count > 0)
    //            {
    //                List<string> captureList = (from Capture cap in tm[0].Groups[1].Captures
    //                                            select cap.Value).ToList();

    //                switch (captureList[0].ToLower())
    //                {
    //                    case "$targetlist":
    //                        return FetchTargetList(captureList[1],
    //                            //trgtQuery,
    //                            phase,
    //                            nestList);

    //                    case "$query":
    //                        if (captureList.Count < 4)
    //                            captureList.Insert(1,
    //                                "plugin");
    //                        return new TargetListQuery(null, //trgtQuery.SchemaName,
    //                            captureList[2],
    //                            captureList[3]);

    //                    case "$repository":
    //                        return new TargetListRepository(captureList[1],
    //                            captureList[2],
    //                            captureList[3],
    //                            (captureList.Count > 4) ? captureList[4] : "");

    //                    default:
    //                        throw new ApplicationException(string.Format("Unknown InfoListName type: {0}",
    //                            captureList[0]));
    //                }
    //            }
    //        }

    //        if (_mc.DefinedInfoLists.ContainsKey(targetListName))
    //        {
    //            if (nestList.Contains(targetListName))
    //                throw new ApplicationException(string.Format("Double InfoListName expansion attempted, \'{0}\'",
    //                    targetListName));
    //            nestList.Add(targetListName);
    //            return FetchTargetList(_mc.DefinedInfoLists[targetListName].Path,
    //                //trgtQuery,
    //                phase,
    //                nestList);
    //        }
    //        else
    //        {
    //            throw new ApplicationException(string.Format("Unknown InfoListName name, \'{0}\'",
    //                targetListName));
    //        }
    //    }

    //}
}
