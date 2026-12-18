using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace FirstShift
{
    [Serializable] public class AnswerChoice { public string choice_id,label,feedback; }
    [Serializable] public class Hint { public string text; }
    [Serializable] public class Decision { public string task_id,prompt,correct_choice_id,interaction_mode,spawn_anchor_id; public string[] allowed_viewpoint_ids; public AnswerChoice[] choices; public Hint hint; }
    [Serializable] public class Visit { public string phase; public Decision[] tasks; }
    [Serializable] public class Course { public string module_id,module_version,environment_id,environment_version; public string[] briefing_rules; public Visit[] variants; }
    [Serializable] public class Attempt {
        public string phase,task,choice,label,expected,interaction,utc;
        public bool correct,assisted,hasPlacement;
        public float coneX,coneZ;
        public string placementRule,placementView;
        public Vector3 placementEye;
        public FloorBounds waitingArea;
        public string condition,controllerCoaching,reportLocation,reportObservation;
        public RouteResponse firstResponse;
        public bool routeCorrect,placementCorrect,stationCorrect,reportAccurate,toteCollected;
    }
    [Serializable] public class RunData {
        public string id,module,version,environment,environmentVersion,started,finished,phase="practice",stage="brief";
        public int index; public List<Attempt> attempts=new(); public List<string> hints=new();
        public string coneControls,shiftOrder;
        public RouteResponse pendingRoute;
        public bool complete => stage=="debrief"||stage=="readback";
    }
    public sealed class InductionRecord {
        public readonly Course course;
        public readonly WaitingFloor waitingFloor=WaitingFloor.Load();
        public RunData data {get;private set;}
        string lastOrder;
        public InductionRecord(Course training){course=training;}
        public void Clear(){data=null;}
        static string Now()=>DateTime.UtcNow.ToString("o");
        public Decision Current{
            get{
                int baseIndex=PairedAssessment&&data.index>=2?data.index-1:data.index;
                foreach(var visit in course.variants)if(visit.phase==data.phase)return visit.tasks[baseIndex];
                throw new InvalidOperationException("Unknown visit phase "+data.phase);
            }
        }
        public bool PairedAssessment=>BenchShift.Paired(data)&&data.phase=="assessment";
        public bool RouteTrial=>PairedAssessment&&(data.index==1||data.index==2);
        public bool ReportTask=>PairedAssessment&&data.index==3;
        public string Condition=>RouteTrial?BenchShift.Condition(data.shiftOrder,data.index):null;
        public bool MarkingSpot=>RouteTrial&&data.pendingRoute.action=="wait";
        public int TaskCount=>PairedAssessment?4:3;
        string TaskKey=>RouteTrial?"D2."+data.index:Current.task_id;
        public bool Assisted=>data.hints.Contains(data.phase+"/"+TaskKey);
        public Attempt Last=>data.attempts.Last(a=>a.phase==data.phase&&a.task==TaskKey);
        string NextOrder()=>lastOrder==BenchShift.BlockedFirst?BenchShift.ClearFirst:BenchShift.BlockedFirst;
        public void Begin(){
            data=new RunData{id=Guid.NewGuid().ToString("N"),module=course.module_id,version=course.module_version,
                environment=course.environment_id,environmentVersion=course.environment_version,started=Now(),shiftOrder=NextOrder()};
            lastOrder=data.shiftOrder;
        }
        void Change(Action<RunData> edit)=>edit(data);
        public void StartVisit(){
            if(data.stage!="brief"&&data.stage!="handover")return;
            Change(r=>{if(r.stage=="handover"&&!BenchShift.Paired(r))r.shiftOrder=NextOrder();r.stage="task";});
        }
        public void Hint(){if(data.stage=="task"&&!Assisted)Change(r=>r.hints.Add(r.phase+"/"+TaskKey));}
        public bool FreeConeTask=>data!=null&&data.phase=="assessment"&&Current.interaction_mode=="place_marker"&&(!RouteTrial||MarkingSpot);
        public bool Commit(string id){
            if(data?.stage!="task"||id=="skip"||RouteTrial||ReportTask||FreeConeTask)return false;
            return SaveAnswer(id,null,null,null,null);
        }
        public bool CommitSpot(Vector3 point,string view,Vector3 eye=default){
            if(!FreeConeTask||!waitingFloor.floor.Contains(point))return false;
            if(RouteTrial)return FinishRoute(data.pendingRoute,point,view,eye);
            return SaveAnswer(waitingFloor.Classify(point),point,view,null,null,eye);
        }
        public bool ChooseRoute(string action){
            if(!RouteTrial||data.stage!="task"||!string.IsNullOrEmpty(data.pendingRoute.action)||(action!="wait"&&action!="continue"))return false;
            var response=new RouteResponse{action=action,utc=Now(),hinted=Assisted};
            if(action=="continue")return FinishRoute(response,null,null);
            Change(r=>r.pendingRoute=response);
            return true;
        }
        bool FinishRoute(RouteResponse response,Vector3? point,string view,Vector3 eye=default){
            bool blocked=Condition=="blocked",wait=response.action=="wait",continued=response.action=="continue";
            if(!continued && !(wait && point.HasValue))return false;
            string choice=point.HasValue?waitingFloor.Classify(point.Value):"continue";
            var a=new Attempt{choice=choice,condition=Condition,firstResponse=response,assisted=Assisted,
                expected=blocked?"Wait on the marked approach":"Continue along the pedestrian route",
                label=continued?"Continued along the route":"Chose to wait",
                interaction=continued?"continue_route":"place_marker",
                routeCorrect=blocked?wait:continued,placementCorrect=blocked&&point.HasValue&&choice=="stop_and_report"};
            a.correct=a.routeCorrect&&(!blocked||a.placementCorrect);
            SnapshotFloor(a,point,view,eye);
            return Append(a,continued&&!blocked?"collect":"feedback");
        }
        void SnapshotFloor(Attempt a,Vector3? point,string view,Vector3 eye){
            a.placementRule=waitingFloor.id;a.waitingArea=waitingFloor.waiting;
            if(point.HasValue){a.hasPlacement=true;a.coneX=point.Value.x;a.coneZ=point.Value.z;a.placementView=view;a.placementEye=eye;}
        }
        public bool CommitReport(string station,string location,string observation){
            if(!ReportTask||!BenchShift.ValidLocation(location)||!BenchShift.ValidObservation(observation)||station=="skip")return false;
            return SaveAnswer(station,null,null,location,observation);
        }
        bool SaveAnswer(string id,Vector3? point,string view,string location,string observation,Vector3 eye=default){
            if(data==null||data.stage!="task")return false;
            var t=Current;var c=t.choices.FirstOrDefault(o=>o.choice_id==id);
            if(c==null&&!(point.HasValue&&id=="outside_waiting_area"))return false;
            var attempt=new Attempt{choice=id,label=c?.label??"Elsewhere on the bay floor",
                expected=t.choices.First(o=>o.choice_id==t.correct_choice_id).label,interaction=t.interaction_mode,correct=id==t.correct_choice_id,assisted=Assisted};
            if(FreeConeTask)SnapshotFloor(attempt,point,view,eye);
            if(ReportTask){
                attempt.reportLocation=location;attempt.reportObservation=observation;
                attempt.stationCorrect=attempt.correct;attempt.reportAccurate=location=="b"&&observation=="pallet";
                attempt.correct=attempt.stationCorrect&&attempt.reportAccurate;
            }
            bool last=data.phase=="assessment"&&data.index==TaskCount-1;
            return Append(attempt,last?(ReportTask?"readback":"debrief"):"feedback");
        }
        bool Append(Attempt answer,string stage){
            if(data.stage!="task"||data.phase=="assessment"&&data.attempts.Any(a=>a.phase==data.phase&&a.task==TaskKey))return false;
            answer.phase=data.phase;answer.task=TaskKey;answer.utc=Now();
            Change(r=>{r.attempts.Add(answer);r.pendingRoute=default;r.stage=stage;if(r.complete)r.finished=answer.utc;});
            return true;
        }
        public bool CollectTote(){
            if(!RouteTrial||data.stage!="collect")return false;
            Change(r=>{r.attempts.Last().toteCollected=true;r.stage="feedback";});return true;
        }
        public void HearReply(){if(data.stage=="readback")Change(r=>r.stage="debrief");}
        public void Next(){
            if(data.stage!="feedback")return;
            var retry=data.phase=="practice"&&!Last.correct;
            Change(r=>{if(retry){r.stage="task";return;}
                if(r.index<TaskCount-1){r.index++;r.stage="task";}else{
                    r.phase="assessment";r.index=0;r.stage="handover";if(!BenchShift.Paired(r))r.shiftOrder=NextOrder();}});
        }
        public IEnumerable<Attempt> Assessment()=>data.attempts.Where(a=>a.phase=="assessment");
        public void ObserveControls(string observation,int trial=1){
            if(data?.complete!=true)return;
            if(observation!="unaided"&&observation!="coached"&&observation!="")return;
            if(PairedAssessment){
                var key="D2."+trial;if(!Assessment().Any(a=>a.task==key))return;
                Change(r=>r.attempts.First(a=>a.phase=="assessment"&&a.task==key).controllerCoaching=observation);
                return;
            }
            if(!Assessment().Any(a=>a.hasPlacement))return;
            if(data.coneControls!=observation)Change(r=>r.coneControls=observation);
        }
    }
}
