using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CollectorCore
{
    /// <summary>
    /// The TQueueRequestPath class holds a list of reference to the TQueueControllerBase derived object that will process 
    /// submitted TargetRequests in the order of the TQueueRequestPath list.
    /// </summary>
    public class TQueueRequestPath
    {
        //  List of TQueueControllers used at each step of the request path
        //
        public string Name { get; private set; }

        public List<TQueueControllerBase> PathControllers = new List<TQueueControllerBase>();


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
            int nextStep = (nextStepIdx < PathControllers.Count) ? nextStepIdx : (PathControllers.Count -1); 
            PathControllers[nextStep].EnqueueRequest(tReq);
        }


        //  
        //  Constructor
        //
        public TQueueRequestPath(string name, List<TQueueControllerBase> tqSteps)
        {
            Name = name;
            PathControllers = tqSteps;
            //PathControllers.Add(mc.WorkQueueCompletion); // Pre-populate with the last step, Completion
        }
    }



    public class RequestPathStep
    {
        public TQueueControllerBase TQStepController { get; private set; }

        public int StepIndex { get; private set; }

        public RequestPathStep(TQueueControllerBase qController)
        { }
    }

}
