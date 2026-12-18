using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        WarehouseCrew inboundCrew,outboundCrew;
        Transform shuttle,shuttleLoad;
        Renderer shuttleBeacon;
        Material beaconOn,beaconOff;
        void BuildStaging(){
            var white=model.Flat(Color.white,true);
            inboundCrew=new WarehouseCrew(workcell,white,6.84f,0,false);
            outboundCrew=new WarehouseCrew(workcell,white,10.69f,6.9f,true);
            var bed=new JoinedBoxes(fixtureCube);
            var edging=new JoinedBoxes(fixtureCube);
            var slats=new JoinedBoxes(fixtureCube);
            foreach(var worker in new[]{inboundCrew,outboundCrew}){
                fixtures.Shadow(worker.Base,new(0,.018f,0),.72f,.58f);
                float centre=worker.Centre;
                bed.Add(new(centre,.789f,-14.212f),new(1.69f,.081f,.421f));
                for(int i=0;i<24;i++)slats.Add(new(centre-.804f+.07f*i,.84f,-14.212f),new(.063f,.023f,.39f));
                foreach(float side in new[]{-1f,1f})
                    edging.Add(new(centre,.803f,-14.212f+side*.213f),new(1.69f,.053f,.024f));
            }
            foreach(float x in new[]{6.84f,9.24f,10.69f,13.09f}){
                bed.Add(new(x,.041f,-14.34f),new(.535f,.082f,.524f));
                edging.Add(new(x,.784f,-14.615f),new(.69f,.024f,.016f));
                fixtures.Shadow(workcell,new(x,.015f,-14.34f),.92f,.86f);
                HallBox("Transfer table",new(x,.809f,-14.31f),new(.71f,.085f,.60f),Steel,true,workcell);
                HallBox("Pedestal",new(x,.386f,-14.34f),new(.37f,.771f,.36f),FrameSteel,true,workcell);
            }
            FixtureMesh(WorkPart("Transfer frame",Vector3.zero),bed.Finish("Transfer frame"),model.Flat(Graphite,true));
            FixtureMesh(WorkPart("Transfer edging",Vector3.zero),edging.Finish("Transfer edging"),model.Flat(Amber,true));
            FixtureMesh(WorkPart("Return slats",Vector3.zero),slats.Finish("Return slats"),model.Flat(Aluminium,true));
            // End rails isolate the staging line without closing the perimeter aisle.
            foreach(float x in new[]{5.87f,14.16f}){
                foreach(float z in new[]{-13.2f,-14.72f,-16f,-18f})
                    HallBox("Staging post",new(x,.545f,z),new(.095f,1.09f,.095f),Amber,true,workcell);
                foreach(float y in new[]{.46f,.99f})
                    HallBox("Staging end rail",new(x,y,-15.6f),new(.08f,.1f,4.88f),Amber,true,workcell);
            }
            foreach(float z in new[]{-15.89f,-18.02f}){
                for(int i=0;i<5;i++)
                    HallBox("Rail post",new(5.87f+i*2.0725f,.535f,z),new(.089f,1.07f,.089f),Amber,true,workcell);
                foreach(float y in new[]{.44f,.98f})
                    HallBox("Staging rail",new(10.013f,y,z),new(8.28f,.1f,.085f),Amber,true,workcell);
                HallBox("Line edge",new(10,.014f,z),new(8.3f,.018f,.14f),Amber,false,workcell);
            }
            HallBox("Shuttle guide",new(10,.012f,-17),new(8.28f,.016f,.078f),BayModel.Ink,false,workcell);
            foreach(float x in new[]{7,13}){
                HallBox("Transfer dock",new(x,.23f,-17),new(1.27f,.46f,1.18f),Steel,true,workcell);
                HallBox("Dock lip",new(x,.471f,-17),new(1.32f,.02f,1.22f),Amber,false,workcell);
            }
            shuttle=WorkPart("Pallet shuttle",Vector3.zero);
            HallBox("Chassis",new(0,.192f,0),new(1.27f,.264f,.87f),Amber,false,shuttle);
            HallBox("Bumper",new(0,.114f,0),new(1.35f,.107f,.91f),BayModel.Ink,false,shuttle);
            HallBox("Deck",new(0,.38f,0),new(1.24f,.114f,.94f),Steel,false,shuttle);
            shuttleBeacon=HallBox("Motion indicator",new(0,.236f,-.444f),new(.62f,.069f,.02f),Amber,false,shuttle).GetComponent<Renderer>();
            beaconOn=model.Flat(BayModel.Gold);beaconOff=model.Flat(BayModel.Ink);
            shuttleLoad=WorkPart("Pallet transfer",Vector3.zero);
            DispatchPallet("Fleet pallet",new(0,.08f,0),new(1.18f,.16f,.95f),shuttleLoad);
            foreach(float x in new[]{-.281f,.281f}){
                HallBox("Packed stock",new(x,.55f,0),new(.54f,.78f,.88f),Color.white,false,shuttleLoad,"carton");
                HallBox("Band",new(x,.55f,0),new(.043f,.79f,.894f),BayModel.Slate,false,shuttleLoad);
            }
            fixtures.Shadow(shuttle,new(0,.028f,0),1.64f,1.21f);
            for(int i=0;i<3;i++){
                float x=7.6f+2.74f*i;
                Equipment.Install(workcell,white,"Reserve",new(x,0,-20.37f),new(.884f,1.48f,.84f));
                HallBox("Stock sign brace",new(x,3.12f,-19.91f),new(.947f,.216f,.216f),Steel,false,workcell);
                HallSign("RESERVE   /   R0"+(i+1),new(x,3.12f,-19.79f),1.06f,.269f,colour:StockSign);
            }
            var boundary=WorkPart("Rack bounds",new(10.34f,2.24f,-20.37f));
            boundary.gameObject.layer=WaitingFloor.SurfaceLayer;
            boundary.gameObject.AddComponent<BoxCollider>().size=new(8.24f,4.5f,1.04f);
        }
#if UNITY_EDITOR
        public void PreviewCrew(float seconds,float delta){
            StageAt(seconds);
            packing.Tick(delta);
        }
#endif
        void StageAt(float seconds){
            if(touring)return;
            if(Covering){
                baker.Pose(line.incoming,true,line.BakerIdle,seconds,line.incoming>=6||line.WaitingForTray);
                porter.Pose(line.outgoing,true,line.outgoing==0,seconds,!line.carryingOut);
                return;
            }else if(OnShift&&shift.Scheduled){
                inboundCrew.Pose(shift.inboundWork,true,shift.inboundWork>=shift.inboundJobs*12,seconds);
                outboundCrew.Pose(shift.outboundWork,true,shift.outboundWork>=shift.outboundJobs*12,seconds);
            }else{
                inboundCrew.Pose(seconds);outboundCrew.Pose(seconds);
            }
            float t=seconds%16;
            bool back=t>=8;
            t%=8;
            float a=back?11.68f:8.32f,b=back?8.32f:11.68f;
            float progress=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.7f,6.3f,t));
            float x=Mathf.Lerp(a,b,progress);
            shuttle.localPosition=new(x,0,-17);
            float transfer=Mathf.SmoothStep(1,0,Mathf.InverseLerp(0,1.5f,t))-Mathf.SmoothStep(0,1,Mathf.InverseLerp(6.5f,8,t));
            shuttleLoad.localPosition=new(x+(back?1:-1)*1.32f*transfer,.481f,-17);
            shuttleBeacon.sharedMaterial=(progress>0 && progress<1 && t%1<.5f)?beaconOn:beaconOff;
        }
    }
}
