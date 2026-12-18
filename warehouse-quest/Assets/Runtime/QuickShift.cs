using System;
using UnityEngine;

namespace FirstShift
{
    [Serializable]
    public sealed class DemoVisit
    {
        public DispatchReceipt dispatch;
        public string id = "", gate = "", first = "", started = "", finished = "";
        public bool received, hinted, hintBeforeChoice, placed, inside;
        public float x, z;
    }

    [Serializable]
    public sealed class DemoFeed
    {
        public int schema = 1;
        public ShiftSnapshot work;
        public bool paused, canStartShort, canStartDispatch;
        public string run, stage, courseStep, nextActivityLabel;
        public DemoVisit visitor = new();
        public FloorBounds waiting, vehicle, floor, load;
    }

    public sealed partial class WarehouseTrainer
    {
        [Serializable] class ShortCheckpoint {
            public string stage;
            public DemoVisit visitor;
            public Vector3 eye, draft;
            public float yaw;
            public bool gateRetry, hasDraft;
            public bool Valid=>visitor!=null && Guid.TryParseExact(visitor.id,"N",out _) && (stage switch {
                "demoReceive"=>!visitor.received && string.IsNullOrEmpty(visitor.first),
                "demoGate"=>visitor.received && string.IsNullOrEmpty(visitor.first),
                "demoRoute"=>!string.IsNullOrEmpty(visitor.gate) && string.IsNullOrEmpty(visitor.first),
                "demoSpot"=>visitor.first=="wait",
                "demoResult"=>visitor.first=="continue" || (visitor.first=="wait" && visitor.placed),
                _=>false
            });
        }
        const int ShortControlsLayer=11;
        bool HasShortCheckpoint=>CanPlayShort && progress.shortTask?.Valid==true;
        string savedShortState;
        string demoPublished, pendingCommand;
        public string LiveSnapshot=>demoPublished;
        internal void QueueCommand(string token)=>pendingCommand=token;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaClass supervisor;
#endif
        float nextRemotePoll;
        DemoFeed demo;
        Vector3? demoDraft;
        bool demoHintVisible, demoGuide, demoMovement, demoGateRetry;
        Vector3 shortTaskEye;
        Quaternion shortTaskHeading;
        Vector3 radioPosition;
        Quaternion radioRotation;
        bool IsDemo => screen.StartsWith("demo", StringComparison.Ordinal);
        bool InReceiving=>head.position.x>7.34f && head.position.z>Record.waitingFloor.floor.minZ;
        bool DemoCanMove => screen=="demoReceive" || screen=="demoGate" || screen=="demoRoute" || screen=="demoSpot";

        void InitDemo()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            supervisor=new AndroidJavaClass("studio.firstshift.live.SupervisorProvider");
#endif
            var floor = Record.waitingFloor;
            demo = new DemoFeed {run=Guid.NewGuid().ToString("N"), waiting=floor.waiting,
                vehicle=floor.vehicle, floor=floor.floor, load=floor.besideLoad};
        }

        void PublishDemo()
        {
            demo.paused=pausedBySystem||screen=="coverPause"||screen=="workPause";
            demo.work=WorkSnapshot();
            demo.courseStep=progress.step.ToString();
            demo.nextActivityLabel=SequenceActionLabel;
            bool shortAvailable=screen=="home" && CanPlayShort;
            bool dispatchAvailable=screen=="home" && CanPlayDispatch;
            // A request sent while a step was locked cannot start it after its unlock.
            if((shortAvailable && !demo.canStartShort) || (dispatchAvailable && !demo.canStartDispatch))
                demo.run=Guid.NewGuid().ToString("N");
            demo.canStartShort=shortAvailable;demo.canStartDispatch=dispatchAvailable;
            demo.stage = Covering?"packingCover":OnShift?screen:(IsDemo || IsDispatch) ? screen : AtReceptionMenu ? "ready" : "induction";
            if(IsDemo && CanPlayShort){
                var checkpoint=new ShortCheckpoint{stage=screen,visitor=demo.visitor,eye=shortTaskEye,yaw=shortTaskHeading.eulerAngles.y,
                    gateRetry=demoGateRetry,hasDraft=demoDraft.HasValue,draft=demoDraft.GetValueOrDefault()};
                string state=JsonUtility.ToJson(checkpoint);
                if(state!=savedShortState){
                    SaveCourseProgress(CourseStep.ShortShift,shortTask:checkpoint);
                    savedShortState=state;
                }
            }
            string json = JsonUtility.ToJson(demo);
            if(json==demoPublished)return;
            demoPublished=json;
#if UNITY_ANDROID && !UNITY_EDITOR
            supervisor.CallStatic("publish",json);
#endif
        }

        internal void PollDemoRemote(bool force=false)
        {
            if((!force && Time.unscaledTime<nextRemotePoll) || (!OnShift && (screen!="home" || (!CanPlayShort && !CanPlayDispatch))))return;
            nextRemotePoll=Time.unscaledTime+.45f;
            string token=pendingCommand;
            pendingCommand=null;
#if UNITY_ANDROID && !UNITY_EDITOR
            token??=supervisor.CallStatic<string>("consume");
#endif
            if(OnShift){WorkCommand(token);return;}
            string expected=demo.run+":"+demo.visitor.id;
            if(CanPlayDispatch && token==expected+":dispatch")StartDispatch();
            else if(CanPlayShort && token==expected)StartDemo();
        }

        void StartDemo()
        {
            if(screen!="home" || !CanPlayShort)return;
            var checkpoint=progress.shortTask;
            if(HasShortCheckpoint){
                demo.visitor=checkpoint.visitor;demoGateRetry=checkpoint.gateRetry;
                demoDraft=checkpoint.hasDraft?checkpoint.draft:null;demoGuide=false;demoMovement=false;demoHintVisible=false;
                shortTaskEye=checkpoint.eye;shortTaskHeading=Quaternion.Euler(0,checkpoint.yaw,0);
                Move(shortTaskEye,shortTaskEye+shortTaskHeading*Vector3.forward);
                Show(checkpoint.stage);return;
            }
            rejectedCrate=null;
            demo.visitor=new DemoVisit {id=Guid.NewGuid().ToString("N"),started=DateTime.UtcNow.ToString("o")};
            demoDraft=null;demoGateRetry=false;demoHintVisible=false;demoGuide=false;demoMovement=false;station=null;
            Move("entry");EnterShortTask("demoReceive");
        }

        void EnterShortTask(string next)
        {
            if(next=="demoResult")MoveAreaView();
            shortTaskEye=head.position;shortTaskHeading=LevelHeadHeading();
            demoGuide=false;demoHintVisible=false;demoMovement=false;
            Show(next);
        }

        void RestartShortTask()
        {
            rejectedCrate=null;
            demoDraft=null;demoGateRetry=false;demoHintVisible=false;demoGuide=false;demoMovement=false;
            RequireCenteredSticks();
            Move(shortTaskEye,shortTaskEye+shortTaskHeading*Vector3.forward,viewEyeHeight);
            radio.Select(null);Show(screen);
        }

        void FinishDemo()
        {
            if(screen!="demoResult")return;
            var visitor=demo.visitor;
            if(visitor.finished.Length==0)visitor.finished=DateTime.UtcNow.ToString("o");
            CompleteShortShift();
            demoGuide=false;Move("entry");Show("home");
        }

        string DemoHint() => screen=="demoReceive" ? "Check both digits on the timber crate labels against your order." : screen=="demoGate" ? "Find the pedestrian gate marked Bench B." :
            screen=="demoSpot" ? "Look for the marked approach before the pallet." :
            "Check whether the pallet leaves your marked route clear.";

        void ToggleDemoGuide(){
            RequireCenteredSticks();
            demoGuide=!demoGuide;demoMovement=false;
            if(demoGuide){
                radioRotation=Look(head.forward);
                radioPosition=head.position+radioRotation*new Vector3(-.16f,-.13f,1.13f);
            }
            Show(screen);
        }

        void DemoAction(string id)
        {
            var visitor=demo.visitor;
            if(demoMovement && demoGuide){
                if(id=="demoMovementBack")demoMovement=false;
                else if(id=="useWalking"||id=="useTeleport")SetSmoothWalking(id=="useWalking");
                else if(!SelectTurn(id))return;
                Show(screen);return;
            }
            switch(id) {
                case "restartTask":if(demoGuide)RestartShortTask();return;
                case "pauseShort":if(demoGuide){demoGuide=false;Move("entry");Show("home");}return;
                case "demoMovement":if(demoGuide){demoMovement=true;Show(screen);}return;
                case "sayAgain": radio.Replay();return;
                case "demoHelp":
                    visitor.hinted=true;demoGuide=true;demoHintVisible=true;Show(screen);return;
                case "demoContinue":case "demoWait":
                    if(screen!="demoRoute" || visitor.first.Length!=0)return;
                    visitor.first=id=="demoWait"?"wait":"continue";
                    visitor.hintBeforeChoice=visitor.hinted;demoHintVisible=false;demoGuide=false;
                    EnterShortTask(visitor.first=="wait"?"demoSpot":"demoResult");
                    return;
                case "demoConfirm":
                    if(screen!="demoSpot" || !demoDraft.HasValue)return;
                    var spot=demoDraft.Value;
                    visitor.placed=true;visitor.x=spot.x;visitor.z=spot.z;
                    visitor.inside=demo.waiting.Contains(spot);EnterShortTask("demoResult");return;
                case "finishShort":FinishDemo();return;
            }
        }

        void DemoPanel()
        {
            var v=demo.visitor;
            bool result=screen=="demoResult", gate=screen=="demoGate";
            if(gate)groups["gate"].SetActive(true);
            if(gate || screen=="demoReceive")ShowCrateLabels();
            if(result) {
                walkthrough.WaitingArea(demo.waiting,anchorEye,v.placed?new Vector3(v.x,0,v.z):null);
                if(v.placed)PositionCone(new Vector3(v.x,0,v.z));
            } else if(screen=="demoSpot"&&demoDraft.HasValue)PositionCone(demoDraft.Value);

            if(screen=="demoRoute"){
                // The cone and tote are the choices. Both have labels at the actual props.
                var coneAt=new Vector3(1.73f,0,-1.12f);
                PositionCone(coneAt);
                WorldControl("demoWait","Wait here",coneAt+Vector3.up*.40f,.50f,.13f);
                HitZone.Add(ui,"button","demoWait",coneAt+Vector3.up*.18f,new(.32f,.36f,.32f),9);
                WorldControl("demoContinue","Collect tote",packing.tote.position+new Vector3(0,.38f,-.10f),.54f,.13f);
                packing.toteTarget.SetActive(true);
            } else if(screen=="demoSpot"&&demoDraft.HasValue){
                var at=demoDraft.Value;
                HitZone.Add(ui,"button","demoConfirm",at+Vector3.up*.16f,new(.29f,.32f,.29f),9);
                WorldControl("demoConfirm","Confirm spot",at+Vector3.up*.38f,.43f,.10f);
            } else if(result){
                WorldControl("finishShort","Finish shift",fixtures.trainingLift.TransformPoint(0,1.36f,.86f),1.04f,.24f);
            }
            if(!demoGuide)return;
            // Only the explicitly requested radio card is placed beside the visitor.
            var world=ui;
            var card=new GameObject("Shift radio controls").transform;card.SetParent(world,false);ui=card;radioControls=card;
            ui.SetPositionAndRotation(radioPosition,radioRotation);
            if(demoMovement){DrawMovementSettings(true);model.DrawControlPanel(card);ui=world;return;}
            Box(ui,Vector3.zero,new(1.05f,.57f,.016f),BayModel.Slate);
            Text("SHIFT RADIO     /     B OR Y TO CLOSE",-.48f,.234f,.030f,BayModel.Gold);
            Button("demoMovement","Movement",.342f,.223f,.275f,.068f,false);
            string caption=demoHintVisible&&DemoCanMove?DemoHint():radio.Caption(Cue());
            Text(Wrap(caption,53),-.48f,.14f,.031f,BayModel.Ivory);
            Text(screen=="demoSpot" && demoDraft.HasValue?"Restart task clears the cone so you can place it again.":"Press A or X to replay the radio.",-.48f,-.025f,.026f,BayModel.Ivory);
            Button("sayAgain","Replay radio",-.29f,-.115f,.31f,.069f,false);
            if(DemoCanMove)Button("demoHelp","Hint",.09f,-.115f,.25f,.069f,false);
            if(result)Button("finishShort","Finish shift",.16f,-.115f,.43f,.069f,false);
            Button("restartTask","Restart task",-.21f,-.217f,.54f,.074f,true);
            Button("pauseShort","Pause shift",.30f,-.217f,.35f,.074f,false);
            model.DrawControlPanel(card);
            ui=world;
        }

        void WorldControl(string id,string label,Vector3 at,float width,float height)
        {
            var sign=new GameObject(label).transform;sign.SetParent(ui,false);sign.position=at;
            // Face the approach, as the existing bench and gate signs do.
            model.Shape(PrimitiveType.Cube,"Label",sign,Vector3.zero,new(width,height,.026f),id=="demoContinue"?PackingSign:BayModel.Slate);
            model.Text(sign,label,new(0,0,-.017f),height*.50f,BayModel.Ivory,TextAnchor.MiddleCenter);
            HitZone.Add(sign,"button",id,Vector3.zero,new(width,height,.06f),9);
        }

        void DemoInput(int i,HandPose pose,bool down,bool up,bool menu)
        {
            if(menu){if(demoGuide){if(!demoMovement)radio.Replay();}else {ToggleDemoGuide();radio.Replay();}return;}
            int mask=demoGuide?1<<ShortControlsLayer:(1<<9)|(1<<WaitingFloor.SurfaceLayer);
            if(!demoGuide && screen=="demoGate")mask|=1<<8;
            var hand=hands[i];var ray=pose.aim*Vector3.forward;
            bool hit=Physics.Raycast(pose.origin,ray,out var contact,24,mask);
            var target=hit?contact.collider.GetComponent<HitZone>():null;
            if(demoGuide && (!target || !target.transform.IsChildOf(radioControls)))target=null;
            if(target && ((target.kind=="crate" && (!InReceiving || Vector3.Distance(head.position,target.transform.position)>2.4f)) || (target.kind=="gate" && InReceiving)))target=null;
            Vector3 point=default;
            bool floor=!demoGuide&&screen=="demoSpot"&&hit&&Record.waitingFloor.TryPoint(contact,transform,out point);
            string key=target?target.kind+"/"+target.id:floor?"floor":null;
            hand.Paint(pose,hit?contact.point:pose.origin+ray*1.3f,key!=null,true);
            if(down){hand.pressed=key;hand.pressedRevision=revision;}
            if(!up)return;
            bool selected=key!=null && key==hand.pressed && hand.pressedRevision==revision;
            hand.pressed=null;
            if(!selected)return;
            if(target && target.kind=="crate"){CheckCrate(target,hand);return;}
            hand.Pulse();
            if(floor){demoDraft=point;Show("demoSpot");return;}
            if(target.kind=="button"){DemoAction(target.id);return;}
            if(target.kind=="tote"&&screen=="demoRoute"){DemoAction("demoContinue");return;}
            if(target.kind!="gate"||screen!="demoGate")return;
            if(demo.visitor.gate.Length==0)demo.visitor.gate=target.id;
            if(target.id!="route_b"){demoGateRetry=true;Show("demoGate");return;}
            EnterShortTask("demoRoute");
        }
    }
}
