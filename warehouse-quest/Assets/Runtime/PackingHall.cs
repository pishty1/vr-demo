using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        Transform ovenTray;
        readonly Renderer[] trayBands=new Renderer[4];
        void TrayBand(Transform parent,int index,float width,float depth){
            trayBands[index]=Detail("Batch strip",new(0,.016f,depth),new(width,.062f,.026f),Brass,parent).GetComponent<Renderer>();
        }
        Transform trayLift,stampHead,railCase,coolingBatch;
        void BuildPackingHall(){
            var steel=new JoinedBoxes(fixtureCube);
            var frame=new JoinedBoxes(fixtureCube);
            var brass=new JoinedBoxes(fixtureCube);
            var cream=new JoinedBoxes(fixtureCube);
            var glass=new JoinedBoxes(fixtureCube);
            var lamps=new JoinedBoxes(fixtureCube);
            var oak=new JoinedBoxes(fixtureCube);
            var red=new JoinedBoxes(fixtureCube);
            Transform Block(string name,Vector3 pos,Vector3 size,string finish)=>
                HallBox(name,pos,size,Color.white,true,coverBench,finish);
            // 30 x 20 m footprint. Only the floor in front of the packing line is walkable.
            Block("Mill floor",new(10,-.076f,-17.5f),new(30,.15f,20),"concrete");
            Block("North brick",new(10,4.6f,-27.5f),new(30,9.2f,.16f),"mill-brick");
            Block("South brick",new(10,4.6f,-7.50f),new(30,9.2f,.16f),"mill-brick");
            foreach(float x in new[]{-5,25})Block("Mill gable",new(x,4.6f,-17.5f),new(.16f,9.2f,20),"mill-brick");
            steel.Add(new(10,9.22f,-17.5f),new(30,.20f,20));
            for(int side=-1;side<=1;side+=2){
                float z=-17.5f+side*9.86f;
                frame.Add(new(10,.74f,z),new(30,1.48f,.12f));
                cream.Add(new(10,1.49f,z),new(30,.07f,.16f));
                for(int i=0;i<9;i++){
                    float x=-3.2f+i*3.30f;
                    glass.Add(new(x,5.36f,z),new(2.68f,5.68f,.09f));
                    for(int u=-2;u<=2;u++)
                        steel.Add(new(x+u*.668f,5.36f,z-side*.061f),new(.049f,5.71f,.059f));
                    for(int v=-4;v<=4;v++)
                        steel.Add(new(x,5.36f+v*.71f,z-side*.061f),new(2.71f,.05f,.06f));
                    cream.Add(new(x,2.49f,z),new(2.92f,.126f,.31f));
                }
            }
            for(int i=0;i<5;i++){
                float z=-9.2f-4.23f*i;
                steel.Add(new(10,7.81f,z),new(30,.15f,.2f));
                for(int j=0;j<10;j++){
                    float x=-5+j*3;
                    steel.Beam(new(x,7.81f,z),new(x+1.5f,9.13f,z),.078f);
                    steel.Beam(new(x+1.5f,9.13f,z),new(x+3,7.81f,z),.078f);
                }
                foreach(float x in new[]{1.5f,7.2f,12.8f,18.5f}){
                    steel.Add(new(x,6.97f,z),new(.033f,1.67f,.033f));
                    frame.Add(new(x,6.10f,z),new(.48f,.24f,.48f));
                    frame.Add(new(x,5.97f,z),new(.87f,.085f,.87f));
                    lamps.Add(new(x,5.92f,z),new(.67f,.05f,.67f));
                }
            }
            // Second-level cooling galleries overlook the open loading court.
            foreach(int side in new[]{-1,1}){
                float cx=10+side*10.05f,edge=10+side*5.22f;
                oak.Add(new(cx,4.09f,-19.5f),new(9.85f,.21f,14.1f));
                frame.Add(new(cx,3.90f,-12.49f),new(9.95f,.39f,.22f));
                frame.Add(new(edge,3.90f,-19.5f),new(.24f,.39f,14.1f));
                for(int k=0;k<=10;k++){
                    if(side<0 || k!=6)steel.Add(new(edge,4.745f,-12.5f-k*1.4f),new(.062f,1.1f,.065f));
                    if(k<=7 && (side>0 || k!=1))steel.Add(new(edge+side*k*1.36f,4.745f,-12.5f),new(.062f,1.1f,.062f));
                }
                foreach(float y in new[]{4.62f,5.29f}){
                    if(side>0)brass.Add(new(cx,y,-12.50f),new(9.75f,.066f,.073f));
                    else brass.Add(new(-.96f,y,-12.50f),new(7.88f,.066f,.073f));
                    if(side<0)brass.Add(new(edge,y,-19.49f),new(.075f,.069f,14.08f));
                    else{
                        brass.Add(new(edge,y,-16.06f),new(.075f,.069f,7.22f));
                        brass.Add(new(edge,y,-23.73f),new(.075f,.069f,5.61f));
                    }
                }
                for(int k=0;k<4;k++){
                    float z=k==1?-18.58f:-12.55f-k*4.58f;
                    frame.Add(new(edge,1.95f,z),new(.27f,3.90f,.27f));
                    frame.Add(new(edge,.32f,z),new(.48f,.64f,.49f));
                    frame.Beam(new(edge,2.94f,z),new(edge+side,3.92f,z),.123f);
                    brass.Add(new(edge,.69f,z),new(.34f,.087f,.34f));
                }
                for(int k=0;k<6;k++){
                    float x=cx+side*(k-2)*1.40f;
                    for(int j=0;j<3;j++){
                        float z=-14.1f-j*3.52f;
                        float h=(k+j)%3==0?1.58f:.79f;
                        oak.Add(new(x,4.196f+h*.5f,z),new(1.21f,h,1.08f));
                        steel.Add(new(x,4.196f+h*.5f,z),new(.066f,h+.01f,1.095f));
                    }
                }
                // End balustrades leave the packing aisle open along its length.
                float end=10+side*9.35f;
                HallBox("Walkway end",new(end,.62f,-10.15f),new(.136f,1.24f,5.35f),Enamel,true,coverBench);
                brass.Add(new(end,1.26f,-10.15f),new(.17f,.06f,5.35f));
                HallBox("Process barrier",new(10+side*6.85f,.52f,-13.08f),new(5.5f,1.04f,.22f),Enamel,true,coverBench);
                brass.Add(new(10+side*6.85f,1.07f,-13.08f),new(5.5f,.064f,.26f));
                for(int i=0;i<3;i++){
                    float x=10+side*(5.66f+i*1.44f);
                    cream.Add(new(x,.56f,-12.956f),new(1.33f,.74f,.031f));
                    frame.Add(new(x,.56f,-12.925f),new(1.25f,.658f,.04f));
                }
            }
            // Painted aisle boundaries and work-bay numbers.
            foreach(float z in new[]{-8.52f,-12.18f})cream.Add(new(10,.004f,z),new(18.48f,.008f,.068f));
            for(int n=0;n<3;n++){
                float x=5.32f+4.68f*n;
                foreach(float sign in new[]{-1f,1f})cream.Add(new(x+sign*1.86f,.004f,-12.38f),new(.062f,.008f,.46f));
            }
            // Public side of the sorting bench and its two hand-off tables.
            Block("Oak counter",new(CentreX,.948f,-13.204f),new(8.42f,.094f,.96f),"mill-oak");
            HallBox("Counter body",new(CentreX,.45f,-13.23f),new(8.39f,.90f,.91f),Enamel,true,coverBench);
            Detail("Control plate",new(CentreX,.689f,-12.742f),new(3.105f,.628f,.10f),new Color32(28,55,49,255));
            brass.Add(new(CentreX,.989f,-12.72f),new(8.45f,.035f,.043f));
            for(int i=0;i<7;i++){
                float x=CentreX+(i-3)*1.17f;
                frame.Add(new(x,.38f,-12.76f),new(1.06f,.655f,.065f));
                brass.Add(new(x,.64f,-12.72f),new(.163f,.03f,.042f));
            }
            foreach(int side in new[]{-1,1}){
                foreach(float dx in new[]{-1.05f,1.05f})
                    steel.Add(new(CentreX+side*3.48f+dx,5.29f,-14.25f),new(.035f,5.02f,.035f));
                frame.Add(new(CentreX+side*1.63f,1.88f,-13.47f),new(.08f,1.8f,.079f));
                brass.Add(new(CentreX+side*1.63f,1.039f,-13.47f),new(.14f,.088f,.135f));
                float x=CentreX+side*2.33f;
                steel.Add(new(x,.792f,-14.35f),new(3.22f,.116f,.69f));
                foreach(float dx in new[]{-1.36f,1.36f})frame.Add(new(x+dx,.377f,-14.35f),new(.2f,.754f,.38f));
                for(int i=0;i<32;i++)brass.Add(new(x+(i-15.5f)*.099f,.839f,-14.35f),new(.072f,.025f,.63f));
                steel.Add(new(x+side*.8f,.76f,-13.86f),new(.58f,.17f,.56f));
            }
            oak.Add(new(7.68f,1.019f,-13.03f),new(.88f,.048f,.488f));
            foreach(float dx in new[]{-.422f,.422f})oak.Add(new(7.68f+dx,1.13f,-13.03f),new(.036f,.222f,.47f));
            foreach(float dz in new[]{-.226f,.226f})oak.Add(new(7.68f,1.08f,-13.03f+dz),new(.876f,.087f,.037f));
            // Belt one: dough cutter, travelling oven and tray lift.
            void Belt(float x,float z,float length){
                steel.Add(new(x,.87f,z),new(length,.18f,1.1f));
                for(float p=-length/2+.24f;p<length/2;p+=1.52f)
                    frame.Add(new(x+p,.41f,z),new(.13f,.82f,.81f));
                brass.Add(new(x,.91f,z+.56f),new(length,.054f,.065f));
            }
            Belt(1.92f,-17.4f,11.2f);
            frame.Add(new(-2.75f,1.34f,-17.4f),new(1.7f,2.68f,1.65f));
            foreach(float dx in new[]{-.76f,.76f})steel.Add(new(-.92f+dx,1.68f,-17.93f),new(.13f,1.53f,.12f));
            frame.Add(new(-.92f,2.42f,-17.4f),new(1.75f,.23f,1.32f));
            stampHead=WorkPart("Biscuit cutter",Vector3.zero,coverBench);
            Detail("Stamp plate",Vector3.zero,new(.96f,.18f,.96f),Brass,stampHead);
            Detail("Stamp shaft",new(0,.55f,0),new(.13f,1.1f,.13f),Iron,stampHead);
            Block("Travelling oven",new(2.52f,1.15f,-17.4f),new(3.92f,2.30f,1.75f),"mill-brick");
            steel.Add(new(2.52f,2.34f,-17.4f),new(4,.136f,1.82f));
            steel.Add(new(2.52f,3.17f,-17.4f),new(.48f,1.66f,.48f));
            for(int i=0;i<3;i++){
                steel.Add(new(1.28f+i*1.24f,1.24f,-16.5f),new(1.05f,.82f,.143f));
                lamps.Add(new(1.28f+i*1.24f,1.35f,-16.41f),new(.62f,.093f,.052f));
            }
            ovenTray=WorkPart("Oven tray",Vector3.zero,coverBench);
            var roundsOnTray=new JoinedBoxes(fixtureCube);
            for(int u=-2;u<=2;u++)for(int v=-2;v<=2;v++)roundsOnTray.Add(new(u*.182f,.052f,v*.17f),new(.15f,.05f,.141f));
            MillMesh("Oven batch",roundsOnTray,Gold,ovenTray);
            Detail("Black iron tray",Vector3.zero,new(1,.05f,.91f),Iron,ovenTray);
            TrayBand(ovenTray,0,.98f,.456f);
            foreach(float x in new[]{6.29f,7.51f})frame.Add(new(x,2.71f,-17.92f),new(.107f,5.42f,.136f));
            steel.Add(new(6.90f,5.38f,-17.92f),new(1.42f,.14f,.17f));
            steel.Add(new(5.40f,4.268f,-17.4f),new(1.72f,.12f,1.18f));
            frame.Add(new(3.70f,4.74f,-17.4f),new(1.72f,1.10f,1.28f));
            foreach(float x in new[]{12.69f,22.26f}){
                steel.Add(new(x,1.27f,-16.54f),new(1.36f,.78f,.06f));
                foreach(float y in new[]{.99f,1.17f,1.35f,1.53f})brass.Add(new(x,y,-16.49f),new(1.1f,.036f,.07f));
            }
            trayLift=WorkPart("Tray elevator",Vector3.zero,coverBench);
            Detail("Lift deck",Vector3.zero,new(1.16f,.106f,1.05f),Iron,trayLift);
            coolingBatch=WorkPart("Cooling batch",Vector3.zero,coverBench);
            Detail("Cooling tray",new(0,.081f,0),new(1,.05f,.91f),Iron,coolingBatch);
            var liftRounds=WorkPart("Baked rounds",new(0,.081f,0),coolingBatch);
            FixtureMesh(liftRounds,ovenTray.Find("Oven batch").GetComponent<MeshFilter>().sharedMesh,model.Flat(Gold,true));
            TrayBand(liftRounds,1,.98f,.456f);
            // Belt three and the siding behind the packing room.
            Belt(17.6f,-17.4f,10.8f);
            {
                var t=railCase=WorkPart("Consignment",Vector3.zero,coverBench);
                HallBox("Tea chest",Vector3.zero,new(.88f,.56f,.60f),Color.white,false,t,"mill-oak");
                foreach(float x in new[]{-.313f,.313f})Detail("Strapping",new(x,0,0),new(.026f,.58f,.62f),Iron,t);
                WorkText(t,"MILLBROOK",new(0,0,.308f),.09f,.53f,Ivory);
            }
            foreach(float x in new[]{12.69f,22.26f})frame.Add(new(x,1.04f,-17.40f),new(1.58f,2.08f,1.69f));
            foreach(float z in new[]{-24.82f,-23.32f})steel.Add(new(10,.15f,z),new(30,.15f,.13f));
            for(int w=0;w<3;w++){
                float x=10+(w-1)*8.1f;
                for(int j=0;j<10;j++){
                    float y=1.186f+j*.209f;
                    if(w!=2)red.Add(new(x,y,-24),new(7.64f,.20f,2.62f));
                    else foreach(float side in new[]{-1f,1f})red.Add(new(x+side*2.59f,y,-24),new(2.46f,.20f,2.62f));
                }
                if(w==2)steel.Add(new(x,2.1f,-25.25f),new(2.76f,2.18f,.096f));
                steel.Add(new(x,1.018f,-24),new(7.78f,.26f,2.67f));
                steel.Add(new(x,3.253f,-24),new(7.92f,.18f,2.81f));
                foreach(float dx in new[]{-3.72f,-1.37f,1.37f,3.72f})steel.Add(new(x+dx,2.1f,-22.665f),new(.10f,2.15f,.123f));
                foreach(float dx in new[]{-2.55f,2.55f}){
                    var wheel=model.Shape(PrimitiveType.Cylinder,"Wagon wheel",coverBench,new(x+dx,.672f,-23.30f),new(.974f,.084f,.974f),Iron,true);
                    wheel.transform.localRotation=Quaternion.Euler(90,0,0);
                    steel.Beam(new(x+dx-.93f,1.2f,-22.62f),new(x+dx+.93f,3.11f,-22.62f),.083f);
                }
                if(w==2)continue;
                WorkText(coverBench,"M   B   W",new(x,2.27f,-22.584f),.462f,2.22f,Ivory);
                WorkText(coverBench,"BISCUIT   TRAFFIC",new(x,1.75f,-22.584f),.153f,2.22f,Ivory);
            }
            MillMesh("Ironwork",steel,new Color32(70,80,70,255));
            MillMesh("Painted frames",frame,Enamel);
            MillMesh("Railings",brass,Brass);
            MillMesh("Sills",cream,Ivory);
            MillMesh("Factory windows",glass,new Color32(199,223,218,255),lit:false);
            MillMesh("Pendant glow",lamps,new Color32(255,227,155,255),lit:false);
            MillMesh("Warehouse joinery",oak,new Color32(175,120,70,255));
            MillMesh("Wagon planks",red,Berry);
        }

        void TickWorks(){
            var b=line.bakery;
            float cycle=b.oven;
            float progress=cycle/Bakehouse.OvenTime;
            float press=Travel(.12f,.163f,progress)-Travel(.19f,.24f,progress);
            stampHead.localPosition=new(-.92f,1.825f-.657f*press,-17.4f);
            if(ovenTray.gameObject.activeSelf!=(b.ovenLot!=0))ovenTray.gameObject.SetActive(b.ovenLot!=0);
            ovenTray.localPosition=new(Mathf.Lerp(-2.58f,6.90f,progress),.988f,-17.4f);
            float lift=b.lift;
            trayLift.localPosition=new(6.9f,Mathf.Lerp(.907f,4.29f,Travel(0,5,lift)-Travel(8,12,lift)),-17.40f);
            coolingBatch.localPosition=new(Mathf.Lerp(6.9f,3.72f,Travel(5,8,lift)),
                lift<5?trayLift.localPosition.y:4.29f,-17.4f);
            bool carrying=b.Raising && lift<8;
            if(coolingBatch.gameObject.activeSelf!=carrying)coolingBatch.gameObject.SetActive(carrying);
        }
        static float Travel(float start,float end,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
    }
}
