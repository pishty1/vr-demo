using System;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        enum CourseStep { ShortShift, Induction, Dispatch, Finished }
        [Serializable] class CourseProgress {
            public CourseStep step;
            public string inductionId;
            public ShortCheckpoint shortTask;
            public DispatchCheckpoint dispatchTask;
        }

        CourseProgress progress = new();

        bool CanPlayShort=>progress.step==CourseStep.ShortShift;
        bool CanPlayInduction=>progress.step==CourseStep.Induction;
        bool CanPlayDispatch=>progress.step==CourseStep.Dispatch;
        bool CurrentInduction=>Record.data!=null && Record.data.id==progress.inductionId;
        bool CanResumeInduction=>CanPlayInduction && CurrentInduction && Record.data.stage!="debrief";

        string SequenceAction=>CanPlayShort?"quickShift":CanPlayInduction?(CanResumeInduction?"resume":"start"):CanPlayDispatch?"dispatch":"startAgain";
        string SequenceActionLabel=>CanPlayShort?(HasShortCheckpoint?"Resume short shift":"Start short shift"):CanPlayInduction?(CanResumeInduction?"Resume induction":"Check in for induction"):CanPlayDispatch?(HasDispatchCheckpoint?"Resume dispatch run":"Start dispatch run"):"Start again";
        string SequenceInstruction=>"More activities at reception / "+SequenceActionLabel;
        string SequenceTitle=>CanPlayShort?"1 of 3   Short shift":CanPlayInduction?"2 of 3   Warehouse induction":CanPlayDispatch?"3 of 3   Dispatch run":"All three activities complete";

#if UNITY_EDITOR
        public void PrepareDispatchCapture(DispatchCheckpoint task){
            SaveCourseProgress(CourseStep.Dispatch,dispatchTask:task);
            Show("home");
        }
#endif
        void SaveCourseProgress(CourseStep step,string inductionId=null,ShortCheckpoint shortTask=null,DispatchCheckpoint dispatchTask=null){
            progress=new CourseProgress{step=step,inductionId=inductionId,shortTask=shortTask,dispatchTask=dispatchTask};
        }
        void CompleteShortShift(){
            if(CanPlayShort)SaveCourseProgress(CourseStep.Induction,Record.data!=null && Record.data.stage!="debrief"?Record.data.id:null);
        }
        void CompleteInductionIfReady(){
            if(CanPlayInduction && CurrentInduction && Record.data.stage=="debrief")
                SaveCourseProgress(CourseStep.Dispatch,Record.data.id);
        }
        void CompleteDispatchRun(){
            if(CanPlayDispatch && demo.visitor.dispatch.delivered)
                SaveCourseProgress(CourseStep.Finished,progress.inductionId);
        }
    }
}
