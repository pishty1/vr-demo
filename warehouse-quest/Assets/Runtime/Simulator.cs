using System;
using System.Linq;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        internal WarehouseShift shift;
        bool Working=>screen=="work";
        bool OnShift=>Reviewing||Working||screen=="workPause"||screen=="workDone"||screen=="workStopped";
        string Objective=>shift.duty switch {
            Duty.Unload=>"Receiving bay   ·   Load "+(shift.index+1)+" / "+shift.orders.Count,
            Duty.Count=>"Count "+shift.AuditCode,
            Duty.Receive=>"Inspect "+shift.Incoming.code,
            Duty.PutAway=>"Store "+shift.Incoming.code,
            Duty.Pick when shift.openBasket=>"Pick any packs   "+shift.Order.products.Count+" / 5",
            Duty.Pick=>shift.Remaining,
            Duty.Weigh=>"Weigh the order",
            Duty.Pack=>shift.Weight+" g · Select carton",
            Duty.Print=>"Print the label",
            Duty.Load=>"Send to conveyor",
            Duty.Transit=>"Parcel in transit",
            Duty.Collect=>"Collect parcel",
            Duty.Palletize=>"Match the pallet",
            Duty.Release=>"Dispatch "+shift.Order.number,
            Duty.Deliver when shift.routeClosed=>"Front aisle to Door "+shift.Order.door,
            Duty.Deliver=>"Deliver to Door "+shift.Order.door,
            _=>"Shift complete"
        };
        string Instruction=>shift.duty switch {
            Duty.Unload=>"At the bay beside Packing, select the ID on the lorry doors. Then go to Goods In.",
            Duty.Count=>"Read the bin quantity at Stock Control.",
            Duty.Receive=>"At Goods In, hold split cartons. Accept intact ones.",
            Duty.PutAway=>team!=null?"Scan the matching bin.":"Scan the matching bin or grip the carton and release on the bin.",
            Duty.Pick when shift.openBasket=>"Grip packs to move between bin and cart. Weigh to finish. B / Y switches stations.",
            Duty.Pick=>team!=null?"Scan a blue bin for each unit.":"Scan a bin or grip a pack and release over the cart.",
            Duty.Weigh=>"Select Weigh at Pack & Weigh.",
            Duty.Pack=>"Small up to 1000 g. Large above 1000 g.",
            Duty.Print=>team!=null?"Select Print label.":"Grip the label and release on the carton, or select Print label.",
            Duty.Load=>team!=null?"Select Send.":"Select Send or grip the parcel and release on Send.",
            Duty.Transit or Duty.Collect=>"Follow the conveyor to the far end and select Collect.",
            Duty.Palletize=>team!=null?"Select the pallet ID printed on the parcel.":"Grip the parcel and release on its pallet, or select the matching pallet.",
            Duty.Release=>"Check the loaded parcel and select Dispatch load.",
            Duty.Deliver when shift.routeClosed=>"Return along the belt to Packing. Pass Goods In and turn down the walkway to Door "+shift.Order.door+".",
            Duty.Deliver=>"Take the parcel to Dispatch and select Hand over at Door "+shift.Order.door+".",
            _=>"Review your shift."
        };
        void LaunchWork(ShiftMode mode,bool resume=false,Job job=Job.Operative,Duty practice=Duty.Pick,int mission=0){
            if(mode!=ShiftMode.Team)EndLink();
            if(!resume){
                int count=mode==ShiftMode.Day?2:mode==ShiftMode.Extended?3:mode==ShiftMode.Full||mode==ShiftMode.Team?3:mode==ShiftMode.Career?career.OrderCount:mode==ShiftMode.Scenario||job==Job.Supervisor?2:1;
                shift=mode==ShiftMode.Free?WarehouseShift.Practice(Guid.NewGuid().GetHashCode(),practice):WarehouseShift.Create(mode==ShiftMode.Assessment?2546:Guid.NewGuid().GetHashCode(),mode,count);
                shift.mission=mission;shift.role=job;
                shift.Handoff();
            }
            if(!resume)cart.localPosition=new(11.33f,0,-10.02f);
            RequireCenteredSticks();
            float x=shift.duty switch {
                Duty.Count or Duty.Pick or Duty.PutAway=>10.25f,
                Duty.Pack or Duty.Print or Duty.Weigh or Duty.Load=>13.3f,
                Duty.Transit or Duty.Collect=>15f,_=>8f
            };
            if(TeamGuest)x=team.local switch {Station.Picking=>10.25f,Station.Packing=>13.26f,_=>16.7f};
            Move(new Vector3(x,1.65f,-11.14f),new Vector3(x,1.65f,-13));
            if(shift.duty==Duty.Unload)Move(new(18.15f,1.65f,-10.55f),new(21,1.65f,-10.55f));
            if(shift.Loading||shift.rehearsal&&shift.duty==Duty.Deliver){
                float doorX=shift.Order.door=="01"?-3.5f:3.5f;
                Move(new(doorX,1.65f,-17.9f),new(doorX,1.65f,-19.4f));
            }
            if((resume||mode==ShiftMode.Free)&&(shift.duty==Duty.Collect||!shift.rehearsal&&shift.duty==Duty.Deliver))Move(new(16.65f,1.65f,-16.4f),new(15,1.65f,-18));
            Show("work");TraceWork(true);PublishDemo();
        }
        void WorkPanel(bool readTask=false){
            workToken=Guid.NewGuid().ToString("N");
            StageAt(shift.seconds);RefreshYard(true);LocateDecisions();SaveCareer();SaveMission();
            RefreshLoading();
            if(Working){
                var item=shift.Incoming;
                arrival.gameObject.SetActive(item!=null);
                if(item!=null){
                    SetWorkText(inboundCode,item.code,.39f,.092f);
                    damage.gameObject.SetActive(item.damaged);
                }
                RefreshGoods();
                SetWorkText(scaleReadout,(shift.duty==Duty.Pack||shift.duty==Duty.Print||shift.duty==Duty.Load)?shift.Weight+" g":"0 g",.65f,.068f);
                packedBox.gameObject.SetActive(shift.duty==Duty.Print||shift.duty==Duty.Load);
                labelStrip.gameObject.SetActive(shift.duty==Duty.Print&&team==null);
                SetWorkText(stripText,"Door "+shift.Order.door,.37f,.065f);
                printed.gameObject.SetActive(shift.duty==Duty.Load);
                SetWorkText(parcelLabel,"Door "+shift.Order.door,.39f,.08f);
                beltBox.gameObject.SetActive(shift.duty==Duty.Transit||shift.duty==Duty.Collect);
                simActions["collect"].gameObject.SetActive(shift.duty==Duty.Collect);
                BeltPosition();
                bool doors=shift.duty==Duty.Deliver;
                foreach(var d in new[]{"01","02"})simActions[d].gameObject.SetActive(doors);
                foreach(var panel in terminals)SetWorkText(panel,Objective,2.21f,.115f);
                foreach(var panel in statusLines)SetWorkText(panel,shift.feedback==""?(shift.openBasket?"Grip a pack or scan a bin   /   B or Y for stations":"Trigger to scan   /   A or X for task"):shift.feedback,2.20f,.08f);
                if(shift.duty==Duty.Deliver||shift.duty==Duty.Collect){
                    var at=shift.duty==Duty.Collect?new Vector3(15,1.96f,-18.23f):new Vector3(shift.Order.door=="01"?-3.5f:3.5f,1.94f,-19.6f);
                    DispatchInstruction("Shipping order",at,2.24f,shift.Order.number,Objective);
                    if(doors&&Guided&&!shift.routeClosed)
                        DispatchInstruction("Rear aisle direction",new(16.65f,1.88f,-20.91f),2.32f,
                            "DISPATCH   /   Door "+shift.Order.door,"Turn right past the racks");
                    if(doors && shift.feedback.StartsWith("Check the label",StringComparison.Ordinal)){
                        at.x=-at.x;DispatchInstruction("Door correction",at,2.24f,"Check the label",Objective);
                    }
                }
                if(shift.mission>0&&!shift.rehearsal){
                    string hint=shift.events.Count>0&&!shift.events.Last().accepted?shift.feedback:shift.duty switch {
                        Duty.Receive=>"Intact: Accept    /    Split seam: Hold",
                        Duty.PutAway=>"Match the code at Stock Control",
                        Duty.Pick=>"Scan each requested bin",
                        Duty.Weigh=>"Select Weigh at Pack & Weigh",
                        Duty.Print=>"Use the printer beside the scale",
                        Duty.Load=>"Select Send on the conveyor",
                        Duty.Transit or Duty.Collect=>"Follow the rollers to Collect",
                        Duty.Unload=>"Match the lorry ID at Bay 03",
                        _=>Instruction
                    };
                    foreach(var panel in statusLines)SetWorkText(panel,hint,2.2f,.084f);
                    SetWorkText(missionProgress,"MISSION "+shift.mission+"   /   "+shift.MissionStep,3.24f,.123f);
                }
                TeamPanel();
                if(shift.incident!=""&&!TeamGuest)WorkRadio();
                else if(shift.duty==Duty.Count)CountPanel();
                return;
            }
            foreach(var door in new[]{"01","02"})simActions[door].gameObject.SetActive(false);
            TeamPanel();FollowTools();
            var face=LevelHeadHeading();
            ui.SetPositionAndRotation(head.position+face*new Vector3(0,-.075f,1.12f),face);
            Box(ui,Vector3.zero,new(1.21f,.78f,.024f),BayModel.Slate);
            if(screen=="workPause"&&(readTask||shift.mode!=ShiftMode.Free)){TaskGuide();return;}
            Text("WAREHOUSE SIMULATOR    /    "+(shift.rehearsal?"UNSCORED PRACTICE":(shift.ShiftLabel+"   /   "+shift.role).ToUpperInvariant()),-.55f,.33f,.028f,BayModel.Gold);
            if(Reviewing){SkillPanel();return;}
            if(screen=="workStopped"){
                Text("Instructor ended this shift",-.55f,.22f,.047f,BayModel.Ivory);
                Text(shift.Delivered+" / "+shift.orders.Count+" delivered   ·   Incomplete",-.55f,.104f,.034f,BayModel.Gold);
                Text(shift.mode==ShiftMode.Career?(careerReadOnly?"Career save unavailable":"Career progress saved"):"No completion award",-.55f,.012f,.03f,BayModel.Ivory);
                Button("reception","Return to reception",0,-.24f,1.05f,.09f,true);
                model.DrawControlPanel(ui);return;
            }
            if(shift.mode==ShiftMode.Free){PracticePanel();return;}
            Text(shift.Done?(shift.mission==0?"Shift complete":missions.Finished?"All missions complete":"Mission "+shift.mission+" complete"):"Shift paused",-.55f,.247f,.054f,BayModel.Ivory);
            string line=shift.Delivered+" / "+shift.orders.Count+" orders   ·   "+shift.inspected+" inspected   ·   "+shift.quarantined+" held";
            Text(line,-.55f,.148f,.031f,BayModel.Ivory);
            if(shift.Done){
                Text(shift.mode==ShiftMode.Free?"Practice complete":shift.correct+" correct actions   ·   "+shift.errors+(shift.errors==1?" correction":" corrections"),-.55f,.06f,.034f,BayModel.Gold);
                string result=shift.mode==ShiftMode.Career?(careerReadOnly?"Save failed":career.Grade+"   ·   +"+shift.Points+" XP   ·   "+career.xp+" total"):
                    "Elapsed   "+TimeSpan.FromSeconds(shift.seconds).ToString(@"mm\:ss");
                if(shift.mode!=ShiftMode.Free)result+="   ·   "+shift.Stars+" / 3 stars";
                FitDispatchText(Text(result,-.55f,-.02f,.031f,BayModel.Ivory),1.1f,.033f);
                if(shift.mission==1&&!shift.rehearsal)
                    Text("First order shipped!   Next up: two deliveries at Bay 03.",-.55f,-.083f,.03f,BayModel.Ivory);
                if(team==null){
                    bool next=shift.mission>0&&!missions.Finished;
                    Button(next?"mission":"skills",next?"Next mission":"Skill review",-.27f,-.165f,.51f,.09f,true);
                    Button(next?"skills":shift.mission>0?"mission":"moreWork",next?"Skill review":shift.mission>0?"Replay missions":"Another shift",.27f,-.165f,.51f,.09f,false);
                }
            }
            if(shift.rehearsal)Button("returnReview","Back to review",0,-.284f,1.05f,.09f,false);
            else Button("reception",team==null?"Return to reception":"Leave shared shift",0,-.284f,1.05f,.09f,false);
            model.DrawControlPanel(ui);
        }
        void BeltPosition(){
            beltBox.localPosition=new Vector3(15,1.178f,Mathf.Lerp(-13.1f,-17.92f,shift.beltTime/4));
        }
        void TickWork(float delta){
            TickLink();
            if(!Working)return;
            if(TeamGuest){
                if(!AwaitTeam||team.Connected(Time.unscaledTime)){StageAt(shift.seconds);BeltPosition();}
                return;
            }
            if(Time.unscaledTime>=nextWorkPublish){
                nextWorkPublish=Time.unscaledTime+1;
                PublishDemo();
            }
            if(WorkModal)return;
            TickHints(delta);
            var before=shift.duty;
            shift.Advance(delta);StageAt(shift.seconds);RefreshYard(false);TraceWork();
            if(before!=Duty.Transit)return;
            BeltPosition();
            foreach(var roller in rollers)roller.Rotate(Vector3.up,delta*1315,Space.Self);
            if(shift.duty!=before)AdvanceTeam();
        }
        void WorkAction(HitZone zone,int hand)=>WorkAction(zone.id,hand,zone.transform.position);
        void WorkAction(string action,int hand,Vector3 at,string barcode=null){
            if(shift.duty==Duty.Transit)return;
            if(shift.duty==Duty.Unload){
                if(!shift.AtBay)return;
                if(action=="leftLoad"||action=="rightLoad")action=LoadChoice(action=="leftLoad");
            }
            if(AwaitTeam||team?.pending.Length>0){hands[hand].Pulse(.15f,.025f);return;}
            if(TeamGuest){
                team.pending=action;hands[hand].Pulse();TeamPanel();return;
            }
            scannerHand=hand;
            bool ok=shift.Apply(action,barcode);
            hands[hand].Pulse(ok?.32f:.58f,ok?.04f:.12f);
            if(ok)radio.Effect("reader",at);
            AdvanceTeam();
        }
        void AdvanceTeam(){
            if(shift.rehearsal){
                if(shift.events.Last().accepted)EndRetry(true);
                else Show("work");
                return;
            }
            PlaceBarrier();shift.Handoff();
            Show(shift.Done?"workDone":"work");
        }
    }
}
