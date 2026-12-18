using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using U=UnityEngine.Object;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer : MonoBehaviour
    {
        public Material surface;
        public Material transition;
        public InductionRecord Record {get;private set;}
        BayModel model; Transform rig,head,ui,stand; Camera eyes; GameObject pallet,cone,ticket,ghost;
        WarehouseFixtures fixtures; PackingBench packing; ReceptionDesk reception; ShiftRadio radio; DecisionWalkthrough walkthrough;
        Vector3? pendingSpot; Vector3 pendingEye; string pendingView; GameObject placedTarget,confirmButton; bool reviewConeView,taskCardHidden;
        string checkinFrom,viewpointId; int reviewIndex; TextMesh soundLabel;
        readonly Dictionary<string,GameObject> groups=new(); readonly Dictionary<string,Transform> pads=new();
        readonly Dictionary<string,BayView> views=new(); readonly Dictionary<string,BayMark> marks=new();
        QuestHand[] hands; int owner=-1,revision; string screen="home",station,tipValue;
        Vector3 gripStart; TextMesh tip,stepHeading; Vector3 anchorEye; Quaternion heading;
        bool aligned,hadTrackedHead,pausedBySystem,armed; float fadeUntil;
        const float BlinkHold=.035f, BlinkReveal=.12f;
        const float VisitorEyeHeight=1.65f;
        float viewEyeHeight=VisitorEyeHeight,trackedRestHeight;
        XRInputSubsystem headInput;
        float receptionHeightSample,receptionHeightTime;
        Renderer curtain; Material fade;
        readonly List<XRDisplaySubsystem> displays=new(); bool xrReported;

        void Start(){
            if(model!=null)return;
            Initialise();
#if UNITY_ANDROID && !UNITY_EDITOR && !FIRST_SHIFT_DEVICE_QA
            using var intent=UnityEngine.Android.AndroidApplication.currentActivity.Call<AndroidJavaObject>("getIntent");
            if(intent!=null && intent.Call<bool>("getBooleanExtra","millbrookTour",false))StartWorks();
#endif
        }
        public void Initialise(){
            model=new BayModel(surface); Record=new InductionRecord(JsonUtility.FromJson<Course>(Resources.Load<TextAsset>("course").text));
            InitDemo();
            QualitySettings.vSyncCount=0;Application.targetFrameRate=72;Screen.sleepTimeout=SleepTimeout.NeverSleep;
            rig=new GameObject("Tracking origin").transform;rig.SetParent(transform,false);
            eyes=new GameObject("Eyes").AddComponent<Camera>();eyes.tag="MainCamera";head=eyes.transform;head.SetParent(rig,false);
            eyes.stereoTargetEye=StereoTargetEyeMask.Both;eyes.nearClipPlane=.035f;eyes.farClipPlane=80;eyes.clearFlags=CameraClearFlags.SolidColor;eyes.backgroundColor=new Color32(151,170,161,255);
            if(transition){
                var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);sphere.name="Teleport fade";sphere.GetComponent<Collider>().enabled=false;
                sphere.transform.SetParent(head,false);sphere.transform.localScale=Vector3.one*.44f;curtain=sphere.GetComponent<Renderer>();
                curtain.allowOcclusionWhenDynamic=false;curtain.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                fade=new Material(transition);curtain.sharedMaterial=fade;curtain.enabled=false;
            }
            hands=new[]{new QuestHand(0,rig,model),new QuestHand(1,rig,model)};
            RequireCenteredSticks();
            model.Part("bay",transform);pallet=model.Part("pallet",transform);
            fixtures=new WarehouseFixtures(transform,pallet.transform,model);
            BuildDispatch();BuildWorkcell();ReadMissions();
            packing=new PackingBench(transform,model);radio=new ShiftRadio(head,fixtures.fan,packing.scanner);
            reception=new ReceptionDesk(transform,model);walkthrough=new DecisionWalkthrough(transform,model);
            foreach(var v in model.layout.views)views[v.id]=v;
            BuildFloorTargets();
            foreach(string kind in new[]{"gate","zone_a","zone_b","station"}){groups[kind]=new GameObject(kind);groups[kind].transform.SetParent(transform,false);}
            foreach(var m in model.layout.markers){
                string type=m.kind.StartsWith("zone")?"zone":m.kind;marks[m.kind+"/"+m.id]=m;
                var prop=model.Part(type+"-"+m.id,groups[m.kind].transform).transform;
                prop.SetPositionAndRotation(BayModel.Point(m.position),BayModel.Facing(m.yaw));pads[m.kind+"/"+m.id]=prop;
                Vector3 size=type=="gate"?new(1.26f,.07f,1.26f):type=="zone"?new(.77f,.055f,.77f):new(.40f,.13f,.28f);
                HitZone.Add(prop,type,m.id,Vector3.zero,size);
                if(m.sign!=null&&m.sign.Length==3)HitZone.Add(groups[m.kind].transform,type,m.id,BayModel.Point(m.sign),type=="gate"?new(1.65f,.65f,.055f):new(1.42f,.60f,.055f));
            }
            stand=model.Part("stand",transform).transform;cone=model.Part("cone",transform);ticket=model.Part("ticket",transform);
            ghost=model.Part("cone",transform);ghost.name="Floor cone";ghost.transform.localScale=Vector3.one*2.15f;
            placedTarget=HitZone.Add(ghost.transform,"placed","cone",Vector3.zero,new(.14f,.16f,.14f)).gameObject;
            placedTarget.SetActive(false);
            Move("entry");Show("home");
            Debug.Log("FIRST_SHIFT_READY native warehouse "+Application.version);
        }
        void OnEnable(){if(yard)SetYard(OnShift&&shift.Scheduled);Application.onBeforeRender+=TrackHead;}
        void OnDisable(){
            if(yard)SetYard(false);
            Application.onBeforeRender-=TrackHead;
            if(headInput!=null){headInput.trackingOriginUpdated-=TrackingOriginChanged;headInput=null;}
            continuousHeadPose=false;
        }
        void OnDestroy(){ReleaseTour();ReleaseWorks();packing?.Release();inboundCrew?.Release();outboundCrew?.Release();model?.Release();}
        void TrackHead(){
            if(!head||pausedBySystem)return;
            var d=InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if(!d.isValid)d=InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if(d.isValid && (headInput==null || !headInput.running)){
                if(headInput!=null)headInput.trackingOriginUpdated-=TrackingOriginChanged;
                headInput=d.subsystem;
                if(headInput!=null)headInput.trackingOriginUpdated+=TrackingOriginChanged;
            }
            if((d.TryGetFeatureValue(CommonUsages.isTracked,out var tracked)&&!tracked)||
                !d.TryGetFeatureValue(CommonUsages.devicePosition,out var pos)||!d.TryGetFeatureValue(CommonUsages.deviceRotation,out var rot)){
                continuousHeadPose=false;return;
            }
            ApplyHeadPose(pos,rot);
        }
        void TrackingOriginChanged(XRInputSubsystem unused){continuousHeadPose=false;}
        internal void ApplyHeadPose(Vector3 pos,Quaternion rot){
            var previous=head.position;
            var facing=Look(head.forward);
            head.SetLocalPositionAndRotation(pos,rot);
            if(!hadTrackedHead){
                hadTrackedHead=true;trackedRestHeight=pos.y;
                Align();
            }else if(!continuousHeadPose || (head.position-previous).sqrMagnitude>=.25f){
                // Keep the visitor in place when OpenXR supplies a new coordinate frame.
                trackedRestHeight=pos.y;
                PlaceRig(previous,facing);enteredWestWalkway=false;
            }else TrackDispatchTravel(previous,head.position);
            continuousHeadPose=true;
        }
        void Update(){
            if(model==null)return;
            if(curtain&&curtain.enabled){float alpha=Mathf.Clamp01((fadeUntil-Time.unscaledTime)/BlinkReveal);fade.color=new Color(0,0,0,alpha);curtain.enabled=alpha>0;}
            TrackHead();
            if(!pausedBySystem){
                TickWarehouse(Time.unscaledDeltaTime);
                PollDemoRemote();
                if(hadTrackedHead&&reception.root.gameObject.activeSelf)
                    FitReceptionHeight(ReadingEye().y,Time.unscaledDeltaTime);
            }
            for(int i=0;i<2;i++){
                var pose=hands[i].Read(rig);
#if UNITY_EDITOR
                if(i==1 && previewCover && !hadTrackedHead && !pose.tracked)pose=PreviewPointer();
#endif
                InputFrame(i,pose);
            }
            if(IsDispatch && Order.scanned && !Order.delivered)CarryDispatchTote();
            if(!xrReported&&(Time.frameCount<12||Time.frameCount%45==0)){
                SubsystemManager.GetSubsystems(displays);
                if(eyes.stereoEnabled&&displays.Exists(s=>s.running)){xrReported=true;Debug.Log("FIRST_SHIFT_XR_DISPLAY running; stereo=True");}
            }
        }
        internal void TickWarehouse(float elapsed){
            TickCoach(elapsed);
            TickWork(elapsed);
            if(Covering)TickCover(elapsed);
            else if(!OnShift){
                idleSeconds+=elapsed;
                if(idleSeconds>=nextIdlePose){StageAt(idleSeconds);nextIdlePose=idleSeconds+.05f;}
            }
            fixtures.Tick(elapsed);
            if(!Covering && packing.Tick(elapsed))radio.Scan();
            TickDispatchReader(elapsed);
            radio.Tick();
        }
        void OnApplicationPause(bool stop){if(model==null)return;if(stop)Interrupt();else ReturnFocus();}
        void OnApplicationFocus(bool focus){if(model==null)return;if(!focus)Interrupt();else ReturnFocus();}
        void ReturnFocus(){pausedBySystem=false;radio?.Suspend(false);PublishDemo();}
        void Interrupt(){
            if(pausedBySystem)return;
            RequireCenteredSticks();
            pausedBySystem=true;if(touring)TourSound(false);else if(Covering)StopMachinery();continuousHeadPose=false;enteredWestWalkway=false;radio?.Suspend(true);
            if(screen=="task"||screen=="feedback"||screen=="collect")PauseVisit();else Stow();
            PublishDemo();
        }
        void PauseVisit(){station=null;MoveTaskView(Record.Current.spawn_anchor_id);Show("pause");}
        string Side=>Record.data.phase=="practice"?"a":"b";
        string Bench=>Side=="a"?"Bench A":"Bench B";
        string Mode=>Record.Current.interaction_mode;
        static Quaternion Look(Vector3 direction){direction.y=0;return direction.sqrMagnitude<.00001f?Quaternion.identity:Quaternion.LookRotation(direction);}
        void Move(string id){var v=views[id];Move(BayModel.Point(v.eye),BayModel.Point(v.aim));}
        void MoveTaskView(string id){
            if(!Record.FreeConeTask&&!Record.RouteTrial){Move(id);return;}
            Move(TaskEye(id),transform.TransformPoint(Record.waitingFloor.lookAt));
        }
        void Move(float[] view){Move(BayModel.Point(view),BayModel.Point(view,3));}
        void Blink(){
            if(!Application.isPlaying||!aligned||!hadTrackedHead||!curtain)return;
            fadeUntil=Time.unscaledTime+BlinkHold+BlinkReveal;
            fade.color=Color.black;curtain.enabled=true;
        }
        void Move(Vector3 eye,Vector3 aim,float restingHeight=VisitorEyeHeight){
            Blink();
            viewEyeHeight=restingHeight;
            heading=Look(aim-eye);anchorEye=eye;anchorEye.y=transform.position.y+viewEyeHeight;Align();
        }
        void Align(){
            PlaceRig(anchorEye,heading);aligned=true;
        }
        void PlaceRig(Vector3 eye,Quaternion facing){
            rig.rotation=facing*Quaternion.Inverse(Look(head.localRotation*Vector3.forward));
            var origin=eye-rig.rotation*head.localPosition;
            // Hands and eyes share this offset; physical leaning still moves them one-to-one.
            origin.y=transform.position.y+viewEyeHeight-trackedRestHeight;
            rig.position=origin;
        }
        internal bool TryGetRenderedEye(out Vector3 midpoint){
            if(eyes.stereoEnabled&&xrReported){
                Vector3 left=eyes.GetStereoViewMatrix(Camera.StereoscopicEye.Left).inverse.GetColumn(3);
                Vector3 right=eyes.GetStereoViewMatrix(Camera.StereoscopicEye.Right).inverse.GetColumn(3);
                float separation=(right-left).sqrMagnitude;
                if(separation>.0004f&&separation<.0169f){midpoint=(left+right)*.5f;return true;}
            }
            midpoint=head.position;return false;
        }
        Vector3 ReadingEye(){TryGetRenderedEye(out var midpoint);return midpoint;}
        internal void FitReceptionHeight(float eyeHeight,float elapsed){
            var stationPose=reception.station;
            if(owner>=0||hands[0].pressed!=null||hands[1].pressed!=null||Mathf.Abs(eyeHeight-stationPose.position.y)<.14f){
                receptionHeightTime=0;return;
            }
            // Keep the desk still during a nod or a reach. Refit once the new posture settles.
            if(receptionHeightTime==0||Mathf.Abs(eyeHeight-receptionHeightSample)>.045f){
                receptionHeightSample=eyeHeight;receptionHeightTime=0;
            }
            receptionHeightTime+=Mathf.Min(elapsed,.1f);
            if(receptionHeightTime<.6f)return;
            var eye=stationPose.position;eye.y=eyeHeight;
            reception.Position(eye,stationPose.rotation);receptionHeightTime=0;Physics.SyncTransforms();
        }
        void Stow(){
            ReleaseStock();
            owner=-1;armed=false;if(ghost)ghost.SetActive(false);
            if(placedTarget)placedTarget.SetActive(false);
            if(screen=="checkin"){reception?.Rest();Tip("Squeeze the side grip to lift the pass.");}
            if(cone&&ticket){cone.transform.SetParent(transform,true);ticket.transform.SetParent(transform,true);}
            if(hands!=null)foreach(var h in hands){h.pressed=null;h.hover=null;}
        }
        void ResetTool(){
            var prop=Mode=="file_ticket"?ticket:cone;
            var offset=Mode=="file_ticket"?new Vector3(-.13f,-.25f,.25f):new Vector3(-.18f,-.30f,.35f);
            stand.SetPositionAndRotation(anchorEye+heading*offset,heading);
            prop.transform.SetPositionAndRotation(stand.position+Vector3.up*(Mode=="file_ticket"?-.061f:0),heading);
        }
        void ClearUI(){if(ui){ui.gameObject.SetActive(false);if(Application.isPlaying)Destroy(ui.gameObject);else DestroyImmediate(ui.gameObject);}ui=new GameObject("Training panel").transform;ui.SetParent(transform,false);tip=null;stepHeading=null;radioControls=null;soundLabel=null;confirmButton=null;tipValue=null;revision++;}
        void Show(string next,bool readTask=false){
            taskLines=null;replayTaskLabel=null;
            radio.StopTask();
            if(next=="debrief")CompleteInductionIfReady();
            if(IsDispatch && !next.StartsWith("dispatch",StringComparison.Ordinal))ResetDispatchFloor();
            EndFloorAim();Stow();screen=next;ClearUI();foreach(var g in groups.Values)g.SetActive(false);
            walkthrough.Clear();
            receptionHeightTime=0;
            if(AtReceptionMenu||next=="checkin"||next=="brief"){
                reception.Place(head.position,heading,next=="brief");
                bool showPass=next=="brief"||next=="checkin"||(next=="home"&&CanPlayInduction&&!CanResumeInduction);
                reception.badge.gameObject.SetActive(showPass);reception.reader.gameObject.SetActive(showPass);
                ui.SetParent(reception.station,false);
            }else reception.Hide();
            pallet.SetActive(false);cone.SetActive(false);ticket.SetActive(false);stand.gameObject.SetActive(false);ghost.SetActive(false);
            if(IsDemo && next!="demoGate" && next!="demoReceive"){pallet.SetActive(true);pallet.transform.position=new Vector3(2.56f,0,.63f);}
            else if(ShowDelivery(next)){
                pallet.SetActive(true);pallet.transform.position=new Vector3(Side=="a"?-2.56f:2.56f,0,.63f);
            }
            bool picked=next=="feedback"&&Record.RouteTrial&&Record.Last.toteCollected;
            packing.tote.gameObject.SetActive(!picked);packing.toteTarget.SetActive(next=="collect");
            SetFloorState();
            if(Covering)CoverPanel();else if(Learning)ControlPanel();else if(OnShift)WorkPanel(readTask);else if(IsDispatch)DispatchPanel();else if(IsDemo)DemoPanel();else if(next=="task")Task();else if(next=="walk")WalkPanel();else if(next=="checkin")DeskPanel();else if(next=="collect")CollectionCard();else Panel();
            if(next=="task" && taskCardHidden)ui.gameObject.SetActive(false);
            radio.Select(next=="menu"?radio.Cue:Cue());
            if(readTask&&taskLines!=null)radio.ReadTask(taskLines);
            SetCoach();
            Physics.SyncTransforms();
            PublishDemo();
        }
        void EnterTask(){station=null;if(!Record.FreeConeTask)pendingSpot=null;if(!Record.ReportTask){reportLocation=null;reportObservation=null;}viewpointId=Record.Current.spawn_anchor_id;MoveTaskView(viewpointId);Show("task");}
        void RestartInductionTask(){
            if(Record.data==null || (Record.data.stage!="task" && Record.data.stage!="collect"))return;
            RequireCenteredSticks();
            pendingSpot=null;reportLocation=null;reportObservation=null;station=null;taskCardHidden=false;
            EnterRecord();
        }
        void Inspect(){
            var available=Record.Current.allowed_viewpoint_ids;
            if(available==null||available.Length<2)return;
            viewpointId=viewpointId=="floor"?Record.Current.spawn_anchor_id:available[(Array.IndexOf(available,viewpointId)+1)%available.Length];
            MoveTaskView(viewpointId);Show("task");
        }
        string Cue(){
            switch(screen){
                case "dispatchPick":return string.IsNullOrEmpty(dispatchMessage)?"dispatch-pick":"dispatch-mismatch";
                case "dispatchScan":return "dispatch-scan";
                case "dispatchReport":return "task/report";
                case "dispatchRoute":return string.IsNullOrEmpty(dispatchMessage)?"scan-confirmed":"dispatch-recheck";
                case "dispatchDone":return "dispatch-delivered";
                case "dispatchWest":return "dispatch-west";
                case "dispatchDrop":return "dispatch-door";
                case "demoReceive":return rejectedCrate==null?"receiving-order":"crate-mismatch";
                case "demoGate":return demoGateRetry?"short-retry":"received-gate";
                case "demoRoute":return "short-route";
                case "demoSpot":return demoDraft.HasValue?"short-confirm":"short-spot";
                case "demoResult":return "short-finish";
                case "checkin":return "reception";
                case "handover":return BenchShift.Paired(Record.data)?"handover-order":"handover";
                case "brief":case "debrief":return screen;
                case "feedback":return PracticeReportReceived?"practice-report-received":null;
                case "collect":return "collect-tote";
                case "readback":return BenchShift.Reply(Record.Last);
                case "task":
                    if(Record.RouteTrial)return Record.MarkingSpot?"mark-spot":"tote-order";
                    if(Record.ReportTask)return station==null?"report-order":reportLocation==null?"report-fields":TicketReady?"tray":"report-observation";
                    if(Record.PairedAssessment&&Mode=="route_gate")return "tote-order";
                    if(Mode=="route_gate")return "route-"+Side;
                    if(Mode=="place_marker")return "obstruction";
                    return station==null?"report":"tray";
                default:return null;
            }
        }
        void EnterRecord(){
            switch(Record.data.stage){
                case "task":EnterTask();break;
                case "collect":Move(new Vector3(2.65f,1.57f,3.34f),packing.tote.position);Show("collect");break;
                case "feedback":MoveTaskView(Record.Current.spawn_anchor_id);Show("feedback");break;
                default:Move("entry");Show(Record.data.stage);break;
            }
        }
        void Task(){
            string mode=Mode;
            if(Record.RouteTrial&&!Record.MarkingSpot){WorkOrderCard();return;}
            if(!Record.FreeConeTask)groups[mode=="route_gate"?"gate":mode=="place_marker"?"zone_"+Side:"station"].SetActive(true);
            bool tool=mode=="place_marker"||station!=null;
            stand.gameObject.SetActive(tool);cone.SetActive(mode=="place_marker");ticket.SetActive(station!=null);
            ResetTool();
            if(mode=="place_marker"){ConeCard();return;}
            if(Record.ReportTask&&station!=null){ReportCard();return;}
            float scale=station==null?1:.48f;
            ui.SetPositionAndRotation(anchorEye+heading*new Vector3(0,station==null?.295f:.19f,1.21f*scale),heading);ui.localScale=Vector3.one*scale;
            Box(ui,Vector3.zero,new(1f,.325f,.014f),BayModel.Slate);
            Text((Record.data.phase=="practice"?"PRACTICE":"ASSESSMENT")+"   "+(Record.data.index+1)+" / "+Record.TaskCount,-.465f,.122f,.024f,BayModel.Gold);
            if(station!=null)Button("stations","STATIONS",.072f,.12f,.15f,.05f,false);
            else if(Record.Current.allowed_viewpoint_ids?.Length>1)
                Button("inspect",viewpointId==Record.Current.spawn_anchor_id?"INSPECT":"RETURN",.072f,.12f,.15f,.05f,false);
            Button("sayAgain","REPLAY",.243f,.12f,.155f,.05f,false);Button("menu","HELP",.415f,.12f,.135f,.05f,false);
            stepHeading=Text(TaskStepTitle(),-.465f,.058f,.044f,BayModel.Ivory);
            var lines=Wrap(radio.Caption(Cue()),57).Split('\n');
            for(int i=0;i<lines.Length;i++)Text(lines[i],-.465f,-.002f-i*.035f,.027f,BayModel.Ivory);
            tip=Text("",-.465f,-.111f,.024f,BayModel.Gold);Tip(DefaultTip());
        }
        void ConeCard(){
            bool free=Record.FreeConeTask;
            ui.position=anchorEye+heading*new Vector3(-.58f,.115f,1.30f);ui.rotation=Look(ui.position-anchorEye);
            Box(ui,Vector3.zero,new(.78f,.35f,.016f),BayModel.Slate);
            if(free){ui.gameObject.layer=WaitingFloor.SurfaceLayer;ui.gameObject.AddComponent<BoxCollider>().size=new(.78f,.35f,.016f);}
            Text(Record.RouteTrial?"BENCH B   /   VISIT "+Record.data.index+" OF 2":(free?"ASSESSMENT   /   BENCH B":"PRACTICE   /   BENCH A")+"   ·   2 / 3",-.365f,.139f,.021f,BayModel.Gold);
            Button("sayAgain","REPLAY",.137f,.137f,.14f,.047f,false);Button("menu","HELP",.301f,.137f,.128f,.047f,false);
            stepHeading=Text(TaskStepTitle(),-.365f,.087f,.041f,BayModel.Ivory);
            Text(Wrap(radio.Caption(Cue()),50),-.365f,.025f,.023f,BayModel.Ivory);
            tip=Text("",-.365f,-.064f,.024f,BayModel.Gold);
            Button("inspect",viewpointId==Record.Current.spawn_anchor_id?"SIDE VIEW":"RETURN",-.251f,-.132f,.225f,.060f,false);
            if(free){
                confirmButton=Button("confirmSpot","CONFIRM SPOT",.199f,-.132f,.326f,.060f,true);
                RefreshPending();
            }else Tip(DefaultTip());
        }
        void PositionCone(Vector3 local){
            ghost.transform.SetPositionAndRotation(transform.TransformPoint(local+Vector3.up*(WaitingFloor.PaintHeight+.069f*ghost.transform.localScale.y)),transform.rotation);
            ghost.SetActive(true);
        }
        void RefreshPending(){
            bool staged=pendingSpot.HasValue&&owner<0;
            ghost.SetActive(staged);placedTarget.SetActive(staged);
            if(staged)PositionCone(pendingSpot.Value);
            if(confirmButton)confirmButton.SetActive(staged);
            Tip(staged?"Select Confirm spot to save this position.":DefaultTip());
            Physics.SyncTransforms();
        }
        string DefaultTip()=>Mode=="route_gate"?"Point at a gate sign. Squeeze and release the trigger.":Mode=="place_marker"?
            "Squeeze the side grip to pick up the cone.":
            station==null?"Point at a station sign and pull the trigger.":"Squeeze the side grip to pick up the ticket.";
        void Tip(string text){
            if(!tip || tipValue==text)return;
            tipValue=text;tip.text=text;
            if(stepHeading && screen=="task")stepHeading.text=TaskStepTitle();
            if(stepHeading && screen=="checkin")stepHeading.text=owner<0?"Pick up your visitor pass":"Tap the reader";
        }
        void Box(Transform p,Vector3 pos,Vector3 size,Color col)=>model.Shape(PrimitiveType.Cube,"Sign",p,pos,size,col);
        TextMesh Text(string s,float x,float y,float h,Color color)=>model.Text(ui,s,new Vector3(x,y,-.014f),h,color);
        GameObject Button(string id,string label,float x,float y,float w,float h,bool bright){
            var button=new GameObject(label).transform;button.SetParent(ui,false);button.localPosition=new(x,y,0);
            Color color=bright?BayModel.Gold:(Color)new Color32(65,91,124,255);
            Box(button,new(0,0,-.012f),new(w,h,.012f),color);
            var text=model.Text(button,label,new(0,0,-.023f),Mathf.Min(.033f,h*.53f),bright?BayModel.Ink:BayModel.Ivory,TextAnchor.MiddleCenter);
            if(id=="sound" || id=="coverSound")soundLabel=text;
            int layer=(IsDemo && ui==radioControls || WorkModal || screen=="coverPause")?ShortControlsLayer:9;
            HitZone.Add(button,"button",id,new(0,0,-.024f),new(w,h,.018f),layer);
            return button.gameObject;
        }
        bool AtReceptionMenu=>screen=="activities"||screen=="roster"||screen=="home"||screen=="movement"||screen=="simulator"||screen=="jobs"||screen=="jobs2"||screen=="special"||screen=="leaveWork"||screen=="team";
        bool SelectTurn(string id){
            int degrees;
            switch(id){
                case "turn15":degrees=15;break;
                case "turn30":degrees=30;break;
                case "turnOff":degrees=0;break;
                default:return false;
            }
            SetSnapTurnDegrees(degrees);
            return true;
        }
        void DrawMovementSettings(bool inShift){
            Box(ui,Vector3.zero,new(1.10f,.68f,.024f),BayModel.Slate);
            Text("MOVEMENT",-.50f,.28f,.028f,BayModel.Gold);
            Text("Right-stick turning",-.50f,.21f,.046f,BayModel.Ivory);
            Text(SnapTurnDegrees==0?"Turn your head to look around.":"Push sideways once. Centre the stick for another turn.",-.50f,.145f,.029f,BayModel.Ivory);
            Button("turn15","15° steps",-.34f,.065f,.30f,.075f,SnapTurnDegrees==15);
            Button("turn30","30° steps",0,.065f,.30f,.075f,SnapTurnDegrees==30);
            Button("turnOff","Head only",.34f,.065f,.30f,.075f,SnapTurnDegrees==0);
            Text(SmoothWalking?"Travel: slow walking":"Travel: teleport",-.50f,-.025f,.035f,BayModel.Ivory);
            Text(SmoothWalking?"Left stick walks. Right stick forward aims a teleport.":"Aim at open floor. Push either stick forward and release.",-.50f,-.084f,.029f,BayModel.Ivory);
            Text("During missions, press A or X to read and hear your task.",-.50f,-.15f,.029f,BayModel.Ivory);
            Button(SmoothWalking?"useTeleport":"useWalking",SmoothWalking?"Switch to teleport":"Switch to slow walking",-.22f,-.253f,.55f,.078f,false);
            Button(inShift?"demoMovementBack":"welcome",inShift?"Back to shift controls":"Back to reception",.30f,-.253f,.39f,.078f,false);
        }
        void Panel(){
            bool atDesk=ui.parent==reception.station;
            if(atDesk)ui.localPosition=new Vector3(0,-.13f,1.00f);
            else ui.SetPositionAndRotation(anchorEye+heading*new Vector3(0,-.025f,1.12f),heading);
            if(screen=="movement"){DrawMovementSettings(false);return;}
            string kicker="FIRST SHIFT  /  WAREHOUSE",title="",body="";var buttons=new List<(string,string)>();
            void B(string id,string label)=>buttons.Add((id,label));
            switch(screen){
                case "home":
                    kicker=SideShift?"FIRST SHIFT   /   PAUSED":missions.Finished?"ALL MISSIONS COMPLETE":"MISSION "+(missions.Current+1)+" OF "+MissionPath.Modes.Length;
                    title=SideShift?"Shift in progress":missions.Finished?"Warehouse complete":MissionPath.Titles[missions.Current];
                    body=SideShift?shift.ShiftLabel+" paused.\nResume the order or choose More activities.":MissionPath.Briefs[missions.Current];
                    if(missions.Resuming&&!SideShift)body="Continue from your last decision.\nPress A or X on the floor for your task.";
                    if(missionSaveFailed)body+="\nMission saves unavailable on this headset.";
                    B("mission",SideShift?"Resume "+shift.ShiftLabel:missions.Action);B("activities","More activities");break;
                case "activities":
                    kicker="FIRST SHIFT   /   RECEPTION";title="More activities";
                    body="Your mission progress stays separate.";
                    B("welcome","Back to missions");
                    B("tour","Millbrook   /   Factory tour");
                    B("cover","Millbrook   /   Packing shift");
                    B("simulator",SideShift?"Manage paused shift":"Practice and other shifts");
                    B(SequenceAction,"Original course   /   "+SequenceActionLabel);break;
                case "roster":
                    kicker="WAREHOUSE SIMULATOR   /   CLOCK IN";title="Choose your shift";
                    body="Match the ID on each arriving lorry.\nProcess each load before releasing the next.";
                    B("dayWork","Two deliveries   /   Bay 03");
                    B("extendedWork","Three deliveries   /   Bay 03");
                    B("fullWork","Three orders   /   Stock already here");
                    B("simulator","Back");break;
                case "simulator":
                    kicker="FIRST SHIFT   /   CLOCK IN";title="Warehouse simulator";
                    body="Inspect, stock, pick, pack and ship.\nA or X reads your task. B or Y pauses.";
                    if(SideShift){
                        B("resumeWork","Resume "+shift.ShiftLabel);
                        B("leaveWork",shift.mode==ShiftMode.Career?"Save and leave career":"End current shift");
                    }
                    else {
                        B("guidedWork","Training   /   One small order");
                        B("roster","Full shift   /   Choose workload");
                        B("freeWork","Free practice   /   Stations");
                        B("jobs","Practise a job role");
                        B("special","Career, scenarios and assessment");
                    }
                    B("welcome","Back to reception");break;
                case "team":
                    title="Shared shift";kicker="FIRST SHIFT   /   USB TEAM";
                    body="Connect all headsets to one Mac.\nChoose one host and one person per role.";
                    B("teamHost","Host   /   Goods in and open stations");
                    B("teamPicking","Join picking");
                    B("teamPacking","Join packing");
                    B("teamDispatch","Join dispatch");
                    B("special","Back");break;
                case "leaveWork":
                    title="Leave this shift?";
                    body=shift.mode==ShiftMode.Career?"Your career stays on this headset.":"Current order progress will be lost.";
                    B("simulator","Keep shift");B("endWork","Leave shift");break;
                case "special":
                    LoadCareer();
                    title="Choose your shift";
                    body=careerReadOnly?"Career save unavailable.":career.Grade+"   /   "+career.xp+" XP   /   "+career.completed+" shifts\nCareer progress saves on this headset.";
                    if(!careerReadOnly)B("career",career.checkpoint==""?"Start career shift":"Resume career shift");
                    B("team","Shared shift   /   USB team");
                    B("scenario","Scenario   /   Disrupted shift");
                    B("assessment","Assessment   /   Fixed order");
                    B("simulator","Back");break;
                case "jobs":case "jobs2":
                    title="Choose a role";
                    body="Your team covers the other stations.\nUse the trigger to complete your tasks.";
                    if(screen=="jobs"){
                        B("jobReceiving","Goods in");B("jobInspection","Quality inspection");
                        B("jobInventory","Stock control");B("jobPicker","Order picking");B("jobs2","More roles");
                    }else {
                        B("jobPacker","Packing");B("jobDispatcher","Dispatch");B("jobSupervisor","Shift supervisor");B("jobs","Previous roles");
                    }
                    B("simulator","Back");break;
                case "brief":
                    kicker="RECEPTION  /  SIGNED IN";title="Your first shift at Bench A";
                    body=Wrap(radio.Caption("brief"),44)+"\nPress B or Y for task controls and Restart task.";
                    B("begin","Choose the gate to Bench A");break;
                case "handover":
                    kicker="ASSESSMENT  /  BENCH B";title="Now find Bench B";body=Wrap(radio.Caption(Cue()),53);
                    B("begin","Begin assessment");break;
                case "feedback":
                    var last=Record.Last;kicker=Record.data.phase.ToUpper()+"  /  "+Bench;
                    if(PracticeReportReceived){
                        title="Begin Bench B briefing";
                        body=Wrap(radio.Caption(Cue()),49);
                        B("next","Begin Bench B briefing");break;
                    }
                    title=Record.data.phase=="assessment"?"Decision recorded":last.correct?"That follows the briefing":"Take another look";
                    body=Record.data.phase=="assessment"?"Your first action is saved for the trainer debrief.":Wrap(Record.Current.choices.First(x=>x.choice_id==last.choice).feedback,49);
                    B("next",Record.data.phase=="practice"&&!last.correct?"Try this task again":Record.data.phase=="practice"&&Record.data.index==Record.TaskCount-1?"Go to assessment briefing":"Next task");break;
                case "debrief":
                    var answers=Record.Assessment().ToArray();int count=answers.Count(a=>a.correct&&!a.assisted);
                    kicker="INDUCTION SUMMARY";
                    title=CanPlayDispatch?"Start the dispatch run":"Your induction summary";
                    body=CanPlayDispatch?FirstDispatchOrder+"\n"+Wrap(radio.Caption(Cue()),53)+"\n":"";
                    body+=count+" of "+Record.TaskCount+" correct without hints\n"+string.Join("\n",answers.Select((a,i)=>(i+1)+". "+DecisionLabel(a)+"   ·   "+(a.choice=="skip"?"Skipped":a.correct?(a.assisted?"Hint used":"No hint"):"Review")));
                    if(CanPlayDispatch)B("dispatch","Continue to dispatch");
                    B("walk","Revisit my decisions");B("detail","Review written results");break;
                case "fieldcheck":
                    kicker="TRAINER  /  WORKPLACE TRANSPORT";title="Check it on your site";
                    body="On a supervised site walk, ask the learner to show:\nTheir pedestrian entrance and marked route.\nWhere to stop if a pallet blocks the path.\nWho takes the report and what to tell them.\nRecord your observation against the site traffic plan.";
                    B("review","Back to debrief");B("reception","Return to reception");break;
                case "detail":
                    title="First assessment actions";
                    body=string.Join("\n",Record.Assessment().Select((a,i)=>{
                        string verb=a.interaction=="route_gate"?"Gate":a.interaction=="place_marker"?"Cone":a.interaction=="file_ticket"?"Ticket":"Task";
                        if(!string.IsNullOrEmpty(a.condition))return (i+1)+". "+DecisionLabel(a)+"\n     "+FirstActionNote(a);
                        if(!string.IsNullOrEmpty(a.reportLocation))return (i+1)+". "+a.label+"\n     "+BenchShift.Location(a.reportLocation)+" · "+BenchShift.Observation(a.reportObservation)+
                            (!a.stationCorrect?"\n     File at the Supervisor help point.":"")+(!a.reportAccurate?"\n     Observed at Bench B · pallet across the walkway.":"");
                        string line=(i+1)+". "+verb+" · "+a.label+(a.assisted?" (with hint)":"");
                        return Wrap(line,53)+(a.correct?"":"\n     Expected · "+a.expected);
                    }));
                    B("review","Back to debrief");break;
                case "observation":
                    kicker="TRAINER   /   BENCH B";title=Record.PairedAssessment?"Controller use · visit "+observationVisit+" of 2":"Placing the cone";
                    body=Record.PairedAssessment?"Walkway · "+BenchShift.Condition(Record.data.shiftOrder,observationVisit)+"\nDid the visitor need help using the controller?\nObservation · "+ControlObservation():
                        "Did the visitor need spoken or hands-on help with the\ncontroller to place and confirm the cone?\nObservation · "+ControlObservation();
                    B("unaided","Managed without controller coaching");B("coached","Needed controller coaching");
                    B("unobserved","Mark as unobserved");B("review","Back to debrief");break;
                case "menu":
                    title="Task controls";
                    if(Record.data.stage=="collect"){
                        body="Collect the tote from Bench B.";B("close","Resume task");B("restartTask","Restart task");
                        B("pause","Pause induction");break;
                    }
                    body=Record.RouteTrial&&!Record.MarkingSpot?
                        "Side view lets you inspect without choosing. Continue\nor Wait records your first decision. If you wait, place\nthe cone where you would stand.":Mode=="place_marker"?(Record.FreeConeTask?
                        "Grip the small cone, aim at the floor, then release.\nGrip again to adjust. Pull the trigger on the placed cone\nor on Confirm spot when you are ready.":
                        "Grip the small cone, aim at a ring, then release.\nUse Side view to see the load from another angle."):
                        Wrap(DefaultTip(),55);B("close","Resume task");
                    B("restartTask","Restart task");
                    B("toggleWorkOrder",taskCardHidden?"Show work order here":"Hide work order");
                    if(station!=null)B("stations","Choose another station");B("hint","Show a hint");
                    B("pause","Pause induction");break;
                case "credits":
                    title="Supervisor radio";body="Supervisor radio by ElevenLabs (Lily).\nTask guide by Kokoro (Emma).\nAll recordings play offline on the headset.";
                    B("menu","Back to task menu");break;
                case "pause":
                    title="Induction paused";body="Your decisions stay available until you close the app.";B("resume","Resume induction");
                    if(Record.data.stage=="task"||Record.data.stage=="collect")B("restartTask","Restart task");break;

                case "readback":
                    kicker="SUPERVISOR RADIO   /   HANDOVER";title=Record.Last.stationCorrect?"Report received":"Report reviewed";
                    body=Wrap(radio.Caption(Cue()),48)+"\nFiled at "+Record.Last.label+".\nNext order  ·  "+FirstDispatchOrder;
                    B("finishReply","Open shift summary");break;
            }
            if(screen=="debrief"){
                if(Record.PairedAssessment||Record.Assessment().Any(a=>a.hasPlacement))B("observation","Record controller coaching");
                B("fieldcheck","Trainer field check");
            }
            var lines=body.Split('\n');
            float height=.46f+buttons.Count*.087f+Mathf.Max(0,lines.Length-3)*.052f;
            if(screen=="menu"||screen=="credits"){
                var facing=LevelHeadHeading();
                ui.SetPositionAndRotation(head.position+facing*new Vector3(0,-.05f,1.1f),facing);
            }
            Box(ui,Vector3.zero,new(1.12f,height,.024f),BayModel.Slate);
            Box(ui,new(-.55f,0,-.011f),new(.012f,height,.011f),BayModel.Gold);
            float top=height/2;Text(kicker,-.51f,top-.05f,.024f,BayModel.Gold);Text(title,-.51f,top-.132f,.053f,BayModel.Ivory);
            if(screen=="home")Button("movement","MOVEMENT",.17f,top-.052f,.235f,.05f,false);
            if(screen=="home"||screen=="menu"||screen=="pause"||Cue()!=null){
                Button("sound",SoundLabel,.415f,top-.052f,.20f,.05f,false);
                if(Cue()!=null)Button("sayAgain","REPLAY",.217f,top-.052f,.16f,.05f,false);
                else if(screen=="menu")Button("credits","AUDIO INFO",.18f,top-.052f,.22f,.05f,false);
            }
            for(int i=0;i<lines.Length;i++)Text(lines[i],-.51f,top-.223f-i*.052f,atDesk?.035f:.028f,BayModel.Ivory);
            for(int i=0;i<buttons.Count;i++){var b=buttons[i];Button(b.Item1,b.Item2,0,-height/2+.077f+(buttons.Count-1-i)*.087f,1.00f,.072f,i==0);}
        }
        string SoundLabel=>radio.SoundOn?"SOUND ON":"SOUND OFF";
        string ControlObservation(){
            string value=Record.PairedAssessment?Record.Assessment().First(a=>a.task=="D2."+observationVisit).controllerCoaching:Record.data.coneControls;
            return value=="unaided"?"Without coaching":value=="coached"?"Coaching given":"Unobserved";
        }
        void DeskPanel(){
            ui.localPosition=new Vector3(0,-.12f,.98f);
            Box(ui,Vector3.zero,new(1.12f,.48f,.022f),BayModel.Slate);
            Text("VISITOR RECEPTION",-.51f,.19f,.027f,BayModel.Gold);
            Button("sayAgain","REPLAY",.21f,.19f,.16f,.055f,false);
            Button("sound",SoundLabel,.413f,.19f,.195f,.055f,false);
            stepHeading=Text("Pick up your visitor pass",-.51f,.12f,.052f,BayModel.Ivory);
            var lines=Wrap(radio.Caption("reception"),43).Split('\n');
            for(int i=0;i<lines.Length;i++)Text(lines[i],-.51f,.05f-i*.044f,.035f,BayModel.Ivory);
            tip=Text("",-.51f,-.076f,.029f,BayModel.Gold);Tip("Squeeze the side grip to lift the pass.");
            Button("cancelDesk","BACK",-.39f,-.177f,.22f,.070f,false);
            Button("deskButton","CHECK IN WITH TRIGGER",.235f,-.177f,.55f,.070f,true);
        }
        void VisitDesk(){
            if(screen!="home" || !CanPlayInduction || CanResumeInduction)return;
            checkinFrom=screen;station=null;Show("checkin");
        }
        void SignIn(){
            if(screen!="checkin" || !CanPlayInduction || CanResumeInduction)return;
            Record.Begin();
            SaveCourseProgress(CourseStep.Induction,Record.data.id);
            pendingSpot=null;
            radio.Effect("reader",reception.reader.position);Show("brief");
        }
        void WalkTo(int index){
            if(Record.data?.complete!=true)return;
            var answers=Record.Assessment().ToArray();
            reviewIndex=Mathf.Clamp(index,0,answers.Length-1);
            var decision=ReviewDecision(answers[reviewIndex]);
            station=null;reviewConeView=false;
            if(string.IsNullOrEmpty(answers[reviewIndex].placementRule))Move(decision.spawn_anchor_id);
            else MoveAreaView();
            Show("walk");
        }
        void MoveAreaView(){
            Move(transform.TransformPoint(new Vector3(1.10f,1.71f,-4.48f)),transform.TransformPoint(new Vector3(2.50f,.45f,-.53f)));
        }
        void WalkConeView(){
            var answer=Record.Assessment().ElementAt(reviewIndex);
            if(!answer.hasPlacement)return;
            reviewConeView=!reviewConeView;
            var rule=Record.waitingFloor;
            if(reviewConeView)Move(transform.TransformPoint(answer.placementView=="floor"?answer.placementEye:answer.placementView=="junction"?rule.sideEye:rule.approachEye),
                transform.TransformPoint(new Vector3(answer.coneX,0,answer.coneZ)));
            else MoveAreaView();
            Show("walk");
        }
        Decision ReviewDecision(Attempt answer)=>Record.course.variants.First(v=>v.phase=="assessment").tasks.First(t=>t.task_id==(string.IsNullOrEmpty(answer.condition)?answer.task:"D2"));
        void WalkPanel(){
            var answers=Record.Assessment().ToArray();
            var answer=answers[reviewIndex];var decision=ReviewDecision(answer);
            bool gate=decision.interaction_mode=="route_gate",tray=decision.interaction_mode=="file_ticket";
            string group=gate?"gate":tray?"station":"zone_b";
            bool area=!string.IsNullOrEmpty(answer.placementRule);
            bool trial=!string.IsNullOrEmpty(answer.condition),reported=!string.IsNullOrEmpty(answer.reportLocation);
            if(area){
                Vector3? spot=answer.hasPlacement?new Vector3(answer.coneX,0,answer.coneZ):null;
                if(answer.condition=="clear")walkthrough.Pin(packing.tote.position,anchorEye,"BENCH B TOTE",true,true);
                else walkthrough.WaitingArea(answer.waitingArea,anchorEye,spot);
                if(spot.HasValue){
                    PositionCone(spot.Value);
                    walkthrough.Pin(transform.TransformPoint(spot.Value),anchorEye,"YOUR CONE",false,false);
                }
            }else{
                groups[group].SetActive(true);
                bool matched=reported?answer.stationCorrect:answer.correct;
                if(answer.choice!="skip"&&!matched)
                    walkthrough.Pin(pads[group+"/"+answer.choice].position,anchorEye,"YOUR CHOICE",false,tray);
                walkthrough.Pin(pads[group+"/"+decision.correct_choice_id].position,anchorEye,matched?"CHOICE MATCHED":"BRIEFED LOCATION",true,tray);
                if(answer.choice!="skip"&&!gate){
                    var selected=pads[group+"/"+answer.choice];
                    var prop=tray?ticket:ghost;
                    prop.transform.SetPositionAndRotation(selected.position+Vector3.up*(tray?.021f:.15f),selected.rotation);
                    prop.SetActive(true);
                }
            }
            if(area){
                ui.position=anchorEye+heading*new Vector3(-.58f,.12f,1.49f);ui.rotation=Look(ui.position-anchorEye);
            }else ui.SetPositionAndRotation(anchorEye+heading*new Vector3(0,.345f,1.31f),heading);
            Box(ui,Vector3.zero,new(1.04f,.40f,.016f),BayModel.Slate);
            Text("TRAINER WALKTHROUGH    "+(reviewIndex+1)+" / "+answers.Length,-.485f,.155f,.026f,BayModel.Gold);
            if(answer.hasPlacement)Button("locate",reviewConeView?"SHOW AREA":"SHOW CONE",.352f,.15f,.276f,.053f,false);
            Text(trial?(answer.condition=="clear"?"Clear walkway":"Blocked walkway"):gate?"Pedestrian gate":tray?"Reporting station":"Waiting position",-.485f,.096f,.041f,BayModel.Ivory);
            string first=answer.choice=="skip"?"You skipped this decision.":"Your choice · "+answer.label;
            if(trial)first=answer.label+" · "+(string.IsNullOrEmpty(answer.firstResponse.action)?"No action":answer.firstResponse.hinted?"After a hint":"Before any hint");
            if(reported)first=BenchShift.Location(answer.reportLocation)+" · "+BenchShift.Observation(answer.reportObservation);
            Text(first,-.485f,.026f,.030f,BayModel.Ivory);
            string result=area?(answer.hasPlacement?(answer.correct?"Inside the briefed waiting area":"Outside the briefed waiting area")+(answer.assisted?" · hint used":""):"Hatching shows the briefed waiting area."):
                answer.correct?(answer.assisted?"Matched the briefing with a hint.":"Matched the briefing independently."):"Briefed location · "+answer.expected;
            if(trial&&answer.condition=="clear")result=answer.toteCollected?"Collected the blue tote at Bench B.":"The marked route to the tote was open.";
            if(trial&&answer.condition=="blocked"&&!answer.hasPlacement)result=answer.firstResponse.action=="wait"?"Waiting spot skipped. Hatching shows the briefed area.":"The pallet blocked the marked route.";
            if(reported)result=(answer.stationCorrect?"Station matched":"Review station")+" · "+(answer.reportAccurate?"Report matched":"Review report details");
            Text(result,-.485f,-.029f,.028f,BayModel.Ivory);
            Button("review","DEBRIEF",-.355f,-.133f,.25f,.067f,false);
            if(reviewIndex>0)Button("walkBack","PREVIOUS",0,-.133f,.28f,.067f,false);
            Button(reviewIndex==answers.Length-1?"walkDone":"walkNext",reviewIndex==answers.Length-1?"FINISH":"NEXT DECISION",.325f,-.133f,.33f,.067f,true);
        }
        static string Wrap(string value,int width){
            var words=value.Split(' ');var lines=new List<string>();string line="";
            foreach(var word in words){if(line.Length+word.Length+1>width&&line.Length>0){lines.Add(line);line="";}line+=(line.Length>0?" ":"")+word;}
            lines.Add(line);return string.Join("\n",lines);
        }
        void Action(string id){
            if(id=="replayTask"&&taskLines!=null){
                radio.ReadTask(taskLines);
                return;
            }
            if(Learning){
                if(id=="skipCoach"){BeginOrder();return;}
                if(id=="coachReplay"){radio.ReadTask(ControlCue);return;}
                if(id=="coachExit"){Move("entry");Show("home");return;}
            }
            if(screen=="activities" && id=="tour"){StartWorks();return;}
            if(screen=="activities" && id=="cover"){StartCover();return;}
            if(Covering){CoverAction(id);return;}
            if(ReviewAction(id))return;
            if(screen=="activities"&&id==SequenceAction)Show("home");
            if(id=="activities"&&screen=="home"){Show("activities");return;}
            if(id=="mission"&&(screen=="home"||screen=="workDone")){StartMission();return;}
            if(OnShift && shift.mode==ShiftMode.Free && id.StartsWith("try",StringComparison.Ordinal) && Enum.TryParse<Duty>(id.Substring(3),out var stationDuty)){
                LaunchWork(ShiftMode.Free,practice:stationDuty);return;
            }
            if(Working && id.StartsWith("reply-",StringComparison.Ordinal)){
                shift.Apply(id.Substring(6));AdvanceTeam();return;
            }
            if(screen=="team" && id.StartsWith("team",StringComparison.Ordinal)&&Enum.TryParse<Station>(id.Substring(4),out var slot)){
                StartTeam(slot);return;
            }
            if((screen=="jobs"||screen=="jobs2")&&id.StartsWith("job",StringComparison.Ordinal)&&Enum.TryParse<Job>(id.Substring(3),out var role)){
                LaunchWork(ShiftMode.Training,false,role);return;
            }
            if(screen=="movement"&&SelectTurn(id)){Show(screen);return;}
            switch(id){
                case "team":case "simulator":case "jobs":case "jobs2":case "special":case "leaveWork":Show(id);break;
                case "endWork":shift=null;Show("simulator");break;
                case "career":shift=career.Restore();LaunchWork(ShiftMode.Career,shift!=null);break;
                case "assessment":LaunchWork(ShiftMode.Assessment);break;
                case "scenario":LaunchWork(ShiftMode.Scenario);break;
                case "resumeWork":LaunchWork(shift.mode,true);break;
                case "guidedWork":LaunchWork(ShiftMode.Training);break;
                case "roster":Show(id);break;
                case "dayWork":LaunchWork(ShiftMode.Day);break;
                case "extendedWork":LaunchWork(ShiftMode.Extended);break;
                case "fullWork":LaunchWork(ShiftMode.Full);break;
                case "freeWork":LaunchWork(ShiftMode.Free);break;
                case "moreWork":LaunchWork(shift.mode,false,shift.role);break;
                case "continueWork":Show("work");break;
                case "movement":if(screen=="home")Show(id);break;
                case "welcome":Show("home");break;
                case "useTeleport":case "useWalking":SetSmoothWalking(id=="useWalking");Show("home");break;
                case "dispatch":StartDispatch();break;
                case "quickShift":StartDemo();break;
                case "startAgain":
                    if(screen=="home" && progress.step==CourseStep.Finished){
                        Record.Clear();demo.visitor=new DemoVisit();savedShortState=null;SaveCourseProgress(CourseStep.ShortShift);Show("home");
                    }
                    break;
                case "reception":if(screen=="workStopped"||team!=null||shift?.mode==ShiftMode.Free){EndLink();shift=null;}taskCardHidden=false;Move("entry");Show("home");break;
                case "start":VisitDesk();break;
                case "deskButton":SignIn();break;
                case "cancelDesk":Show(checkinFrom);break;
                case "begin":if((screen=="brief"||screen=="handover")&&screen==Record.data?.stage){Record.StartVisit();EnterRecord();}break;
                case "next":if(screen=="feedback"&&Record.data?.stage=="feedback"){Record.Next();EnterRecord();}break;
                case "resume":if(CanResumeInduction)EnterRecord();else Show("home");break;
                case "menu":if(screen=="task"||screen=="collect"||screen=="credits"){RequireCenteredSticks();Show("menu");}break;
                case "credits":Show("credits");break;
                case "close":if(screen=="menu" && (Record.data?.stage=="task"||Record.data?.stage=="collect")){RequireCenteredSticks();Show(Record.data.stage);}break;
                case "toggleWorkOrder":
                    if(screen=="menu" && Record.data?.stage=="task"){
                        taskCardHidden=!taskCardHidden;
                        if(!taskCardHidden){anchorEye=head.position;heading=LevelHeadHeading();}
                        Show("task");
                    }
                    break;
                case "stations":EnterTask();break;
                case "inspect":Inspect();break;
                case "continueRoute":ChooseRoute("continue");break;
                case "waitRoute":ChooseRoute("wait");break;
                case "collectTote":PickUpTote();break;
                case "locA":ReportField("a",null);break;
                case "locB":ReportField("b",null);break;
                case "sawPallet":ReportField(null,"pallet");break;
                case "sawCarton":ReportField(null,"carton");break;
                case "sawClear":ReportField(null,"clear");break;
                case "editReport":reportLocation=null;reportObservation=null;Show("task");break;
                case "finishReply":Record.HearReply();Move("entry");Show("debrief");break;
                case "sayAgain":radio.Replay();break;
                case "sound":radio.Toggle();if(Learning&&radio.SoundOn)radio.ReadTask(ControlCue);if(soundLabel)soundLabel.text=SoundLabel;
                    if(taskLines!=null){
                        replayTaskLabel.text=ReplayLabel;
                        if(radio.SoundOn)radio.ReadTask(taskLines);
                    }
                    break;
                case "hint":Record.Hint();Show("task");Tip(Record.RouteTrial?(Record.MarkingSpot?"Use the marked approach when choosing a spot.":"Check whether the marked route to the tote is clear."):
                    Record.FreeConeTask?"Wait on Bench B's marked route before the load.":Wrap(Record.Current.hint.text,60));break;
                case "pause":PauseVisit();break;
                case "restartTask":if(screen=="menu"||screen=="pause"||screen=="collect")RestartInductionTask();break;
                case "review":case "walkDone":Move("entry");Show("debrief");break;
                case "detail":Show("detail");break;
                case "fieldcheck":Show("fieldcheck");break;
                case "observation":observationVisit=1;Show("observation");break;
                case "coached":case "unaided":case "unobserved":
                    Record.ObserveControls(id=="unobserved"?"":id,observationVisit);
                    if(Record.PairedAssessment&&observationVisit==1){observationVisit=2;Show("observation");}else Show("debrief");break;
                case "confirmSpot":if(screen=="task"&&Record.FreeConeTask&&owner<0&&pendingSpot.HasValue)Submit(null,pendingSpot);break;
                case "walk":WalkTo(0);break;
                case "walkNext":WalkTo(reviewIndex+1);break;
                case "walkBack":WalkTo(reviewIndex-1);break;
                case "locate":WalkConeView();break;
            }
        }
        void Submit(string id,Vector3? spot=null){
            string mode=Mode;var where=station;
            bool saved=spot.HasValue?Record.CommitSpot(spot.Value,pendingView,pendingEye):
                Record.ReportTask?Record.CommitReport(id,reportLocation,reportObservation):Record.Commit(id);
            if(!saved)return;
            Stow();pendingSpot=null;
            string group=mode=="route_gate"?"gate":mode=="file_ticket"?"station":"zone_"+Side;
            var at=spot.HasValue?transform.TransformPoint(spot.Value):pads[group+"/"+id].position;
            radio.Effect(mode=="route_gate"?"latch":mode=="file_ticket"?"paper":"rubber",at);
            station=null;
            if(mode=="route_gate"&&id!="vehicle_shortcut")Move(marks["gate/"+id].view);
            else if(where!=null)Move("report_view");
            Show(Record.data.stage);
            if(mode=="place_marker"&&Record.data.stage=="feedback"){
                if(spot.HasValue)PositionCone(spot.Value);
                else{ghost.SetActive(true);ghost.transform.position=pads["zone_"+Side+"/"+id].position+Vector3.up*.15f;}
            }
        }
        bool CanPick(HandPose h,Transform tool)=>CanPick(h,tool.position);
        bool CanPick(HandPose h,Vector3 position){
            if(Vector3.Distance(h.position,position)<.18f)return true;
            Vector3 delta=position-h.origin,dir=h.aim*Vector3.forward;float along=Vector3.Dot(delta,dir);
            return along>0 && along<1.15f && (delta-along*dir).magnitude<.095f;
        }
        bool InTray(HandPose h){
            if(station==null||Vector3.Distance(h.position,gripStart)<.08f)return false;
            Vector3 p=pads["station/"+station].InverseTransformPoint(ticket.transform.position);
            return Mathf.Abs(p.x)<.19f&&Mathf.Abs(p.z)<.14f&&p.y>-.045f&&p.y<.17f;
        }
        void BadgeInput(int i,HandPose pose,bool grab,bool drop){
            var hand=hands[i];
            if(grab&&owner<0&&CanPick(pose,reception.badge)){
                owner=i;gripStart=pose.position;hand.pressed=null;
                reception.Hold(hand.grip);hand.Pulse(.31f,.032f);Tip("Touch the pass to the lit reader while holding the grip.");
            }
            if(owner!=i)return;
            if(pose.grip&&Vector3.Distance(gripStart,pose.position)>.07f&&reception.TouchesReader()){
                hand.Pulse(.56f,.07f);Action("deskButton");
            }else if(drop){Stow();Tip("Pass returned. Grip the pass and touch the reader.");}
        }
        public void InputFrame(int i,HandPose p,float elapsed=-1f){
            var hand=hands[i];
            hand.TrackGrip(p);
            if(OnShift)FollowTools();
            if(!p.tracked){
                if(gripOwner==i)ReleaseStock();
                if(floorHand==i)EndFloorAim();
                hand.stickLatched=true;
                if(i==0)walkVelocity=Vector2.zero;else turning=false;
                if(screen=="task" && (owner==i || hand.pressed!=null))PauseVisit();
                else if(owner==i)Stow();
                hand.pressed=null;hand.hover=null;
                hand.syncTriggerAndGrip=true;hand.menuWas=hand.secondaryWas=false;
                hand.Paint(p,Vector3.zero,false,false);return;
            }
            if(hand.syncTriggerAndGrip){
                // A button already held when tracking returns has no new press edge.
                hand.triggerWas=p.trigger;hand.gripWas=p.grip;hand.syncTriggerAndGrip=false;
            }
            bool triggerDown=p.trigger&&!hand.triggerWas,triggerUp=!p.trigger&&hand.triggerWas,grab=p.grip&&!hand.gripWas,drop=!p.grip&&hand.gripWas,menu=p.menu&&!hand.menuWas;
            hand.triggerWas=p.trigger;hand.gripWas=p.grip;hand.menuWas=p.menu;
            bool secondary=p.secondary&&!hand.secondaryWas;hand.secondaryWas=p.secondary;
            if(!pausedBySystem && Covering && (secondary || menu)){
                RequireCenteredSticks();
                Show(screen=="cover"?"coverPause":"cover");return;
            }
            if(!pausedBySystem&&Learning&&menu){
                if(lesson==Lesson.Ready)BeginOrder();else radio.ReadTask(ControlCue);
                return;
            }
            if(!pausedBySystem && (secondary||menu) && (Working||screen=="workPause")){
                RequireCenteredSticks();Show(Working?"workPause":"work",Working&&menu);return;
            }
            if(!pausedBySystem && secondary && (owner<0||screen=="task")){
                EndFloorAim();
                if(IsDemo){ToggleDemoGuide();return;}
                if(IsDispatch && screen!="dispatchDone"){ToggleDispatchControls();return;}
                if(screen=="task"||screen=="collect"||screen=="menu"){Action(screen=="menu"?"close":"menu");return;}
            }
            if(Working&&!pausedBySystem&&HandleStock(i,p,grab,drop))return;
            if(!pausedBySystem&&MovementInput(i,p,elapsed>=0?elapsed:Time.unscaledDeltaTime))return;
            if(IsDispatch){if(!pausedBySystem)DispatchInput(i,p,triggerDown,triggerUp,menu);return;}
            if(IsDemo){if(!pausedBySystem)DemoInput(i,p,triggerDown,triggerUp,menu);return;}
            bool free=screen=="task"&&Record.FreeConeTask;
            Vector3 dir=p.aim*Vector3.forward;int mask=screen=="task"?(1<<8)|(1<<9):1<<9;
            if(WorkModal || screen=="coverPause")mask=1<<ShortControlsLayer;
            else if(free||Working||screen=="cover")mask|=1<<WaitingFloor.SurfaceLayer;
            HitZone z=null;var end=p.origin+dir*1.3f;
            bool hitSurface=Physics.Raycast(p.origin,dir,out var hit,Working||screen=="cover"?3.5f:24,mask);
            if(hitSurface){if(hit.collider.gameObject.layer!=WaitingFloor.SurfaceLayer)z=hit.collider.GetComponent<HitZone>();end=hit.point;}
            Vector3 floorPoint=default;
            bool onFloor=free&&hitSurface&&Record.waitingFloor.TryPoint(hit,transform,out floorPoint);
            if(screen=="cover" && z && z.kind!="cover")z=null;
            if(Working && !WorkModal && z && z.kind!="work")z=null;
            if(!Working && z && z.kind=="work")z=null;
            string key=z?z.kind+"/"+z.id:null;
            bool carryingClose=owner==i&&(screen=="checkin"||(screen=="task"&&Mode=="file_ticket"));
            hand.Paint(p,end,z!=null||(owner==i&&onFloor),!carryingClose);
            if(pausedBySystem)return;
            if(key!=null && key!=hand.hover)hand.Pulse(.09f,.014f);hand.hover=key;
            if(menu&&owner<0&&reception.root.gameObject.activeSelf){
                trackedRestHeight=head.localPosition.y;
                PlaceRig(head.position,Look(head.forward));
                reception.Position(head.position,Look(head.forward));receptionHeightTime=0;
                hand.pressed=null;hand.Pulse();Physics.SyncTransforms();return;
            }
            if(menu && (screen=="task"||screen=="collect"||screen=="menu")){
                bool open=screen!="menu";
                Action(open?"menu":"close");
                if(open)radio.Replay();
                return;
            }
            if(triggerDown && owner<0 && z){hand.pressed=key;hand.pressedRevision=revision;if(z.kind=="gate"){armed=true;Tip("Release to enter this gate. Aim away to cancel.");}}
            if(triggerUp){
                bool matched=hand.pressed!=null&&key==hand.pressed&&hand.pressedRevision==revision;hand.pressed=null;
                if(armed){armed=false;if(screen=="task")Tip(DefaultTip());}
                if(matched&&z&&owner<0){
                    if(screen=="cover" && z.kind=="cover"){CoverInput(z,i);return;}
                    if(Working && z.kind=="work"){WorkAction(z,i);return;}
                    if(z.kind=="button"){hand.Pulse();Action(z.id);return;}
                    if(z.kind=="tote"&&screen=="collect"){hand.Pulse();Action("collectTote");return;}
                    if(z.kind=="placed"&&free){hand.Pulse();Action("confirmSpot");return;}
                    if(z.kind=="gate"&&screen=="task"){hand.Pulse(.55f,.065f);Submit(z.id);return;}
                    if(z.kind=="station"&&screen=="task"&&owner<0){station=z.id;Move(marks["station/"+station].view);Show("task");hand.Pulse();return;}
                }
            }
            if(screen=="home"&&grab&&CanPick(p,reception.badge))VisitDesk();
            if(screen=="collect"&&grab&&((z&&z.kind=="tote")||CanPick(p,packing.tote.position+Vector3.up*.12f))){hand.Pulse();Action("collectTote");return;}
            if(screen=="checkin"){BadgeInput(i,p,grab,drop);return;}
            if(screen!="task"||Mode=="route_gate")return;
            GameObject tool=Mode=="place_marker"?cone:ticket;
            bool pointingAtCone=free&&z&&z.kind=="placed";
            if(grab&&owner<0&&tool.activeSelf&&(pointingAtCone||CanPick(p,tool.transform))){
                if(Record.ReportTask&&!TicketReady){Tip(reportLocation==null?"Select the walkway first.":"Select what you observed first.");return;}
                owner=i;gripStart=p.position;hand.pressed=null;
                tool.transform.SetParent(hand.grip,false);tool.transform.localPosition=new(0,0,.047f);tool.transform.localRotation=Quaternion.identity;
                if(free)RefreshPending();
                hand.Pulse(.4f,.045f);
                Tip(free?"Release to preview your spot.":Mode=="place_marker"?"Aim at a floor circle. Release to mark it.":"Move the ticket into the tray opening and let go.");
            }
            if(owner!=i)return;
            if(free){
                ghost.SetActive(onFloor);
                if(onFloor)PositionCone(floorPoint);
                Tip(onFloor?"Release to preview your spot.":"Aim at a clear patch of floor.");
                if(drop){
                    if(onFloor){pendingSpot=floorPoint;pendingView=viewpointId;pendingEye=transform.InverseTransformPoint(head.position);hand.Pulse(.38f,.045f);}
                    Stow();ResetTool();RefreshPending();
                    if(!onFloor)Tip(pendingSpot.HasValue?"Previous spot kept. Move or confirm it.":"Grip again and aim at a clear patch of floor.");
                }
                return;
            }
            bool marking=Mode=="place_marker",inside=marking?(z&&z.kind=="zone"):InTray(p);
            ghost.SetActive(marking&&inside);if(marking&&inside)ghost.transform.position=pads["zone_"+Side+"/"+z.id].position+Vector3.up*.15f;
            if(!marking)Tip(inside?"Release the side grip to file the ticket.":"Move the ticket over the tray opening.");
            if(drop){string answer=inside?(marking?z.id:station):null;Stow();ResetTool();
                if(answer!=null){hand.Pulse(.55f,.065f);Submit(answer);}else Tip(marking?"Grip the cone again.":"Grip the ticket again.");}
        }
    }
}
