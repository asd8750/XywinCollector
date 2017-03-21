 using System;
using System.Data;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace CollectorCore
{
    /// <summary>
    /// InfoListName -- Base class for the InfoListName family
    /// </summary>
    //public class TargetList : SortedDictionary<string, List<string>>
    //{
    //    //public TargetListCollection Parent = null;

    //    public void Add(string name, string extra)
    //    {
    //        if (!this.ContainsKey(name))
    //            Add(name,
    //                new List<string>());
    //        if (extra != null)
    //            if (!this[name].Contains(extra))
    //                this[name].Add(extra);
    //    }

    //    public TargetList() {}
    //}


    ///// <summary>
    ///// InfoListName holding entries obtained from persisted query repository tables 
    ///// </summary>
    //public class TargetListQuery : TargetList
    //{
    //    public TargetListQuery(string schemaName, string tableName, string columns, int maxCols = 2)
    //    {
    //        List<string> neededColumns = new List<string>(); // Parse any column names
    //        neededColumns = columns.Split(new char[]{
    //            ','
    //        },
    //            maxCols).ToList();

    //        TargetRequest tReq = new TargetRequest();
    //        tReq.QSrcText = string.Format("SELECT {0} FROM [{1}].[{2}] WHERE 1=0",
    //            columns, schemaName, tableName);
    //        RepCache.ExecuteTargetRequest(tReq);

    //        DataTable fetchedData = tReq.ResultTable;

    //        //TODO: Fix this !!!!!!!!!!!!!!!!!
    //        ValueCollectionBase vcb = new ValueCollectionBase("vlc1", fetchedData);

    //        //foreach (DataRow dr in fetchedData.Rows)
    //        //{
    //        //    Add(dr[0].ToString(),
    //        //        (fetchedData.Columns.Count > 1) ? dr[1].ToString() : null);
    //        //}
    //        tReq.CloseRequest();
    //    }
    //}


    ///// <summary>
    ///// InfoListName holding entries obtained from a specified repository table
    ///// </summary>
    //public class TargetListRepository : TargetList
    //{
    //    public TargetListRepository(string schemaName, string tableName, string columns, string where, int maxCols = 2)
    //    {
    //        string sqlColumns = "[" + string.Join("],[",
    //            columns.Split(new char[]{
    //                                        ','
    //                                    },
    //                maxCols)) + "]";

    //        string sqlFetchCols = string.Format("SELECT {0} FROM [{1}].[{2}] {3}",
    //            sqlColumns,
    //            schemaName,
    //            tableName,
    //            (string.IsNullOrEmpty(where)) ? "" : string.Format(" WHERE {0}", where));

    //        DataTable fetchedData = RepCache.SubmitSqlTableQuery(sqlFetchCols);

    //        //TODO: Fix this !!!!!!!!!!!!!!!!!
    //        ValueCollectionBase vcb = new ValueCollectionBase("vlc1", fetchedData);
 
    //        //if (fetchedData != null)
    //        //    foreach (DataRow dr in fetchedData.Rows)
    //        //    {
    //        //        Add(dr[0].ToString(),
    //        //            (fetchedData.Columns.Count > 1) ? dr[1].ToString() : null);
    //        //    }
    //    }
    //}

}
