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
    /// <summary>
    /// Enumeration of standard column ordinals
    /// </summary>
    public enum SysColumns
    {
        CaptureDateTime = -1,
        TimeNow = -2,
        TargetCode = -3,
        TargetName = -4
    }


    /// <summary>
    /// Contains the datatype signature of a result and/or repository data table.
    /// </summary>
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
        //  Public Static Constructs
        //
        // ========================================================================================================
        ////
        ////  List of pre-defined system columns that can appear in a table
        ////
        //public static readonly Dictionary<string, ResultSignatureCol> StdSysCols = new Dictionary
        //    <string, ResultSignatureCol>(StringComparer.CurrentCultureIgnoreCase){
        //        {
        //            "#CaptureDateTime", new ResultSignatureCol(name: "z_CaptureDateTime", label: "#CaptureDateTime",
        //                srcDataSpec: "datetime", persistDataSpec: "datetime", srcDataType: "datetime", clrTypeName: "DateTime",
        //                ordinal: (int) SysColumns.CaptureDateTime, maxLength: 0)
        //        },
        //        {
        //            "#timeNow", new ResultSignatureCol(name: "z_timeNow", label: "#timeNow",
        //                srcDataSpec: "datetime", persistDataSpec: "datetime", srcDataType: "datetime", clrTypeName: "DateTime",
        //                ordinal: (int) SysColumns.TimeNow, maxLength: 0)
        //        },
        //        {
        //            "#TargetCode", new ResultSignatureCol("z_TargetCode", "#TargetCode",
        //                "int", "int", "int", "int",
        //                ordinal: (int) SysColumns.TargetCode, maxLength: 0)
        //        },
        //        {
        //            "#TargetName", new ResultSignatureCol("z_TargetName", "#TargetName",
        //                "varchar(256)", "varchar(256)", "varchar", "string",
        //                ordinal: (int) SysColumns.TargetName, maxLength: 256)
        //        }
        //    };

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
