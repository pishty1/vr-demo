using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FirstShift
{
    [Serializable] public sealed class SkillResult {
        public string skill;
        public int firstTry,decisions,corrections,recovered;
    }
    [Serializable] public sealed class MissedDecision {
        public string skill,state;
        public int sequence;
        public WarehouseShift Retry()=>JsonUtility.FromJson<WarehouseShift>(state);
    }

    public sealed partial class WarehouseShift
    {
        public List<MissedDecision> missed=new();
        public bool rehearsal;
        static string Skill(string task)=>task switch {
            "Unload"=>"Delivery matching",
            "Receive"=>"Inspection",
            "PutAway"=>"Putaway",
            "Pick"=>"Order picking",
            "Weigh" or "Pack"=>"Weighing and packing",
            "Print" or "Load"=>"Labelling and loading",
            "Collect" or "Deliver"=>"Dispatch",
            "Palletize" or "Release"=>"Vehicle loading",
            "Radio / route"=>"Route planning",
            _ when task.StartsWith("Stock check")=>"Counting",
            _ when task.StartsWith("Radio /")=>"Radio decisions",
            _=>null
        };
        public SkillResult[] Results(){
            if(rehearsal||mode==ShiftMode.Free)return Array.Empty<SkillResult>();
            var rows=new Dictionary<string,SkillResult>();
            // A radio interruption can be resolved in the middle of a stock retry.
            var pending=new HashSet<(string,string)>();
            foreach(var e in events){
                string skill=Skill(e.task);
                if(skill==null)continue;
                if(!rows.TryGetValue(skill,out var row))rows.Add(skill,row=new SkillResult{skill=skill});
                var key=(e.order,e.task);
                if(!pending.Contains(key))row.decisions++;
                if(!e.accepted){
                    row.corrections++;pending.Add(key);
                }else if(pending.Remove(key))row.recovered++;
                else row.firstTry++;
            }
            return rows.Values.OrderByDescending(r=>r.corrections).ThenBy(r=>r.skill,StringComparer.Ordinal).ToArray();
        }
        void Remember(ShiftEvent entry){
            if(mode==ShiftMode.Team||mode==ShiftMode.Free||rehearsal)return;
            string skill=Skill(entry.task);
            missed??=new();
            // Keep just one example per skill. Never nest history or other saved examples.
            if(skill==null||missed.Any(m=>m.skill==skill))return;
            var copy=SharedCopy();
            copy.missed=new();copy.rehearsal=true;copy.correct=copy.errors=0;
            copy.feedback="Practice only   /   Repeat this decision";
            missed.Add(new MissedDecision{skill=skill,sequence=entry.sequence,state=JsonUtility.ToJson(copy)});
        }
        public string RadioCorrection=>incident switch {
            "route"=>"The rear aisle is closed. Report it and divert.",
            "scanner"=>"No confirmation yet. Use a spare scanner.",
            "missing"=>"A similar code is a different item. Request stock.",
            "priority"=>"The urgent order can still go first. Swap orders.",
            "belt"=>"The parcel is still on the belt. Request service.",
            "dock"=>"The old label points to the wrong door. Relabel.",
            _=>"Check the message and try again."
        };
        string WrongStep=>duty switch {
            Duty.Receive=>"Inspect the seam. Choose Accept or Hold.",
            Duty.PutAway=>"Store "+Incoming.code+" in its matching bin first.",
            Duty.Pick=>"Finish picking first. Still needed "+Remaining,
            Duty.Weigh=>"Select Weigh before choosing the carton.",
            Duty.Pack=>"Choose a carton for "+Weight+" g before printing.",
            Duty.Print=>"Attach the shipping label before sending.",
            Duty.Load=>"Label attached. Select Send at the conveyor.",
            Duty.Collect=>"Collect the parcel at the conveyor exit first.",
            _=>"Press A or X to hear your task."
        };
    }

    public sealed partial class WarehouseTrainer
    {
        WarehouseShift reviewedShift;
        SkillResult[] reviewRows;
        int reviewPage;
        string retryResult;
        bool Reviewing=>screen=="skillReview";
        void SkillPanel(){
            var row=reviewRows[reviewPage];
            var sample=shift.missed?.FirstOrDefault(m=>m.skill==row.skill);
            var e=sample==null?null:shift.events.Find(a=>a.sequence==sample.sequence);
            void Line(string s,float y,float size,Color color)=>FitDispatchText(Text(s,-.54f,y,size,color),1.08f,size);
            Line(row.skill+"    "+(reviewPage+1)+" / "+reviewRows.Length,.24f,.046f,BayModel.Ivory);
            Line(row.firstTry+" / "+row.decisions+" right first time    ·    "+row.recovered+" corrected",.15f,.032f,BayModel.Gold);
            if(e!=null){
                string choice=e.task.StartsWith("Radio /")?shift.ResponseLabel(e.action):e.action;
                Line(retryResult??("You chose "+choice+"   /   "+e.order),.071f,.03f,BayModel.Ivory);
                var advice=Wrap(e.message,55).Split('\n');
                for(int line=0;line<advice.Length&&line<2;line++)
                    Line(advice[line],.012f-line*.042f,.031f,BayModel.Ivory);
                Button("repeatDecision","Practise this decision   /   Unscored",0,-.123f,1.07f,.09f,true);
            }else{
                Line(row.corrections==0?"Every decision was right on the first try.":"Review corrections in the instructor report.",.038f,.031f,BayModel.Ivory);
            }
            Button("previousSkill","Previous",-.37f,-.263f,.32f,.09f,false);
            Button("nextSkill","Next",0,-.263f,.32f,.09f,false);
            Button("finishReview","Summary",.37f,-.263f,.32f,.09f,false);
            model.DrawControlPanel(ui);
        }
        bool ReviewAction(string key){
            if(screen=="workDone"&&team==null&&key=="skills"){
                reviewRows=shift.Results();reviewPage=0;retryResult=null;Show("skillReview");return true;
            }
            if(shift?.rehearsal==true&&key=="returnReview"){EndRetry(false);return true;}
            if(!Reviewing)return false;
            if(key=="finishReview"){Show("workDone");return true;}
            if(key=="repeatDecision"){
                var m=shift.missed.First(a=>a.skill==reviewRows[reviewPage].skill);
                reviewedShift=shift;shift=m.Retry();shift.id=Guid.NewGuid().ToString("N");
                LaunchWork(shift.mode,true);return true;
            }
            if(key=="nextSkill"||key=="previousSkill"){
                retryResult=null;
                reviewPage=(reviewPage+reviewRows.Length+(key=="nextSkill"?1:-1))%reviewRows.Length;
                Show("skillReview");
            }
            return true;
        }
        void EndRetry(bool ok){
            retryResult=ok?"Practice complete   /   Original score unchanged":"Practice stopped   /   Original score unchanged";
            shift=reviewedShift;reviewedShift=null;
            RequireCenteredSticks();Show("skillReview");
        }
    }
}
