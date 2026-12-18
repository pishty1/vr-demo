using UnityEngine;

namespace FirstShift
{
    internal static class Equipment
    {
        internal static Transform InstallLift(Transform parent, Material material, Vector3 at, float scale=1, float yaw=0){
            var lift=Install(parent,material,"Forklift",at,Vector3.one*scale,yaw);
            lift.gameObject.layer=WaitingFloor.SurfaceLayer;
            var body=lift.gameObject.AddComponent<BoxCollider>();
            body.center=new(0,1.15f,-.625f);body.size=new(1.25f,2.30f,2.62f);
            var forks=lift.gameObject.AddComponent<BoxCollider>();
            forks.center=new(0,.085f,1.30f);forks.size=new(1.02f,.17f,1.26f);
            return lift;
        }
        internal static Transform Install(Transform parent,Material material,string name,Vector3 at,Vector3 scale,float yaw=0){
            var obj=new GameObject(name);
            var t=obj.transform;t.SetParent(parent,false);
            t.localPosition=at;t.localScale=scale;t.localRotation=Quaternion.Euler(0,yaw,0);
            var mesh=Resources.Load<Mesh>("Warehouse/"+name);
            if(!mesh)throw new System.InvalidOperationException("Missing warehouse asset "+name);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=material;
            return t;
        }
    }
    public sealed partial class WarehouseTrainer
    {
        void BuildEquipment(){
            var finish=model.Flat(Color.white,true);
            Transform Place(string name,Vector3 at,Vector3 size,float yaw=0)=>
                Equipment.Install(dispatchHall,finish,name,at,size,yaw);
            void Block(Transform parent,Vector3 centre,Vector3 size){
                parent.gameObject.layer=WaitingFloor.SurfaceLayer;
                var bounds=parent.gameObject.AddComponent<BoxCollider>();
                bounds.center=centre;bounds.size=size;
            }
            // The induction vehicle and all of its original sightlines stay in the training bay.
            var lines=new JoinedBoxes(fixtureCube);
            void Parking(float x,float z,float width,float depth){
                foreach(float sign in new[]{-1f,1f}){
                    lines.Add(new(x+sign*width*.5f,.006f,z),new(.062f,.008f,depth));
                    lines.Add(new(x,.006f,z+sign*depth*.5f),new(width+.062f,.008f,.062f));
                }
            }
            Parking(18.9f,-18.5f,1.94f,4.16f);
            Parking(19.24f,-13.93f,1.94f,1.02f);
            FixtureMesh(WorkPart("Vehicle bays",Vector3.zero,dispatchHall),lines.Finish("Parking lines"),model.Flat(Amber,true));
            HallBox("Parking sign bracket",new(18.9f,2.99f,-20.94f),new(2.05f,.32f,.23f),Steel);
            HallSign("FLEET   /   04",new(18.9f,2.99f,-20.82f),2.16f,.43f);
            Equipment.InstallLift(dispatchHall,finish,new(18.9f,0,-18.43f));
            var badge=WorkPart("Fleet number",new(18.299f,.87f,-19.36f),dispatchHall);
            badge.localRotation=Quaternion.Euler(0,-90,0);
            HallBox("Fleet decal",Vector3.zero,new(.43f,.216f,.016f),BayModel.Ink,false,badge);
            WorkText(badge,"FL 04",new(0,0,.011f),.145f,.376f,BayModel.Ivory);
            fixtures.Shadow(dispatchHall,new(18.9f,.018f,-18.98f),2.08f,3.55f);
            var jack=Place("PumpTruck",new(19.24f,0,-13.93f),Vector3.one);
            Block(jack,new(.563f,.62f,0),new(.37f,1.24f,.51f));
            Block(jack,new(-.18f,.097f,0),new(1.126f,.194f,.53f));
            fixtures.Shadow(dispatchHall,new(19.24f,.018f,-13.93f),1.85f,.89f);
            var cabinet=Place("Cabinet",new(20.61f,0,-15.84f),Vector3.one,-90);
            Block(cabinet,new(0,1.03f,0),new(1.24f,2.06f,.6f));
            DispatchPallet("Ready pallet",new(18.9f,.08f,-15.67f),new(1.22f,.16f,1));
            var cases=new JoinedBoxes(fixtureCube);
            var labels=new JoinedBoxes(fixtureCube);
            var stripes=new JoinedBoxes(fixtureCube);
            for(int level=0;level<3;level++)
                foreach(float dx in new[]{-.29f,.29f})foreach(float dz in new[]{-.231f,.231f}){
                    float y=.36f+.4f*level;
                    cases.Add(new(dx,y,dz),new(.574f,.4f,.455f));
                    if(dz<0)continue;
                    labels.Add(new(dx-.107f,y+.036f,.46f),new(.145f,.112f,.003f));
                    for(int n=0;n<11;n++)
                        stripes.Add(new(dx-.161f+.011f*n,y+.032f,.463f),new(n%3==0?.007f:.003f,.055f,.002f));
                }
            void Detail(string title,JoinedBoxes boxes,Material material)=>
                FixtureMesh(WorkPart(title,new(18.9f,0,-15.67f),dispatchHall),boxes.Finish(title),material);
            Detail("Freight cases",cases,model.Finish("carton",Color.white));
            Detail("Freight labels",labels,model.Flat(BayModel.Ivory,true));
            Detail("Freight codes",stripes,model.Flat(BayModel.Ink,true));
            foreach(float dx in new[]{-.29f,.29f})
                HallBox("Freight band",new(18.9f+dx,.76f,-15.67f),new(.047f,1.215f,.935f),BayModel.Slate);
            Block(WorkPart("Pallet load",new(18.9f,.76f,-15.67f),dispatchHall),Vector3.zero,new(1.18f,1.2f,.94f));
            fixtures.Shadow(dispatchHall,new(18.9f,.02f,-15.67f),1.72f,1.46f);
            // Match the existing animated rollers, start and collection heights.
            var belt=Place("Conveyor",new(15.073f,0,-15.5f),new(1.75f,1.027f,1.28f),90);
            Block(belt,new(0,.758f,-.057f),new(3.2f,.238f,1.03f));
            foreach(float z in new[]{-1.11f,1.09f})
                Block(belt,new(z,.332f,-.057f),new(.16f,.664f,.76f));
            HallBox("End roller crossbar",new(15,.852f,-12.687f),new(1.31f,.136f,.067f),Steel);
            foreach(float side in new[]{-1f,1f}){
                HallBox("Roller rail",new(15+side*.636f,.926f,-15.5f),new(.055f,.148f,5.63f),Steel);
                HallBox("Rail cap",new(15+side*.636f,1.006f,-15.5f),new(.058f,.016f,5.64f),Amber);
            }
            fixtures.Shadow(dispatchHall,new(15,.025f,-15.5f),1.7f,6);
        }
    }
}
