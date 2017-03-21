using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading;

namespace MonitorLib
{
    public enum QueryPersistQueueState
    {
        Idle = 0,
        Waiting,
        Running
    }

    public class QueryPersistQueue
    {
        public string Name;
        public QueryPersistQueueState Status = QueryPersistQueueState.Idle;
        public ConcurrentQueue<TargetRequest> ResultsQueue = new ConcurrentQueue<TargetRequest>();

        public QueryPersistQueue(string qName)
        {
            Name = qName;
        }
    }

    public class PersistWorkerPool
    {
        //
        //  Perist worker information
        //
        private object _queueLock = new object();

        public bool StopWorkers = false;

        public ConcurrentQueue<string> QueryWaitQueue = new ConcurrentQueue<string>();
        public ConcurrentDictionary<string, QueryPersistQueue> QueryPersistQueueList = new ConcurrentDictionary<string, QueryPersistQueue>();

        public List<Thread> PersistThreads = new List<Thread>();

        //  Methods
        //
        public void EnqueueTargetRequest(TargetRequest tReq)
        {
            lock (_queueLock)
            {
                QueryPersistQueue qPq = null;
                if (!QueryPersistQueueList.TryGetValue(tReq.TargetQuery.Name,
                                                       out qPq))
                {
                    qPq = new QueryPersistQueue(tReq.TargetQuery.Name);
                    QueryPersistQueueList.TryAdd(tReq.TargetQuery.Name,
                                                 qPq);
                }
                qPq.ResultsQueue.Enqueue(tReq);

                if (qPq.Status == QueryPersistQueueState.Idle)
                {
                    qPq.Status = QueryPersistQueueState.Waiting;
                    if (QueryWaitQueue.Contains(qPq.Name))
                        throw new ApplicationException("This query should not be on QueryWaitQueue");
                    QueryWaitQueue.Enqueue(qPq.Name);
                }
            }
        }

        public void QueueCompleted(QueryPersistQueue qPq)
        {
            lock (_queueLock)
            {
                if (qPq.ResultsQueue.Count == 0)
                    qPq.Status = QueryPersistQueueState.Idle;
                else
                {
                    qPq.Status = QueryPersistQueueState.Waiting;
                    QueryWaitQueue.Enqueue(qPq.Name);
                }
            }
        }

        //  Constructors
        //
        public PersistWorkerPool(MonitorControl mc, int maxThreads)
        {
            for (int tIdx = 0; tIdx < maxThreads; tIdx++)
            {
                PersistWorker newPWorker = new PersistWorker(this,
                                                             mc);
                Thread thrd = new Thread(newPWorker.PersistResultsWorker);
                thrd.IsBackground = true;
                thrd.Start();
                PersistThreads.Add(thrd);
            }
        }
    }

    public class PersistWorker
    {
        private MonitorControl _mc;
        private PersistWorkerPool _parentPool = null;

        public void PersistResultsWorker()
        {
            string queryName = string.Empty;
            QueryPersistQueue qPq;
            TargetRequest tReq = null;

            TargetQueryBase trgtQuery;
            Thread myThread = Thread.CurrentThread;

            while (!_parentPool.StopWorkers) // Loop until the stop flag is set
            {

                while (_parentPool.QueryWaitQueue.TryDequeue(out queryName))
                    // Loop until the queue is cleared of results to persist
                {
                    using (SqlConnection connRep = new SqlConnection(_mc.RepoConnectionString))
                    {
                        qPq = null;
                        try
                        {
                            if (!_parentPool.QueryPersistQueueList.TryGetValue(queryName,
                                                                               out qPq))
                                throw new ApplicationException(
                                    string.Format("Could not retrieve the QueuePersistQueue fo {0}",
                                                  queryName));
                            connRep.Open();

                            #region Request Loop

                            while (qPq.ResultsQueue.TryDequeue(out tReq))
                            {
                                if (tReq == null)
                                    throw new ApplicationException("PersistWorker: Null return from TryDequeue");

                                if ((tReq.ResultTable != null) && (tReq.ResultTable.Rows.Count > 0))
                                {
                                    tReq.MoveToNextStage(TargetRequestState.Persisting);
                                    trgtQuery = tReq.TargetQuery;

                                    //  Perform some validation checks on the result object
                                    //
                                    if (tReq.ResultSignature == null)
                                        throw new ApplicationException(
                                            "No result signatures for this TargetRequest");

                                    //  Test for results that have returned rows
                                    //
                                    if (trgtQuery.TDef == null)
                                    {
                                        lock(trgtQuery.QueryLock)
                                        {
                                            TableDef tbl = TableDef.FetchTableDef(trgtQuery); // Make sure we have a TableDef structure
                                            trgtQuery.TDef = tbl;
                                        }
                                    }

                                    if (trgtQuery.TDef.PersistType != TargetQueryPersistType.NotPersisted)
                                        trgtQuery.TDef.PersistQueryResult(connRep, tReq);

                                }
                                tReq.MoveToNextStage(TargetRequestState.Complete);
                                tReq = null;
                            }

                            #endregion Request Loop

                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(ex);  // TODO: Do something with this exception (Log it!)
                        }
                        finally
                        {
                            // Release any in-process TargetRequest
                            if (tReq != null)
                            {
                                tReq.MoveToNextStage(TargetRequestState.Complete);
                                tReq = null;
                            }
                            tReq = null;

                            //  Mark the queue idle unless there is more requests to process.  In that case, Mark the queue for work
                            if (qPq != null)
                                _parentPool.QueueCompleted(qPq);
                        }
                    }
                }


                lock (_mc.SleepLock)
                {
                    Monitor.Wait(_mc.SleepLock);
                }
            }

        }


        public PersistWorker(PersistWorkerPool pool, MonitorControl mc)
        {
            _parentPool = pool; // Save a reference to the parent instance of this pool
            _mc = mc;
        }
    }
}
