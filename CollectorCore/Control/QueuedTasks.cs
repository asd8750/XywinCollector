using System;
using System.Collections.Concurrent;
using System.Collections.Generic;


namespace CollectorCore
{
    public class QueuedTasksControl
    {
        private ConcurrentStack<QueuedTask> _tableDefCompletionTasks = new ConcurrentStack<QueuedTask>();

        public void AddCompletionTask(QueuedTask tCmpl)
        {
            _tableDefCompletionTasks.Push(tCmpl);
        }

        public void InvokeQueuedTasks()
        {
            QueuedTask queuedTask = null;
            while (_tableDefCompletionTasks.TryPop(out queuedTask))
            {
                queuedTask.InvokeCompletionMethod(); // Call completion tasks in reverse order
            }
        }

        public QueuedTasksControl()
        { }
    }



    /// <summary>
    /// This is a "generic" class to hold information to invoke a procedure at TaskUnit completion time
    /// </summary>
    public class QueuedTask
    {
        public Action<List<object>> CompletionMethod;
        public List<object> ParameterObjects;

        public void InvokeCompletionMethod()
        {
            CompletionMethod(ParameterObjects);
        }

        public QueuedTask(Action<List<object>> cmplMethod, object param1, object param2 = null, object param3 = null)
        {
            CompletionMethod = cmplMethod;
            ParameterObjects.Add(param1);
            if (param2 != null) ParameterObjects.Add(param2);
            if (param3 != null) ParameterObjects.Add(param3);
        }

    }

}
