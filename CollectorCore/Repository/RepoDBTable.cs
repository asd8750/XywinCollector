using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CollectorCore
{
    /// <summary>
    /// Class representation of a repository table
    /// </summary>
    public class RepoDBTable
    {
        public string SchemaName { get; private set; }
        public string TableName { get; private set; }
        public ResultSignature TableSignature { get; protected set; }

        public RepoDBTable(string schemaName, string tableName)
        {

            SchemaName = schemaName;
            TableName = tableName;
        }
    }


    public class RepoDBTableList : IEnumerable<RepoDBTable>
    {
        private List<RepoDBTable> _tableList = new List<RepoDBTable>();

        //  Indexers
        //
        public RepoDBTable this[string schemaName, string tableName]
        {
            get
            {
                return _tableList.FirstOrDefault(rt => ((string.Compare(schemaName, rt.SchemaName, StringComparison.InvariantCultureIgnoreCase) == 0)
                                                        && (string.Compare(tableName, rt.TableName, StringComparison.InvariantCultureIgnoreCase) == 0)));
            }
        }

        public List<RepoDBTable> this[string schemaName]
        {
            get { return _tableList.Where(rt => (string.Compare(schemaName, rt.SchemaName, StringComparison.InvariantCultureIgnoreCase) == 0)).Select(rt => rt).ToList(); }
        }


        //  Enumerable methods
        //
        public IEnumerator<RepoDBTable> GetEnumerator()
        {
            return _tableList.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _tableList.GetEnumerator();
        }

        //  Constructors
        //
        public RepoDBTableList(List<RepoDBTable> initList)
        {
            _tableList = initList;
        }
    }

}
