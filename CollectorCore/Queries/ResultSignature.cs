using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Sql;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using AlgerSoftwareDesigns.AlgerLib;
using CollectorCore.Repository; 

namespace CollectorCore
{
    public class ResultSignature
    {
        //  Private data fields
        //
        public List<ResultSignatureCol> Columns { get; private set; }

        // ========================================================================================================
        //
        //  Public Properties
        //
        // ========================================================================================================
        public int ID { get; set; }

        public bool Persisted           // This is persisted if the ID is not zero
        { get { return ID != 0; } }

        public ResultSignatureCol this[string name]
        {
            get { return Columns.Find(p => string.Compare(name, p.Label, StringComparison.CurrentCultureIgnoreCase) == 0); }
        }


        // ========================================================================================================
        //
        //  Public Methods
        //
        // ========================================================================================================

        public bool ContainsColumn(string colName)
        {
            return this.Columns.Find(p => (System.String.Compare(p.Name, colName, System.StringComparison.OrdinalIgnoreCase) == 0)) != null;
        }


        public void UnlinkSignature()
        {
            ID = 0;                             // Disconnect this ResultSiganture object from the underflying QueryResults table row
        }


        // Fetch existing result signature column information from the repository.
        //
        public static ResultSignature FetchResultSignature(int resultID)
        {
            List<QueryResult> qrySig = RepCache.LoadQueryResults(resultID);

            switch (qrySig.Count)
            {
                case 0:
                    throw new ApplicationException(string.Format("Cannot fetch QueryResult[{0}]", resultID));
                   // return null;

                case 1:
                    break;

                default:
                    throw new ApplicationException(("Found multiple QueryResults for the same ID"));
            }

            ResultSignature newResult = new ResultSignature();

            List<QueryResultCol> newColumns = RepCache.LoadQueryResultCols(qrySig[0].ID);

            foreach (var drc in newColumns)
            {
                ResultSignatureCol newCol = new ResultSignatureCol()
                {
                    Name = drc.ColumnName,
                    Label = drc.ColumnLabel,
                    MaxLength = drc.MaxLength,
                    Precision = drc.Precision,
                    Scale = drc.Scale,
                    ClrDataType = drc.CLRDataType,
                    PersistDataSpec = drc.PersistDataSpec,
                    SrcDataSpec = drc.SrcDataSpec,
                    SrcDataType = drc.SrcDataType,
                    Ordinal = drc.Ordinal
                };
                newResult.AddColumn(newCol);
            }

            newResult.ID = qrySig[0].ID;
            return newResult;
        }


        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        //public int FindMatchingResultSignature()
        //{
        //    //  Search for an existing result signature in the repository.  Column order is not relevant.
        //    //
        //    StringBuilder sbFinsSql = new StringBuilder();
        //    sbFinsSql.AppendLine(
        //                         "SELECT qr.ID, COUNT(qrcc.ID) " +
        //                         "  FROM dbo.QueryResult qr " +
        //                         "      INNER JOIN ( " +
        //                         "              SELECT qrc.ID, qrc.QueryResultID, qrc.ColumnName " +
        //                         "                  FROM dbo.QueryResultCol qrc " +
        //                         "                      WHERE ( ");

        //    for (var idx = 0; idx < Columns.Count; idx++)
        //    {
        //        sbFinsSql.AppendFormat(
        //                               "{0}(qrc.ColumnName='{1}' AND qrc.PersistDataSpec='{2}') \n",
        //                               (idx > 0) ? " OR " : "",
        //                               Columns[idx].Name,
        //                               Columns[idx].PersistDataSpec);
        //    }

        //    sbFinsSql.AppendFormat(
        //                           "                          ) \n" +
        //                           "              ) qrcc \n" +
        //                           "          ON (qr.ID = qrcc.QueryResultID) \n" +
        //                           "  WHERE qr.ColumnCount={0} \n" +
        //                           " \n" +
        //                           "  GROUP BY qr.ID \n" +
        //                           "  HAVING (COUNT(qrcc.ID)={0}) \n",
        //                           Columns.Count);

        //    //  Execute the constructed command and see if anything was found
        //    //
        //    DataTable sigTab = RepCache.SubmitSqlTableQuery(sbFinsSql.ToString());

        //    int sigCnt = (sigTab != null) ? sigTab.Rows.Count : 0;
        //    switch (sigCnt)
        //    {
        //        case 0:
        //            return 0;

        //        case 1:
        //            int sigId = (int) sigTab.Rows[0]["ID"]; // Get the fetched signature ID
        //            if (Persisted)
        //            {
        //                if (ID != sigId)
        //                    throw new ApplicationException("FindMatchingResultSignature: Cannot set non-zero ID on existing object to a different value");
        //            }
        //            else
        //            {
        //                ID = sigId;
        //            }
        //            return ID; // Capture the matching signature ID number

        //        default:
        //            throw new ApplicationException("More than one persisted signature found");
        //    }
        //}


        /// <summary>
        /// Save the current SQL result signature information into the repository database.
        /// </summary>
        //public int SaveSignature()
        //{
        //    //  Create and save the QueryResult record
        //    //
        //    QueryResult newResult = new QueryResult {ColumnCount = Columns.Count, DateUpdated = DateTime.Now};
        //    RepCache.InsertOnSubmit(newResult,
        //                            true);

        //    //  Now store the associated QueryResultCol records
        //    //
        //    int newOrdinal = 0;
        //    foreach (ResultSignatureCol sCol in Columns)
        //    {
        //        QueryResultCol newCol = new QueryResultCol
        //            {
        //                ColumnName = sCol.Name,
        //                ColumnLabel = sCol.Label,
        //                SrcDataType = sCol.SrcDataType,
        //                SrcDataSpec = sCol.SrcDataSpec,
        //                PersistDataSpec = sCol.PersistDataSpec,
        //                CLRDataType = sCol.ClrDataType,
        //                MaxLength = sCol.MaxLength,
        //                Scale = (short)sCol.Scale,
        //                Ordinal = (sCol.Ordinal < 0) ? sCol.Ordinal : newOrdinal++,
        //                QueryResultID = newResult.ID,
        //                QueryResult = newResult
        //            };
        //        try
        //        {
        //            RepCache.InsertOnSubmit(newCol, true);
        //        }
        //        catch (Exception ex)
        //        {
        //            Exception tex = ex;
        //            List<QueryResultCol> allColls = RepCache.LoadQueryResultCols(-1);
        //        }
        //    }

        //    ID = newResult.ID; // Set the ID to declare this signature persisted
        //    RepCache.SubmitChanges();

        //    return ID; // Return the new ResultID
        //}


        public ResultSignatureCol AddColumn(ResultSignatureCol newCol)
        {
            if (newCol.Ordinal >= 0)
                newCol.Ordinal = Columns.Count(p => (p.Ordinal >= 0));

            Columns.Add(newCol);
            return newCol;
        }


        //  Constructors
        //
        public ResultSignature()
        {
            Columns = new List<ResultSignatureCol>();
            ID = 0;
        }
    }


}
