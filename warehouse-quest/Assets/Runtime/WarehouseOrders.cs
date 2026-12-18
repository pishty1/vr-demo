using System.Linq;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        string reportLocation,reportObservation;
        int observationVisit=1;
        bool TicketReady=>BenchShift.ValidLocation(reportLocation)&&BenchShift.ValidObservation(reportObservation);
        bool PracticeReportReceived=>screen=="feedback" && Record.data.phase=="practice" && Mode=="file_ticket" && Record.Last.correct;
        const string FirstDispatchOrder="Pick tote B-17 from shelf B.";

        bool ShowDelivery(string panel){
            if(panel=="walk"){
                var answer=Record.Assessment().ElementAt(reviewIndex);
                if(!string.IsNullOrEmpty(answer.condition))return answer.condition=="blocked";
                return answer.task=="D2"||answer.task=="D3"&&!Record.PairedAssessment;
            }
            if(Record.data==null||Record.data.index==0)return false;
            if(panel!="task"&&panel!="feedback"&&panel!="menu"&&panel!="pause"&&panel!="credits")return false;
            return Record.RouteTrial?Record.Condition=="blocked":!Record.ReportTask;
        }
        static string DecisionLabel(Attempt answer){
            if(string.IsNullOrEmpty(answer.condition))return answer.label;
            string location=answer.condition=="clear"?"Clear walkway":"Blocked walkway";
            return location+" · "+answer.label;
        }
        static string FirstActionNote(Attempt answer){
            if(string.IsNullOrEmpty(answer.firstResponse.action))return "No first response recorded.";
            return answer.firstResponse.hinted?"First action followed a hint.":"First action came before any hint.";
        }
        void WorkOrderCard(){
            ui.position=anchorEye+heading*new Vector3(-.55f,.12f,1.37f);ui.rotation=Look(ui.position-anchorEye);
            Box(ui,Vector3.zero,new(.88f,.34f,.016f),BayModel.Slate);
            Text("DISPATCH   /   VISIT "+Record.data.index+" OF 2",-.407f,.132f,.023f,BayModel.Gold);
            Button("sayAgain","REPLAY",.164f,.13f,.153f,.05f,false);Button("menu","HELP",.338f,.13f,.135f,.05f,false);
            Text("Inspect the walkway",-.407f,.061f,.038f,BayModel.Ivory);
            Text(radio.Caption(Cue()),-.407f,.006f,.024f,BayModel.Ivory);
            tip=Text("",-.407f,-.039f,.024f,BayModel.Gold);Tip("Choose Continue or Wait here.");
            Button("inspect",viewpointId==Record.Current.spawn_anchor_id?"SIDE VIEW":"RETURN",-.292f,-.107f,.225f,.072f,false);
            Button("continueRoute","CONTINUE",-.004f,-.107f,.253f,.072f,false);
            Button("waitRoute","WAIT HERE",.283f,-.107f,.245f,.072f,false);
        }
        void ChooseRoute(string action){
            if(screen!="task"||!Record.ChooseRoute(action))return;
            if(action=="wait"){pendingSpot=null;Show("task");}
            else EnterRecord();
        }
        void CollectionCard(){
            ui.position=anchorEye+heading*new Vector3(-.31f,.14f,.82f);ui.rotation=Look(ui.position-anchorEye);ui.localScale=Vector3.one*.73f;
            Box(ui,Vector3.zero,new(.68f,.265f,.016f),BayModel.Slate);
            Text("DISPATCH   /   BENCH B",-.31f,.093f,.024f,BayModel.Gold);
            Button("pause","PAUSE",.065f,.09f,.145f,.05f,false);
            Button("sayAgain","REPLAY",.235f,.09f,.15f,.05f,false);
            Text(radio.Caption(Cue()),-.31f,.015f,.033f,BayModel.Ivory);
            Text("Grip the tote or point at it and pull the trigger.",-.31f,-.068f,.023f,BayModel.Gold);
            Button("restartTask","RESTART",.15f,-.103f,.22f,.041f,false);
        }
        void PickUpTote(){
            if(screen!="collect"||!Record.CollectTote())return;
            radio.Effect("rubber",packing.tote.position);Show("feedback");
        }
        string ReportStepTitle()=>reportLocation==null?"Name the walkway":reportObservation==null?"Describe what you saw":owner>=0?"File the ticket":"Pick up the ticket";

        void ReportCard(){
            ui.SetPositionAndRotation(anchorEye+heading*new Vector3(0,.115f,.56f),heading);
            ui.localScale=Vector3.one*.49f;
            Box(ui,Vector3.zero,new(1.15f,.565f,.016f),BayModel.Slate);
            Text("SHIFT HANDOVER",-.535f,.238f,.027f,BayModel.Gold);
            Button("stations","STATIONS",.045f,.236f,.202f,.054f,false);
            Button("sayAgain","REPLAY",.266f,.236f,.175f,.054f,false);Button("menu","HELP",.462f,.236f,.14f,.054f,false);
            Text(Wrap(radio.Caption(Cue()),65),-.535f,.165f,.026f,BayModel.Ivory);
            stepHeading=Text(ReportStepTitle(),-.535f,.061f,.040f,BayModel.Ivory);
            if(reportLocation==null){
                Button("locA","Bench A walkway",-.26f,-.041f,.49f,.071f,false);
                Button("locB","Bench B walkway",.26f,-.041f,.49f,.071f,false);
            }else{
                Button("editReport","EDIT REPORT",.345f,.062f,.28f,.054f,false);
                if(reportObservation==null){
                    Button("sawCarton","Loose carton",-.353f,-.041f,.306f,.071f,false);
                    Button("sawClear","Walkway clear",0,-.041f,.33f,.071f,false);
                    Button("sawPallet","Pallet across route",.35f,-.041f,.33f,.071f,false);
                }else{
                    Text(BenchShift.Location(reportLocation)+"  ·  "+BenchShift.Observation(reportObservation),-.535f,-.042f,.030f,BayModel.Ivory);
                }
            }
            tip=Text("",-.535f,-.165f,.029f,BayModel.Gold);
            Tip(TicketReady?"Squeeze the side grip to pick up the ticket.":reportLocation==null?"Select the walkway you are reporting.":"Select the observation for this walkway.");
        }
        void ReportField(string location,string observation){
            if(screen!="task"||!Record.ReportTask||station==null)return;
            if(reportLocation==null && BenchShift.ValidLocation(location))reportLocation=location;
            else if(reportLocation!=null && reportObservation==null && BenchShift.ValidObservation(observation))reportObservation=observation;
            else return;
            Show("task");
        }
    }
}
