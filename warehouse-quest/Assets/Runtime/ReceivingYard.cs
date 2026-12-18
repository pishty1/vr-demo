using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        Renderer yardWall,truckPaint;
        Transform yard,truck,manifestButtons;
        TextMesh bayBoard,truckId,leftDocket,rightDocket,dispatchClock;
        int lastBoard=-1,lastLoad=-1;
        void SetYard(bool visible){
            // The original solid wall still bounds locomotion and rays during a delivery.
            yardWall.enabled=false;
            if(!visible){
                truck.gameObject.SetActive(false);
                manifestButtons.gameObject.SetActive(false);
                SetWorkText(bayBoard,"Bay available",2.32f,.099f);
                SetWorkText(dispatchClock,Working?"ORDER    /    "+shift.Order.number:"BAY 03    /    RECEIVING",3.22f,.125f);
            }
        }
        void BuildYard(){
            yard=WorkPart("Receiving yard",new(20.94f,0,-10.55f));
            yard.localRotation=Quaternion.Euler(0,-90,0);
            Transform Part(string name,Vector3 at,Vector3 size,Color c,Transform parent=null)=>
                HallBox(name,at,size,c,false,parent??yard);
            void Wall(Vector3 at,Vector3 size)=>HallBox("Bay surround",at,size,Color.white,false,yard,"cladding");
            Wall(new(-5.99f,2.8f,-.09f),new(9.16f,5.6f,.16f));
            Wall(new(2.5f,2.8f,-.09f),new(2.18f,5.6f,.16f));
            Wall(new(0,4.82f,-.09f),new(2.83f,1.57f,.16f));
            Wall(new(0,.41f,-.09f),new(2.83f,.82f,.16f));
            foreach(int side in new[]{-1,1}){
                Part("Bay jamb",new(side*1.37f,2.31f,.03f),new(.1f,3.5f,.16f),Amber);
                for(int i=0;i<7;i++)Part("Jamb stripe",new(side*1.37f,.88f+i*.45f,.116f),new(.1f,.2f,.02f),BayModel.Ink);
            }
            Part("Receiving sill",new(0,.78f,.12f),new(2.8f,.23f,.26f),Steel);
            SignColour(Part("Bay fascia",new(0,3.8f,.09f),new(2.83f,.52f,.19f),InboundSign),InboundSign);
            WorkText(yard,"GOODS IN    /    BAY 03",new(0,3.8f,.197f),.2f,2.52f,BayModel.Ivory);
            Part("Manifest desk",new(0,.65f,.29f),new(2.48f,1.3f,.36f),Graphite);
            HallBox("Desk barrier",new(0,.65f,.29f),new(2.46f,1.28f,.35f),Steel,true,yard);
            bayBoard=WorkText(yard,"Arrivals",new(0,1.16f,.49f),.099f,2.32f,BayModel.Gold);
            manifestButtons=WorkPart("Delivery choices",new(0,.87f,.51f),yard);
            TextMesh DocketKey(bool left){
                var key=WorkKey(left?"leftLoad":"rightLoad","IN-001",new(left?.56f:-.56f,0,0),1.03f,InboundSign,manifestButtons);
                return key.GetComponentInChildren<TextMesh>();
            }
            leftDocket=DocketKey(true);rightDocket=DocketKey(false);
            var clock=WorkPart("Shift clock",new(10.25f,2.64f,-13.47f));
            foreach(float x in new[]{8.66f,11.84f})
                HallBox("Display mount",new(x,2.68f,-13.51f),new(.074f,.76f,.074f),Steel,false,workcell);
            progressBand=HallBox("Progress board",new(10.25f,3.04f,-13.47f),new(3.4f,.38f,.09f),StockSign,false,workcell).GetComponent<Renderer>();
            missionProgress=WorkText(workcell,"STOCK CONTROL",new(10.25f,3.04f,-13.414f),.123f,3.24f,BayModel.Ivory);
            Part("Clock housing",Vector3.zero,new(3.4f,.39f,.09f),Graphite,clock);
            dispatchClock=WorkText(clock,"06:00",new(0,0,.056f),.125f,3.22f,BayModel.Gold);

            Part("Yard sky",new(0,10,-42),new(120,48,.3f),Steel).GetComponent<Renderer>().sharedMaterial=model.Flat(new Color32(155,202,226,255));
            Part("Apron",new(0,-.12f,-20),new(90,.21f,42),Steel).GetComponent<Renderer>().sharedMaterial=model.Finish("concrete",Color.white);
            for(int i=-4;i<=4;i++){
                float h=4+(i*i+1)%5;
                Part("Depot",new(8*i,h*.5f,-32),new(7.95f,h,4),i%2==0?Steel:FrameSteel);
                var strip=Part("Depot windows",new(8*i,h-.82f,-29.95f),new(6.97f,.44f,.09f),Amber);
                strip.GetComponent<Renderer>().sharedMaterial=model.Flat(BayModel.Gold);
                Part("Bay lane",new(1.85f+i*3.7f,0,-14),new(.12f,.014f,28),Amber);
            }
            foreach(int x in new[]{-4,4}){
                Part("Light mast",new(x,2.9f,-14),new(.1f,5.8f,.1f),Steel);
                Part("Apron lamp",new(x,5.8f,-14),new(1.1f,.2f,.46f),Amber).GetComponent<Renderer>().sharedMaterial=model.Flat(BayModel.Ivory);
            }
            truck=WorkPart("Inbound lorry",Vector3.zero,yard);
            void Body(Vector3 at,Vector3 size,Color c)=>Part("Lorry",at,size,c,truck);
            Body(new(0,.78f,-4.1f),new(2.31f,.46f,8.25f),BayModel.Ink);
            Body(new(0,2.29f,-3.02f),new(2.49f,2.61f,6.02f),BayModel.Ivory);
            Body(new(0,1.75f,-7.23f),new(2.33f,2.08f,2.34f),Amber);
            Body(new(0,2.46f,-7.67f),new(2.36f,.82f,1.51f),BayModel.Ink);
            truckPaint=Part("Rear doors",new(0,2.27f,.025f),new(2.33f,2.46f,.066f),Steel,truck).GetComponent<Renderer>();
            Body(new(0,2.27f,.067f),new(.036f,2.46f,.026f),BayModel.Ink);
            foreach(int side in new[]{-1,1}){
                foreach(float z in new[]{-1.1f,-2.16f,-7.2f}){
                    var wheel=model.Shape(PrimitiveType.Cylinder,"Tyre",truck,new(1.08f*side,.46f,z),new(.92f,.14f,.92f),BayModel.Ink,true);
                    wheel.transform.localRotation=Quaternion.Euler(0,0,90);
                }
                Body(new(.79f*side,2.28f,.09f),new(.05f,2.42f,.052f),BayModel.Ivory);
                Body(new(.73f*side,1.73f,.13f),new(.26f,.053f,.07f),BayModel.Ink);
                for(int i=0;i<4;i++)Body(new(1.09f*side,1.28f+i*.66f,.08f),new(.2f,.082f,.06f),Steel);
                Body(new(.96f*side,.84f,.076f),new(.36f,.13f,.03f),Color.red);
                Body(new(.59f*side,1.14f,.08f),new(1.1f,.066f,.03f),Amber);
            }
            var hardware=new JoinedBoxes(fixtureCube);
            var inset=new JoinedBoxes(fixtureCube);
            foreach(int side in new[]{-1,1}){
                hardware.Add(new(1.178f*side,2.26f,.078f),new(.051f,2.53f,.05f));
                foreach(float h in new[]{1.28f,1.94f,2.60f,3.26f}){
                    hardware.Add(new(1.177f*side,h,.118f),new(.044f,.131f,.038f));
                    hardware.Add(new(.79f*side,h,.12f),new(.107f,.068f,.034f));
                    inset.Add(new(1.045f*side,h,.115f),new(.024f,.024f,.009f));
                }
                hardware.Add(new(.79f*side,1.73f,.152f),new(.127f,.147f,.041f));
                inset.Add(new(.691f*side,1.73f,.184f),new(.241f,.034f,.026f));
                inset.Add(new(.598f*side,1.73f,.173f),new(.03f,.086f,.024f));
            }
            foreach(float h in new[]{1.035f,3.52f})hardware.Add(new(0,h,.08f),new(2.38f,.06f,.061f));
            FixtureMesh(WorkPart("Door fittings",Vector3.zero,truck),hardware.Finish("Door fittings"),model.Flat(Aluminium,true));
            FixtureMesh(WorkPart("Locking handles",Vector3.zero,truck),inset.Finish("Locking handles"),model.Flat(Graphite,true));
            Body(new(0,2.48f,.124f),new(1.3f,.46f,.06f),BayModel.Ink);
            truckId=WorkText(truck,"IN-000",new(0,2.48f,.163f),.256f,1.2f,BayModel.Ivory);
        }
        string LoadChoice(bool left)=>left==shift.ManifestLeft?shift.Docket(shift.index):shift.OtherDocket;
        void RefreshYard(bool force){
            if(!shift.Scheduled)return;
            float t=shift.seconds;
            bool leaving=shift.unloaded>0&&t-shift.departedAt<6;
            int load=shift.unloaded-(leaving?1:0);
            float progress=leaving?1-(t-shift.departedAt)/6:1-(shift.ArrivalTime-t)/6;
            bool visible=load<shift.orders.Count&&progress>=0;
            if(truck.gameObject.activeSelf!=visible)truck.gameObject.SetActive(visible);
            if(visible)truck.localPosition=new(0,0,Mathf.SmoothStep(-20,-.52f,progress));
            if(!force&&lastBoard==(int)t&&lastLoad==load&&manifestButtons.gameObject.activeSelf==(shift.AtBay&&shift.duty==Duty.Unload))return;
            lastBoard=(int)t;lastLoad=load;
            if(visible){
                SetWorkText(truckId,shift.Docket(load),1.2f,.256f);
                truckPaint.sharedMaterial=model.Flat(load%2==0?new Color32(39,107,128,255):new Color32(157,66,38,255),true);
            }
            bool choose=shift.AtBay&&shift.duty==Duty.Unload;
            manifestButtons.gameObject.SetActive(choose);
            if(choose){
                SetWorkText(leftDocket,LoadChoice(true),.93f,.107f);
                SetWorkText(rightDocket,LoadChoice(false),.93f,.107f);
            }
            string line=shift.ClockTime+"   /   "+shift.BayStatus;
            SetWorkText(dispatchClock,line,3.22f,.125f);
            if(choose)line=shift.feedback.StartsWith("Check the ID")?shift.feedback:"Match the ID   /   "+shift.LoadCount(load)+" cartons";
            SetWorkText(bayBoard,line,2.32f,.099f);
        }
    }
}
