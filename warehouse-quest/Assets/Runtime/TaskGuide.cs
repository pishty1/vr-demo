using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        Transform radioControls;
        string[] taskLines;
        TextMesh replayTaskLabel;
        string ReplayLabel=>radio.SoundOn?"Replay task":"Sound is off";
        internal static string[] TaskLines(WarehouseShift job,bool shared,bool waiting){
            if(waiting)return new[]{"wait"};
            if(job.incident!="")return new[]{"incident-"+job.incident};
            if(job.duty==Duty.Pick&&!job.openBasket){
                var lines=new List<string>();
                foreach(var code in WarehouseShift.Codes){
                    int n=job.Needed(code);
                    if(n>0)lines.Add("pick-"+code+"-"+n);
                }
                lines.Add(shared?"pick-team":"pick");
                return lines.ToArray();
            }
            string key=job.duty switch {
                Duty.Receive=>"receive-"+job.Incoming.code,
                Duty.PutAway=>(shared?"put-team-":"put-")+job.Incoming.code,
                Duty.Count=>"count-"+job.AuditCode,
                Duty.Pick=>"basket",
                Duty.Deliver=>(job.routeClosed?"detour-":"door-")+job.Order.door,
                Duty.Print or Duty.Load or Duty.Palletize when shared=>job.duty.ToString().ToLowerInvariant()+"-team",
                _=>job.duty.ToString().ToLowerInvariant()
            };
            return new[]{key};
        }

        void TaskGuide(){
            taskLines=TaskLines(shift,team!=null,AwaitTeam);
            string step=shift.mission>0&&!shift.rehearsal?shift.MissionStep:shift.Order.number;
            Text("CURRENT TASK    /    "+step,-.55f,.325f,.029f,BayModel.Gold);
            Button("sound",SoundLabel,.438f,.32f,.22f,.06f,false);
            string title=AwaitTeam?Assignment:shift.incident!=""?"Radio call":Objective;
            FitDispatchText(Text(title,-.55f,.222f,.052f,BayModel.Ivory),1.09f,.055f);
            string copy=string.Join(" ",taskLines.Select(radio.TaskCaption));
            var body=Wrap(copy,50).Split('\n');
            for(int i=0;i<body.Length;i++)
                FitDispatchText(Text(body[i],-.55f,.125f-i*.057f,.034f,BayModel.Ivory),1.1f,.036f);
            Button("continueWork","Resume shift",-.275f,-.163f,.52f,.092f,true);
            replayTaskLabel=Button("replayTask",ReplayLabel,.275f,-.163f,.52f,.092f,false).GetComponentInChildren<TextMesh>();
            if(shift.rehearsal)Button("returnReview","Back to review",0,-.282f,1.07f,.089f,false);
            else Button("reception",team==null?"Return to reception":"Leave shared shift",0,-.282f,1.07f,.089f,false);
            model.DrawControlPanel(ui);
        }

        string TaskStepTitle(){
            if(Mode=="route_gate")return "Choose a gate to "+Bench;
            if(Mode=="file_ticket"){
                if(station==null)return "Choose a reporting station";
                if(Record.ReportTask)return ReportStepTitle();
                return owner<0?"Pick up the ticket":"File the ticket";
            }
            if(Record.RouteTrial && !Record.MarkingSpot)return "Inspect the walkway";
            if(owner>=0)return "Place the cone";
            return pendingSpot.HasValue?"Confirm your spot":"Pick up the cone";
        }

    }
}
