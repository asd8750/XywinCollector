using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;

namespace CollectorCore
{
    /// <summary>
    /// The TaskRequestPath class holds a list of reference to the TQueueControllerBase derived object that will process 
    /// submitted TargetRequests in the order of the TaskRequestPath list.
    /// </summary>
    public class TaskRequestPath
    {
        //  List of TQueueControllers used at each step of the request path
        //
        public string Name { get; private set; }
        public bool IsDefaultPath { get; private set; }
        public int DefOrder { get; private set; }  // Order of definition
        public List<TQueueControllerBase> PathControllers = new List<TQueueControllerBase>();


        public static TQueueControllerBase GetFirstPathStep(MonitorControl mc, string pathName)
        {
            //TaskRequestPath defPathStep = null;

            if (!string.IsNullOrEmpty(pathName))
            {
                if (mc.DefinedRequestPaths.ContainsKey(pathName))
                    return mc.DefinedRequestPaths[pathName][0];
            }

            return null;
        }

        public TQueueControllerBase this[int stepNo] 
        {
            get
            {
                if ((stepNo >= 0) && (stepNo < PathControllers.Count)) return PathControllers[stepNo];
                return null;
            }
        }



        //  Add this new TQueueController object to this RequestPath
        //
        public void AddRequestPathStep(TQueueControllerBase tqCntrl)
        {
            int ourStepIdx = PathControllers.Count - 1; // The next path step will be placed at this position
            PathControllers.Insert(ourStepIdx, tqCntrl);
            tqCntrl.SetRequestPathStep(this, ourStepIdx);  // Inform this TQueueControllerBase derived object of its path position
        }

        //  Pass the submitted TargetRequest to the indicated TQueueController in the RequestPath
        //
        public void SubmitRequest(TargetRequest tReq, int nextStepIdx)
        {
            if (nextStepIdx < 0)
                throw new ApplicationException("SubmitRequest nextIndex was less than zero");
            if (nextStepIdx < PathControllers.Count)
                PathControllers[nextStepIdx].EnqueueRequest(tReq);  // If the nextStepIdx is too high -- Ignore the request
            //TODO: Is ignoring the best policy?
        }


        //  
        //  Constructor
        //
        public TaskRequestPath(string name, bool isDefaultPath, int defOrder, List<TQueueControllerBase> tqSteps)
        {
            bool hasDefaultPath = false;

            Name = name;
            IsDefaultPath = isDefaultPath;
            DefOrder = defOrder;
            PathControllers = tqSteps;

            for (int idx=0; idx < PathControllers.Count; idx++)
            {
                PathControllers[idx].SetRequestPathStep(this, idx);  // Inform the TQueueControllerBase of its position in the step list
            }
        }

    }

}
