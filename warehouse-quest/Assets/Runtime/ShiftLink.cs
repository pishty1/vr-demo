using System;
using System.Linq;
using UnityEngine;

namespace FirstShift
{
    [Serializable] public sealed class ShiftSnapshot
    {
        public string id,mode,role,task,order,objective,incident,token;
        public string[] options;
        public bool canEnd;
        public float blockedAt;
        public string arrivals;
        public int total,delivered,errors,correct,elapsed;
        public float x,z;
        public ShiftEvent[] history;
        public SkillResult[] skills;
        public TrailPoint[] trail;
        public bool trailTrimmed;
    }
    public sealed partial class WarehouseTrainer
    {
        string workToken;
        float nextWorkPublish;
        ShiftSnapshot WorkSnapshot(){
            if(!OnShift)return null;
            var pos=dispatchHall.InverseTransformPoint(head.position);
            return new ShiftSnapshot{id=shift.id,mode=shift.rehearsal?"Practice":shift.ShiftLabel,skills=shift.Results(),role=shift.role.ToString(),task=screen=="workStopped"?"Stopped":shift.duty.ToString(),
                blockedAt=shift.routeClosed?shift.barrierX:0,canEnd=!shift.rehearsal&&team==null&&screen=="workPause"&&!pausedBySystem,
                arrivals=shift.Scheduled?shift.ClockTime+"   /   "+shift.BayStatus:"",
                order=shift.Order.number,objective=shift.incident==""?Objective:shift.IncidentText,
                incident=shift.incident,token=workToken,options=Working?shift.Options():Array.Empty<string>(),
                total=shift.orders.Count,delivered=shift.Delivered,errors=shift.errors,correct=shift.correct,
                elapsed=(int)shift.seconds,x=pos.x,z=pos.z,
                trail=shift.trail?.ToArray(),trailTrimmed=shift.trailTrimmed,history=shift.events.Skip(Math.Max(0,shift.events.Count-120)).ToArray()};
        }
        void WorkCommand(string token){
            if(shift.rehearsal||screen=="workStopped"||TeamGuest||token==null||pausedBySystem||shift.Done)return;
            string prefix=workToken+":";
            if(!token.StartsWith(prefix,StringComparison.Ordinal))return;
            string command=token.Substring(prefix.Length);
            if(command=="pause"&&Working){RequireCenteredSticks();Show("workPause");}
            else if(command=="resume"&&screen=="workPause")Show("work");
            else if(command=="end"&&screen=="workPause"&&team==null)Show("workStopped");
            else if(Working){
                if(command=="route"&&shift.Options().Contains(command))PlaceBarrier(true);
                if(shift.Inject(command))Show("work");
            }
        }
        void WorkRadio(){
            var face=LevelHeadHeading();
            ui.SetPositionAndRotation(head.position+face*new Vector3(0,-.06f,1.12f),face);
            Box(ui,Vector3.zero,new(1.16f,.65f,.024f),BayModel.Slate);
            Text("SHIFT RADIO    /    "+shift.Order.number,-.52f,.255f,.029f,BayModel.Gold);
            var lines=Wrap(shift.IncidentText,45).Split('\n');
            for(int i=0;i<lines.Length;i++)Text(lines[i],-.52f,.158f-.061f*i,.036f,BayModel.Ivory);
            if(shift.feedback==shift.RadioCorrection)FitDispatchText(Text(shift.feedback,-.52f,.013f,.025f,BayModel.Gold),1.04f,.025f);
            int n=0;
            foreach(string key in shift.Responses)Button("reply-"+key,shift.ResponseLabel(key),0,-.094f-.117f*n++,1.05f,.091f,false);
            model.DrawControlPanel(ui);
        }
        bool WorkModal=>OnShift && (!Working||shift.incident!=""&&!TeamGuest||shift.duty==Duty.Count);
    }
}
