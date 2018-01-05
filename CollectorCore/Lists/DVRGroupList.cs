using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;

namespace CollectorCore
{
    public class DvrGroupRow
    {
        //private DvrGroupList _parentDvrList = null;
        private List<string> _listOrdinal = null;

        private DataRowView _dvRow { get; set; }

        public bool IsFirst { get; set; }
        public bool IsLast { get; set; }

        public bool ContainsColumnName(string colName) // Test if the row contains a specific column name
        {
            return _listOrdinal.Contains(colName,StringComparer.CurrentCultureIgnoreCase); // Is the needed column one of the view columns
        }

        public object this[string colName]
        {
            get
            {
                if (!_listOrdinal.Contains(colName, StringComparer.CurrentCultureIgnoreCase))
                    throw new ApplicationException("DvrGroupRow: Unknown column name"); // Is the needed ordinal out of range?
                return _dvRow[colName];
            }
        } // Return the column value by name

        public object this[int colOrdinal]
        {
            get
            {
                if ((colOrdinal < 0) && (colOrdinal >= _listOrdinal.Count))
                    throw new ApplicationException("DvrGroupRow: Ordinal out of range"); // Is the needed ordinal out of range?
                return _dvRow[_listOrdinal[colOrdinal]];
            }
        } // Return the column value by the revised position ordinal

        public DvrGroupRow(List<string> listOrdinal, DataRowView newDvRow, bool isFirst = false, bool isLast = false)
        {
            _listOrdinal = listOrdinal;
            _dvRow = newDvRow;
            IsFirst = isFirst;
            IsLast = isLast;
        }
    }


    /// <summary>
    /// 
    /// </summary>
    public class DvrGroupList : IEnumerable<DvrGroupRow>,
                                IDisposable
    {
        private DataTable _srcDataTable;

        public string Name { get; set; }
        public List<string> ColumnNames { get; private set; }


        //
        //  Build a dataset from a list of objects
        //
        static private DataTable Convert(string tableName, object srcObj, List<string> colNames)
        {
            DataTable rtnTable = new DataTable(tableName); // Table to be returned

            Type srcType = srcObj.GetType(); // Get the type of the input object

            List<Type>
                INames = srcObj.GetType().GetInterfaces().ToList(); // Also, get the list of interfaces implemented

            //  Dictionary object passed.  
            //  The key becomes the first column of the DataTable.
            //  Succeeding columns will be fields/properties from the object in the dictionary value side
            //
            if (INames.Any(x => x.Name == "IDictionary"))
            {
                IDictionary objDict = srcObj as IDictionary; // Get a reference to the IDictionary class functions
                List<Type> dicTypeNames =
                    objDict.GetType().GetGenericArguments().ToList(); // Get Dictionary creation Types

                if (dicTypeNames[0].Name != "String") // The "key" type must be string
                    throw new ApplicationException(
                        string.Format("ToDataTable: Dictionary key must be 'String', not {0}", dicTypeNames[0].Name));

                //  Handle a dictionary value type of 'String' as one row.  Each 'key' is a column name
                //
                if ((dicTypeNames[1].Name == "String") || (dicTypeNames[1].Name == "Object"))
                {
                    foreach (string colName in colNames)
                    {
                        if (objDict.Contains(colName))
                        {
                            rtnTable.Columns.Add(colName, objDict[colName].GetType());
                        }
                    }
                    DataRow newRow = rtnTable.NewRow();
                    foreach (DataColumn col in rtnTable.Columns)
                    {
                        newRow[col.ColumnName] = objDict[col.ColumnName];
                    }
                    rtnTable.Rows.Add(newRow);
                }

                //  Handle a dictionary with object values.  Retrieved data will be from fields and properties of those objects.
                //
                else if ((dicTypeNames[1].IsClass) &&
                         ((dicTypeNames[1].GetFields().Count() +
                           (dicTypeNames[1].GetProperties().GetUpperBound(0) + 1)) > 0))
                {
                    Type valType = dicTypeNames[1];
                    Dictionary<string, string> srcKind =
                        new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase);

                    //  Define the columns in the table
                    //
                    rtnTable.Columns.Add("_label_", typeof(string)); // Add column for the dictionary key
                    srcKind.Add("_label_", "Label");

                    foreach (string colName in colNames)
                    {
                        if (valType.GetField(colName) != null)
                        {
                            srcKind.Add(colName, "Field");
                            rtnTable.Columns.Add(colName, valType.GetField(colName).GetType());
                        }
                        else if (valType.GetProperty(colName) != null)
                        {
                            srcKind.Add(colName, "Property");
                            rtnTable.Columns.Add(colName, valType.GetProperty(colName).PropertyType);
                        }
                        else
                            throw new ApplicationException(string.Format(
                                "Column name '{0}' is not a Field or Property of '{1}'",
                                colName,
                                valType.Name));
                    }

                    //  Populate the rows and columns
                    //
                    foreach (string key in objDict.Keys)
                    {
                        DataRow newRow = rtnTable.NewRow();
                        foreach (DataColumn col in rtnTable.Columns)
                        {
                            if (srcKind[col.ColumnName] == "Field")
                                newRow[col.ColumnName] = valType.GetField(col.ColumnName).GetValue(objDict[key]);
                            else if (srcKind[col.ColumnName] == "Property")
                                newRow[col.ColumnName] =
                                    valType.GetProperty(col.ColumnName).GetValue(objDict[key], null);
                            else if (srcKind[col.ColumnName] == "Label")
                                newRow[col.ColumnName] = key;
                            else
                                throw new ApplicationException(string.Format("Unknown srcKind: {0}",
                                    srcKind[col.ColumnName]));
                        }
                        rtnTable.Rows.Add(newRow);
                    }

                }

                //  Unknown / not-allowed object passed to this method
                //
                else
                {
                    throw new ApplicationException("Unknown Dictionary object passed to ToDataTable");
                }
            }

            //
            //  Now handle an IList collection
            //
            else if (INames.Any(x => x.Name == "IList"))
            {
                IList objList = srcObj as IList; // Get a reference to the IList class functions
                Type listType = objList.GetType().GetGenericArguments().ToList()[0]; // Get Dictionary creation Types

                //  Handle a list with object values.  Retrieved data will be from fields and properties of those objects.
                //
                if ((listType.IsClass) &&
                    ((listType.GetFields().Count() + (listType.GetProperties().GetUpperBound(0) + 1)) > 0))
                {
                    Dictionary<string, string> srcKind =
                        new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase);

                    //  Define the columns in the table
                    //
                    rtnTable.Columns.Add("_row_", typeof(string)); // Add column for the dictionary key
                    srcKind.Add("_row_", "Row");

                    foreach (string colName in colNames)
                    {
                        if (listType.GetField(colName) != null)
                        {
                            srcKind.Add(colName, "Field");
                            rtnTable.Columns.Add(colName, listType.GetField(colName).GetType());
                        }
                        else if (listType.GetProperty(colName) != null)
                        {
                            srcKind.Add(colName, "Property");
                            rtnTable.Columns.Add(colName, listType.GetProperty(colName).PropertyType);
                        }
                        else
                            throw new ApplicationException(string.Format(
                                "Column name '{0}' is not a Field or Property of '{1}'",
                                colName,
                                listType.Name));
                    }

                    //  Populate the rows and columns
                    //
                    for (int idx = 0; idx < objList.Count; ++idx)
                    {
                        Object lObj = objList[idx];
                        DataRow newRow = rtnTable.NewRow();
                        foreach (DataColumn col in rtnTable.Columns)
                        {
                            if (srcKind[col.ColumnName] == "Field")
                                newRow[col.ColumnName] = listType.GetField(col.ColumnName).GetValue(lObj);
                            else if (srcKind[col.ColumnName] == "Property")
                                newRow[col.ColumnName] = listType.GetProperty(col.ColumnName).GetValue(lObj, null);
                            else if (srcKind[col.ColumnName] == "Row")
                                newRow[col.ColumnName] = idx;
                            else
                                throw new ApplicationException(string.Format("Unknown srcKind: {0}",
                                    srcKind[col.ColumnName]));
                        }
                        rtnTable.Rows.Add(newRow);
                    }

                }

                else
                {
                    throw new ApplicationException("Unknown List object passed to ToDataTable");
                }

            }

            return rtnTable;
        }



        public IEnumerable<List<DvrGroupRow>> ByGroup(List<string> groupKeys, List<string> moreSortKeys = null)
        {
            DataView sortedView = null; // DataView into the original DataTable
            DataTable grpTable = null; // DataTable of the distinct groups in the data table
            DataView grpList = null; // Sorted view of the group list
            List<string> listOrdinal = null;

            //  Validate the grouping key list column name lists being supplied.  It must be a subset of the SortKey list
            //
            if ((groupKeys != null) && (groupKeys.Any()))
            {
                var groupKeysNotInList =
                    groupKeys.Where(
                                 t2 =>
                                     ColumnNames.All(
                                         t1 => string.Compare(t1, t2, StringComparison.CurrentCultureIgnoreCase) != 0))
                             .ToList();
                if (groupKeysNotInList.Count > 0)
                    throw new ApplicationException(
                        string.Format("Grouping keys supplied not found in list: {0}",
                            string.Join(",", groupKeysNotInList)));
            }
            else
            {
                groupKeys = new List<string>(){ ColumnNames.First() }; // Default grouping is not supplied
            }

            listOrdinal = new List<string>();
            foreach (string grpCol in groupKeys)
                listOrdinal.Add(grpCol); // The grouping keys are the first in the new column order              

            //  Validate the sorting key list column name lists being supplied
            //
            if ((moreSortKeys != null) && (moreSortKeys.Any()))
            {
                var sortColNamesNotInList =
                    moreSortKeys.Where(
                                    t2 =>
                                        ColumnNames.All(
                                            t1 => string.Compare(t1, t2, StringComparison.CurrentCultureIgnoreCase) != 0))
                                .ToList();
                if (sortColNamesNotInList.Count > 0)
                    throw new ApplicationException(
                        string.Format("SortKey names supplied not found in list: {0}",
                            string.Join(",", sortColNamesNotInList)));

                var sortColNamesInGrpList =
                    moreSortKeys.Where(
                                    t2 =>
                                        groupKeys.Any(
                                            t1 => string.Compare(t1, t2, StringComparison.CurrentCultureIgnoreCase) == 0))
                                .ToList();
                if (sortColNamesInGrpList.Count > 0)
                    throw new ApplicationException(
                        string.Format("SortKey names cannot be in grouping list: {0}",
                            string.Join(",", sortColNamesInGrpList)));
            }
            else
            {
                moreSortKeys = new List<string>(){ }; // Default - no extra sort keys beyond the hroup keys
            }

            foreach (string srtCol in moreSortKeys)
                listOrdinal.Add(srtCol); // The extra sort keys are next in the new column order    

            // Add the remaining columns that are neither group or extra sort keys
            //
            listOrdinal.AddRange(ColumnNames.Where(cn => (!listOrdinal.Contains(cn))).ToList());

            //  Set up the dataviews for the enumeration mechanism
            //
            List<string> fullSortKeyList = new List<string>(groupKeys);
            fullSortKeyList.AddRange(moreSortKeys);

            sortedView = _srcDataTable.DefaultView;
            sortedView.Sort = String.Join(",", fullSortKeyList.Select(x => (x + " ASC")).ToList());

            grpTable = sortedView.ToTable(true,
                groupKeys.ToArray()); // Get the list of unique combinations in the grouping keys
            grpList = grpTable.DefaultView;
            grpList.Sort = String.Join(",", groupKeys.Select(x => (x + " ASC")).ToList());

            //  DataRowView Grouper
            //
            int grpIdx = 0;
            List<DvrGroupRow> thisGroup = new List<DvrGroupRow>();
            for (int sIdx = 0; sIdx < sortedView.Count; sIdx++)
            {
                bool allSame = false;
                if (sIdx > 0)
                    allSame = groupKeys.All(cName =>
                                                sortedView[sIdx][cName].ToString() == grpTable.Rows[grpIdx][cName].ToString());
                else
                    allSame = true;

                if (!allSame)
                {
                    yield return thisGroup;
                    thisGroup = new List<DvrGroupRow>();
                    ++grpIdx;
                }

                if (thisGroup.Count > 0)
                    thisGroup[thisGroup.Count - 1].IsLast = false;
                thisGroup.Add(new DvrGroupRow(listOrdinal, sortedView[sIdx], (thisGroup.Count == 0), true));
            }
            if (thisGroup.Count > 0)
                yield return thisGroup; // Return the last grouping
        }


        //  IEnumerator - GetEnumerator
        //
        public IEnumerator<DvrGroupRow> GetEnumerator()
        {
            for (int _rIndex = 0; _rIndex < _srcDataTable.DefaultView.Count; _rIndex++)
            {
                yield return new DvrGroupRow(ColumnNames,
                    _srcDataTable.DefaultView[_rIndex],
                    (_rIndex == 0),
                    (_rIndex == (_srcDataTable.DefaultView.Count - 1)));
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }



        //  Constructors
        //
        public DvrGroupList(string name, DataTable srcDataTable)
        {
            _srcDataTable = srcDataTable;
            ColumnNames = (from DataColumn col in _srcDataTable.Columns select col.ColumnName).ToList();
        }

        public DvrGroupList(string name, IDictionary objectList, List<string> colNames)
            : this(name, Convert(name, objectList, colNames)) { }

        public DvrGroupList(string name, IList objectList, List<string> colNames)
            : this(name, Convert(name, objectList, colNames)) { }

        public void Dispose()
        {
            _srcDataTable = null;
        }
    }


}
