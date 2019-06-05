using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CollectorCore
{
    /// <summary>
    /// The generic results class from a dataprovider
    /// </summary>
    public class DBQueryResult
    {
        public int SeqQuery = 0;
        public int Seq = 0;
        public DataTable QueryTable = null;
        public ResultSignature QuerySignature = null;
        public Int64 RowCount => (QueryTable != null) ? QueryTable.Rows.Count : 0;

        public DBQueryResult(DataTable qTable, ResultSignature qSig = null, int seqQuery = 0, int seq = 0)
        {
            QueryTable = qTable;
            QuerySignature = qSig;
            SeqQuery = seqQuery;
            Seq = seq;
        }
    }


    /// <summary>
    /// Collection of DBQueryResult objects
    /// </summary>
    public class DBQueryResultList : IEnumerable<DBQueryResult>
    {
        private List<DBQueryResult> resultList = new List<DBQueryResult>();
        public List<DBQueryResult> ResultList => resultList;  // Returned results
        public Exception LastException { get; set; }

        public void Add(DataTable dt, ResultSignature rs, int seqQuery = 0, int seq = 0)
        {
            resultList.Add(new DBQueryResult(dt, rs, seqQuery, seq)); // Add a new result
        }

        public void Add(DBQueryResult dbResult)
        {
            resultList.Add(dbResult); // Add a new result
        }


        // ===============================================================================================
        //
        //  Query Result Streaming
        //
        // ===============================================================================================
        public virtual void ForwardDBQueryResult(DBQueryResult dbResult)
        { throw new NotImplementedException(); }

        //
        //  IEnumerator implementation
        //
        IEnumerator<DBQueryResult> IEnumerable<DBQueryResult>.GetEnumerator()
        {
            throw new NotImplementedException();
        }

        public IEnumerator<DBQueryResult> GetEnumerator()
        {
            throw new NotImplementedException();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            throw new NotImplementedException();
        }


        // ===============================================================================================
        //
        //  Result Signature Generator
        //
        // ===============================================================================================

        public virtual ResultSignature GenerateResultSignature(IDataReader dtr, DataTable sch)
        { throw new NotImplementedException(); }

        public DBQueryResultList() { }

    }

}
