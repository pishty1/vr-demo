using System;
using UnityEngine;

namespace FirstShift
{
    [Serializable] public sealed class DispatchReceipt
    {
        public string firstPick="", selected="", firstRoute="", firstDoor="", reportedAt="", condition="";
        public int rejectedScans, missedWestAttempts;
        public string lastMissedWestDoor="";
        public bool scanned, delivered, reported, usedWestWalkway;
        public float stopX,stopZ,reportX,reportZ;
        public bool stoppedToReport;
    }
    [Serializable] public sealed class DispatchCheckpoint
    {
        public string stage,message;
        public DemoVisit visitor;
        public Vector3 eye,westExit;
        public float yaw;
    }

    public sealed partial class WarehouseTrainer
    {
        bool lastDispatchBlocked;
        int dispatchPickHand;
        Transform westSignLight;
        const float DispatchEnd=-21f;
        const float WalkwayOffset=3.5f, WalkwayHalfWidth=.86f;
        const float RouteSignZ=-12.85f, BlockedLoadZ=-14.2f, LoadHalfDepth=.5f;
        const float ReaderDwell=.65f;
        static readonly Vector3 PrintedPosition=new(2.23f,1.41f,-9.83f);
        HitZone[] dispatchTargets;
        Transform enterSign, reportSign;
        Transform scanStripe;
        bool feedingPaper;
        static readonly Vector3 ReaderTray=new(2.23f,1.026f,-9.602f);
        float readerTimeRemaining;
        Transform dispatchHall, dispatchPaper;
        Transform reportAcknowledgement, westEntranceMarker, westPassageMarker;
        readonly Transform[] dispatchBins=new Transform[3];
        readonly Vector3[] binHomes=new Vector3[3];
        static readonly string[] BinCodes={"B-12","B-17","B-71"};
        GameObject dispatchLoad;
        string dispatchMessage;
        bool enteredWestWalkway, continuousHeadPose, dispatchControls;
        Vector3 dispatchCheckpoint,westExitCheckpoint;
        Quaternion dispatchCheckpointHeading;
        bool IsDispatch=>screen.StartsWith("dispatch",StringComparison.Ordinal);
        DispatchReceipt Order=>demo.visitor.dispatch;
        bool HasDispatchCheckpoint{
            get{
                var saved=progress?.dispatchTask;
                var order=saved?.visitor?.dispatch;
                if(order==null || !Guid.TryParseExact(saved.visitor.id,"N",out _) || order.delivered ||
                    (order.condition!="clear" && order.condition!="blocked"))return false;
                return saved.stage switch{
                    "dispatchPick"=>!order.scanned,
                    "dispatchScan"=>!order.scanned && Array.IndexOf(BinCodes,order.selected)>=0,
                    "dispatchRoute" or "dispatchReport"=>order.scanned && order.selected=="B-17",
                    "dispatchWest"=>order.scanned && order.selected=="B-17" && order.condition=="blocked" && order.reported && !order.usedWestWalkway,
                    "dispatchDrop"=>order.scanned && order.selected=="B-17" && (order.condition=="clear" || order.reported),
                    _=>false
                };
            }
        }
        static readonly Color Steel=new Color32(102,117,138,255), Amber=new Color32(227,164,65,255);

        Transform HallBox(string name,Vector3 at,Vector3 size,Color color,bool solid=false,Transform parent=null,string finish=null){
            var obj=model.Shape(PrimitiveType.Cube,name,parent??dispatchHall,at,size,color,true);
            if(finish!=null)obj.GetComponent<Renderer>().sharedMaterial=model.Finish(finish,color);
            if(solid){obj.layer=WaitingFloor.SurfaceLayer;obj.GetComponent<Collider>().enabled=true;}
            return obj.transform;
        }
        Transform HallSign(string label,Vector3 at,float width,float height,string action=null,Color? colour=null){
            // Signs face arriving pedestrians from the picking bay (+Z).
            var frame=new GameObject(label).transform;frame.SetParent(dispatchHall,false);
            frame.localPosition=at;frame.localRotation=Quaternion.Euler(0,180,0);
            // Keep the original controller target even on compact equipment labels.
            float scale=action switch {"scan"=>.52f,"enter" or "report"=>.84f,_=>1f};
            var face=HallBox("Sign face",Vector3.zero,new(width*scale,height*scale,.045f),colour??BayModel.Slate,false,frame);
            if(colour.HasValue)SignColour(face,colour.Value);
            var lettering=model.Text(frame,label,new(0,0,-.027f),height*.50f*scale,BayModel.Ivory,TextAnchor.MiddleCenter);
            FitDispatchText(lettering,width*.87f*scale,height*.66f*scale);
            if(action!=null)HitZone.Add(frame,"dispatch",action,new(0,0,-.032f),new(width,height,.08f),9);
            return frame;
        }
        void BuildDispatch(){
            dispatchHall=new GameObject("Dispatch hall").transform;dispatchHall.SetParent(transform,false);
            PrepareDispatchFixtures();
            // Keep the cross-aisle open between Training and Dispatch.
            HallBox("Receiving end wall",new(14.18f,2.8f,-7.45f),new(13.8f,5.6f,.16f),Color.white,true,finish:"cladding");
            var dispatchLintel=HallBox("Dispatch entrance lintel",new(2.0f,3.91f,-7.45f),new(9.0f,.38f,.20f),FrameSteel);
            SignColour(dispatchLintel,OutboundSign);
            var hallTitle=model.Text(dispatchLintel.parent,"DISPATCH",new(2.0f,3.91f,-7.33f),.24f,BayModel.Ivory,TextAnchor.MiddleCenter);
            hallTitle.transform.localRotation=Quaternion.Euler(0,180,0);
            HallBox("Dispatch slab",new(6.99f,-.072f,-14.04f),new(28.18f,.14f,14.2f),Color.white,true,finish:"concrete");
            foreach(float side in new[]{-1f,1f}){
                var sideWall=HallBox("Cladding",new(side<0?-7.05f:21.03f,2.8f,-14.05f),new(.16f,5.6f,14.1f),Color.white,true,finish:"cladding");
                if(side>0)yardWall=sideWall.GetComponent<Renderer>();
                for(int z=-9;z>=-20;z-=3){
                    HallBox("Portal upright",new(side<0?-6.9f:20.88f,2.6f,z),new(.16f,5.2f,.20f),FrameSteel,true);
                    HallBox("Overhead beam",new(6.99f+side*6.99f,5.17f,z),new(13.98f,.18f,.19f),FrameSteel);
                    foreach(float column in new[]{-3.5f,3.5f}){
                        float x=6.99f+side*6.99f+column;
                        HallBox("Light housing",new(x,5.045f,z),new(2.45f,.085f,.232f),Steel);
                        HallBox("LED diffuser",new(x,4.99f,z),new(2.39f,.032f,.189f),BayModel.Ivory)
                            .GetComponent<Renderer>().sharedMaterial=model.Flat(new Color32(244,250,255,255));
                    }
                }
            }
            HallBox("Roof",new(6.99f,5.58f,-14.05f),new(28.18f,.14f,14.2f),Steel);
            foreach(float x in new[]{-6.93f,20.92f}){
                HallBox("Steel wall guard",new(x,.377f,-14.05f),new(.09f,.75f,13.96f),Steel);
                HallBox("Wall guard trim",new(x,.78f,-14.05f),new(.103f,.058f,13.96f),Amber);
            }
            HallBox("End guard",new(14.18f,.375f,-7.57f),new(13.8f,.75f,.09f),Steel);
            HallBox("End trim",new(14.18f,.78f,-7.57f),new(13.8f,.058f,.108f),Amber);
            // Full collision plane with two recessed trailer openings.
            HallBox("Dock boundary",new(6.99f,2.76f,-21.14f),new(28.08f,5.52f,.18f),Steel,true).GetComponent<Renderer>().enabled=false;
            void WallSpan(float min,float max,float bottom=0){
                HallBox("Dock wall",new((min+max)*.5f,(bottom+5.52f)*.5f,-21.14f),new(max-min,5.52f-bottom,.18f),Color.white,finish:"cladding");
            }
            WallSpan(-7.05f,-5.18f);WallSpan(-1.82f,1.82f);WallSpan(5.18f,21.03f);
            WallSpan(-5.18f,-1.82f,3.27f);WallSpan(1.82f,5.18f,3.27f);
            // Outbound staging: a gravity roller bed and two strapped timber cases.
            for(int i=0;i<22;i++){
                var roller=model.Shape(PrimitiveType.Cylinder,"Steel roller",dispatchHall,new(15,.93f,-18.12f+i*.25f),new(.105f,.62f,.105f),Steel,true);
                roller.transform.localRotation=Quaternion.Euler(0,0,90);
            }
            BuildEquipment();
            HallBox("Conveyor service plate",new(13.76f,.008f,-15.5f),new(.80f,.012f,2.1f),Color.white,finish:"tread");
            foreach(float x in new[]{-WalkwayOffset,WalkwayOffset}){
                HallBox("Marked walkway",new(x,.006f,-13.8f),new(2*WalkwayHalfWidth,.012f,10.8f),new Color32(124,175,144,255),finish:"concrete");
                foreach(float edge in new[]{-.88f,.88f})HallBox("Yellow route line",new(x+edge,.016f,-13.8f),new(.06f,.008f,10.8f),Amber);
                shutterFaces.Add(HallBox("Dock shutter",new(x,1.65f,-20.95f),new(3.45f,3.3f,.09f),BayModel.Ink,true).GetComponent<Renderer>());
                for(int n=0;n<13;n++)shutterFaces.Add(HallBox("Shutter slat",new(x,.13f+n*.245f,-20.88f),new(3.32f,.215f,.06f),Steel).GetComponent<Renderer>());
                foreach(float side in new[]{-1f,1f}){
                    HallBox("Dock buffer",new(x+side*1.90f,.51f,-20.81f),new(.17f,.86f,.28f),BayModel.Ink);
                    HallBox("Dock buffer cap",new(x+side*1.90f,.96f,-20.81f),new(.18f,.058f,.29f),Amber);
                }
                fixtures.Shadow(dispatchHall,new(x,.03f,-19.65f),2.6f,1.30f);
                string door=x<0?"01":"02";
                HallBox("Bay sign mount",new(x,4.33f,-20.95f),new(1.71f,.64f,.23f),Steel);
                HallBox("Counter trim",new(x,.83f,-19.222f),new(1.49f,.34f,.043f),Steel);
                HallSign(door,new(x,4.33f,-20.83f),1.9f,.86f,colour:OutboundSign);
                HallBox("Handover counter",new(x,.52f,-19.65f),new(2.15f,1.04f,.82f),FrameSteel,true);
                HallSign("DISPATCH "+door,new(x,.83f,-19.19f),1.45f,.31f,"door"+door,OutboundSign);
            }
            fixtures.Shadow(dispatchHall,new(0,.03f,-9.72f),3.55f,1.42f);
            HallBox("Picking shelf",new(0,.94f,-9.72f),new(3.1f,.13f,.83f),Color.white,true,finish:"timber");
            foreach(float x in new[]{-1.42f,1.42f})HallBox("Shelf leg",new(x,.47f,-9.72f),new(.10f,.94f,.74f),FrameSteel,true);
            foreach(float x in new[]{-1.48f,1.48f}){
                HallBox("Rack upright",new(x,1.37f,-10.03f),new(.075f,2.74f,.085f),FrameSteel,true);
            }
            HallBox("Rack header",new(0,2.38f,-10.07f),new(3.04f,.12f,.09f),Amber);
            HallSign("B   /   PICKING",new(0,2.38f,-10.02f),1.53f,.32f,colour:StockSign);
            for(int i=0;i<3;i++){
                binHomes[i]=new Vector3((i-1)*.88f,1.02f,-9.70f);
                var bin=new GameObject(BinCodes[i]).transform;bin.SetParent(dispatchHall,false);
                bin.localPosition=binHomes[i];bin.localRotation=Quaternion.Euler(0,180,0);
                var blue=(Color)new Color32(48,114,153,255);
                FixtureMesh(bin,toteMesh,model.Flat(blue,true));
                HallBox("Inventory tag",new(0,.17f,-.205f),new(.44f,.158f,.008f),BayModel.Ivory,false,bin);
                model.Text(bin,BinCodes[i],new(-.059f,.17f,-.212f),.092f,BayModel.Ink,TextAnchor.MiddleCenter);
                for(int bar=0;bar<9;bar++)HallBox("Barcode",new(.083f+bar*.013f,.17f,-.213f),new(bar%3==0?.010f:.005f,.093f,.003f),BayModel.Ink,false,bin);
                HitZone.Add(bin,"dispatch",BinCodes[i],new(0,.16f,0),new(.58f,.33f,.42f),9);
                dispatchBins[i]=bin;
            }
            HallBox("Scan pedestal",new(2.23f,.51f,-9.75f),new(.65f,1.02f,.63f),Aluminium,true);
            HitZone.Add(dispatchHall,"dispatch","readerSurface",new(2.23f,.51f,-9.75f),new(.656f,1.026f,.636f),9);
            HallBox("Label printer",new(2.23f,1.17f,-10.03f),new(.6f,.31f,.34f),Steel);
            HallBox("Scanner plinth",new(2.23f,.04f,-9.75f),new(.75f,.08f,.73f),Steel);
            HallBox("Reader deck",new(2.23f,1.012f,-9.807f),new(.78f,.024f,.97f),Steel);
            HallBox("Reader hinge",new(2.23f,1.28f,-10.217f),new(.29f,.29f,.07f),BayModel.Ink);
            HallBox("Scanner sign mount",new(2.23f,1.05f,-9.34f),new(.48f,.18f,.05f),Steel);
            FitPrinter();
            scanStripe=HallBox("Barcode sweep",ReaderTray,new(.40f,.009f,.006f),BayModel.Gold);
            scanStripe.GetComponent<Renderer>().sharedMaterial=model.Flat(BayModel.Gold);
            scanStripe.gameObject.SetActive(false);
            HitZone.Add(dispatchHall,"dispatch","readerSurface",new(2.23f,1.29f,-10.05f),new(.63f,.54f,.39f),9);
            HallBox("Paper slot",new(2.23f,1.27f,-9.84f),new(.49f,.035f,.045f),BayModel.Ink);
            HallSign("SCANNER",new(2.23f,1.14f,-9.306f),.78f,.29f,"scan",PackingSign);
            dispatchPaper=new GameObject("Printed dispatch label").transform;
            dispatchPaper.SetParent(dispatchHall,false);
            dispatchPaper.localPosition=PrintedPosition;
            dispatchPaper.localRotation=Quaternion.Euler(0,180,0);
            HallBox("Label paper",Vector3.zero,new(.53f,.29f,.023f),BayModel.Ivory,false,dispatchPaper);
            var print=model.Text(dispatchPaper,"B-17 / 02",new(0,0,-.015f),.12f,BayModel.Ink,TextAnchor.MiddleCenter);
            FitDispatchText(print,.45f,.21f);
            for(int n=0;n<3;n++){
                DispatchPallet("Staging pallet",new(0,.12f,-12.5f-n*1.36f),new(2.15f,.24f,1.05f));
                fixtures.Shadow(dispatchHall,new(0,.03f,-12.5f-n*1.36f),2.55f,1.36f);
                for(int k=0;k<2;k++)HallBox("Wrapped load",new((k-.5f)*.96f,.74f,-12.5f-n*1.36f),new(.92f,1f,.91f),k==0?Color.white:new Color32(231,224,212,255),true,finish:"carton");
            }
            var load=new GameObject("Delivery across east walkway").transform;load.SetParent(dispatchHall,false);load.localPosition=new(WalkwayOffset,0,BlockedLoadZ);
            DispatchPallet("Pallet",new(0,.10f,0),new(1.85f,.20f,2*LoadHalfDepth),load);
            fixtures.Shadow(load,new(0,.031f,0),2.2f,1.32f);
            HallBox("Crated delivery",new(0,.68f,0),new(1.7f,.97f,.88f),Color.white,true,load,"carton");
            foreach(float x in new[]{-.55f,.55f})HallBox("Consignment strap",new(x,.68f,0),new(.033f,.978f,.89f),BayModel.Slate,false,load);
            dispatchLoad=load.gameObject;
            foreach(float x in new[]{-WalkwayOffset,WalkwayOffset})HallBox("Sign hanger",new(x,3.83f,RouteSignZ),new(.024f,2.96f,.024f),Steel);
            foreach(float x in new[]{2.43f,4.57f})HallBox("Radio post",new(x,.58f,-12.30f),new(.095f,1.16f,.10f),Amber,true);
            HallSign("EAST WALKWAY",new(WalkwayOffset,2.22f,RouteSignZ),1.30f,.27f);
            enterSign=HallSign("Enter walkway",new(4.57f,1.18f,-12.25f),.92f,.22f,"enter");
            reportSign=HallSign("Report obstruction",new(2.43f,1.18f,-12.25f),1.04f,.22f,"report");
            var westSign=HallSign("WEST WALKWAY",new(-WalkwayOffset,2.22f,RouteSignZ),1.30f,.27f);
            westSignLight=HallBox("West sign light",new(0,.16f,-.031f),new(1.30f,.045f,.035f),BayModel.Gold,false,westSign);
            westSignLight.GetComponent<Renderer>().sharedMaterial=model.Flat(BayModel.Gold);
            westSignLight.gameObject.SetActive(false);
            dispatchTargets=dispatchHall.GetComponentsInChildren<HitZone>(true);
            ResetDispatchFloor();
        }

        // Only the physical hall is available between orders. Restore the working
        // props from the in-memory checkpoint when the dispatch activity starts.
        void ResetDispatchFloor(){
            for(int i=0;i<3;i++){
                dispatchBins[i].SetParent(dispatchHall,false);dispatchBins[i].localPosition=binHomes[i];
                dispatchBins[i].localRotation=Quaternion.Euler(0,180,0);dispatchBins[i].localScale=Vector3.one;
            }
            feedingPaper=false;dispatchPaper.localPosition=PrintedPosition;scanStripe.gameObject.SetActive(false);
            foreach(var target in dispatchTargets)target.gameObject.SetActive(false);
            enterSign.gameObject.SetActive(false);
            reportSign.gameObject.SetActive(false);
            westSignLight.gameObject.SetActive(false);
            dispatchLoad.SetActive(false);
            dispatchPaper.gameObject.SetActive(false);
            ReaderColor(BayModel.Gold);
        }

        void StartDispatch(){
            if(!CanPlayDispatch || (screen!="home" && screen!="debrief"))return;
            var saved=HasDispatchCheckpoint?progress.dispatchTask:null;
            if(saved!=null)demo.visitor=JsonUtility.FromJson<DemoVisit>(JsonUtility.ToJson(saved.visitor));
            else{
                bool blocked=!lastDispatchBlocked;
                lastDispatchBlocked=blocked;
                demo.visitor=new DemoVisit{id=Guid.NewGuid().ToString("N"),started=DateTime.UtcNow.ToString("o"),
                    dispatch=new DispatchReceipt{condition=blocked?"blocked":"clear"}};
            }
            dispatchMessage=saved?.message;enteredWestWalkway=false;dispatchControls=false;
            foreach(var target in dispatchTargets)target.gameObject.SetActive(true);
            dispatchLoad.SetActive(Order.condition=="blocked");dispatchPaper.gameObject.SetActive(Order.scanned);
            ReaderColor(Order.scanned?new Color32(92,231,170,255):BayModel.Gold);
            if(saved==null){
                Move(new Vector3(0,1.58f,-5.65f),new Vector3(0,1.15f,-9.72f));EnterDispatchStep("dispatchPick");return;
            }
            if(Order.scanned)AttachScannedTote();
            else if(saved.stage=="dispatchScan")PlaceOnDispatchReader();
            dispatchCheckpoint=saved.eye;westExitCheckpoint=saved.westExit;dispatchCheckpointHeading=Quaternion.Euler(0,saved.yaw,0);
            MoveToDispatchCheckpoint();
            // Build 15 saved the unfinished detour under its final handover step.
            if(saved.stage=="dispatchDrop" && Order.reported && !Order.usedWestWalkway){
                dispatchMessage=null;
                SaveDispatchTask("dispatchWest");Show("dispatchWest");
            }else Show(saved.stage);
        }

        void SaveDispatchTask(string stage){
            var saved=new DispatchCheckpoint{stage=stage,message=dispatchMessage,eye=dispatchCheckpoint,
                westExit=westExitCheckpoint,yaw=dispatchCheckpointHeading.eulerAngles.y,
                visitor=JsonUtility.FromJson<DemoVisit>(JsonUtility.ToJson(demo.visitor))};
            SaveCourseProgress(CourseStep.Dispatch,progress.inductionId,dispatchTask:saved);
        }
        void EnterDispatchStep(string next){
            dispatchCheckpoint=head.position;dispatchCheckpointHeading=LevelHeadHeading();
            SaveDispatchTask(next);Show(next);
        }
        void MoveToDispatchCheckpoint(){
            var checkpoint=Order.usedWestWalkway?westExitCheckpoint:dispatchCheckpoint;
            Move(checkpoint,checkpoint+dispatchCheckpointHeading*Vector3.forward);
        }
        void ToggleDispatchControls(){
            RequireCenteredSticks();
            dispatchControls=!dispatchControls;Show(screen);
        }
        void RestartDispatchTask(){
            if(!dispatchControls || screen=="dispatchDone")return;
            dispatchControls=false;dispatchMessage=null;enteredWestWalkway=false;
            if(screen=="dispatchScan")PlaceOnDispatchReader();
            RequireCenteredSticks();
            MoveToDispatchCheckpoint();SaveDispatchTask(screen);radio.Select(null);Show(screen);
        }

        void DispatchPanel(){
            reportAcknowledgement=null;westEntranceMarker=null;westPassageMarker=null;
            westSignLight.gameObject.SetActive(screen=="dispatchWest" && !AtWestPassage(dispatchHall.InverseTransformPoint(head.position)));
            enterSign.gameObject.SetActive(screen=="dispatchRoute" && !dispatchControls);
            reportSign.gameObject.SetActive(screen=="dispatchRoute" && !dispatchControls);
            if(dispatchControls){
                var facing=LevelHeadHeading();
                ui.SetPositionAndRotation(head.position+facing*new Vector3(0,-.10f,1.1f),facing);
                radioControls=ui;
                Box(ui,Vector3.zero,new(.84f,.42f,.014f),BayModel.Slate);
                Text("DISPATCH",-.38f,.15f,.025f,BayModel.Gold);
                FitDispatchText(Text(Wrap(radio.Caption(Cue()),51),-.38f,.083f,.025f,BayModel.Ivory),.76f,.071f);
                Button("dispatchResume","Resume task",-.198f,-.015f,.36f,.075f,true);
                Button("dispatchRestart","Restart task",.198f,-.015f,.36f,.075f,false);
                Button("dispatchReception","Return to reception",0,-.12f,.55f,.071f,false);
                return;
            }
            if(screen=="dispatchPick")
                DispatchInstruction("Dispatch pick order",new(0,1.76f,-9.40f),1.38f,Order.rejectedScans>0?"Scan mismatch":"Move to shelf B","Pick tote B-17");
            else if(screen=="dispatchScan")
                DispatchInstruction("Dispatch scanner status",new(2.23f,1.65f,-9.82f),.91f,"On the scanner","Reading "+Order.selected);
            else if(screen=="dispatchRoute"){
                if(string.IsNullOrEmpty(dispatchMessage))
                    DispatchInstruction("Dispatch scan acknowledgement",new(2.23f,1.65f,-9.82f),.91f,"B-17 confirmed","Inspect the east walkway");
                else
                    DispatchInstruction("Dispatch route feedback",new(2.84f,1.59f,RouteSignZ-.45f),1.45f,"Dispatch radio",
                        Order.condition=="blocked" && Order.firstRoute=="enter" && !Order.stoppedToReport?"Report the obstruction":"Recheck the east walkway");
            }
            else if(screen=="dispatchWest"){
                if(dispatchMessage!=null){
                    float doorX=Order.lastMissedWestDoor=="01"?-WalkwayOffset:WalkwayOffset;
                    DispatchInstruction("West route refusal",new(doorX,1.46f,-19.46f),2.1f,
                        "Delivery paused · West walkway missed","Return to the west entrance");
                }
                reportAcknowledgement=DispatchInstruction("Dispatch report acknowledgement",new(2.84f,1.59f,RouteSignZ-.45f),1.45f,"Report received","Enter the west walkway");
                westEntranceMarker=DispatchInstruction("West entrance marker",new(-WalkwayOffset,1.66f,RouteSignZ),1.62f,"West walkway","Enter here");
                westPassageMarker=DispatchInstruction("West passage marker",new(-WalkwayOffset,1.68f,BlockedLoadZ-1.46f),1.80f,"West walkway","Continue past the pallet");
                westPassageMarker.gameObject.SetActive(false);
                UpdateWestMarkers(dispatchHall.InverseTransformPoint(head.position));
            }else if(screen=="dispatchDrop"){
                if(dispatchMessage!=null)
                    DispatchInstruction("Wrong door feedback",new(-WalkwayOffset,1.46f,-19.46f),1.91f,"Wrong door · B-17","Use Door 02");
                DispatchInstruction("Door 02 handover marker",new(WalkwayOffset,1.46f,-19.46f),1.91f,"B-17   /   Select the counter","Deliver to Door 02");
            }
            if(screen=="dispatchDone")DeliveryBoard();
            if(screen=="dispatchReport"){
                foreach(var east in new[]{false,true}){
                    var sign=new GameObject("Report location").transform;sign.SetParent(ui,false);
                    sign.position=new Vector3(east?2.85f:1.86f,1.49f,-12.2f);sign.rotation=Quaternion.Euler(0,180,0);
                    string label=east?"East walkway":"West walkway";
                    HallBox("Report key",Vector3.zero,new(.84f,.20f,.04f),BayModel.Ink,false,sign);
                    model.Text(sign,label,new(0,0,-.025f),.083f,BayModel.Ivory,TextAnchor.MiddleCenter);
                    HitZone.Add(sign,"dispatch",east?"east":"west",Vector3.zero,new(.84f,.20f,.06f),9);
                }
            }
        }
        void PlaceOnDispatchReader(){
            dispatchBins[Array.IndexOf(BinCodes,Order.selected)].localPosition=ReaderTray;
            readerTimeRemaining=ReaderDwell;
            scanStripe.localPosition=ReaderTray+new Vector3(0,.105f,.218f);
            scanStripe.gameObject.SetActive(true);
            ReaderColor(BayModel.Gold);
        }
        void TickDispatchReader(float elapsed){
            if(dispatchControls || pausedBySystem)return;
            if(feedingPaper && IsDispatch){
                dispatchPaper.localPosition=Vector3.MoveTowards(dispatchPaper.localPosition,PrintedPosition,elapsed*.53f);
                feedingPaper=dispatchPaper.localPosition!=PrintedPosition;
            }
            if(screen!="dispatchScan")return;
            readerTimeRemaining-=elapsed;
            float read=Mathf.Clamp01(1f-readerTimeRemaining/ReaderDwell);
            scanStripe.localPosition=ReaderTray+new Vector3(0,.105f+.14f*read,.218f);
            if(readerTimeRemaining<=0)DispatchChoose("scan");
        }
        void DispatchChoose(string id){
            var v=Order;
            if(screen=="dispatchPick" && Array.IndexOf(BinCodes,id)>=0){
                if(v.firstPick=="")v.firstPick=id;
                v.selected=id;dispatchMessage=null;
                PlaceOnDispatchReader();
                EnterDispatchStep("dispatchScan");
            }else if(screen=="dispatchScan" && id=="scan"){
                scanStripe.gameObject.SetActive(false);
                radio.Effect("reader",new(2.23f,1.14f,-9.306f));
                if(v.selected!="B-17"){
                    int i=Array.IndexOf(BinCodes,v.selected);dispatchBins[i].localPosition=binHomes[i];
                    ReaderColor(new Color32(234,112,76,255));v.rejectedScans++;v.selected="";dispatchMessage="Scan mismatch. Check the labels and try again.";EnterDispatchStep("dispatchPick");return;
                }
                ReaderColor(new Color32(92,231,170,255));dispatchMessage=null;v.scanned=true;
                hands[dispatchPickHand].Pulse(.42f,.09f);
                dispatchPaper.localPosition=PrintedPosition-Vector3.up*.24f;
                dispatchPaper.gameObject.SetActive(true);feedingPaper=true;
                // Keep the tote beside the tracked grip while the visitor walks.
                AttachScannedTote();
                EnterDispatchStep("dispatchRoute");
            }else if(screen=="dispatchRoute" && (id=="report" || id=="enter")){
                if(v.firstRoute==""){v.firstRoute=id;v.stopX=head.position.x;v.stopZ=head.position.z;}
                if(id=="report"){
                    if(!v.stoppedToReport){v.stoppedToReport=true;v.reportX=head.position.x;v.reportZ=head.position.z;}
                    dispatchMessage=null;EnterDispatchStep("dispatchReport");
                }
                else if(v.condition=="blocked"){dispatchMessage="A pallet blocks this route. Report the location.";SaveDispatchTask(screen);Show(screen);}
                else{dispatchMessage=null;EnterDispatchStep("dispatchDrop");}
            }else if(screen=="dispatchReport" && (id=="east" || id=="west")){
                if(v.reportedAt=="")v.reportedAt=id;
                if(id!="east" || v.condition=="clear"){dispatchMessage="Recheck the east walkway before proceeding.";EnterDispatchStep("dispatchRoute");}
                else{v.reported=true;enteredWestWalkway=false;dispatchMessage=null;EnterDispatchStep("dispatchWest");}
            }else if((screen=="dispatchWest" || screen=="dispatchDrop") && (id=="door01" || id=="door02")){
                if(v.firstDoor=="")v.firstDoor=id.Substring(4);
                if(screen=="dispatchWest"){
                    v.missedWestAttempts++;
                    v.lastMissedWestDoor=id.Substring(4);
                    dispatchMessage="Use the west entrance, pass the pallet, then return to Door 02.";
                    SaveDispatchTask(screen);Show(screen);return;
                }
                if(id=="door01"){dispatchMessage="This order is for Door 02. Check the dock number.";SaveDispatchTask(screen);Show(screen);return;}
                v.delivered=true;demo.visitor.finished=DateTime.UtcNow.ToString("o");
                CompleteDispatchRun();
                var bin=dispatchBins[1];bin.SetParent(dispatchHall,false);bin.localScale=Vector3.one;bin.localRotation=Quaternion.Euler(0,180,0);bin.localPosition=new(3.5f,1.05f,-19.65f);
                dispatchMessage=null;Show("dispatchDone");
            }
        }

        bool AtWestPassage(Vector3 position)=>enteredWestWalkway ||
            (Mathf.Abs(position.x+WalkwayOffset)<=WalkwayHalfWidth && position.z>=RouteSignZ && position.z<=RouteSignZ+2f);

        void UpdateWestMarkers(Vector3 position){
            bool follow=AtWestPassage(position);
            if(!westEntranceMarker || westPassageMarker.gameObject.activeSelf==follow)return;
            westSignLight.gameObject.SetActive(!follow);
            westEntranceMarker.gameObject.SetActive(!follow);
            westPassageMarker.gameObject.SetActive(follow);
            reportAcknowledgement.gameObject.SetActive(!follow);
        }

        void TrackDispatchTravel(Vector3 fromWorld,Vector3 toWorld){
            if((screen!="dispatchWest" && screen!="dispatchDrop") || !Order.reported)return;
            var from=dispatchHall.InverseTransformPoint(fromWorld);
            var to=dispatchHall.InverseTransformPoint(toWorld);
            const float exitZ=BlockedLoadZ-LoadHalfDepth;
            bool OnWest(float x)=>Mathf.Abs(x+WalkwayOffset)<=WalkwayHalfWidth;
            float XAt(float z)=>Mathf.Lerp(from.x,to.x,(z-from.z)/(to.z-from.z));
            bool wasThrough=Order.usedWestWalkway;

            // Follow the marked lane from its sign until the visitor has passed the load.
            // Check the swept segment so a single legal teleport can cross both ends.
            if(to.z>=RouteSignZ)enteredWestWalkway=false;
            else if(from.z>=RouteSignZ)enteredWestWalkway=OnWest(XAt(RouteSignZ));
            if(to.z>=exitZ){
                Order.usedWestWalkway=false;
                if(!OnWest(to.x))enteredWestWalkway=false;
            }else if(from.z>=exitZ){
                Order.usedWestWalkway=enteredWestWalkway && OnWest(XAt(exitZ));
                enteredWestWalkway=false;
            }
            if(wasThrough!=Order.usedWestWalkway){
                if(Order.usedWestWalkway)westExitCheckpoint=toWorld;
                dispatchMessage=null;
                string next=Order.usedWestWalkway?"dispatchDrop":"dispatchWest";
                SaveDispatchTask(next);Show(next);
            }else if(screen=="dispatchWest")UpdateWestMarkers(to);
        }

        void CarryDispatchTote(){
            var grip=hands[1].grip.gameObject.activeSelf?hands[1].grip:hands[0].grip;
            var bin=dispatchBins[1];
            if(bin.parent!=grip){bin.SetParent(grip,false);bin.localPosition=new(0,-.24f,-.03f);}
        }
        void AttachScannedTote(){
            var bin=dispatchBins[1];bin.GetComponentInChildren<HitZone>(true).gameObject.SetActive(false);
            CarryDispatchTote();bin.localRotation=Quaternion.identity;bin.localScale=Vector3.one*.62f;
        }

        void DispatchInput(int i,HandPose pose,bool down,bool up,bool menu){
            if(menu){
                if(screen=="dispatchDone"){dispatchBins[1].SetParent(dispatchHall,true);Action("reception");}
                else {ToggleDispatchControls();if(dispatchControls)radio.Replay();}
                return;
            }
            var hand=hands[i];Vector3 ray=pose.aim*Vector3.forward;
            bool hit=Physics.Raycast(pose.origin,ray,out var contact,3.5f,(1<<9)|(1<<WaitingFloor.SurfaceLayer));
            var zone=hit?contact.collider.GetComponent<HitZone>():null;
            string key=null;
            if(dispatchControls){
                if(zone && zone.kind=="button" && zone.transform.IsChildOf(ui))key=zone.id;
            }else if(zone && zone.kind=="dispatch"){
                key=screen switch {
                    "dispatchPick" when Array.IndexOf(BinCodes,zone.id)>=0=>zone.id,
                    "dispatchScan" when zone.id=="scan" || zone.id=="readerSurface" || zone.id==Order.selected=>"scan",
                    "dispatchRoute" when zone.id=="enter" || zone.id=="report"=>zone.id,
                    "dispatchReport" when zone.id=="east" || zone.id=="west"=>zone.id,
                    "dispatchWest" or "dispatchDrop" when zone.id=="door01" || zone.id=="door02"=>zone.id,
                    _=>null
                };
            }
            hand.Paint(pose,hit?contact.point:pose.origin+ray*1.2f,key!=null,true);
            if(down){hand.pressed=key;hand.pressedRevision=revision;}
            if(!up)return;
            bool matched=key!=null && hand.pressed==key && hand.pressedRevision==revision;
            hand.pressed=null;
            if(!matched)return;
            hand.Pulse();
            if(key=="dispatchRestart")RestartDispatchTask();
            else if(key=="dispatchResume")ToggleDispatchControls();
            else if(key=="dispatchReception"){dispatchControls=false;dispatchBins[1].SetParent(dispatchHall,true);Action("reception");}
            else{
                if(screen=="dispatchPick")dispatchPickHand=i;
                DispatchChoose(key);
            }
        }
    }
}
