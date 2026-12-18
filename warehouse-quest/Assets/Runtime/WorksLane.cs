using UnityEngine;
using System.Collections.Generic;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        // One vertex-coloured mesh per moving assembly, shared by all its instances.
        Mesh Assembly(string name,params (Color32 tint,Vector3 at,Vector3 size)[] blocks){
            var pieces=new CombineInstance[blocks.Length];
            var colors=new Color32[blocks.Length*fixtureCube.vertexCount];
            for(int i=0;i<blocks.Length;i++){
                var b=blocks[i];
                pieces[i]=new CombineInstance{mesh=fixtureCube,transform=Matrix4x4.TRS(b.at,Quaternion.identity,b.size)};
                for(int j=0;j<fixtureCube.vertexCount;j++)colors[i*fixtureCube.vertexCount+j]=b.tint;
            }
            var mesh=new Mesh{name=name};mesh.CombineMeshes(pieces);mesh.colors32=colors;mesh.UploadMeshData(true);
            millMeshes.Add(mesh);return mesh;
        }
        Transform Moving(Mesh mesh,Transform parent,Vector3 pos){
            var t=WorkPart(mesh.name,pos,parent);
            FixtureMesh(t,mesh,model.Flat(Color.white,true));return t;
        }
        Mesh emptyPan,crateModel,closedTin,handTruck;

        void BuildProps(){
            {
                var pieces=new List<(Color32,Vector3,Vector3)>{(Iron,new(0,.036f,0),new(1.13f,.072f,.84f)),(Brass,new(0,.069f,.404f),new(1.13f,.05f,.038f))};
                emptyPan=Assembly("Return pan",pieces.ToArray());
                ProductModels();
                crateModel=Assembly("Rail case",(Chestnut,new(0,.36f,0),new(.93f,.72f,.82f)),(Ivory,new(0,.4f,.413f),new(.42f,.24f,.018f)),(Brass,new(-.32f,.36f,0),new(.05f,.74f,.84f)),(Brass,new(.32f,.36f,0),new(.05f,.74f,.84f)));
                closedTin=Assembly("Sealed tins",(Berry,new(0,.16f,0),new(.85f,.32f,.65f)),(Gold,new(0,.326f,0),new(.87f,.041f,.68f)),(Ivory,new(0,.18f,.332f),new(.49f,.12f,.014f)));
                handTruck=Assembly("Works trolley",(Enamel,new(0,.27f,0),new(.9f,.12f,.69f)),(Iron,new(0,.113f,0),new(.64f,.226f,.6f)),(Brass,new(-.435f,.629f,0),new(.05f,.77f,.66f)));
            }
        }
        static readonly Color32 Cacao=new(96,49,34,255),SlateBlue=new(44,77,108,255),Mint=new(88,143,130,255);
        readonly List<Transform> rotors=new(),fans=new(),pistons=new(),forks=new();
        readonly List<TextMesh> readings=new();
        readonly List<Vector3> posts=new();
        readonly List<Transform> streams=new(),trolleys=new();
        int peopleOnCarts;
        float refresh;
        Transform Drum(string name,Vector3 pos,float diameter,float height,Color c){
            return model.Shape(PrimitiveType.Cylinder,name,works,pos,new(diameter,height/2,diameter),c,true).transform;
        }
        void Employee(float x,float y,float z,bool green=false){
            staff.Add(new WarehouseCrew(works,model.Flat(Color.white,true),0,staff.Count*.58f,green,bakery:true));
            posts.Add(new(x,y,z));
        }
        void DepartmentPlate(string title,float x,float y,float z,float w,Color32 paint){
            Plate(title,x,y+3.28f,z,w,paint);
            Fit(Iron,x,y+2.72f,z,w,.5f,.09f);
            readings.Add(WorkText(works," ",new(x,y+2.72f,z+.055f),.175f,w-.3f,Ivory));
        }
        void Guard(float x,float end,float y,float z,float front,float back){
            Barrier("Production floor",new((x+end)/2,y+1,z+(front-back)/2),new(end-x,2,front+back));
            Rail(x,y,z+front,end,z+front,false);Rail(x,y,z-back,end,z-back,false);
            Rail(x,y,z-back,x,z+front,false);Rail(end,y,z-back,end,z+front,false);
            fixtures.Shadow(works,new((x+end)/2,y+.012f,z),end-x,Mathf.Min(front,back)*1.87f);
        }
        void Runway(float x,float z,float X,float Z,float y,Color32 c){
            bool along=x!=X;
            float length=Mathf.Abs(x-X)+Mathf.Abs(z-Z);
            Vector3 At(float p,float h,float d=0)=>new(Mathf.Lerp(x,X,p)+(along?0:d),y+h,Mathf.Lerp(z,Z,p)+(along?d:0));
            Vector3 Size(float a,float b,float d)=>along?new(a,b,d):new(d,b,a);
            Parts(Iron).Add(At(.5f,.885f),Size(length+.18f,.22f,1.28f));
            for(int j=0;j<length*3;j++)Parts(Aluminium).Add(At((j+.5f)/(length*3),.99f),Size(.092f,.018f,1.23f));
            for(float d=.65f;d<length;d+=2.3f)Parts(c).Add(At(d/length,.406f),Size(.17f,.812f,1.09f));
            foreach(float side in new[]{-.64f,.64f})Parts(c).Add(At(.5f,.941f,side),Size(length,.102f,.052f));
        }
        void Shaft(float x,float y,float z,float height){
            foreach(float dx in new[]{-.79f,.79f})foreach(float dz in new[]{-.78f,.78f}){
                Fit(Enamel,x+dx,y+height*.5f,z+dz,.13f,height,.13f);
                Fit(Brass,x+dx,y+height-.18f,z+dz,.21f,.17f,.21f);
            }
            Fit(Iron,x,y+height,z,1.82f,.17f,1.84f);
            foreach(float dx in new[]{-.69f,.69f})Fit(Copper,x+dx,y+height/2,z,.04f,height,.04f);
        }
        void BuildProduction(){
            DepartmentPlate("01    /    GOODS IN",4,0,-17,4.2f,Enamel);
            Shaft(5.25f,0,-20,15);
            Guard(3,7,0,-20,2.96f,3);Guard(4,6,6,-20,1.64f,1.64f);
            Employee(3.6f,0,-18.21f);Employee(7,0,-31.63f,true);
            // Top floor. Grain elevators, three flour cyclones and a horizontal auger.
            Guard(3,7,12,-24,5.6f,5.8f);
            Guard(2,64.6f,12,-31,2.54f,4.74f);
            audioFloor=12;
            DepartmentPlate("02    /    FLOUR MILL",10,12,-28.39f,4.82f,SlateBlue);
            Runway(5.25f,-20,5.25f,-31,12,SlateBlue);Runway(5.25f,-31,63,-31,12,Enamel);
            for(int j=0;j<4;j++){
                float x=5.25f+j*3.21f;
                Drum("Flour silo",new(x,14.58f,-33.54f),2.33f,4.48f,Porcelain);
                foreach(float y in new[]{12.48f,13.21f,16.44f,16.89f})Drum("Silo hoop",new(x,y,-33.54f),2.43f,.12f,SlateBlue);
                Fit(SlateBlue,x,15,-32.38f,1.12f,.85f,.18f);
                WorkText(works,"0"+(j+1),new(x,15,-32.27f),.38f,.85f,Ivory);
                Fit(Copper,x,16.88f,-32.28f,.31f,.32f,2.53f);
                Fit(Copper,x,15.42f,-31.1f,.31f,2.99f,.31f);
            }
            Fit(Iron,10,17.1f,-33.54f,12,.31f,.31f);
            Employee(7.51f,12,-29.48f);Employee(12,12,-29.48f,true);
            Hum("mill-drive",10,-31,.3f);
            FinishSection();
            DepartmentPlate("03    /    MIXING",23,12,-28.39f,4.84f,Enamel);
            for(int i=0;i<3;i++){
                float x=19+4*i;
                Drum("Copper kneader",new(x,13.285f,-31),2.46f,.49f,Copper);
                Drum("Rolled lip",new(x,13.54f,-31),2.54f,.117f,Brass);
                Drum("Dough",new(x,13.6f,-31),2.27f,.066f,Porcelain);
                Fit(Enamel,x,14,-32.41f,.55f,4,.56f);
                Fit(Enamel,x,16,-31.66f,.65f,.41f,2.19f);
                var arm=Moving(Assembly("Kneading arm",(Iron,new(0,1.03f,0),new(.12f,2.2f,.12f)),(Brass,Vector3.zero,new(1.97f,.11f,.16f)),(Iron,new(.86f,-.17f,0),new(.13f,.34f,.22f)),(Iron,new(-.86f,-.17f,0),new(.13f,.34f,.22f))),works,new(x,13.84f,-31));
                for(int j=0;j<3;j++){
                    float angle=j*2.0944f;
                    var lump=Detail("Folding dough",new(.63f*Mathf.Cos(angle),-.187f,.63f*Mathf.Sin(angle)),new(.46f,.21f,.35f),new Color32(248,216,149,255),arm);
                    lump.localRotation=Quaternion.Euler(0,-120*j,16);
                }
                rotors.Add(arm);
                for(int j=0;j<4;j++)Fit(Porcelain,x-1+j*.67f,12.55f,-34.3f,.62f,1.09f,.69f);
            }
            Employee(16.36f,12,-29.24f);Employee(22.2f,12,-29.24f,true);Employee(27.67f,12,-29.24f);
            Hum("packing-motors",24,-31,.31f);
            DepartmentPlate("04    /    BAKEHOUSE",43,12,-28.39f,5.18f,Berry);
            PressAt(33,12,-31,Berry);
            foreach(float x in new[]{39,46,53}){
                HallBox("Brick oven",new(x,14.32f,-31),new(6.93f,1.97f,2.58f),Color.white,false,works,"mill-brick");
                Fit(Iron,x,12.4f,-31,6.94f,.8f,2.61f);
                Fit(Iron,x,15.32f,-31,6.96f,.15f,2.71f);
                Fit(Iron,x,16.55f,-31,.87f,2.55f,.87f);
                for(int k=-1;k<=1;k++){
                    Fit(Iron,x+2.19f*k,14.16f,-29.69f,1.93f,1.18f,.18f);
                    Fit(Glow,x+2.19f*k,14.18f,-29.586f,1.49f,.19f,.03f);
                    Fit(Berry,x+2.19f*k,13.11f,-29.81f,.19f,.63f,.15f);
                }
            }
            Shaft(63,6,-31,9.6f);
            Employee(31,12,-29.41f,true);Employee(40,12,-33.14f);Employee(50,12,-33.14f,true);Employee(58,12,-29.46f);
            Hum("packing-motors",46,-31,.36f);
            FinishSection();
            BuildMiddle();BuildGround();BuildTransport();ProductStations();BuildBoard();
        }
        void PressAt(float x,float y,float z,Color32 c){
            foreach(float dx in new[]{-.91f,.91f})Fit(c,x+dx,y+1.33f,z-.74f,.23f,2.66f,.29f);
            Fit(c,x,y+2.68f,z,2.22f,.36f,1.89f);
            pistons.Add(Moving(Assembly("Stamp head",(Brass,Vector3.zero,new(1.46f,.17f,1.16f)),(Iron,new(0,.79f,0),new(.27f,1.6f,.27f))),works,new(x,y+1.7f,z)));
        }
        void BuildMiddle(){
            Guard(3.75f,17,6,-7,1.46f,1.46f);
            Runway(5.25f,-7,15,-7,6,Cacao);
            Runway(18,-7,21,-7,6,Enamel);
            Shaft(5.25f,0,-7,8.3f);
            Guard(4,6.6f,0,-7,1.7f,1.7f);
            Guard(60.1f,66,6,-19,12,14);
            Guard(17,60.1f,6,-7,2.14f,2.2f);
            Guard(13,20,6,-18,13,13);
            Guard(20,49,6,-30,2.46f,3.78f);
            Runway(63,-31,63,-7,6,Mint);Runway(63,-7,18,-7,6,Mint);
            Runway(18,-7,18,-30,6,Enamel);Runway(15,-30,15,-7,6,SlateBlue);Runway(15,-7,18,-7,6,Enamel);
            Runway(18,-30,47,-30,6,Chestnut);
            audioFloor=6;
            DepartmentPlate("05    /    COOLING",62,6,-10,4.4f,Mint);
            // Cross-draught cooling cages, viewed from the west.
            Mesh blade=Assembly("Fan rotor",(Mint,Vector3.zero,new(.12f,2.33f,.22f)),(Mint,Vector3.zero,new(.13f,.22f,2.33f)),(Brass,Vector3.zero,new(.26f,.36f,.36f)));
            for(int j=0;j<4;j++){
                float z=-12-4.5f*j;
                Fit(SlateBlue,64.45f,8,z,.4f,4,.35f);
                Fit(SlateBlue,63,9.92f,z,3.43f,.22f,.35f);
                var fan=Drum("Cooling shroud",new(63.73f,8.54f,z),2.56f,.29f,Iron);
                fan.localRotation=Quaternion.Euler(0,0,90);
                fans.Add(Moving(blade,works,new(63.39f,8.54f,z)));
                for(int m=-3;m<=3;m++)Fit(Aluminium,63.18f,8.54f,z+m*.35f,.047f,2.6f,.036f);
                for(int m=0;m<5;m++)Fit(Aluminium,65,6.71f+m*.53f,z,.99f,.05f,3.39f);
            }
            Employee(60.8f,6,-28);Employee(60.8f,6,-10,true);
            Hum("packing-rollers",62,-18,.32f);
            FinishSection();
            DepartmentPlate("06    /    FINISHING",43,6,-4.73f,5.02f,Cacao);
            for(int i=0;i<3;i++){
                float x=40+i*4;
                Drum("Tempering vat",new(x,7.43f,-8.31f),1.48f,2.86f,Copper);
                Drum("Cocoa",new(x,8.85f,-8.31f),1.37f,.073f,i==0?Ivory:Cacao);
                Fit(Brass,x,8.89f,-7.66f,.29f,.22f,1.9f);
                Fit(Cacao,x,8.73f,-7,1.34f,.26f,1.25f);
                if(i==2)for(int k=-5;k<=5;k++){
                    var stream=Detail("Flowing couverture",new(x,7.88f,-7+k*.093f),new(.074f+.012f*(k%3),1.71f,.102f),k%3==0?new Color32(123,64,41,255):Cacao,works);
                    streams.Add(stream);
                }
                for(int n=0;n<4;n++)Fit(Copper,x+.13f*n-.28f,7.92f,-7.58f,.048f,1.62f,.048f);
                Fit(Brass,x,7,-7,1.33f,.065f,1.63f);
            }
            Fit(Mint,33,7.95f,-7,6,1.08f,1.86f);
            for(int n=0;n<10;n++)Fit(Aluminium,30.4f+n*.58f,7.94f,-6.04f,.13f,.67f,.09f);
            Employee(51,6,-5.66f);Employee(35,6,-5.66f,true);
            Hum("mill-drive",43,-7,.25f);
            DepartmentPlate("08    /    PACKING",28,6,-27.41f,4.82f,Enamel);
            foreach(float z in new[]{-11f,-16f,-21f,-26f}){
                Fit(Chestnut,16.5f,6.87f,z,2.6f,.12f,3.5f);
                Fit(Enamel,16.5f,6.46f,z,1.32f,.92f,3.33f);
                Fit(Enamel,16.5f,7.58f,z-1.6f,.12f,1.27f,.12f);
                Fit(Glow,16.5f,8.19f,z,1.44f,.14f,3.33f);
                for(int j=0;j<5;j++)Fit(Berry,16.51f,7.059f+j*.1f,z+1,.65f,.087f,.52f);
            }
            for(int i=0;i<4;i++){
                float x=21+5.1f*i;
                Fit(Enamel,x+1.2f,6.48f,-31.19f,4,.96f,1.22f);
                Fit(Chestnut,x+1.2f,6.99f,-31.19f,4.23f,.11f,1.29f);
                for(int j=0;j<4;j++)Fit(Porcelain,x+j*.76f,7.16f,-31.1f,.66f,.24f,.51f);
                Employee(x,6,-32.34f,i%2==1);
            }
            PressAt(21,6,-30,Enamel);
            Hum("packing-rollers",22,-30,.32f);
            FinishSection();
        }
        void BuildGround(){
            audioFloor=0;
            DepartmentPlate("07    /    TIN SHOP",11,0,-27.63f,4.56f,SlateBlue);
            Guard(3,17,0,-30,2.24f,4.5f);
            Runway(5.25f,-30,15,-30,0,SlateBlue);
            Shaft(15,0,-30,9);PressAt(8,0,-30,SlateBlue);PressAt(12,0,-30,Berry);
            for(int i=0;i<5;i++){
                var coil=Drum("Rolled tinplate",new(5+i*2.1f,1.11f,-33.35f),1.94f,1.58f,Aluminium);
                coil.localRotation=Quaternion.Euler(90,0,0);
                var spindle=Drum("Mandrel",new(5+i*2.1f,1.11f,-33.35f),.57f,1.76f,Iron);
                spindle.localRotation=coil.localRotation;
                Fit(Chestnut,5+i*2.1f,.11f,-33.35f,2,.21f,1.77f);
            }
            Hum("mill-drive",10,-30,.31f);
            DepartmentPlate("09    /    WAREHOUSE",51,0,-27.32f,5.25f,Enamel);
            Shaft(47,0,-30,9);Runway(47,-30,57.55f,-30,0,Enamel);Runway(57.55f,-30,57.55f,-20,0,Enamel);
            Guard(45,59,0,-30,2.54f,3.5f);Guard(55,59,0,-23,4.74f,4.65f);
            Employee(48,0,-31.63f);Employee(52,0,-31.63f,true);
            for(int j=0;j<4;j++){
                float x=27+4.5f*j;
                Guard(x-1.18f,x+1.18f,0,-31,5.16f,5.16f);
                for(int k=0;k<6;k++){
                    float z=-35.6f+k*1.8f;
                    foreach(float dx in new[]{-.88f,.88f})Fit(Enamel,x+dx,2.37f,z,.12f,4.74f,.12f);
                    if(k==5)continue;
                    for(int m=0;m<4;m++){
                        float y=.33f+1.1f*m;
                        Fit(Brass,x,y,z+.9f,1.89f,.11f,1.81f);
                        if((j+m*2+k)%5==0)continue;
                        Fit(Chestnut,x,y+.51f,z+.9f,1.63f,.91f,1.54f);
                        Fit(Ivory,x,y+.53f,z+1.68f,.67f,.27f,.028f);
                        Fit(Iron,x,y+.53f,z+.9f,.053f,.93f,1.59f);
                    }
                }
            }
            // Low electric stackers shuttle between storage and the case lift.
            Mesh truck=Assembly("Stacker",(Brass,new(0,.53f,0),new(1.63f,.66f,1.09f)),(Iron,new(0,.21f,0),new(1.27f,.42f,1.15f)),(Enamel,new(-.35f,1.15f,0),new(.76f,.6f,.99f)),(Iron,new(.72f,1.23f,0),new(.16f,2.46f,.97f)),(Iron,new(1.36f,.31f,0),new(1.31f,.1f,.83f)));
            for(int n=0;n<2;n++){
                var f=Moving(truck,works,new(48,0,-34.8f-n*2.2f));
                Moving(crateModel,f,new(1.37f,.36f,0));forks.Add(f);
            }
            Guard(44.8f,59,0,-35.6f,1.98f,2.69f);
            DepartmentPlate("10    /    RAILWAY",64,0,-18,4.9f,Berry);
            Hum("packing-rollers",56,-25,.32f);
            Employee(55.4f,0,-19.21f,true);
            FinishSection();
        }
    }
}
