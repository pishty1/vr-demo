#if UNITY_EDITOR || FIRST_SHIFT_DEVICE_QA
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using FirstShift;

public static class WarehouseScenario
{
    // The editor and the isolated headset check drive the same native handlers and colliders.
    public static void Exercise(WarehouseTrainer trainer,string folder,Action<string> preview=null)
    {
        var head=GameObject.Find("Eyes").transform;
        void Preview(string name){
            if(preview==null)return;
            trainer.InputFrame(0,default);trainer.InputFrame(1,default);
            preview(name);
        }
        int hand=1;
        void Check(bool ok,string detail){if(!ok)throw new Exception("Native acceptance: "+detail);}
        HitZone Find(string kind,string id,bool closest=false){
            var zones=UnityEngine.Object.FindObjectsByType<HitZone>(FindObjectsSortMode.None).Where(z=>z.kind==kind&&z.id==id).ToArray();
            Check(zones.Length>0,"missing "+kind+"/"+id);return closest?zones.OrderBy(z=>Vector3.Distance(head.position,z.transform.position)).First():zones.OrderByDescending(z=>z.transform.position.y).First();
        }
        void Frame(Vector3 from,Vector3 towards,bool trigger=false,bool grip=false,bool menu=false,Vector2 stick=default,bool secondary=false){
            var q=Quaternion.LookRotation((towards-from).normalized,Vector3.up);
            trainer.InputFrame(hand,new HandPose{tracked=true,trigger=trigger,grip=grip,menu=menu,secondary=secondary,stick=stick,position=from,origin=from,aim=q,rotation=q},1f/72);
        }
        var layout=JsonUtility.FromJson<BayLayout>(Resources.Load<TextAsset>("Bay/layout").text);
        Vector3 FloorAt(string name){var p=BayModel.Point(layout.views.Single(v=>v.id==name).eye);p.y=0;return p;}
        void Jump(string name)=>PointAndMove(FloorAt(name));
        void PointAndMove(Vector3 floor){
            var from=head.position;
            Frame(from,floor);
            Frame(from,floor,stick:Vector2.up);Check(Vector3.Distance(from,head.position)<.002f,"moved before stick release");
            Frame(from,floor);
        }
        void Tap(string kind,string id){
            var from=head.position;var p=Find(kind,id).transform.position;
            Frame(from,p);Frame(from,p,true);Frame(from,p);
        }
        void Button(string id){
            if(GameObject.Find("activities hit")&&(id=="simulator"||id=="quickShift"||id=="start"||id=="startAgain"||id=="resume"||id=="dispatch"))
                Tap("button","activities");
            Tap("button",id);
        }
        void Guide(){Frame(head.position,head.position+head.forward,secondary:true);Frame(head.position,head.position+head.forward);}
        void Primary(){Frame(head.position,head.position+head.forward,menu:true);Frame(head.position,head.position+head.forward);}

        void Lift(string id){
            var p=GameObject.Find(id).transform.position;var aim=p+head.forward;
            Frame(p,aim);Frame(p,aim,false,true);Check(GameObject.Find(id).transform.parent.name.EndsWith("Hand"),"unheld "+id);
        }
        void Mark(string id){
            Lift("cone");var p=GameObject.Find("stand").transform.position;var target=Find("zone",id).transform.position;
            Frame(p,target,false,true);Frame(p,target);
        }
        void DropAt(Vector3 target){
            Lift("cone");var p=GameObject.Find("stand").transform.position;
            Frame(p,target,false,true);Frame(p,target);
        }
        Vector3 ConeSpot(){var p=GameObject.Find("Floor cone").transform.position;p.y=0;return p;}
        int CountTargets(string kind)=>UnityEngine.Object.FindObjectsByType<HitZone>(FindObjectsSortMode.None).Count(z=>z.kind==kind);
        void FileTicket(string id,string location="locB",string observation="sawPallet"){
            Tap("station",id);
            if(trainer.Record.ReportTask){
                Check(!trainer.Record.Commit(id)&&!trainer.Record.CommitReport(id,"","pallet"),"incomplete report accepted");
                var paper=GameObject.Find("ticket").transform;var at=paper.position;
                Frame(at,at+head.forward);Frame(at,at+head.forward,false,true);Frame(at,at+head.forward);
                Check(!paper.parent.name.EndsWith("Hand"),"blank ticket could be filed");
                Check(!GameObject.Find(observation+" hit"),"report exposed observations before the location");
                Button(location);Check(GameObject.Find(observation+" hit") && !GameObject.Find(location+" hit"),"report did not advance to its observation");
                Button("editReport");Check(GameObject.Find(location+" hit") && !GameObject.Find(observation+" hit"),"editing the report did not return to location");
                Button(location);Button(observation);
                Check(!GameObject.Find(observation+" hit") && GameObject.Find("Training panel").GetComponentsInChildren<TextMesh>().Any(t=>t.text=="Pick up the ticket"),"completed form did not advance to the ticket");
                Preview("handover-ticket");
            }
            Lift("ticket");var tray=GameObject.Find("station-"+id).transform;
            var p=tray.position+Vector3.up*.058f-tray.forward*.04f;
            Frame(p,p+tray.forward,false,true);Frame(p,p+tray.forward);
        }
        var voice=GameObject.Find("Supervisor radio").GetComponent<AudioSource>();
        var script=JsonUtility.FromJson<ShiftRadio.Script>(Resources.Load<TextAsset>("Radio/lines").text).lines.ToDictionary(l=>l.id,l=>l.text);
        var fan=GameObject.Find("Extractor sound").GetComponent<AudioSource>();
        var scanner=GameObject.Find("Parcel scanner sound").GetComponent<AudioSource>();
        Check(scanner.clip.name=="scanner"&&scanner.spatialBlend==1&&scanner.transform.parent.name=="Handheld scanner","scanner sound is detached from the picker");
        var toteRoot=GameObject.Find("Blue dispatch tote").transform;
        Check(Physics.Raycast(toteRoot.position+Vector3.up,Vector3.down,out var toteHit,1.2f,1<<WaitingFloor.SurfaceLayer)&&toteHit.collider.transform==toteRoot,"floor pointer passed through the tote");
        Check(fan.clip.name=="vent"&&fan.loop&&fan.spatialBlend==1,"ventilation is not a spatial loop");
        Check(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length==1,"listener count");
        void CheckAudio(string id){
            Check(voice.clip && voice.clip.name==id,"wrong radio audio for "+id);
            if(id=="dispatch-scan")
                Check(voice.clip.length>=.30f && voice.clip.length<=.65f,"scanning announcement does not fit the reader dwell");
            else Check(voice.clip.samples>20000,"incomplete radio audio for "+id);
        }
        void CheckCue(string id){
            CheckAudio(id);
            var displayed=GameObject.Find("Training panel").GetComponentsInChildren<TextMesh>().Select(t=>t.text);
            Check(string.Join(" ",displayed).Replace("\n"," ").Contains(script[id]),"missing or incomplete caption for "+id);
        }
        var receptionStation=GameObject.Find("Reception station").transform;
        var welcome=GameObject.Find("Training panel").transform;
        void SettleHeight(float height){
            for(int frame=0;frame<55;frame++)trainer.FitReceptionHeight(height,1f/72);
        }
        var seatedPose=new Vector3(0,1.05f,0);
        trainer.ApplyHeadPose(new Vector3(0,2.2f,0),Quaternion.identity);
        trainer.ApplyHeadPose(seatedPose,Quaternion.identity);
        trainer.TickWarehouse(.01f);
        Check(GameObject.Find("Task narration").GetComponent<AudioSource>().clip.name=="coach-welcome","missing tracked welcome");
        var originalEye=head.position;
        Check(Mathf.Abs(originalEye.y-1.65f)<.003f,"seated headset started below the visitor eye height");
        var relativeHand=new Vector3(.18f,-.31f,.24f);
        var gripWorld=head.parent.TransformPoint(seatedPose+relativeHand);
        Check(Vector3.Distance(gripWorld-originalEye,head.parent.rotation*relativeHand)<.003f,"seated height moved the hand relative to the eyes");
        var lean=new Vector3(.08f,-.12f,.03f);
        trainer.ApplyHeadPose(seatedPose+lean,Quaternion.identity);
        Check(Vector3.Distance(head.position-originalEye,head.parent.rotation*lean)<.003f,"seated calibration flattened a natural lean");
        trainer.ApplyHeadPose(seatedPose,Quaternion.identity);
        trainer.ApplyHeadPose(new Vector3(.24f,1.85f,.13f),Quaternion.Euler(0,42,0));
        Check(Vector3.Distance(head.position,originalEye)<.003f,"changed tracking origin displaced the visitor");
        trainer.ApplyHeadPose(seatedPose,Quaternion.identity);
        Debug.Log("FIRST_SHIFT_SEATED_HEIGHT PASS 1.05 m and 1.85 m tracking origins maintain a 1.65 m visitor, hand offset and natural lean");
        SettleHeight(1.05f);
        Check(Mathf.Abs(welcome.position.y-.92f)<.01f&&welcome.parent==receptionStation,"seated visitor cannot read the welcome panel");
        var pass=receptionStation.Find("Reception desk/Visitor pass");
        Check(pass.position.y<1.05f&&1.05f-pass.position.y<.46f,"seated pass is out of reach");
        SettleHeight(1.12f);Check(Mathf.Abs(receptionStation.position.y-1.05f)<.01f,"small head movements shifted the desk");
        SettleHeight(1.85f);Check(Mathf.Abs(welcome.position.y-1.72f)<.01f,"standing visitor kept the seated desk");
        var foot=GameObject.Find("Pedestal foot").GetComponent<Renderer>();
        Check(Mathf.Abs(foot.bounds.min.y)<.005f,"height adjustment lifted the pedestal off the floor");
        Frame(head.position,head.position+head.forward,menu:true);Frame(head.position,head.position+head.forward);
        Check(trainer.Record.data==null&&Mathf.Abs(receptionStation.position.y-1.65f)<.003f,"reception shortcut did not calibrate the visitor and desk");
        SettleHeight(originalEye.y);Preview("welcome");
        var facing=head.forward;
        float TurnFromStart()=>Vector3.SignedAngle(Vector3.ProjectOnPlane(facing,Vector3.up),Vector3.ProjectOnPlane(head.forward,Vector3.up),Vector3.up);
        void Turn(Vector2 stick)=>Frame(head.position,head.position+head.forward,stick:stick);
        Check(trainer.SnapTurnDegrees==15,"unexpected default turn step");
        var leanedPose=seatedPose+new Vector3(.19f,-.04f,.11f);
        trainer.ApplyHeadPose(leanedPose,Quaternion.identity);
        var leanedEye=head.position;
        Turn(Vector2.zero);Turn(Vector2.right*.45f);
        Check(Mathf.Abs(TurnFromStart())<.1f,"small stick deflection turned the view");
        Turn(Vector2.right);
        Check(Mathf.Abs(TurnFromStart()-15)<.1f && Vector3.Distance(leanedEye,head.position)<.002f,"full stick deflection did not turn exactly 15 degrees about the leaned eye");
        if(Application.isPlaying){
            var blink=GameObject.Find("Teleport fade").GetComponent<Renderer>();
            Check(blink.enabled && blink.sharedMaterial.color.a>.99f,"turn exposed the change of heading before the blink");
        }
        for(int n=0;n<120;n++)Turn(Vector2.right);
        Turn(Vector2.left);
        Frame(head.position,FloorAt("junction"),stick:Vector2.up);Frame(head.position,FloorAt("junction"));
        Check(Vector3.Distance(leanedEye,head.position)<.002f && Mathf.Abs(TurnFromStart()-15)<.1f,"holding or rolling the turn stick repeated a turn or committed a teleport");
        trainer.InputFrame(hand,default);Turn(Vector2.left);Turn(Vector2.zero);
        Check(Mathf.Abs(TurnFromStart()-15)<.1f,"returning controller fired a held turn");
        Turn(Vector2.left);Turn(Vector2.zero);
        Check(Mathf.Abs(TurnFromStart())<.1f,"recentered stick did not rearm turning");
        trainer.SetSnapTurnDegrees(30);
        Turn(Vector2.zero);Turn(Vector2.right);Turn(Vector2.zero);
        Check(Mathf.Abs(TurnFromStart()-30)<.1f,"alternate turn did not turn exactly 30 degrees");
        Turn(Vector2.left);Turn(Vector2.zero);
        trainer.SetSnapTurnDegrees(0);
        Turn(Vector2.zero);Turn(Vector2.right);Turn(Vector2.zero);
        Check(Mathf.Abs(TurnFromStart())<.1f && Vector3.Distance(leanedEye,head.position)<.002f,"disabled stick turning displaced the view");
        trainer.ApplyHeadPose(leanedPose,Quaternion.Euler(0,24,0));
        Check(Mathf.Abs(TurnFromStart()-24)<.1f,"disabling stick turns also disabled physical head turning");
        trainer.ApplyHeadPose(leanedPose,Quaternion.identity);
        trainer.SetSnapTurnDegrees(15);
        trainer.ApplyHeadPose(seatedPose,Quaternion.identity);
        Frame(head.position,FloorAt("junction"),stick:Vector2.up);trainer.InputFrame(hand,default);
        Frame(head.position,FloorAt("junction"),stick:Vector2.up);Frame(head.position,FloorAt("junction"));
        Check(Vector3.Distance(originalEye,head.position)<.035f,"tracking loss committed a teleport");
        Turn(Vector2.right);Turn(Vector2.zero);
        Check(Mathf.Abs(TurnFromStart()-15)<.1f,"floor teleport test did not start from a turned heading");
        trainer.ApplyHeadPose(seatedPose,Quaternion.Euler(90,0,0));
        var lookingDown=head.rotation;var turnedRig=head.parent.rotation;
        var crossAisle=new Vector3(0,0,-5.65f);
        PointAndMove(crossAisle);
        Check(GameObject.Find("Dispatch hall") && !GameObject.Find("Printed dispatch label") && CountTargets("dispatch")==0,
            "dispatch hall closed or order active before induction");
        Preview("open-dispatch");
        PointAndMove(new(0,0,-8.36f));
        Check(Mathf.Abs(head.position.z+8.36f)<.05f && trainer.Record.data==null,"dispatch floor inaccessible at startup");
        PointAndMove(crossAisle);
        var inbound=new Vector3(10.5f,0,-5.65f);
        var rayDirection=(inbound-head.position).normalized;
        Physics.Raycast(head.position,rayDirection,out var inboundHit,24,1<<WaitingFloor.SurfaceLayer);
        PointAndMove(inbound);
        Check(Vector2.Distance(new(head.position.x,head.position.z),new(inbound.x,inbound.z))<.06f &&
            Mathf.Abs(trainer.Record.waitingFloor.floor.maxX-trainer.Record.waitingFloor.floor.minX-27.96f)<.01f,$"doubled receiving floor is unreachable at {head.position}, ray {inboundHit.point} {inboundHit.normal}");
        Preview("inbound-stock");
        PointAndMove(crossAisle);PointAndMove(new Vector3(originalEye.x,0,originalEye.z));
        var landing=FloorAt("junction");
        PointAndMove(landing);
        Check(Vector3.Distance(originalEye,head.position)>1 && Mathf.Abs(head.position.y-1.65f)<.003f &&
            Vector2.Distance(new(head.position.x,head.position.z),new(landing.x,landing.z))<.05f &&
            trainer.Record.data==null,"floor-pointed teleport missed the landing, changed height or started an induction");
        Check(Quaternion.Angle(lookingDown,head.rotation)<.1f && Quaternion.Angle(turnedRig,head.parent.rotation)<.1f,
            "teleporting while looking straight down changed the tracked view or rig heading");
        trainer.ApplyHeadPose(seatedPose,Quaternion.identity);
        Check(Mathf.Abs(TurnFromStart()-15)<.1f,"looking up after teleport lost the selected heading");
        Turn(Vector2.left);Turn(Vector2.zero);
        var betweenStations=new Vector3(-.91f,0,-3.42f);
        hand=0;Frame(head.position,betweenStations);
        Check(!trainer.SmoothWalking,"continuous walking enabled by default");
        var beforeAim=head.position;
        for(int n=0;n<36;n++)Frame(head.position,betweenStations,stick:Vector2.up);
        Check(Vector3.Distance(beforeAim,head.position)<.002f,"default left stick moved before teleport release");
        Frame(beforeAim,betweenStations);
        Check(Vector2.Distance(new Vector2(head.position.x,head.position.z),new Vector2(betweenStations.x,betweenStations.z))<.05f,"left-controller floor teleport failed");
        trainer.SetSmoothWalking(true);var walkingStart=head.position;
        for(int n=0;n<50;n++)Frame(head.position,head.position+head.forward,stick:Vector2.up);
        float walked=head.position.z-walkingStart.z;
        Check(walked>.30f && walked<.53f,"opt-in left-stick walking exceeded comfortable speed or did not move");
        var stopped=head.position;Frame(stopped,stopped+head.forward);
        Check(Vector3.Distance(stopped,head.position)<.002f,"continued walking after stick release");
        for(int n=0;n<50;n++)Frame(head.position,head.position+head.forward,stick:Vector2.down);
        Check(Vector3.Distance(walkingStart,head.position)<.025f,"left stick did not reverse");
        trainer.SetSmoothWalking(false);
        Debug.Log("FIRST_SHIFT_MOVEMENT PASS heading-preserving teleport, one 30 or 15 degree turn per deflection, off mode, seated eye pivot, tracking loss and optional slow walk");
        hand=1;PointAndMove(new Vector3(.25f,0,-.9f));
        Check(Mathf.Abs(head.position.x-.25f)<.05f,"open vehicle-lane paint acted as an invisible wall");
        PointAndMove(new Vector3(-2.56f,0,-1.15f));PointAndMove(new Vector3(-2.56f,0,1.75f));
        var beforeDenied=head.position;PointAndMove(new Vector3(2.56f,0,1.75f));
        Check(Vector3.Distance(head.position,beforeDenied)<.04f,"teleport passed through the parked lift");
        PointAndMove(new Vector3(-2.56f,0,4.22f));
        Check(Vector3.Distance(head.position,beforeDenied)<.04f,"teleport entered the workbench");
        Primary();
        Check(GameObject.Find("mission hit") && GameObject.Find("activities hit") && !GameObject.Find("quickShift hit") && !GameObject.Find("dispatch hit") && !GameObject.Find("start hit") && !GameObject.Find("Visitor pass"),"later activity unlocked at reception");
        var demoFolder=Path.Combine(folder,"Showcase");
        Button("movement");Button("turn30");Check(trainer.SnapTurnDegrees==30,"30 degree menu setting was ignored");
        Button("turnOff");Check(trainer.SnapTurnDegrees==0,"off menu setting was ignored");
        Button("turn15");Check(trainer.SnapTurnDegrees==15,"15 degree menu setting was ignored");
        Button("useWalking");Check(trainer.SmoothWalking,"slow walking selection was ignored");
        Button("movement");Button("useTeleport");Check(!trainer.SmoothWalking,"teleport selection was ignored");
        DemoFeed Live()=>JsonUtility.FromJson<DemoFeed>(trainer.LiveSnapshot);
        void RemoteNext(string token){
            trainer.QueueCommand(token);trainer.PollDemoRemote(true);
        }
        ShiftChecks.Exercise();
#if UNITY_EDITOR
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder,"ready.json"),trainer.LiveSnapshot);
#endif
        var simFloor=GameObject.Find("Simulator floor");
        Check(simFloor&&GameObject.Find("Scan pedestal")&&GameObject.Find("Receiving yard"),"missing warehouse at reception");
        Preview("sim-clock");Preview("sim-pedestal");Preview("sim-dock");Preview("sim-idle");
        int triangles=0;
        foreach(string name in new[]{"Reader","Cradle","PumpTruck","Forklift","Conveyor","Reserve","Helmet","Cabinet"}){
            var mesh=Resources.Load<Mesh>("Warehouse/"+name);
            var visible=simFloor.transform.parent.GetComponentsInChildren<MeshFilter>().Where(m=>m.sharedMesh==mesh).ToArray();
            Check(mesh&&visible.Length==(name=="Reserve"?3:name=="Helmet"?2:1)&&mesh.subMeshCount==1,"equipment mesh "+name);
            Check(visible.All(m=>m.GetComponent<Renderer>().enabled),"hidden "+name);
            triangles+=visible.Length*(int)mesh.GetIndexCount(0)/3;
        }
        Check(triangles<45000,"equipment mobile budget");
        Physics.SyncTransforms();
        foreach(string name in new[]{"PumpTruck","Forklift","Cabinet","Conveyor"}){
            var prop=GameObject.Find(name);
            Check(prop.GetComponent<Renderer>().bounds.min.y<.01f&&prop.layer==WaitingFloor.SurfaceLayer,"ungrounded "+name);
            var block=prop.GetComponent<BoxCollider>();
            Check(block&&block.enabled&&Physics.CheckSphere(block.bounds.center,.02f,1<<WaitingFloor.SurfaceLayer),"missing collision "+name);
        }
        var cradle=GameObject.Find("Cradle").GetComponent<Renderer>();
        var seat=cradle.transform.position;
        Check(Mathf.Abs(cradle.bounds.min.y-.995f)<.001f,"dock above bench");
        Preview("sim-aisle");Preview("sim-fleet");Preview("sim-truck");Preview("sim-stock");Preview("sim-conveyor");Preview("sim-uniform");Preview("sim-picker");Preview("sim-outbound");
        Button("activities");Preview("sim-activities");Button("tour");
        Check(trainer.touring,"tour entry");
        Preview("works-hall");Preview("works-morning");
        var millRoot=GameObject.Find("Millbrook • Great Hall");
        var newSounds=millRoot.GetComponentsInChildren<AudioSource>().Where(a=>a.name.StartsWith("Mill sound ")).ToArray();
        Check(newSounds.Length==5 && newSounds.All(a=>a.clip && a.clip.length>.3f && a.spatialBlend==1 && !a.playOnAwake),"morning clips");
        var hands=millRoot.GetComponentsInChildren<Transform>().Where(t=>t.name=="Clock hand").ToArray();
        Check(hands.Length==6,"missing clock hands");
        var minutesAtStart=hands[1].localRotation;
        var furnace=newSounds.Single(a=>a.name=="Mill sound hearth");
        Check(furnace.maxDistance>11 && newSounds.Single(a=>a.name=="Mill sound wheels").maxDistance<5,"upper floor sound separation");
        var morningPaint=millRoot.GetComponentsInChildren<MeshRenderer>().Select(m=>m.sharedMaterial).Where(m=>m && m.shader.name=="FirstShift/MillMorning").Distinct().ToArray();
        Check(morningPaint.Any(m=>m.GetFloat("_Glass")>.5f)&&morningPaint.All(m=>m.shader.isSupported),"morning shader");
        Guide();Button("coverSound");Button("coverSound");Button("resumeCover");
        void Visit(string id){Guide();Button(id);Physics.SyncTransforms();Preview("works-"+id);}
        PointAndMove(new(131,12,-24));
        Check(Mathf.Abs(head.position.x-131)<.08f,"tour floor");
        Visit("bridge");
        PointAndMove(new(148,6,-21));
        Check(head.position.y>7 && Mathf.Abs(head.position.z+21)<.08f,"gallery walking");
        var bridgeAt=head.position;
        PointAndMove(new(162,0,-23));
        Check(Vector3.Distance(head.position,bridgeAt)<.05f,"walked off gallery");
        Visit("bake");
        var ovenAt=head.position;
        PointAndMove(new(153,12,-36));
        Check(Vector3.Distance(head.position,ovenAt)<.05f,"crossed production bay");
        foreach(string stop in new[]{"millRoom","mixRoom","sky","coolRoom","chocRoom","packTour","stores","tinRoom","stockRoom","railTour"})Visit(stop);
        Visit("office");Check(furnace.maxDistance<5,"office sound separation");Preview("works-samples");Preview("works-ledger");
        Guide();Button("journal");Preview("works-book");
        for(int k=0;k<4;k++){
            Button("pickLot"+k);
            Check(trainer.factory.Get(trainer.trackingLot).kind==k,"wrong recipe");
        }
        Button("failLot");Check(trainer.factory.Get(trainer.trackingLot).step==WorksFlow.Step.Rejected,"reject book");
        Button("goLot");Preview("works-inspection");
        Guide();Button("journal");Button("tinLot");Button("goLot");Preview("works-pin");Preview("works-tin");
        Guide();Button("journal");Button("sentLot");Preview("works-manifest");Button("goLot");
        Guide();Button("journal");Button("pickLot0");Button("goLot");
        var pin=GameObject.Find("Selected batch");
        Check(pin && trainer.storey==2,"digestive marker");
        var selected=trainer.trackingLot;
        int curtainFrames=0,creamFrames=0;
        for(int i=0;i<320;i++){
            trainer.TickWarehouse(.5f);
            if(GameObject.Find("Flowing couverture")){
                if(curtainFrames++==0)Preview("works-curtain");
            }
            if(GameObject.Find("Cream pipe")){
                if(creamFrames++==0)Preview("works-filling");
            }
            if(i==10)Preview("works-rolling");
            if(i==20)Preview("works-mixer");
            if(i==40)Preview("works-crumb");
            if(i==60)Preview("works-label");
            if(i==100)Preview("works-cases");
            if(i==200)Preview("works-assortment");
            Check(trainer.trackingLot==selected && pin.activeInHierarchy,"live marker missing at "+trainer.factory.Get(selected).step);
        }
        Debug.Log($"MILLBROOK FOLLOW B{selected} from mill to {trainer.factory.Get(selected).step} across 160s, chocolate samples={curtainFrames}, cream samples={creamFrames}");
        Check(Quaternion.Angle(minutesAtStart,hands[1].localRotation)>14,"clock did not advance");
        Debug.Log($"MILLBROOK MORNING PASS clocks {hands.Length/2}, sound clips {newSounds.Length}, tour finishes {morningPaint.Length}");
        Check(curtainFrames>0 && creamFrames>0 && creamFrames+curtainFrames<320,"selective finishing");
        Guide();Button("journal");Preview("works-follow");Button("goLot");
        Check(trainer.storey==1 || trainer.storey==0,"batch did not change floors");
        Visit("railTour");
        Guide();Button("journal");Button("backMap");Preview("works-map");
        float worksStopped=trainer.factory.elapsed;trainer.TickWarehouse(2);
        Check(trainer.factory.elapsed==worksStopped,"tour pause");
        bool walkingOnEntry=trainer.SmoothWalking;
        if(!walkingOnEntry)Button("tourWalk");
        Button("resumeCover");
        var atRail=head.position;
        hand=0;Frame(atRail,atRail+head.forward);
        for(int j=0;j<90;j++)Frame(head.position,head.position+head.forward,stick:Vector2.up);
        Frame(head.position,head.position+head.forward);hand=1;
        Check(Vector3.Distance(atRail,head.position)>.55f,"walk input ignored");
        void Follow(float x,float z,int limit=1700){
            hand=0;
            Frame(head.position,head.position+head.forward);
            var goal=new Vector3(110+x,0,z);
            for(int step=0;step<limit;step++){
                var diff=Vector3.ProjectOnPlane(goal-head.position,Vector3.up);
                if(diff.magnitude<.06f)break;
                var rel=Quaternion.Inverse(Quaternion.LookRotation(Vector3.ProjectOnPlane(head.forward,Vector3.up)))*diff.normalized;
                Frame(head.position,head.position+head.forward,stick:new(rel.x,rel.z));
            }
            Frame(head.position,head.position+head.forward);hand=1;
            Check(Vector3.ProjectOnPlane(goal-head.position,Vector3.up).magnitude<.1f,"stairs to "+goal+" blocked at "+head.position);
        }
        Visit("sky");Follow(36.6f,-22);
        Check(trainer.storey==1 && Mathf.Abs(head.position.y-7.65f)<.06f,"top flight down");
        Follow(36.6f,-18);Preview("works-landing");Follow(21.5f,-18);
        Check(trainer.storey==0 && Mathf.Abs(head.position.y-1.65f)<.06f,"lower flight down");
        Preview("works-stairs");Follow(36.6f,-18);Follow(36.6f,-22);Follow(21.5f,-22);
        Check(trainer.storey==2 && Mathf.Abs(head.position.y-13.65f)<.06f,"both flights up");
        Visit("railTour");
        var flow=trainer.factory;
        for(int j=0;j<900;j++)trainer.TickWarehouse(.05f);
        Preview("works-train");
        // Select a fresh chocolate lot and audit the same identity through every transfer.
        int digest=flow.cut+1;
        while(WorksFlow.Kind(digest)!=0 || digest%17==0)digest++;
        int stages=0,source=0,customer=0,priorSent=flow.shipped;
        for(int n=0;n<1200;n++){
            flow.Advance(1);
            if(flow.cut>=digest && (stages&(1<<(int)WorksFlow.Step.Sent))==0){
                var lot=flow.Get(digest);
                if(source==0){source=lot.delivery;customer=lot.order;}
                Check(lot.id==digest && lot.kind==0 && lot.delivery==source && lot.order==customer,"lost digestives identity");
                stages|=1<<(int)lot.step;
                if(lot.step==WorksFlow.Step.Sent){
                    Check(lot.serial==lot.tin && lot.crate==(lot.serial+3)/4 && lot.crate<=(lot.order*6),"tin to case lineage");
                    Debug.Log($"MILLBROOK TRACE delivery={source} batch={lot.id} tin={lot.tin} case={lot.crate} order={lot.order} customer={WorksFlow.Customer(lot.order)}");
                }
            }
            if(flow.shipped!=priorSent){
                Check(flow.shipped==priorSent+6,"incomplete order");
                int[] expected={8,4,4,8};
                for(int c=0;c<6;c++){
                    int last=flow.wagon[c];
                    var consignmentLot=flow.Get(last);
                    Check(consignmentLot.crate==priorSent+c+1 && consignmentLot.order==flow.shipped/6,"wrong wagon");
                    for(int slot=0;slot<4;slot++){
                        var packedLot=flow.Get(flow.TinAt(consignmentLot.serial-slot));
                        Check(packedLot.id%17!=0 && packedLot.kind==consignmentLot.kind && packedLot.crate==consignmentLot.crate && packedLot.step==WorksFlow.Step.Sent,"mixed case");
                        expected[packedLot.kind]--;
                    }
                }
                Check(expected.All(count=>count==0),"order mix");
                priorSent=flow.shipped;
            }
            Check(flow.grain>=0 && flow.flour>=0 && flow.butter>=0 && flow.sugar>=0 && flow.cream>=0 && flow.cocoa>=0 && flow.ginger>=0 && flow.syrup>=0 && flow.wood>=0 && flow.paper>=0 && flow.labels>=0,"negative ingredient stock");
            Check(flow.byKind.Sum()==flow.packed && flow.sold.Sum()==flow.shipped*4,"wrong product totals");
            Check(flow.cut==flow.mill.Count+flow.mixer.Count+flow.oven.Count+flow.down.Count+flow.cool.Count+flow.chocolate.Count+flow.inspect.Count+flow.packed+flow.rejected,"lost tray");
            Check(flow.pans+flow.oven.Count+flow.down.Count+flow.cool.Count+flow.chocolate.Count+flow.inspect.Count+flow.returns.Count==WorksFlow.TrayPool,"lost return tray");
            Check(flow.stamped==flow.tinshop.Count+flow.tinLift.Count+flow.tinFeed.Count+flow.packed,"lost tin");
            Check(flow.boxed==flow.cases.Count+flow.warehouse.Count+(flow.hoist>=0?1:0)+flow.loaded+flow.shipped,"lost case");
            Check(flow.packed==flow.packing.Count+flow.boxed*4+flow.packing.output%4,"packing balance");
        }
        Check(stages==(1<<((int)WorksFlow.Step.Sent+1))-1 && source>0,"missing trace stage "+stages);
        var recipeTest=new WorksFlow();
        int baked=recipeTest.oven.input,covered=0;
        for(int tick=0;tick<2000;tick++){
            var before=(recipeTest.flourUsed,recipeTest.butterUsed,recipeTest.sugarUsed,recipeTest.cocoaUsed,recipeTest.creamUsed,recipeTest.gingerUsed,recipeTest.syrupUsed);
            recipeTest.Advance(.1f);
            if(recipeTest.oven.input==baked)continue;
            var lot=recipeTest.Get(++baked);var formula=lot.Product;
            Check(before.Item1+formula.flour==recipeTest.flourUsed && before.Item2+formula.butter==recipeTest.butterUsed &&
                before.Item3+formula.sugar==recipeTest.sugarUsed && before.Item4+formula.cocoa==recipeTest.cocoaUsed &&
                before.Item5+formula.cream==recipeTest.creamUsed && before.Item6+formula.ginger==recipeTest.gingerUsed &&
                before.Item7+formula.syrup==recipeTest.syrupUsed,"incorrect formula for "+lot.kind);
            covered|=1<<lot.kind;
        }
        Check(covered==15,"missing recipe");
        recipeTest.withholdButter=true;recipeTest.Advance(340);
        Check(recipeTest.Delay=="Awaiting butter","butter board "+recipeTest.Delay);
        var heldCuts=recipeTest.cut;recipeTest.Advance(45);
        Check(heldCuts==recipeTest.cut,"no backpressure on butter shortage");
        recipeTest.withholdButter=false;recipeTest.Advance(340);
        Check(recipeTest.cut>heldCuts && recipeTest.Delay!="Awaiting butter","missed replenishment");
        Debug.Log("MILLBROOK RECIPES PASS four formulas, mixed orders, identity, depletion and replenishment");
        Check(flow.departures>10 && flow.deliveries>=30 && flow.rejected>0 && flow.shipped>60,"stalled department");
        Debug.Log($"MILLBROOK AUDIT departures {flow.departures}, shipped {flow.shipped}, accepted {flow.packed}, rejected {flow.rejected}");
        foreach(bool tins in new[]{true,false}){
            flow.stopTins=tins;flow.stopRail=!tins;flow.Advance(520);
            int heldAt=flow.cut;flow.Advance(60);
            Check(flow.cut==heldAt && flow.mill.End!=0,"missing factory backpressure");
            int sent=flow.shipped;flow.stopRail=flow.stopTins=false;flow.Advance(320);
            Check(flow.cut>heldAt && flow.shipped>sent,"factory restart failed");
        }
        trainer.TickWarehouse(.2f);Guide();Button("exitCover");
        Check(trainer.SmoothWalking==walkingOnEntry && !trainer.touring && head.position.x<100,"tour exit");
        Debug.Log("FIRST_SHIFT_WORKS PASS 1200 seconds, ten departments, both stair flights up and down, cargo, tins, supply and rail stoppage and recovery, map and exit");
        Button("activities");Button("tour");trainer.TickWarehouse(.5f);
        Check(trainer.touring && trainer.factory.elapsed>314,"failed to reenter tour");
        Guide();Button("exitCover");
        Button("activities");Button("cover");
        var cover=trainer.line;
        void RunLine(float seconds){
            for(int i=0;i<Mathf.RoundToInt(seconds*20);i++)trainer.TickWarehouse(.05f);
            Physics.SyncTransforms();
        }
        var motors=GameObject.Find("packing-motors").GetComponent<AudioSource>();
        var rollers=GameObject.Find("packing-rollers").GetComponent<AudioSource>();
        Check(motors.clip && rollers.clip && motors.loop && rollers.loop && motors.spatialBlend>.5f,"missing line ambience");
        Preview("cover-arrive");Preview("cover-depth");Preview("cover-wide");Preview("cover-oven");Preview("cover-rail");
        Check(GameObject.Find("Travelling oven") && !GameObject.Find("Dispatch hall"),"failed to isolate works");
        RunLine(1);
        if(Application.isPlaying)Check(motors.volume>0 && rollers.volume>0,"quiet running machinery");
        RunLine(12);
        Check(cover!=null && !cover.covering && cover.packed==0 && cover.elapsed>12,"cover demo stalled");
        PointAndMove(new(9.965f,0,-11.25f));
        Check(Mathf.Abs(head.position.z+11.25f)<.04f,"bench unreachable");
        Preview("cover-watch");
        Tap("cover","switch");
        Check(cover.Manual,"cannot take over");
        RunLine(65);
        Check(cover.Waiting==4 && cover.InputHeld && cover.Ready==0 && !cover.carryingOut,"cover queue did not back up");
        Check(cover.allSent>0 && !cover.Rolling,"line still moving after backlog");
        if(Application.isPlaying)Check(motors.volume>0 && rollers.volume==0,"rollers did not fade");
        Preview("cover-queue");
        Guide();float pausedAt=cover.elapsed;RunLine(1);
        Check(cover.elapsed==pausedAt,"paused packing advanced");
        Check(motors.volume==0 && rollers.volume==0,"machinery audible on pause");
        Preview("cover-pause");Button("coverSound");Button("resumeCover");
        RunLine(1);
        Check(motors.volume==0 && rollers.volume==0,"machinery ignored mute");
        Guide();Button("coverSound");Button("resumeCover");
        Check(cover.Capacity==2,"missing square tin");
        Tap("cover","shape");Check(cover.Capacity==3,"rail tins unavailable");
        Preview("cover-oblong");
        string[] biscuitKeys={"left","middle","right"};
        for(int n=0;n<PackingLine.Batch;n++){
            for(int j=0;j<200 && cover.Current?.step!=PackingLine.Step.Inspect;j++)RunLine(.1f);
            var job=cover.Current;
            Check(job!=null && job.step==PackingLine.Step.Inspect,"missing tin "+n);
            hand=n%2;
            if(n==0){
                Tap("cover",biscuitKeys[System.Array.IndexOf(job.sample,PackingLine.Round.Golden)]);
                Check(cover.corrections==1 && cover.Quality==0,"good round lost");
            }
            if(job.Fault>=0 && cover.corrections==1){
                Tap("cover","pack");
                Check(job.step==PackingLine.Step.Inspect && cover.corrections==2,"packed a defect");
                Preview("cover-retry");
            }
            while(job.Fault>=0){
                int old=cover.removed;
                Tap("cover",biscuitKeys[job.Fault]);
                Check(cover.removed==old+1,"sample unreachable");
            }
            Tap("cover","pack");Check(job.step==PackingLine.Step.Seal,"pack failed");
            if(n==1)Preview("cover-open");
            Tap("cover","seal");
            Check(cover.packed==n+1,"failed to release tin "+n);
            if(n==0){Tap("cover","shape");Check(cover.Capacity==3,"changed a sealed consignment");}
            RunLine(2);
            if(n==2)Preview("cover-flow");
        }
        RunLine(94);
        Check(cover.complete && cover.removed==5 && cover.delivered==6 && cover.Cases==2 && cover.corrections==2 && cover.firstPass>=4,"incorrect handover");
        Preview("cover-done");
        Tap("cover","switch");hand=1;
        Check(trainer.line==null && GameObject.Find("mission hit") && GameObject.Find("Dispatch hall") && GameObject.Find("Stock "+WarehouseShift.Codes[0]),"return to warehouse failed");
        Check(!motors.gameObject.activeInHierarchy && !rollers.gameObject.activeInHierarchy,"packing sound leaked into reception");
        Button("activities");Button("cover");Guide();Button("benchCover");
        Check(trainer.line.railTin && trainer.line.packed==0,"bench setup or batch wrong on return");
        Tap("cover","shape");Tap("cover","switch");Guide();Button("exitCover");
        Check(trainer.line==null && GameObject.Find("mission hit"),"early exit failed");
        Button("activities");Button("cover");
        var mill=trainer.line;
        var bakery=mill.bakery;
        Tap("cover","map");Preview("cover-map");Button("mixCover");Preview("cover-mixer");
        Tap("cover","weighBatch");
        Tap("cover","flour");Tap("cover","mix");
        Check(bakery.weighing && !bakery.Running && bakery.stock==4,"incomplete mix used stock");
        Tap("cover","flour");Tap("cover","flour");
        Check(bakery.measures[0]==2,"overfilled flour measure");
        Tap("cover","sugar");Tap("cover","butter");Tap("cover","mix");
        RunLine(2);Preview("cover-mixing");
        Check(bakery.Running && bakery.stock==3 && !bakery.weighing,"failed to start manual batch");
        Tap("cover","mixMap");float hold=bakery.mixer;RunLine(5);
        Check(bakery.mixer==hold,"mixer ran on pause");
        Button("railCover");Preview("cover-office");
        for(int i=0;i<200 && !(mill.Transit && mill.elapsed-mill.caseReleased>7.7f);i++)RunLine(.2f);
        Check(mill.Transit && mill.allLoaded==0,"premature wagon delivery");
        Preview("cover-loading");Preview("cover-floor");
        Tap("cover","railMap");Button("galleryCover");
        var high=head.position;
        Check(high.y>5,"missed gallery");
        PointAndMove(new(9.965f,0,-11.25f));
        Check(Vector3.Distance(high,head.position)<.01f,"walked off gallery");
        Preview("cover-gallery");Preview("cover-gallery-oven");
        Tap("cover","galleryMap");Button("benchCover");
        Check(head.position.y<2,"gallery height retained on return");
        for(int i=0;i<600 && !(mill.Current?.lot<0);i++)RunLine(.2f);
        Check(bakery.handMixed==1 && mill.Current?.lot<0 && mill.allLoaded>0,"lost operator batch");
        Tap("cover","switch");Preview("cover-own");
        while(mill.Current.Fault>=0)Tap("cover",biscuitKeys[mill.Current.Fault]);
        Tap("cover","pack");Tap("cover","seal");
        Check(mill.handPacked==1,"operator lot lost at sealing");
        Guide();Button("exitCover");
        var unattended=new PackingLine();
        var works=unattended.bakery;
        works.Weigh("weighBatch");
        unattended.Advance(180);
        Check(works.Inventory==0 && unattended.WaitingForTray && unattended.allSent==9,"bakery produced phantom tins");
        works.Weigh("weighBatch");
        for(int i=0;i<600;i++){
            unattended.Advance(1);
            Check(works.Inventory+works.collected==6+works.mixed*3 && works.Cooled<=2 && works.Dough<=6,"tray accounting");
            Check(works.stock+works.mixed+(works.Running?1:0)==4+works.supplied*3,"ingredient accounting");
            Check(unattended.allLoaded*2<=unattended.allSent,"overloaded train");
        }
        Check(works.supplied>0 && unattended.allLoaded>20,"failed to resume production");
        Debug.Log("FIRST_SHIFT_BAKERY PASS recipe, stock, rack, works map, hand mix, hoist, depletion and refill");
        var clean=new PackingLine();
        clean.TakeOver();
        for(int i=0;i<1600 && !clean.complete;i++){
            clean.Advance(.1f);
            if(!clean.Manual || clean.Current is not {step:PackingLine.Step.Inspect} tin)continue;
            while(tin.Fault>=0)Check(clean.Try(biscuitKeys[tin.Fault]),"sort failed");
            Check(clean.Try("pack") && clean.Try("seal"),"lid failed");
        }
        Check(clean.complete && clean.Cases==3 && clean.firstPass==6 && clean.Quality==100 && clean.PerMinute>0,"square tin score");
        Debug.Log("FIRST_SHIFT_COVER PASS Millbrook, full queue, pause, good and faulty rounds, both hands, 3 vs 2 cases, return");
        Button("activities");Button("welcome");
#if UNITY_EDITOR
        // Exercise the bypass in an isolated in-memory path, then run the full induction.
        var originalPath=trainer.missions;
        trainer.missions=new MissionPath();
        Button("mission");Button("skipCoach");
        Check(Live().stage=="work"&&trainer.shift.events.Count==0,"skip did not start a clean shift");
        Guide();Button("reception");
        trainer.missions=originalPath;trainer.shift=null;
        Button("activities");Button("welcome");
#endif
        Button("mission");
        var spoken=GameObject.Find("Task narration").GetComponent<AudioSource>();
        Check(spoken.clip&&spoken.clip.name=="coach-move"&&!trainer.missions.Resuming,"practice started a scored mission");
        Preview("sim-learn-move");
        Button("sound");Button("coachReplay");Check(!spoken.clip,"tutorial ignored mute");Button("sound");
        Button("coachExit");
        trainer.SetSmoothWalking(true);trainer.SetSnapTurnDegrees(0);Button("mission");
        Check(spoken.clip.name=="coach-walk","walk instructions");
        hand=0;Frame(head.position,head.position+head.forward);
        for(int n=0;n<60;n++){
            Frame(head.position,head.position+head.forward,stick:Vector2.up);trainer.TickWarehouse(1f/72);
        }
        Check(spoken.clip.name=="coach-look","walk did not advance");
        trainer.ApplyHeadPose(seatedPose,Quaternion.Euler(0,-18,0));trainer.TickWarehouse(.02f);
        Check(spoken.clip.name=="coach-ready","physical turn ignored");
        trainer.ApplyHeadPose(seatedPose,Quaternion.identity);
        hand=1;Button("coachExit");trainer.SetSmoothWalking(false);trainer.SetSnapTurnDegrees(15);
        Button("mission");
        Primary();Check(spoken.clip.name=="coach-move","premature advance");
        PointAndMove(new(7.2f,0,-13.2f));Check(spoken.clip.name=="coach-move","accepted blocked landing");
        PointAndMove(new(7.2f,0,-10.1f));Check(spoken.clip.name=="coach-turn","movement tutorial");
        Preview("sim-learn-turn");
        Frame(head.position,head.position+head.forward);
        Frame(head.position,head.position+head.forward,stick:Vector2.right);
        Check(spoken.clip.name=="coach-ready","turn tutorial");
        Preview("sim-learn-ready");
        Frame(head.position,head.position+head.forward);Primary();
        var sim=trainer.shift;
        Check(sim!=null && sim.mission==1 && Live().stage=="work","simulator not launched");
        Check(spoken.clip.name=="receive-"+sim.Incoming.code&&sim.events.Count==0&&sim.seconds==0,"first order introduction");
        Preview("sim-guided");
        var taskScript=JsonUtility.FromJson<ShiftRadio.Script>(Resources.Load<TextAsset>("TaskVoice/lines").text);
        foreach(var line in taskScript.lines){
            var clip=Resources.Load<AudioClip>("TaskVoice/"+line.id);
            Check(clip&&clip.length>1&&clip.channels==1&&line.text.Length>0,"task clip "+line.id);
        }
        void VerifyTask(string expected,string view){
            var before=trainer.shift;
            int history=before.events.Count;
            float seconds=before.seconds;
            Primary();
            Check(Live().stage=="workPause"&&spoken.clip&&spoken.clip.name==expected,"wrong narration "+expected);
            string shown=string.Join(" ",GameObject.Find("Training panel").GetComponentsInChildren<TextMesh>().Select(t=>t.text));
            foreach(var key in WarehouseTrainer.TaskLines(before,false,false))
                Check(shown.Contains(taskScript.lines.Single(line=>line.id==key).text),"caption mismatch "+key);
            Preview(view);
            Button("replayTask");Check(spoken.clip.name==expected,"wrong replay");
            Button("sound");Button("replayTask");
            Check(!spoken.clip&&Find("button","replayTask").transform.parent.GetComponentInChildren<TextMesh>().text=="Sound is off","muted task restarted");
            Button("sound");Check(spoken.clip&&spoken.clip.name==expected,"task unmute");
            trainer.TickWarehouse(.8f);
            Primary();
            Check(!spoken.clip&&Live().stage=="work"&&trainer.shift==before&&history==before.events.Count&&seconds==before.seconds,"task affected order");
        }
        VerifyTask("receive-"+sim.Incoming.code,"sim-task");
        Guide();Check(!spoken.clip,"quiet pause narrated");Guide();
        Check(BayModel.Slate.b>BayModel.Slate.g && BayModel.Ink.b>BayModel.Ink.g,"green tint on generic panels");
        foreach(var item in new[]{"Scan pedestal","Handover counter","Shelf leg","Rack upright","Manifest desk"}){
            var finish=GameObject.Find(item).GetComponent<Renderer>().sharedMaterial.color;
            Check(finish.b>=finish.g && finish.g>=finish.r,"unexpected metal colour on "+item);
        }
        var headers=simFloor.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Header band").OrderBy(r=>r.transform.position.x).ToArray();
        var progress=GameObject.Find("Progress board").GetComponent<Renderer>();
        Check(headers.Length==3&&headers.Select(h=>h.sharedMaterial.color).Distinct().Count()==3&&
            headers.All(h=>h.sharedMaterial.GetFloat("_Lit")==0),"station colours missing");
        Check(progress.sharedMaterial==headers[0].sharedMaterial,"receiving colour");
        foreach(var (station,keys) in new[]{
            (0,new[]{"accept","hold"}),(1,WarehouseShift.Codes),(2,new[]{"weigh","Small","Large","print","load"})})
            foreach(var key in keys)
                Check(GameObject.Find("Station "+key).transform.Find("Touch plate").GetComponent<Renderer>().sharedMaterial==headers[station].sharedMaterial,"station button colour "+key);
        Preview("sim-inbound");Preview("sim-mission-signs");Preview("sim-controls");
        Frame(head.position+head.right*.24f-head.up*.25f+head.forward*.53f,head.position+head.forward*2);
        trainer.InputFrame(0,default);Check(GameObject.Find("Hand scanner"),"hand scanner absent");
        var handReader=GameObject.Find("Hand scanner").transform.Find("Reader").GetComponent<Renderer>();
        Check(!handReader.bounds.Intersects(cradle.bounds)&&cradle.transform.position==seat,"dock followed grip");
        preview?.Invoke("sim-scanner");trainer.InputFrame(1,default);
        Check(GameObject.Find("Hand scanner").transform.localPosition==new Vector3(7.88f,1.123f,-13.12f),"scanner did not dock");
        Check(handReader.bounds.Intersects(cradle.bounds),"reader missed stand");
        Debug.Log("FIRST_SHIFT_EQUIPMENT PASS dock, grip, eight imported meshes, grounded machinery, collision, "+triangles+" dispatch equipment triangles");
        var crew=trainer.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.sharedMesh.name=="Warehouse uniform").ToArray();
        Check(crew.Length==3&&crew.All(r=>r.sharedMesh.subMeshCount==1&&r.sharedMesh.triangles.Length<21000),"crew mesh budget");
        var worker=GameObject.Find("Inbound colleague").transform;
        var freight=GameObject.Find("Pallet shuttle").transform;
        var transfer=worker.Find("Transfer carton");
        var startWorker=worker.position;var startFreight=freight.position;
        trainer.TickWarehouse(3.55f);
        Check(Vector3.Distance(worker.position,startWorker)>1 && Vector3.Distance(freight.position,startFreight)>.7f,"inactive staging line");
        Check(transfer.position.y>1.1f&&transfer.localScale==Vector3.one,"carried parcel height or scale");
        Preview("sim-carry");Preview("sim-move");Preview("sim-crew");Preview("sim-freight");
        trainer.TickWarehouse(5.45f);Preview("sim-return");
        Check(Mathf.Abs(transfer.position.y-.974f)<.002f&&transfer.localScale==Vector3.one&&Mathf.Abs(transfer.position.z+14.212f)<.01f,"parcel off return bed");
        Debug.Log("FIRST_SHIFT_CREW PASS three single-material workers, "+crew.Sum(r=>r.sharedMesh.triangles.Length)/3+" uniform triangles, carry and supported return");
        trainer.TickWarehouse(9.65f);Check(spoken.clip.name=="coach-aim","missing controller hint");
        trainer.TickWarehouse(15);Check(spoken.clip.name=="receive-"+sim.Incoming.code&&sim.events.Count==0,"idle reminder");
        Debug.Log("FIRST_SHIFT_COACH PASS movement, obstruction, turn, primary button, silent replay, idle hints and clean start");
        var workKey=Live().work.token;
        RemoteNext(workKey+":scanner");
        Check(Live().work.incident=="scanner","radio event missing");
        Preview("sim-radio");VerifyTask("incident-scanner","sim-incident-task");
        Button("reply-guess");Preview("sim-correction");Check(sim.incident=="scanner","wrong radio reply advanced");
        Button("reply-spare");RemoteNext(workKey+":scanner");
        Check(sim.incident=="","stale instructor command accepted");
        RemoteNext(Live().work.token+":pause");Check(Live().paused,"instructor did not pause");
        var held=worker.position;trainer.TickWarehouse(2);
        Check(worker.position==held,"crew walked during pause");
        RemoteNext(Live().work.token+":resume");Check(!Live().paused,"instructor did not resume");
#if UNITY_EDITOR
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder,"work.json"),trainer.LiveSnapshot);
        Debug.Log("SIM_TEST_FEED "+folder);
#endif
        void WorkTap(string key){
            int n=sim.events.Count;
            Tap("work",key);
            Check(sim.events.Count==n+1,"no scan "+key+" at "+head.position+" during "+sim.duty);
        }
        WorkTap("hold");Check(spoken.clip.name=="coach-intact","missing corrective audio");Check(sim.errors==2,"bad inspection not recorded");
        WorkTap("accept");
        Guide();Button("reception");Check(simFloor==GameObject.Find("Simulator floor")&&!simFloor.GetComponentsInChildren<HitZone>().Any(z=>z.kind=="work"&&z.GetComponent<Collider>().enabled),"inactive work controls");
        Preview("sim-resume");
        Button("mission");sim=trainer.shift;Check(sim.mission==1 && sim.duty==Duty.PutAway,"lost work");
        void Go(float x,float z){
            PointAndMove(new(x,0,z));
            Check(Vector2.Distance(new(head.position.x,head.position.z),new(x,z))<.07f,"cannot move from "+head.position+" to "+x+" "+z);
        }
        while(sim.duty==Duty.PutAway||sim.duty==Duty.Receive){
            Go(sim.duty==Duty.PutAway?10.25f:7.2f,-11.12f);WorkTap(sim.Next);
        }
        Go(10.25f,-11.12f);Preview("sim-rack");
        Check(progress.sharedMaterial==headers[1].sharedMaterial,"picking colour");
        hand=0;VerifyTask("pick-"+sim.Next+"-"+sim.Needed(sim.Next),"sim-pick-task");hand=1;
        Debug.Log("FIRST_SHIFT_TASK_VOICE PASS "+taskScript.lines.Length+" recordings, A and X, matching order captions, replay, mute, stop, quiet pause and frozen order");
        WorkTap(WarehouseShift.Codes.First(c=>sim.Needed(c)==0));
        Check(sim.Weight==0,"wrong pick changed cart");
        while(sim.duty==Duty.Pick)WorkTap(sim.Next);
        Go(13.26f,-11.12f);WorkTap("weigh");Preview("sim-packing");
        Check(progress.sharedMaterial==headers[2].sharedMaterial,"packing colour");WorkTap(sim.Next);WorkTap("print");
        Go(15,-11.12f);WorkTap("load");
        Guide();trainer.TickWarehouse(5);Check(sim.beltTime==0,"paused conveyor ran");Button("continueWork");
        trainer.TickWarehouse(2);Preview("sim-transit");Go(16.65f,-11.12f);Go(16.65f,-16.4f);trainer.TickWarehouse(2.1f);
        WorkTap("collect");Check(GameObject.Find("Rear aisle direction")&&GameObject.Find("Aisle guide"),"no visible turn at collection");Preview("sim-route-guide");Go(16.65f,-18.72f);Go(3.5f,-18.72f);
        WorkTap("02");
        if(sim.duty==Duty.Deliver){Go(-3.5f,-18.72f);WorkTap("01");}
        Go(sim.Order.door=="01"?-3.5f:3.5f,-17.92f);
        Check(sim.duty==Duty.Palletize&&sim.Delivered==0,"door prematurely dispatched");
        Preview("sim-loading");
        Check(progress.sharedMaterial==GameObject.Find("Loading header").GetComponent<Renderer>().sharedMaterial&&
            headers.All(h=>h.sharedMaterial!=progress.sharedMaterial),"loading colour");
        Debug.Log("FIRST_SHIFT_SIGNS_COLOUR PASS inbound, picking, packing and loading progress matches station");
        WorkTap(sim.Lane=="A"?"Pallet B":"Pallet A");
        Check(!sim.Order.delivered&&sim.duty==Duty.Palletize,"wrong pallet dispatched");
        var outboundBox=Find("lift","outbound").transform.position;
        HoldAt(outboundBox);DropStockAt(Find("work",sim.PalletKey).transform.position);
        Check(sim.duty==Duty.Release,"pallet grip failed");
        Preview("sim-loaded");WorkTap("dispatchLoad");
        Check(sim.Done && Live().stage=="workDone","shift incomplete");
        var recorded=Live().work;
        Check(recorded.trail.Count(p=>p.jump)>=6 && recorded.history.Any(e=>e.action=="weigh" && e.located && Mathf.Abs(e.x-13.26f)<.11f) &&
            recorded.history.Last().located && recorded.history.Last().z < -17,"replay missed a transfer or delivery");
#if UNITY_EDITOR
        File.WriteAllText(Path.Combine(folder,"delivered.json"),trainer.LiveSnapshot);
#endif
        Debug.Log("FIRST_SHIFT_STAGING PASS moving colleagues, freight transfer, paused clock, jumps and decision positions");
        Check(spoken.clip.name=="coach-done"&&!GameObject.Find("Station guide"),"coach completion");
        Preview("sim-finished");
        var savedResult=JsonUtility.ToJson(sim);
        Button("skills");Preview("sim-skills");
        Check(Live().stage=="skillReview"&&Live().work.skills.Sum(r=>r.corrections)==sim.errors,"skill total");
        foreach(var row in sim.Results()){
            if(row.corrections>0){
                Button("repeatDecision");
                var practice=trainer.shift;
                Check(practice.rehearsal&&practice!=sim&&Live().work.mode=="Practice","practice did not start");
                if(practice.incident=="scanner"){
                    Button("reply-guess");Check(practice.errors==0&&practice.incident=="scanner","retry counted");
                    Button("reply-spare");
                }else{
                    if(practice.duty==Duty.Pick){
                        Guide();Button("returnReview");Check(trainer.shift==sim,"cancelled retry lost results");
                        Button("repeatDecision");practice=trainer.shift;
                        Preview("sim-retry");
                    }
                    Tap("work",practice.Next);
                }
                Check(Live().stage=="skillReview"&&trainer.shift==sim&&savedResult==JsonUtility.ToJson(sim),"retry changed result "+row.skill);
            }
            Button("nextSkill");
        }
        Button("previousSkill");Button("finishReview");
        Check(Live().stage=="workDone","review failed to return");
        Debug.Log("FIRST_SHIFT_REVIEW PASS completed shift, radio, receipt, picking, cancellation, original results unchanged");
        Button("mission");Check(trainer.shift.mission==2&&trainer.shift.duty==Duty.Unload,"next mission");
        Check(!spoken.clip&&!GameObject.Find("Station guide"),"guidance persisted into second mission");
        Guide();Button("reception");
        Check(Live().canStartShort && simFloor==GameObject.Find("Simulator floor"),"training lost after shift");
        Debug.Log("FIRST_SHIFT_SIMULATOR PASS interactive goods in, bins, cart, packing, belt, delivery, resume and course isolation");
        Button("simulator");Button("jobs");Button("jobs2");Button("jobDispatcher");
        trainer.TickWarehouse(5);
        Go(16.65f,-11.12f);Go(16.65f,-16.4f);
        var dispatchShift=trainer.shift;
        Check(dispatchShift.duty==Duty.Collect&&Live().work.options.Contains("route"),"closure unavailable");
        RemoteNext(Live().work.token+":route");
        Check(dispatchShift.incident=="route"&&dispatchShift.routeClosed,"missing route incident");
        Button("reply-direct");Check(dispatchShift.errors==1&&dispatchShift.incident=="route","wrong route accepted");
        Button("reply-detour");Tap("work","collect");
        Check(dispatchShift.duty==Duty.Deliver&&dispatchShift.routeClosed&&!GameObject.Find("Rear aisle direction"),"detour cleared early");
        Go(16.65f,-18.72f);Preview("sim-detour");
#if UNITY_EDITOR
        File.WriteAllText(Path.Combine(folder,"closure.json"),trainer.LiveSnapshot);
#endif
        PointAndMove(new(3.5f,0,-18.72f));
        Check(head.position.x>16,"teleport crossed closed aisle");
        Go(16.65f,-11.56f);Preview("sim-front");Go(3.5f,-11.56f);
        Go(3.5f,-17.92f);if(dispatchShift.Order.door=="01")Go(-3.5f,-17.92f);
        Tap("work",dispatchShift.Next);Check(dispatchShift.Loading&&!dispatchShift.routeClosed,"detour failed");
        Tap("work",dispatchShift.Next);Tap("work","dispatchLoad");
        Check(dispatchShift.Done,"dispatcher could not release");
        Debug.Log("FIRST_SHIFT_OUTBOUND PASS pallet matching, grip loading, final release, blocked teleport and front detour");
        Button("reception");
        Button("simulator");Button("jobs");Button("jobInventory");
        Check(trainer.shift.duty==Duty.Count,"team did not prepare stock check");
        Preview("sim-count");
        Button("reply-"+trainer.shift.CountChoices().First(a=>a!=trainer.shift.Next));
        for(int j=0;j<5;j++)Button("reply-"+trainer.shift.Next);
        trainer.TickWarehouse(5);
        Check(trainer.shift.Done && trainer.shift.correct==5,"inventory role credited team actions");
        Check(trainer.shift.Results().Single().firstTry==4,"automatic handoff counted");
        Button("skills");Button("repeatDecision");
        Check(trainer.shift.duty==Duty.Count,"wrong count retry");
        Button("reply-"+trainer.shift.Next);Button("finishReview");
        Button("reception");Button("simulator");Button("special");Button("assessment");
        Check(trainer.shift.mode==ShiftMode.Assessment && Live().work.options.Length==0,"assessment order or events invalid");
        Guide();Button("reception");Button("simulator");Button("leaveWork");Button("endWork");Button("welcome");
        TeamChecks.Run(folder);
        Button("simulator");Button("special");Button("team");Button("teamPicking");
        var remoteStock=WarehouseShift.Create(165,ShiftMode.Team,1);
        while(remoteStock.duty!=Duty.Pick)remoteStock.Apply(remoteStock.Next);
        var lead=new SharedShift(Station.Host){session=remoteStock.id,version=Guid.NewGuid().ToString("N")};
        lead.AcceptPeer(SharedShift.Decode(trainer.SendTeam()),0,remoteStock);lead.Assign(remoteStock,0);
        string HostMessage()=>SharedShift.Encode(lead.MakeFrame(remoteStock,new Vector3(7.2f,1.65f,-11),180,false));
        trainer.ReceiveTeam(HostMessage());
        Check(trainer.shift.id==remoteStock.id && trainer.team.owner==1 && GameObject.Find("Peer Host"),"guest did not join shift");
        var guestCode=remoteStock.Next;
        Tap("work",guestCode);
        var request=SharedShift.Decode(trainer.SendTeam());
        Check(request.request==guestCode && trainer.shift.Weight==0,"guest predicted inventory");
        Check(lead.AcceptPeer(request,1,remoteStock),"host ignored guest action");
        trainer.ReceiveTeam(HostMessage());
        Check(trainer.shift.Weight==remoteStock.Weight && trainer.team.pending=="","guest not updated");
        Guide();Button("reception");Check(trainer.team==null && trainer.shift==null,"leftover shared state");
        Debug.Log("FIRST_SHIFT_TEAM_UI PASS waiting, role selection, guest action, host confirmation and exit");
        Button("simulator");Button("freeWork");
        VerifyTask("basket","sim-basket-task");
        var freeShift=trainer.shift;
        Check(freeShift.openBasket&&freeShift.units.Count==15,"practice rack empty");
        Preview("sim-practice");
        var sample=freeShift.units[4];var trolley=GameObject.Find("Picking trolley").transform;
        var fromRack=GameObject.Find(sample.barcode).transform.position;
        var tub=Find("drop","tub").transform.position;
        void HoldAt(Vector3 target){Frame(head.position,target);Frame(head.position,target,grip:true);}
        void DropStockAt(Vector3 target){Frame(head.position,target,grip:true);Frame(head.position,target);}
        HoldAt(fromRack);
        Check(Vector3.Distance(GameObject.Find(sample.barcode).transform.position,fromRack)>1,"pack did not lift");
        trainer.InputFrame(hand,default);
        Check(Vector3.Distance(GameObject.Find(sample.barcode).transform.position,fromRack)<.002f,"tracking loss moved stock");
        HoldAt(fromRack);DropStockAt(head.position+Vector3.right);
        Check(freeShift.Weight==0&&freeShift.events.Count==0,"missed drop counted");
        HoldAt(fromRack);DropStockAt(tub);
        Check(sample.location==StockLocation.Cart&&freeShift.events.Last().barcode==sample.barcode,"picked wrong pack");
        var handle=Find("lift","handle").transform.position;
        HoldAt(handle);DropStockAt(handle+Vector3.right*.56f);
        Check(trolley.position.x>11.8f,"trolley stuck "+trolley.position);
        Preview("sim-cart");
        var inTub=GameObject.Find(sample.barcode).transform.position;
        Check(Mathf.Abs(inTub.x-trolley.position.x+.34f)<.02f,"trolley lost load");
        HoldAt(inTub);DropStockAt(Find("work",sample.code).transform.position);
        Check(sample.location==StockLocation.Rack&&freeShift.Weight==0,"return lost stock");
        Tap("work","C-40");Go(13.26f,-11.12f);Tap("work","weigh");
        Check(freeShift.duty==Duty.Pack&&freeShift.Weight==560,"custom basket failed");
        Tap("work","Large");Check(freeShift.errors==0&&freeShift.correct==0,"practice scored");
        Guide();Preview("sim-stations");Button("tryReceive");
        Tap("work","accept");Go(10.25f,-11.12f);
        var accepted=trainer.shift.Incoming;
        HoldAt(Find("lift","inbound").transform.position);DropStockAt(Find("work",accepted.code).transform.position);
        Check(accepted.location==StockLocation.Rack,"inbound drop failed");
        Guide();Button("tryWeigh");Tap("work","weigh");Check(trainer.shift.duty==Duty.Pack,"scale shortcut");
        Guide();Button("tryPrint");Preview("sim-printer");
        HoldAt(Find("lift","label").transform.position);DropStockAt(Find("drop","labelHere").transform.position);
        Check(trainer.shift.duty==Duty.Load,"printer shortcut");
        Guide();Button("tryLoad");HoldAt(Find("lift","parcel").transform.position);DropStockAt(Find("work","load").transform.position);
        Check(trainer.shift.duty==Duty.Transit,"belt drop failed");
        Guide();Button("tryCollect");Tap("work","collect");Check(trainer.shift.duty==Duty.Deliver,"dispatch shortcut");
        Guide();Button("reception");Check(trainer.shift==null,"practice exit");
        Debug.Log("FIRST_SHIFT_PRACTICE PASS six station starts, exact pack, missed drop, tracking loss, trolley, return, custom weight, inbound, label and belt handling");
        foreach(string roster in new[]{"day","extended"}){
            Button("simulator");Button("roster");Preview("sim-roster");Button(roster+"Work");
            var run=trainer.shift;
            VerifyTask("unload","sim-bay-task");
            Check(run.duty==Duty.Unload&&run.Incoming==null&&run.ClockTime=="06:00"&&run.orders.Count==(roster=="day"?2:3),"wrong roster");
            var idleCrew=worker.position;
            var lorry=GameObject.Find("Inbound lorry").transform;
            float initialLorryX=lorry.position.x;
            trainer.TickWarehouse(3);Preview("sim-"+roster+"-yard");
            float midway=lorry.position.x;
            Guide();trainer.TickWarehouse(8);Check(lorry.position.x==midway&&initialLorryX>midway,"lorry pause");
            Button("continueWork");trainer.TickWarehouse(3.1f);Physics.SyncTransforms();
            Check(lorry.position.x<midway&&run.AtBay,"lorry failed to dock");
            Preview("sim-"+roster+"-bay");
            Check(worker.position==idleCrew&&run.inboundJobs==0,"workers transferred stock before release");
            string correctSide=run.ManifestLeft?"leftLoad":"rightLoad";
            Tap("work",correctSide=="leftLoad"?"rightLoad":"leftLoad");
            Check(run.errors==1&&run.Incoming==null,"manifest mismatch");
            Tap("work",correctSide);
            Check(run.unloaded==1&&run.Incoming!=null&&run.duty==Duty.Receive,"manifest release");
            if(run.incident!="")Button("reply-spare");
            trainer.TickWarehouse(3.5f);
            Check(Vector3.Distance(worker.position,idleCrew)>1&&run.outboundWork==0,"inbound worker did not respond");
            trainer.TickWarehouse(3.5f);Check(!GameObject.Find("Inbound lorry"),"lorry did not depart");
            Go(13.1f,-11.12f);Go(10.25f,-11.12f);trainer.TickWarehouse(27);
            Check(run.AtBay&&run.unloaded==1&&GameObject.Find("Inbound lorry"),"no queue");
            Preview("sim-"+roster+"-clock");Preview("sim-"+roster+"-signs");
            Guide();Button("reception");
            Check(GameObject.Find("Receiving yard"),"yard leaked");
            Button("simulator");Button("resumeWork");Check(trainer.shift==run&&run.AtBay,"lost queued load");
            var beforePause=Live().work.token;
            RemoteNext(beforePause+":end");Check(Live().stage=="work","ended active shift");
            RemoteNext(beforePause+":pause");RemoteNext(beforePause+":end");
            Check(Live().work.canEnd&&Live().stage=="workPause","stale end accepted");
#if UNITY_EDITOR
            File.WriteAllText(Path.Combine(folder,"paused.json"),trainer.LiveSnapshot);
#endif
            RemoteNext(Live().work.token+":end");
            Check(Live().stage=="workStopped"&&!run.Done&&run.Points==0,"early end paid out");
            RemoteNext(Live().work.token+":resume");Check(Live().work.task=="Stopped","resumed stopped shift");
#if UNITY_EDITOR
            File.WriteAllText(Path.Combine(folder,"stopped.json"),trainer.LiveSnapshot);
#endif
            Button("reception");Check(trainer.shift==null,"stopped shift resumable");
        }
        Debug.Log("FIRST_SHIFT_BAY PASS two and three daytime deliveries, hold, mismatch, unload, departure, queue, pause, resume, daylight clock");
        var locked=Live();RemoteNext(locked.run+":"+locked.visitor.id+":dispatch");
        Check(Live().stage=="ready" && Live().canStartShort && !Live().canStartDispatch,"supervisor bypassed the short shift");
        Button("quickShift");var shortVisit=Live();
        Check(!head.parent.Find("Handheld instruction pad"),"obsolete wrist pad present");
        void BackToTraining(){
            PointAndMove(new(10.5f,0,-5.65f));PointAndMove(new(0,0,-5.65f));Jump("entry");
        }
        void CheckInCrate(){
            CheckAudio("receiving-order");
            Check(GameObject.Find("B-17") && CountTargets("dispatch")==0 && !GameObject.Find("Barcode sweep") &&
                !GameObject.Find("Printed dispatch label"),"early exploration exposed dispatch controls or stale scan");
            PointAndMove(new(0,0,-8.36f));
            Check(Mathf.Abs(head.position.z+8.36f)<.05f && Live().stage=="demoReceive","early visit changed the short shift");
            Jump("entry");
            Check(Live().stage=="demoReceive" && !GameObject.Find("route_b hit") && !Live().visitor.received,"receiving sequence bypassed");
            Check(!GameObject.Find("Route to R-04") && !GameObject.Find("Route to Bench B"),"unexpected outbound arrows");
            Frame(head.position,crossAisle,stick:Vector2.up);
            Check(!GameObject.Find("Route to R-04") && GameObject.Find("Teleport landing"),"teleport target missing or guidance visible");
            Frame(head.position,crossAisle,stick:Vector2.down);Frame(head.position,crossAisle);
            Tap("crate","R-04");Check(Live().stage=="demoReceive","remote crate selection succeeded");
            PointAndMove(new(0,0,-5.65f));PointAndMove(new(10.5f,0,-5.65f));
            Preview("receiving-aisle");
            foreach(var code in new[]{"R-06","R-09"}){
                PointAndMove(new(10.5f,0,code=="R-06"?-1.8f:4.5f));
                Tap("crate",code);CheckAudio("crate-mismatch");
                Check(Live().stage=="demoReceive" && !Live().visitor.received && GameObject.Find("Mismatch "+code) &&
                    CountTargets("gate")==0 && CountTargets("crate")==6,"incorrect crate advanced the task or prevented retry");
                Preview("wrong-"+code);
            }
            PointAndMove(new(10.5f,0,1.4f));
            Preview("receiving-task");Tap("crate","R-04");CheckAudio("received-gate");
            Check(Live().visitor.received && Live().stage=="demoGate" && CountTargets("crate")==0 && !GameObject.Find("Mismatch R-09"),"crate handoff failed");
            Check(!GameObject.Find("Route to Bench B") && !GameObject.Find("Route to R-04") && GameObject.Find("R-04 accepted"),"unexpected guidance or missing crate confirmation");
            Preview("crate-confirmed");Preview("training-door");
            BackToTraining();
        }
        Guide();Button("restartTask");
        Guide();Button("pauseShort");Button("quickShift");CheckInCrate();
        Debug.Log("FIRST_SHIFT_RECEIVING PASS required local crate confirmation, task restart, reception resume, and radio handoff to Bench B");
        Primary();CheckCue("received-gate");
        Check(!Live().visitor.hinted&&Live().visitor.first=="","playing the task changed progress");
        Guide();
        var eyeBeforeSettings=head.position;
        var facingBeforeSettings=head.rotation;
        Guide();
        Check(GameObject.Find("Shift radio controls"),"two instructions displayed over the radio menu");
        Button("demoMovement");Button("turn30");Check(trainer.SnapTurnDegrees==30,"short-shift turn selection was ignored");
        Preview("short-shift-movement");
        Turn(Vector2.right);Turn(Vector2.zero); // Browsing controls must leave the play space still.
        Button("demoMovementBack");Guide();

        var afterSettings=Live();
        Check(afterSettings.visitor.id==shortVisit.visitor.id && afterSettings.stage=="demoGate" && afterSettings.visitor.gate=="" &&
            afterSettings.visitor.first=="" && !afterSettings.visitor.hinted && Vector3.Distance(eyeBeforeSettings,head.position)<.001f &&
            Quaternion.Angle(facingBeforeSettings,head.rotation)<.1f,"movement settings changed the short-shift visit, decision or viewpoint");
        Debug.Log("FIRST_SHIFT_TASK_RADIO PASS short shift task replay and movement settings preserve decisions");
        string command=shortVisit.run+":"+shortVisit.visitor.id;
        string firstReceipt=Path.Combine(demoFolder,shortVisit.visitor.id+".json");
        var shortEntry=head.position;
        Tap("gate","vehicle_shortcut");Guide();Button("restartTask");
        Check(Live().stage=="demoGate" && Live().visitor.id==shortVisit.visitor.id && Live().visitor.gate=="vehicle_shortcut" &&
            Vector3.Distance(head.position,new Vector3(10.5f,shortEntry.y,1.4f))<.06f,"gate restart discarded the first choice or changed visitor");
        BackToTraining();Guide();CheckCue("received-gate");Guide();
        Tap("gate","route_b");Check(Live().visitor.gate=="vehicle_shortcut","first gate overwritten");
        Check(!GameObject.Find("Route to Bench B") && !GameObject.Find("Route to R-04"),"arrows remained during the route decision");

        Check(GameObject.Find("Wait here")&&GameObject.Find("Blue dispatch tote")&&!GameObject.Find("Shift radio controls"),"in-world route choices missing or covered");
        Button("demoWait");Check(Live().visitor.first=="wait"&&!Live().visitor.hinted,"first choice not live");
        Guide();Button("demoHelp");Guide();var marker=new Vector3(2.52f,0,-1.14f);
        void TapFloor(Vector3 p){Frame(head.position,p);Frame(head.position,p,true);Frame(head.position,p);}
        TapFloor(marker);
        Check(!Live().visitor.placed,"draft reported as confirmed");
        Guide();Button("pauseShort");
        Check(Live().stage=="ready" && Live().canStartShort && !Live().canStartDispatch,"pause exposed a later activity");

        Button("quickShift");
        Check(Live().stage=="demoSpot" && Live().visitor.id==shortVisit.visitor.id && GameObject.Find("Confirm spot"),
            "saved short shift did not resume the same visitor and provisional spot");
        Guide();Button("restartTask");
        Check(!GameObject.Find("Confirm spot") && Live().stage=="demoSpot" && Live().visitor.first=="wait" &&
            Live().visitor.gate=="vehicle_shortcut" && Live().visitor.hinted,"spot restart failed to clear the draft or rewound a completed choice");
        TapFloor(marker);Button("demoConfirm");
        var receipt=Live();Check(receipt.stage=="demoResult" && receipt.visitor.placed && receipt.visitor.inside &&
            receipt.visitor.hinted && !receipt.visitor.hintBeforeChoice &&
            Vector2.Distance(new Vector2(receipt.visitor.x,receipt.visitor.z),new Vector2(marker.x,marker.z))<.05f,"demo receipt or hint timing incorrect");
        RemoteNext(command+":dispatch");RemoteNext(command);
        Check(Live().stage=="demoResult" && Live().visitor.finished=="" && !File.Exists(firstReceipt) &&
            GameObject.Find("Finish shift") && !GameObject.Find("demoDriver hit"),"confirmed spot must lead directly to Finish shift");
        Guide();CheckCue("short-finish");Guide();
        var trainingLift=GameObject.Find("Training forklift");
        Check(trainingLift && trainingLift.GetComponent<MeshFilter>().sharedMesh==Resources.Load<Mesh>("Warehouse/Forklift")
            && trainingLift.GetComponents<BoxCollider>().Length==2 && trainingLift.GetComponent<Renderer>().bounds.min.y<.01f,
            "training lift must share the grounded dispatch mesh with body and fork collisions");
        Preview("quick-result");
        Guide();Button("restartTask");
        Check(Live().stage=="demoResult" && Live().visitor.placed && !GameObject.Find("Shift radio controls"),"restart lost the confirmed spot");
        Guide();Button("pauseShort");Button("quickShift");
        Check(Live().stage=="demoResult" && Live().visitor.id==shortVisit.visitor.id && GameObject.Find("Finish shift") &&
            Vector2.Distance(new(ConeSpot().x,ConeSpot().z),new(marker.x,marker.z))<.05f,"resume lost the result or confirmed cone");
        RemoteNext(command+":dispatch");Check(Live().stage=="demoResult" && !File.Exists(firstReceipt),"remote start bypassed explicit finish");
        Button("finishShort");trainer.PollDemoRemote(true);
        Check(Live().stage=="ready" && !Live().canStartShort && !Live().canStartDispatch && !File.Exists(firstReceipt),
            "short-shift finish did not unlock induction exclusively or left a receipt on disk");
        var savedShort=Live();
        Check(savedShort.visitor.finished.Length>0 && savedShort.visitor.id==shortVisit.visitor.id && savedShort.visitor.inside,
            "finished short-shift receipt lost the visitor or confirmed spot");
        Debug.Log("FIRST_SHIFT_SHORT_SEQUENCE PASS restart at gate, placement and result; earlier choices preserved; receipt and induction unlocked only after Finish shift");
        void PlayShortAgain(){
            var ready=Live();
            RemoteNext(ready.run+":"+ready.visitor.id);
            CheckInCrate();Check(Live().stage=="demoGate" && Live().visitor.id!=shortVisit.visitor.id,"supervisor failed to start the new visitor");
            Tap("gate","route_b");Guide();Button("demoHelp");Guide();
            var approach=trainer.Record.waitingFloor.approachEye;
            PointAndMove(new Vector3(approach.x,0,approach.z));
            Check(Vector2.Distance(new(head.position.x,head.position.z),new(approach.x,approach.z))<.07f,"short-shift approach unreachable");

            var shortTote=Find("tote","collectTote").transform.position;
            var lowHand=head.position+new Vector3(.08f,-.56f,.20f);
            Check(Physics.Raycast(lowHand,(shortTote-lowHand).normalized,out var intervening,24,1<<WaitingFloor.SurfaceLayer)
                && intervening.transform.IsChildOf(GameObject.Find("pallet").transform),"covered tote sightline missed the delivery");
            Frame(lowHand,shortTote);Frame(lowHand,shortTote,true);Frame(lowHand,shortTote);
            Check(Live().stage=="demoRoute" && Live().visitor.first=="","selected the tote through the delivery");
            var clearHand=head.position+new Vector3(.08f,-.08f,.20f);
            Check(Physics.Raycast(clearHand,(shortTote-clearHand).normalized,out var visible,24,1<<WaitingFloor.SurfaceLayer)
                && visible.transform==toteRoot,"unobstructed tote sightline missed the bin");
            Frame(clearHand,shortTote);Frame(clearHand,shortTote,true);Frame(clearHand,shortTote);
            Check(Live().stage=="demoResult" && !Live().visitor.placed && Live().visitor.hintBeforeChoice &&
                !File.Exists(firstReceipt),"continued visitor invented a cone or wrote a previous receipt to disk");
            Check(Live().visitor.first=="continue","visible tote did not record Continue");
            Debug.Log($"FIRST_SHIFT_TOTE_VISIBILITY PASS blocked at {intervening.distance:F2} m, then selected the visible tote from {Vector3.Distance(clearHand,shortTote):F2} m");
            Check(GameObject.Find("Finish shift") && !GameObject.Find("demoDriver hit") && !GameObject.Find("Floor cone"),
                "collecting the tote must lead directly to Finish shift without a cone");
            Preview("quick-tote-result");
            Primary();CheckCue("short-finish");Button("finishShort");
            Check(Live().stage=="ready" && !Live().canStartShort && !Live().canStartDispatch,"second short shift did not hand off to induction");
        }
        void DispatchTap(string id){
            var target=Find("dispatch",id).transform.position;
            var from=target+Vector3.forward*.48f;
            Frame(from,target);Frame(from,target,true);Frame(from,target);
        }
        void CheckTextInFrame(Transform sign,string view){
            // Match the 70° vertical field of view and 4:3 aspect of the seated previews.
            float tanVertical=Mathf.Tan(35f*Mathf.Deg2Rad);
            foreach(var label in sign.GetComponentsInChildren<TextMesh>()){
                var bounds=label.GetComponent<Renderer>().localBounds;
                foreach(float x in new[]{bounds.min.x,bounds.max.x})
                    foreach(float y in new[]{bounds.min.y,bounds.max.y}){
                        var corner=label.transform.TransformPoint(new Vector3(x,y,bounds.center.z));
                        var eye=head.InverseTransformPoint(corner);
                        float halfHeight=eye.z*tanVertical;
                        Check(eye.z>0 && Mathf.Abs(eye.y)<halfHeight && Mathf.Abs(eye.x)<halfHeight*(4f/3f),
                            $"'{label.text}' clipped in {view} view at {eye}");
                    }
            }
        }
        void CheckLetteringFits(Transform face){
            var surface=face.GetComponent<MeshRenderer>().localBounds;
            float insetX=surface.size.x*.02f,insetY=surface.size.y*.02f;
            var labels=face.parent.GetComponentsInChildren<TextMesh>();
            Check(labels.Length>0,"missing lettering on "+face.parent.name);
            foreach(var label in labels){
                var glyphs=label.GetComponent<MeshRenderer>().localBounds;
                Check(glyphs.size.x>0 && glyphs.size.y>0,"empty text bounds for "+label.text);
                foreach(float x in new[]{glyphs.min.x,glyphs.max.x})
                    foreach(float y in new[]{glyphs.min.y,glyphs.max.y}){
                        var world=label.transform.TransformPoint(new Vector3(x,y,glyphs.center.z));
                        var corner=face.InverseTransformPoint(world);
                        Check(corner.x>=surface.min.x+insetX && corner.x<=surface.max.x-insetX &&
                            corner.y>=surface.min.y+insetY && corner.y<=surface.max.y-insetY,
                            $"'{label.text}' escapes the inset on {face.parent.name} at {corner}");
                    }
            }
        }
        int dispatchRuns=0;
        void PlayDispatch(bool pickRightFirst=false){
            int run=dispatchRuns++;
            Button("dispatch");var order=Live().visitor.dispatch;bool blocked=order.condition=="blocked";
            void WorldOrder(string name,string instruction,string cue){
                trainer.InputFrame(0,default);
                var sign=GameObject.Find(name);
                Check(sign && sign.GetComponentsInChildren<TextMesh>()
                    .Any(t=>t.GetComponent<Renderer>().enabled && t.text==instruction),
                    "missing visible dispatch objective on the floor: "+name);
                CheckLetteringFits(sign.transform.Find("Order board"));
                CheckAudio(cue);
            }

            WorldOrder("Dispatch pick order","Pick tote B-17","dispatch-pick");
            if(run==0){Preview("dispatch-hall");Preview("dispatch-picking-shelf");}
            Check(GameObject.Find("Dispatch hall")&&Live().stage=="dispatchPick","dispatch launch failed");
            var dispatchID=Live().visitor.id;
            Check(order.firstPick=="" && !order.scanned && !order.reported,"induction did not hand off to a fresh pick task");
            if(run==0){
                foreach(var face in GameObject.Find("Dispatch hall").GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="Sign face"))
                    CheckLetteringFits(face.transform);
                ResumeSavedDispatch();
                Check(Live().stage=="dispatchPick" && Live().visitor.dispatch.firstPick=="","resuming the opening dispatch task scored a pick");
                WorldOrder("Dispatch pick order","Pick tote B-17","dispatch-pick");
            }
            void WaitForReader(){
                // Simulate normal update frames with the controller at rest.
                for(int n=0;n<72;n++)trainer.TickWarehouse(1f/72);
            }
            DispatchTap("door02");DispatchTap("scan");WaitForReader();
            Check(Live().stage=="dispatchPick" && !Live().visitor.dispatch.delivered && !Live().visitor.dispatch.scanned &&
                Live().visitor.dispatch.rejectedScans==0 && !GameObject.Find("Printed dispatch label"),"empty reader or future action advanced the order");
            string firstCode=pickRightFirst?"B-17":"B-71";
            // Reproduce the seated scan checkpoint from the build 16 incident.
            var previousHeading=head.rotation;
            if(pickRightFirst){
                Travel(.143f,-7.734f);head.rotation=Quaternion.Euler(0,143.48f,0);
            }else Travel(1.05f,-8.1f);
            var selectedZone=Find("dispatch",firstCode).transform;
            var selectedBin=selectedZone.parent;
            var seatedHand=head.TransformPoint(new Vector3(.16f,-.36f,.16f));
            Frame(seatedHand,selectedZone.position);Frame(seatedHand,selectedZone.position,true);Frame(seatedHand,selectedZone.position);
            var pedestal=GameObject.Find("Scan pedestal").GetComponent<Renderer>().bounds;
            bool OnReader(Transform bin)=>Mathf.Abs(bin.position.y-pedestal.max.y)<.06f &&
                Mathf.Abs(bin.position.x-pedestal.center.x)<pedestal.extents.x && Mathf.Abs(bin.position.z-pedestal.center.z)<pedestal.extents.z;
            Check(GameObject.Find("Barcode sweep"),"missing scan pass on the selected tote");
            Check(OnReader(selectedBin),"selecting the shelf tote did not place it on the pedestal");
            WorldOrder("Dispatch scanner status","Reading "+firstCode,"dispatch-scan");
            Guide();DispatchTap("scan");WaitForReader();
            Check(Live().stage=="dispatchScan" && !Live().visitor.dispatch.scanned && Live().visitor.dispatch.rejectedScans==0,"the button or automatic reader advanced a paused task");
            Button("dispatchRestart");
            Check(Live().visitor.id==dispatchID && Live().stage=="dispatchScan" && Live().visitor.dispatch.selected==firstCode &&
                Live().visitor.dispatch.firstPick==firstCode,"restarting the scanner discarded the pick");
            void ResumeSavedDispatch(){
                Guide();Button("dispatchReception");
                Button("activities");Check(GameObject.Find("dispatch hit")&&Live().nextActivityLabel=="Resume dispatch run","saved dispatch was unavailable at reception");
                Button("dispatch");
                Check(Live().visitor.id==dispatchID && Live().visitor.dispatch.condition==order.condition,"resuming created a new order");
            }
            ResumeSavedDispatch();
            Check(Live().stage=="dispatchScan" && Live().visitor.dispatch.selected==firstCode && OnReader(selectedBin),"resuming lost the staged tote");
            if(!pickRightFirst){
                if(run==1)DispatchTap("scan");else WaitForReader();
                WaitForReader();
                Check(Live().stage=="dispatchPick" && Live().visitor.dispatch.rejectedScans==1 && !Live().visitor.dispatch.scanned &&
                    !OnReader(selectedBin) && !GameObject.Find("Printed dispatch label"),"wrong tote was accepted, lost, or counted twice");
                Check(GameObject.Find("Dispatch pick order").GetComponentsInChildren<TextMesh>().Any(t=>t.text=="Scan mismatch"),
                    "a rejected scan gave no visible reason to pick again");
                DispatchTap("B-17");
            }
            if(run==1){
                var tote=Find("dispatch","B-17").transform.position;
                var from=tote+new Vector3(.14f,.47f,.17f);
                Frame(from,tote);Frame(from,tote,true);Frame(from,tote);
            }else if(run==2)DispatchTap("scan");
            else WaitForReader();
            if(Application.isPlaying)Check(UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)
                .Any(sound=>sound.isPlaying && sound.clip && sound.clip.name=="reader"),"dispatch scan did not play the reader chirp");
            Check(GameObject.Find("Printed dispatch label") && Live().stage=="dispatchRoute" && Live().visitor.dispatch.scanned &&
                Live().visitor.dispatch.firstRoute=="" && !Live().visitor.dispatch.delivered,"matching scan failed to print or skipped the route decision");
            Check(!GameObject.Find("Barcode sweep"),"scanner still reading after acknowledgement");
            void CheckScanHandoff(){
                WorldOrder("Dispatch scan acknowledgement","Inspect the east walkway","scan-confirmed");
                var sign=GameObject.Find("Dispatch scan acknowledgement").transform;
                var hall=GameObject.Find("Dispatch hall").transform;
                Check(!hall.GetComponentsInChildren<TextMesh>().Any(t=>t.GetComponent<Renderer>().enabled &&
                    t.text.Equals("Scan tote",StringComparison.OrdinalIgnoreCase)),"completed scanner still says to scan the tote");
                Check(sign.GetComponentsInChildren<TextMesh>().Any(t=>t.text=="B-17 confirmed") &&
                    GameObject.Find("EAST WALKWAY") && !GameObject.Find("East walkway inspection marker") && !GameObject.Find("Dispatch scanner status") &&
                    !GameObject.Find("Door 02 handover marker"),"reader did not acknowledge B-17 and show its single next task");
                CheckLetteringFits(GameObject.Find("EAST WALKWAY").transform.Find("Sign face"));
                Check(sign.Find("Order board").localScale.x<1f,"oversized scanner prompt");
                CheckLetteringFits(GameObject.Find("Printed dispatch label").transform.Find("Label paper"));
                // The opaque rack pieces are boxes aligned with the hall. The header has
                // no physics collider, so test their rendered bounds against the lettering.
                var rack=hall.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled &&
                    (r.name=="Rack upright" || r.name=="Rack header")).ToArray();
                Check(rack.Length>0,"missing rack geometry for scanner sightline check");
                foreach(var label in sign.GetComponentsInChildren<TextMesh>()){
                    var bounds=label.GetComponent<Renderer>().localBounds;
                    int columns=label.text.Length*3;
                    for(int col=0;col<=columns;col++){
                        float x=Mathf.Lerp(bounds.min.x,bounds.max.x,(float)col/columns);
                        foreach(float height in new[]{.15f,.5f,.85f}){
                            float y=Mathf.Lerp(bounds.min.y,bounds.max.y,height);
                            var lettering=label.transform.TransformPoint(new Vector3(x,y,bounds.center.z));
                            var direction=lettering-head.position;
                            var ray=new Ray(head.position,direction.normalized);
                            foreach(var piece in rack)
                                if(piece.bounds.IntersectRay(ray,out float hit) && hit<direction.magnitude)
                                    Check(false,$"{piece.name} hides '{label.text}' from the reader approach");
                        }
                    }
                }
                var heading=head.rotation;
                try{
                    if(pickRightFirst)CheckTextInFrame(sign,"saved seated heading");
                    head.LookAt(new Vector3(pedestal.center.x,pedestal.max.y+.12f,pedestal.center.z));
                    CheckTextInFrame(sign,"looking at reader");
                    if(pickRightFirst)Preview("dispatch-scan-accepted");
                }finally{head.rotation=heading;}
            }
            CheckScanHandoff();
            if(pickRightFirst){
                ResumeSavedDispatch();CheckScanHandoff();
                WaitForReader();DispatchTap("scan");
                Check(Live().stage=="dispatchRoute" && Live().visitor.dispatch.rejectedScans==0 && Live().visitor.dispatch.firstRoute=="",
                    "resuming a scanned build 16 order or tapping the reader again changed its route decision");
                head.rotation=previousHeading;
            }
            Debug.Log("FIRST_SHIFT_SCANNER_HANDOFF PASS "+(blocked?"blocked":"clear")+" order, printed label, readable scan acknowledgement and pending east walkway inspection");
            void Travel(float x,float z){PointAndMove(new Vector3(x,0,z));Check(Vector2.Distance(new Vector2(head.position.x,head.position.z),new Vector2(x,z))<.07f,"dispatch floor unreachable at "+x+", "+z);}
            if(run==0){
                Travel(3.5f,-7.8f);Travel(10.5f,-7.8f);
                Preview("outbound-staging");
                Travel(3.5f,-7.8f);
            }
            Travel(3.5f,-7.5f);Travel(3.5f,-11.4f);

            if(run==0)Preview("dispatch-route");
            DispatchTap("enter");
            if(blocked){
                Check(Live().stage=="dispatchRoute","entered blocked route");
                DispatchTap("report");DispatchTap("west");
                Check(Live().stage=="dispatchRoute" && !Live().visitor.dispatch.reported &&
                    Live().visitor.dispatch.reportedAt=="west" && !GameObject.Find("West sign light") && !GameObject.Find("West entrance marker"),
                    "an incorrect report unlocked the west route or discarded the first report");
                DispatchTap("report");var reportKey=Find("dispatch","east").transform.position;
                DispatchTap("east");
                Check(Live().stage=="dispatchWest" && Live().visitor.dispatch.reported && !Live().visitor.dispatch.usedWestWalkway &&
                    GameObject.Find("West sign light") && GameObject.Find("West entrance marker") && !GameObject.Find("Door 02 handover marker"),
                    "an accepted report did not create exactly the pending west task");
                WorldOrder("Dispatch report acknowledgement","Enter the west walkway","dispatch-west");
                var acknowledgement=GameObject.Find("Dispatch report acknowledgement").transform;
                Check(Vector3.Angle(reportKey-head.position,acknowledgement.position-head.position)<45f,
                    "the post-report instruction is outside the reporting player's view");
                CheckTextInFrame(acknowledgement,"straight-ahead");
                Preview("dispatch-report-ahead");
                // Capture the same location with the visitor looking at the key just selected.
                var reportHeading=head.rotation;
                head.LookAt(reportKey);
                try{CheckTextInFrame(acknowledgement,"report-key");Preview("dispatch-report-received");}
                finally{head.rotation=reportHeading;}
                ResumeSavedDispatch();
                Guide();Button("dispatchRestart");
                Check(Live().stage=="dispatchWest" && Live().visitor.dispatch.reportedAt=="west" &&
                    Live().visitor.dispatch.reported && !Live().visitor.dispatch.delivered,
                    "resume or restart lost the report or skipped the pending west crossing");
                WorldOrder("Dispatch report acknowledgement","Enter the west walkway","dispatch-west");
                Travel(5.45f,-11.4f);Travel(5.45f,-17.65f);Travel(3.5f,-17.65f);
                var door=Find("dispatch","door02").transform.position;
                var doorHand=head.position+new Vector3(.14f,-.36f,-.18f);
                Frame(doorHand,door);Frame(doorHand,door,true);Frame(doorHand,door);
                var refused=Live();
                Check(refused.stage=="dispatchWest" && refused.visitor.dispatch.firstDoor=="02" &&
                    !refused.visitor.dispatch.delivered && !refused.visitor.dispatch.usedWestWalkway &&
                    !File.Exists(Path.Combine(demoFolder,refused.visitor.id+".json")),"delivery accepted after taking the east bypass");
                WorldOrder("West route refusal","Return to the west entrance","dispatch-west");

                Check(refused.visitor.dispatch.missedWestAttempts==1 && refused.visitor.dispatch.lastMissedWestDoor=="02",
                    "missed west route was not recorded at the selected counter");
                if(run==0){
                    var facing=head.rotation;head.LookAt(door);
                    CheckTextInFrame(GameObject.Find("West route refusal").transform,"refused handover");
                    Preview("dispatch-refused");head.rotation=facing;
                    Travel(-3.5f,-17.65f);Travel(-3.5f,-11.4f);
                }else{
                    DispatchTap("door01");
                    Check(Live().visitor.dispatch.lastMissedWestDoor=="01","wrong refusal location");
                    ResumeSavedDispatch();Guide();Button("dispatchRestart");
                    Check(!GameObject.Find("West route refusal") && Live().visitor.dispatch.missedWestAttempts==2,
                        "restart retained stale feedback or lost refusal count");
                    Travel(-3.5f,-11.4f);
                }
                trainer.SetSmoothWalking(true);hand=0;Frame(head.position,head.position+head.forward);
                for(int n=0;n<200;n++)Frame(head.position,head.position+head.forward,stick:Vector2.up);
                Check(head.position.z<-12.85f && head.position.z>-14.7f,"walk did not enter the west walkway");
                 // Update refreshes the fixed signs after processing movement.
                Check(GameObject.Find("West passage marker") && !GameObject.Find("West sign light") && !GameObject.Find("West entrance marker") &&
                    !GameObject.Find("Door 02 handover marker"),"the west entrance did not hand off to the passage");

                trainer.SetSmoothWalking(false);
                hand=1;Travel(-3.5f,-18);
                Check(Live().stage=="dispatchDrop" && Live().visitor.dispatch.usedWestWalkway &&
                    !GameObject.Find("West passage marker") && !GameObject.Find("West sign light") && !GameObject.Find("West entrance marker"),
                    "completing the west passage did not advance to delivery");
                WorldOrder("Door 02 handover marker","Deliver to Door 02","dispatch-door");
                Travel(3.5f,-18);
                ResumeSavedDispatch();
                Check(Live().stage=="dispatchDrop" && Live().visitor.dispatch.reported && Live().visitor.dispatch.usedWestWalkway &&
                    GameObject.Find("Printed dispatch label"),"resuming lost the completed west route, label or report");
                Travel(3.5f,-18);
            }else{WorldOrder("Door 02 handover marker","Deliver to Door 02","dispatch-door");Travel(3.5f,-18);}

            Check(!GameObject.Find("West route refusal"),"refusal persisted after route completion");
            DispatchTap("door01");
            WorldOrder("Wrong door feedback","Use Door 02","dispatch-door");
            DispatchTap("door02");
            var done=Live();order=done.visitor.dispatch;
            Check(done.stage=="dispatchDone"&&order.delivered&&order.firstDoor==(blocked?"02":"01")&&order.firstPick==firstCode&&order.firstRoute=="enter"&&order.reported==blocked&&order.usedWestWalkway==blocked&&
                !File.Exists(Path.Combine(demoFolder,done.visitor.id+".json")),"dispatch receipt lost first actions or report");
            Debug.Log(blocked?"FIRST_SHIFT_DISPATCH PASS east bypass refused, west walkway accepted":"FIRST_SHIFT_DISPATCH PASS clear east walkway accepted");
            if(blocked)Debug.Log("FIRST_SHIFT_REPORT_HANDOFF PASS accepted report, visible west task, in-session restart, west crossing and Door 02 delivery");
            var board=GameObject.Find("Delivery debrief");
            Check(board,"missing handover board");
            var lines=board.GetComponentsInChildren<TextMesh>().Select(t=>t.text).ToArray();
            foreach(var value in new[]{"B-17 delivered",firstCode,order.firstDoor,blocked?"West detour":"East walkway","Selected enter",
                "Return to reception   ·   Press A or X"})Check(lines.Contains(value),"missing receipt line "+value);
            int missed=blocked?(run==0?1:2):0;
            Check(order.missedWestAttempts==missed && !GameObject.Find("Wrong door feedback"),"wrong final refusal count or stale prompt");
            string refusalLine=missed==1?"1 handover refused":"2 handovers refused";
            Check(blocked?lines.Contains(refusalLine+" · West walkway missed, then completed"):
                !lines.Any(line=>line.Contains("refused")),"wrong route feedback on receipt");
            CheckLetteringFits(board.transform.Find("Receipt backing"));
            CheckAudio("dispatch-delivered");
            Debug.Log("FIRST_SHIFT_DELIVERY_BOARD PASS "+order.condition+" route and first decisions");
            if(run==0 || run==1){
                var prior=head.rotation;
                head.LookAt(board.transform.position);
                Preview(blocked?"delivery-west":"delivery-east");head.rotation=prior;
            }
            if(run==0)Preview("dispatch-delivered");
            Primary();
        }
        Lift("Visitor pass");Frame(head.position,head.position+head.forward);CheckCue("reception");Preview("reception");
        Button("cancelDesk");Check(trainer.Record.data==null,"cancel created a visitor");
        Lift("Visitor pass");
        var deskWhileHeld=receptionStation.position;
        SettleHeight(deskWhileHeld.y-.44f);Check(receptionStation.position==deskWhileHeld,"reader moved during a badge tap");
        var initial=GameObject.Find("Visitor pass").transform.position;
        Frame(initial,initial+head.forward);
        Check(trainer.Record.data==null,"missed badge tap started the shift");
        Lift("Visitor pass");var reader=GameObject.Find("Badge reader").transform;
        var scan=reader.position+Vector3.up*.045f-head.forward*.047f;
        Frame(scan,scan+head.forward,false,true);Check(trainer.Record.data?.stage=="brief","physical badge tap failed");
        Frame(scan,scan+head.forward);CheckCue("brief");
        Button("begin");CheckCue("route-a");Preview("pedestrian-gate");
        Preview("bench-b-sign-front");Preview("bench-b-sign-back");
        var beforeMove=head.position;var beforeAnswers=JsonUtility.ToJson(trainer.Record.data);
        Jump("inspect_b");Check(Vector3.Distance(beforeMove,head.position)>1 && trainer.Record.data.attempts.Count==0,"free movement locked or scored the active task");
        PointAndMove(betweenStations);Check(Mathf.Abs(head.position.x-betweenStations.x)<.04f,"task still snapped to stations");
        Jump("junction");Check(Vector3.Distance(beforeMove,head.position)>1,"allowed task viewpoint unreachable by stick");
        Jump("entry");Check(Vector3.Distance(beforeMove,head.position)<.035f&&JsonUtility.ToJson(trainer.Record.data)==beforeAnswers,"teleport changed an assessment answer");
        var entry=head.position;Button("inspect");Check(Vector3.Distance(entry,head.position)>.5f,"inspection did not move");
        Button("inspect");Check(Vector3.Distance(entry,head.position)<.015f,"failed to return to entry");
        Button("sayAgain");Button("menu");Button("sound");
        Check(UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None).Any(t=>t.text=="SOUND OFF"),"mute control");
        Button("close");CheckCue("route-a");
        Check(trainer.Record.data.attempts.Count==0&&!trainer.Record.Assisted,"accessibility or inspection scored");
        Button("menu");Button("sound");Button("close");
        var a=Find("gate","route_a").transform.position;var v=Find("gate","vehicle_shortcut").transform.position;
        Frame(head.position,v,true);Frame(head.position,a);Check(trainer.Record.data.attempts.Count==0,"cancelled gate scored");
        Tap("gate","vehicle_shortcut");Check(!trainer.Record.Last.correct,"wrong practice route");Button("next");
        hand=0;Tap("gate","route_a");Button("next");Preview("waiting-position");
        Lift("cone");trainer.InputFrame(hand,default);Button("resume");
        Check(trainer.Record.data.attempts.Count==2,"losing controller tracking committed a choice");
        Lift("cone");var stand=GameObject.Find("stand").transform.position;Frame(stand,stand+Vector3.up);
        Check(trainer.Record.data.attempts.Count==2,"missed marker scored");Mark("stop_and_report");Button("next");
        Tap("station","emergency_point");Preview("ticket-tray");Lift("ticket");var st=GameObject.Find("stand").transform.position;
        Frame(st,st+Vector3.forward);Check(trainer.Record.data.attempts.Count==3,"visiting station or dropped ticket scored");
        Button("menu");Button("stations");FileTicket("supervisor_help_point");
        Check(GameObject.Find("Begin Bench B briefing") && Find("button","next").transform.parent.name=="Begin Bench B briefing",
            "filing the practice ticket did not offer the Bench B briefing");
        CheckCue("practice-report-received");

        Button("next");Button("begin");
        hand=1;
        var gateHand=head.position+new Vector3(.13f,-.25f,.18f);
        var nextGate=Find("gate","route_b").transform.position;
        Frame(gateHand,a);Frame(gateHand,a,true);trainer.InputFrame(hand,default);
        Frame(gateHand,nextGate,true);Frame(gateHand,nextGate);
        Check(!trainer.Record.Assessment().Any(),"a held trigger recorded a gate after tracking returned");
        var resumeButton=Find("button","resume").transform.position;
        trainer.InputFrame(hand,default);
        Frame(gateHand,resumeButton,true);Frame(gateHand,resumeButton);
        Check(UnityEngine.Object.FindObjectsByType<HitZone>(FindObjectsSortMode.None).Any(z=>z.kind=="button" && z.id=="resume"),
            "a held trigger resumed an interrupted gate choice");
        Button("resume");Tap("gate","route_b");
        Check(trainer.Record.Assessment().Single().choice=="route_b","fresh trigger failed to confirm gate after tracking loss");
        Debug.Log("FIRST_SHIFT_GATE_TRACKING PASS interrupted gate cancelled, held trigger ignored and fresh pull recorded");
        Button("next");CheckCue("tote-order");
        var record=trainer.Record;
        string[] Options()=>UnityEngine.Object.FindObjectsByType<HitZone>(FindObjectsSortMode.None).Where(z=>z.kind=="button").Select(z=>z.id).OrderBy(id=>id).ToArray();
        var options=Options();
        Check(record.Condition=="blocked"&&GameObject.Find("pallet")&&GameObject.Find("Blue dispatch tote")&&GameObject.Find("Parcel picker")&&!GameObject.Find("cone"),"incorrect opening visit");
        var floor=trainer.Record.waitingFloor;
        Check(CountTargets("zone")==0&&CountTargets("placed")==0,"assessment exposed answer pads or a staged cone");
        Check(!trainer.Record.Commit("stop_and_report"),"categorical answer bypassed floor confirmation");
        var routePaint=new Vector3(2.11f,.027f,1.73f);
        bool SeeRoutePaint(){
            var ray=routePaint-head.position;
            return !Physics.Raycast(head.position,ray.normalized,ray.magnitude-.045f,1<<WaitingFloor.SurfaceLayer);
        }
        Check(!SeeRoutePaint(),"the approach did not occlude the far route stencil");Preview("bench-b-approach");
        Button("inspect");Check(SeeRoutePaint(),"side view did not reveal the far route stencil");Preview("bench-b-inspect");
        Button("inspect");Button("sayAgain");
        Check(!trainer.Record.Assisted&&trainer.Record.Assessment().Count()==1,"assessment inspection or replay recorded a decision");
        Button("waitRoute");CheckCue("mark-spot");
        var openVisit=record;
        Check(openVisit.MarkingSpot&&openVisit.Condition=="blocked"&&!openVisit.data.pendingRoute.hinted&&openVisit.data.pendingRoute.utc.Length>0,"first response not saved on wait");
        Check(!record.ChooseRoute("continue"),"first route response overwritten");
        DropAt(new Vector3(2.56f,.05f,.63f));Check(CountTargets("placed")==0,"pallet accepted as floor");
        DropAt(new Vector3(4.98f,2f,2.4f));Check(CountTargets("placed")==0,"rack accepted as floor");
        DropAt(new Vector3(.20f,.015f,-.96f));
        Check(CountTargets("placed")==1&&trainer.Record.Assessment().Count()==1,"release committed or lost the draft");
        var draft=ConeSpot();Check(floor.Classify(draft)=="use_vehicle_shortcut","wrong draft not in vehicle lane");
        Button("inspect");Check(Vector3.Distance(ConeSpot(),draft)<.001f,"switching view moved draft");
        DropAt(head.position+Vector3.up*2f);
        Check(Vector3.Distance(ConeSpot(),draft)<.001f&&trainer.Record.Assessment().Count()==1,"bad adjustment replaced or committed draft");
        Lift("cone");trainer.InputFrame(hand,default);Button("resume");
        Check(Vector3.Distance(ConeSpot(),draft)<.001f&&trainer.Record.Assessment().Count()==1,"loss of tracking committed the draft");
        Button("menu");Button("hint");
        var chosen=new Vector3(2.779f,.012f,-.815f);
        // Grip the remote draft itself to move it, then confirm with the opposite hand.
        var remote=Find("placed","cone").transform.position;
        Frame(head.position,remote);Frame(head.position,remote,false,true);
        Check(GameObject.Find("cone").transform.parent.name.EndsWith("Hand"),"cannot re-grip the staged cone");
        var origin=GameObject.Find("stand").transform.position;
        Frame(origin,chosen,false,true);Frame(origin,chosen);
        var finalSpot=ConeSpot();
        Check(Vector3.Distance(finalSpot,new Vector3(chosen.x,0,chosen.z))<.018f,"snapped or misplaced free cone");
        Check(trainer.Record.Assessment().Count()==1,"adjustment committed a response");Preview("bench-b-cone");
        hand=0;Button("confirmSpot");
        var confirmed=trainer.Record.Last;
        Check(confirmed.hasPlacement&&Mathf.Abs(confirmed.coneX-finalSpot.x)<.0001f&&Mathf.Abs(confirmed.coneZ-finalSpot.z)<.0001f,"confirmed coordinates differ from draft");
        Check(!trainer.Record.CommitSpot(draft,"junction"),"second answer overwritten");
        Button("next");CheckCue("tote-order");
        Check(record.Condition=="clear"&&!GameObject.Find("pallet")&&GameObject.Find("Parcel picker")&&GameObject.Find("Blue dispatch tote")&&options.SequenceEqual(Options()),"condition leaked through controls or changed background");
        Check(SeeRoutePaint(),"open walkway was visually blocked");Preview("bench-b-clear");
        Button("continueRoute");CheckCue("collect-tote");
        Check(record.data.stage=="collect"&&record.Last.routeCorrect&&!record.Last.toteCollected,"collection resume lost validated choice");
        Preview("collection");Tap("tote","collectTote");Check(record.Last.toteCollected&&!GameObject.Find("Blue dispatch tote"),"tote pickup failed");
        Button("next");CheckCue("report-order");FileTicket("emergency_point");CheckCue("redirect-b-pallet");
        Check(record.data.stage=="readback","radio reply cannot resume");Button("finishReply");
        Check(record.data.complete,"did not reach debrief");
        var rows=record.Assessment().ToArray();Check(rows.Select(r=>r.choice).SequenceEqual(new[]{"route_b","stop_and_report","continue","emergency_point"}),"assessment choices changed");
        Check(rows.Select(r=>r.interaction).SequenceEqual(new[]{"route_gate","place_marker","continue_route","file_ticket"}),"incorrect gesture labels");
        Check(rows[1].correct&&rows[1].assisted&&!rows[1].firstResponse.hinted&&rows[1].routeCorrect&&rows[1].placementCorrect&&rows[2].correct&&rows[2].toteCollected&&!rows[3].stationCorrect&&rows[3].reportAccurate&&!rows[3].correct,"incorrect scoring");
        Check(!File.Exists(Path.Combine(folder,record.data.id+".csv")),"unexpected CSV");
        Check(new InductionRecord(record.course).data==null && record.data.attempts.Count==8,"fresh record inherited attempts");
        var restoredCone=record.Assessment().ElementAt(1);
        Check(restoredCone.placementRule==floor.id&&restoredCone.waitingArea.Contains(finalSpot)&&Mathf.Abs(restoredCone.coneX-finalSpot.x)<.0001f,"floor evidence lost on reload");
        Check(floor.Classify(new(floor.waiting.minX+.001f,0,-1))=="stop_and_report"&&floor.Classify(new(floor.waiting.minX-.001f,0,-1))=="outside_waiting_area","area edge tolerance");
        Check(floor.Classify(new(3.25f,0,.12f))=="beside_load","pallet-edge classification");
        Button("observation");Button("unaided");Button("coached");
        Check(record.Assessment().ElementAt(1).controllerCoaching=="unaided"&&record.Assessment().ElementAt(2).controllerCoaching=="coached"&&record.Assessment().ElementAt(1).assisted,"per-visit controller coaching was conflated with a course hint");
        string saved=JsonUtility.ToJson(record.data);
        Button("walk");Check(GameObject.Find("CHOICE MATCHED"),"matching gate pin missing");
        Button("walkNext");Preview("walk-wait");
        Check(GameObject.Find("pallet")&&GameObject.Find("YOUR CONE")&&GameObject.Find("BRIEFED AREA")&&CountTargets("zone")==0,"waiting area reconstruction");
        Check(Vector3.Distance(ConeSpot(),finalSpot)<.0001f,"debrief moved the cone");
        Button("locate");Button("locate");Check(Vector3.Distance(ConeSpot(),finalSpot)<.0001f,"alternate debrief angle moved cone");
        Button("walkNext");Check(!GameObject.Find("pallet")&&!GameObject.Find("Waiting area outline")&&GameObject.Find("BENCH B TOTE"),"debrief fabricated a blocked route");
        Button("walkNext");Preview("walk-report");
        void CheckPin(string label,string part){
            var pin=GameObject.Find(label).transform;var target=GameObject.Find(part).transform;
            Check(Vector3.Distance(pin.position,target.position+Vector3.up*.04f)<.002f,label+" is not at the recorded target");
        }
        CheckPin("YOUR CHOICE","station-emergency_point");CheckPin("BRIEFED LOCATION","station-supervisor_help_point");
        Check(Vector3.Distance(GameObject.Find("ticket").transform.position,GameObject.Find("station-emergency_point").transform.position)<.04f,"ticket missing from saved tray");
        Tap("station","general_information_board");Button("walkBack");Button("review");
        Check(JsonUtility.ToJson(record.data)==saved,"walkthrough modified assessment");
        Button("detail");Button("review");
        Button("fieldcheck");Check(GameObject.Find("Training panel").GetComponentsInChildren<TextMesh>().Any(t=>t.text=="Check it on your site"),"missing trainer field check");Button("reception");PlayDispatch();Button("startAgain");PlayShortAgain();Button("start");Button("cancelDesk");Check(record.data==null,"restart kept previous attempts");
        Button("start");Button("deskButton");Check(record.data.attempts.Count==0,"fresh induction inherited attempts");
        Button("begin");Tap("gate","route_a");Button("next");Mark("stop_and_report");Button("next");FileTicket("supervisor_help_point");Button("next");Button("begin");
        Guide();Check(!GameObject.Find("askSkip hit") && !record.Commit("skip"),"an induction task could be skipped");
        Button("toggleWorkOrder");Check(!GameObject.Find("Training panel"),"Hide work order was ignored");
        Guide();Button("toggleWorkOrder");Check(GameObject.Find("Training panel"),"Show work order did not restore the panel");
        Guide();
        Button("restartTask");Check(!record.Assessment().Any() && record.data.index==0,"restarting a gate changed the assessment");
        Tap("gate","vehicle_shortcut");Button("next");
        Check(record.Condition=="clear"&&!GameObject.Find("pallet"),"visitors did not alternate arrival order");
        Button("menu");Button("hint");Button("waitRoute");DropAt(chosen);
        var firstWait=record.data.pendingRoute;
        Primary();Button("restartTask");
        Check(record.MarkingSpot && record.data.pendingRoute.utc==firstWait.utc && !GameObject.Find("Floor cone") &&
            !record.Commit("skip"),"restarting a spot lost the first route choice or kept the draft");
        DropAt(chosen);Button("confirmSpot");
        Check(record.Last.firstResponse.action=="wait"&&record.Last.firstResponse.hinted&&!record.Last.routeCorrect&&record.Last.hasPlacement,"restarting the spot changed the first action or hint");
        Button("next");Button("continueRoute");
        Check(record.data.stage=="feedback"&&record.Last.condition=="blocked"&&!record.Last.correct&&!record.Last.toteCollected&&CountTargets("tote")==0,"continued through a blocked route");
        Button("next");Tap("station","emergency_point");Button("locA");Primary();Button("restartTask");
        Check(!GameObject.Find("sawPallet hit") && !GameObject.Find("locA hit") && record.Assessment().Count()==3,
            "restart retained a report draft or discarded an earlier decision");
        FileTicket("emergency_point","locA","sawCarton");Button("finishReply");
        Check(record.data.complete&&record.Assessment().Count()==4&&!record.Assessment().Any(a=>a.correct),"wrong decisions were lost");
        Button("walk");Check(GameObject.Find("YOUR CHOICE")&&GameObject.Find("BRIEFED LOCATION"),"wrong gate did not preserve the first choice");
        Button("walkNext");Check(GameObject.Find("BENCH B TOTE")&&GameObject.Find("YOUR CONE"),"clear route review lost the recorded waiting spot");
        Button("walkNext");Check(GameObject.Find("BRIEFED AREA")&&!GameObject.Find("YOUR CONE"),"blocked continue showed an invented location");
        Button("review");PlayDispatch();Button("startAgain");PlayShortAgain();Button("start");Button("deskButton");Button("begin");
        Tap("gate","route_a");Button("next");Mark("stop_and_report");Button("next");FileTicket("supervisor_help_point");Button("next");Button("begin");
        hand=1;Tap("gate","route_b");Button("next");Button("inspect");Button("waitRoute");
        DropAt(new(-1.823f,.012f,-1.252f));var wrong=ConeSpot();Tap("placed","cone");
        Check(!record.Last.correct&&!record.Last.assisted&&record.Last.choice=="outside_waiting_area","unmarked floor assigned to an invented pad");
        Button("next");Button("continueRoute");Guide();Button("restartTask");Check(!record.Last.toteCollected && record.data.stage=="collect","collection restart skipped the pickup");Tap("tote","collectTote");Button("next");
        FileTicket("supervisor_help_point","locA","sawCarton");CheckCue("ack-a-carton");
        Check(record.Last.stationCorrect&&!record.Last.reportAccurate&&!record.Last.correct,"incorrect read-back silently corrected");Button("finishReply");
        Button("observation");Button("coached");Button("unobserved");Button("walk");Button("walkNext");
        Check(Vector3.Distance(ConeSpot(),wrong)<.001f&&!record.Assessment().ElementAt(1).assisted&&record.Assessment().ElementAt(1).controllerCoaching=="coached","wrong spot or coaching altered the safety decision");
        Button("locate");Button("review");
        PlayDispatch();Button("startAgain");PlayShortAgain();Button("start");Button("deskButton");Button("begin");
        Tap("gate","route_a");Button("next");Mark("stop_and_report");Button("next");FileTicket("supervisor_help_point");Button("next");Button("begin");
        Tap("gate","route_b");Button("next");Check(record.Condition=="clear","clear-first order lost");Preview("bench-b-clear");
        Button("continueRoute");Button("pause");Button("resume");CheckCue("collect-tote");Preview("collection");
        var tote=Find("tote","collectTote").transform.position;Frame(head.position,tote);Frame(head.position,tote,false,true);Frame(head.position,tote);
        Check(record.Last.toteCollected,"one-controller tote grip failed");Button("next");
        Button("waitRoute");DropAt(chosen);Button("confirmSpot");Button("next");FileTicket("supervisor_help_point");
        CheckCue("ack-b-pallet");Preview("supervisor-reply");
        Check(Find("button","finishReply").transform.parent.name=="Open shift summary",
            "the supervisor read-back did not show the next action on screen");
        Button("finishReply");
        CheckCue("debrief");
        Check(Find("button","dispatch").transform.parent.name=="Continue to dispatch" &&
            GameObject.Find("Training panel").GetComponentsInChildren<TextMesh>().Any(t=>t.text=="Start the dispatch run"),
            "the final report opened a summary without a next activity");

        Check(record.Assessment().Count(a=>a.correct&&!a.assisted)==4,"four correct independent decisions did not survive the full visit");
        Preview("paired-debrief");
        PlayDispatch(pickRightFirst:true);
        Debug.Log("FIRST_SHIFT_INDUCTION_HANDOFF PASS correct blocked Bench B report, visible shift summary, dispatch and fresh B-17 order");
        Debug.Log("FIRST_SHIFT_RESTART PASS dispatch retries retained prior picks, induction retries cleared drafts and preserved first responses; future actions refused");
        Debug.Log("FIRST_SHIFT_OBJECTIVES PASS left-hand task note on demand, one presentation in menus, dispatch handoffs and staged report filing");
        Debug.Log("FIRST_SHIFT_NATIVE_ACCEPTANCE PASS: both shift orders, identical route controls, unprompted decisions, in-memory progress, blocked and clear errors, tote collection, per-visit coaching, accurate and inaccurate report read-backs, spatial scanner, walkthrough and fresh sessions.");
    }
}
#endif
