using UnityEngine;
namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        sealed class Crane{
            internal Transform runner,traveller,gripper,load,platform;
            internal Transform[] cargo=new Transform[6];
        }
        readonly Crane crane=new();
        void BuildRail(){
            var p=crane;float z=-20;
            train=WorkPart("Goods train",Vector3.zero,works);
            Rail(68,0,-40,68,-.05f);
            foreach(float x in new[]{70.7f,72.3f})Fit(Iron,x,.17f,-20,.14f,.14f,40);
            for(int i=0;i<50;i++)Fit(Chestnut,71.5f,.055f,-.4f-i*.8f,3,.11f,.24f);
            foreach(float portal in new[]{-.28f,-39.72f}){
                Fit(Iron,71.5f,2.25f,portal,5.37f,4.5f,.26f);
                Fit(Enamel,71.5f,4.63f,portal,5.7f,.26f,.42f);
            }
            Detail("Engine",new(71.5f,1.1f,-28),new(2.68f,1.13f,4.24f),Enamel,train);
            Detail("Cab",new(71.5f,2.12f,-27),new(2.56f,1.98f,1.95f),Berry,train);
            Detail("Cab lights",new(71.5f,2.34f,-27),new(2.64f,.79f,1.56f),Daylight,train);
            Detail("Chimney",new(71.5f,2.03f,-29),new(.47f,1.58f,.47f),Iron,train);
            foreach(float wheelZ in new[]{-26.8f,-29.3f})foreach(float x in new[]{70.6f,72.4f}){
                var wheel=model.Shape(PrimitiveType.Cylinder,"Engine wheel",train,new(x,.59f,wheelZ),new(.84f,.16f,.84f),Iron,true);
                wheel.transform.localRotation=Quaternion.Euler(0,0,90);
            }
            foreach(float x in new[]{57.6f,69.3f}){
                foreach(float dz in new[]{-.84f,.84f})Fit(Enamel,x,2.65f,z+dz,.16f,5.3f,.16f);
                Fit(Brass,x,5.29f,z,.43f,.21f,2);
            }
            Fit(Iron,64.6f,5.33f,z,14.73f,.21f,.33f);
            Fit(Brass,64.6f,5.19f,z,14.73f,.095f,.47f);
            foreach(float x in new[]{69.3f,73.62f}){
                Fit(Enamel,x,5.68f,z,.24f,.27f,12);
                foreach(float end in new[]{-5.79f,5.79f})Fit(Iron,x,2.84f,z+end,.174f,5.68f,.17f);
            }
            p.runner=Detail("Crossbeam",Vector3.zero,new(4.66f,.15f,.2f),Iron,works);
            p.traveller=Detail("Travelling block",Vector3.zero,new(.58f,.22f,.48f),Brass,works);
            p.gripper=Moving(Assembly("Lifting frame",(Iron,Vector3.zero,new(.99f,.09f,.32f)),(Copper,new(.485f,-.135f,0),new(.06f,.31f,.31f)),(Copper,new(-.485f,-.135f,0),new(.06f,.31f,.31f))),works,Vector3.zero);
            p.load=Moving(crateModel,works,Vector3.zero);
            p.platform=Detail("Lifting cable",Vector3.zero,Vector3.one,Iron,works);
            var wagon=WorkPart("Open wagon",new(71.5f,0,z),train);
            Detail("Underframe",new(0,.91f,0),new(3,.27f,11.65f),Iron,wagon);
            foreach(float sign in new[]{-1f,1f}){
                Detail("Planking",new(sign*1.46f,1.29f,0),new(.117f,.55f,11.54f),Berry,wagon);
                Detail("Headboard",new(0,1.64f,sign*5.72f),new(3,1.19f,.13f),Berry,wagon);
                foreach(float dz in new[]{-4f,4f}){
                    var wheel=model.Shape(PrimitiveType.Cylinder,"Rail wheel",wagon,new(sign*.85f,.564f,dz),new(.77f,.14f,.77f),Iron,true);
                    wheel.transform.localRotation=Quaternion.Euler(0,0,90);
                }
            }
            for(int n=0;n<6;n++){
                p.cargo[n]=Moving(crateModel,wagon,new(0,1.05f,(n-2.5f)*1.64f));
                p.cargo[n].localScale=Vector3.one;
            }
        }
        sealed class Transfer{
            internal WorksFlow.Route route;
            internal Transform[] items;
            internal Vector3[] path;
            internal float length;
            internal MeshFilter[] filters;
            internal bool vertical;
            internal TextMesh[] labels;
            internal int[] printed;
        }
        readonly System.Collections.Generic.List<Transfer> transfers=new();
        void Route(WorksFlow.Route line,Mesh mesh,params Vector3[] path){
            var r=new Transfer{route=line,items=new Transform[line.slots.Length],path=path,filters=new MeshFilter[line.slots.Length],vertical=path[0].y!=path[1].y};
            for(int i=1;i<path.Length;i++)r.length+=Vector3.Distance(path[i-1],path[i]);
            for(int n=0;n<r.items.Length;n++){
                r.items[n]=Moving(mesh,works,path[0]);
                r.filters[n]=r.items[n].GetComponent<MeshFilter>();
                if(r.vertical)Detail("Elevator shelf",new(0,-.061f,0),new(1.35f,.12f,1.26f),Brass,r.items[n]);
            }
            if(line==factory.packing || line==factory.cases || line==factory.warehouse){
                r.labels=new TextMesh[r.items.Length];r.printed=new int[r.items.Length];
                for(int i=0;i<r.items.Length;i++){
                    var tag=WorkText(r.items[i]," ",line==factory.packing?new(0,.16f,.339f):new(0,.39f,.433f),.1f,.49f,Iron);
                    r.labels[i]=tag;
                }
            }
            transfers.Add(r);
        }
        void BuildTransport(){
            var b=factory;
            Route(b.mill,crateModel,new(5.25f,13,-20),new(5.25f,13,-31),new(9,13,-31));
            Route(b.mixer,sheet,new(9,13,-31),new(30,13,-31));
            Route(b.oven,batchModels[0,2],new(30,13,-31),new(63,13,-31));
            Route(b.down,batchModels[0,2],new(63,13,-31),new(63,7,-31));
            Route(b.cool,batchModels[0,2],new(63,7,-31),new(63,7,-7));
            Route(b.chocolate,batchModels[0,2],new(63,7,-7),new(37,7,-7));
            Route(b.inspect,batchModels[0,3],new(37,7,-7),new(18,7,-7));
            Route(b.tinshop,closedTin,new(5.25f,1,-30),new(15,1,-30));
            Route(b.tinLift,closedTin,new(15,1,-30),new(15,7,-30));
            Route(b.tinFeed,closedTin,new(15,7,-30),new(15,7,-7),new(18,7,-7));
            Route(b.packing,closedTin,new(18,7,-7),new(18,7,-30));

            Route(b.cases,crateModel,new(18,7,-30),new(47,7,-30),new(47,1,-30));
            Route(b.warehouse,crateModel,new(47,1,-30),new(57.55f,1,-30),new(57.55f,1,-20));
            Route(b.returns,emptyPan,new(18,7,-7),new(21,7,-7),new(21,16,-7),new(21,16,-31),new(30,16,-31),new(30,13,-31));
            foreach(float z in new[]{-14,-26}){
                Fit(Copper,37.5f,17.13f,z,74.94f,.12f,.12f);
                Fit(Copper,37.5f,17.41f,z,74.94f,.12f,.12f);
            }
        }
        void AnimateBelts(){
            foreach(var r in transfers){
                var b=r.route;
                for(int j=0;j<r.items.Length;j++){
                    var item=r.items[j];
                    bool visible=b.slots[j]!=0;
                    if(visible!=item.gameObject.activeSelf)item.gameObject.SetActive(visible);
                    if(!visible)continue;
                    float distance=(j+b.phase)*r.length/r.items.Length;
                    // Stop short of the next machine when its intake is occupied.
                    if(j==r.items.Length-1 && b.phase>=1)distance-=.67f;
                    for(int k=1;k<r.path.Length;k++){
                        var d=r.path[k]-r.path[k-1];
                        if(distance>d.magnitude && k+1<r.path.Length){distance-=d.magnitude;continue;}
                        item.localPosition=r.path[k-1]+d.normalized*distance;
                        item.localRotation=Quaternion.Euler(0,d.z!=0?90:0,0);
                        break;
                    }
                    if(b==factory.returns)item.localRotation=Quaternion.identity;
                    var appearance=ProductAt(b,b.slots[j],item.localPosition);
                    if(r.filters[j].sharedMesh!=appearance)r.filters[j].sharedMesh=appearance;
                    if(r.labels!=null)PrintMark(r,j,b.slots[j]);
                }
            }
        }
        void MoveWorks(){
            var r=factory;float t=r.elapsed,rail=r.rail;
            AnimateBelts();MoveDock();
            train.localPosition=new(0,0,rail<0?0:rail<6?-36*Travel(0,6,rail):36*(1-Travel(6,12,rail)));
            var p=crane;
            float cycle=r.hoist<0?9:r.hoist*9/7;
            float rise=Travel(0,1.25f,cycle)-Travel(5.1f,6.15f,cycle);
            float across=Travel(1.25f,4.1f,cycle);
            float dest=(r.loaded-2.5f)*1.64f;
            var position=new Vector3(Mathf.Lerp(57.55f,71.5f,across),1+rise*2.74f+.05f*across,-20+dest*Travel(4.1f,5.1f,cycle));
            p.load.gameObject.SetActive(cycle<6.15f);p.load.localPosition=position;
            float top=position.y+.78f+2.57f*Travel(6.15f,6.67f,cycle)-2.62f*Travel(8.57f,9,cycle);
            float gx=Mathf.Lerp(position.x,57.55f,Travel(7.25f,8.57f,cycle));
            float gz=Mathf.Lerp(position.z,-20,Travel(6.67f,7.25f,cycle));
            p.runner.localPosition=new(71.46f,5.49f,gz);
            p.traveller.localPosition=new(gx,5.05f,gz);
            p.gripper.localPosition=new(gx,top,gz);
            p.platform.localPosition=new(gx,(top+5.05f)/2,gz);
            p.platform.localScale=new(.048f,5.05f-top,.048f);
            for(int n=0;n<6;n++)p.cargo[n].gameObject.SetActive(n<r.loaded || (cycle>=6.15f && cycle<9 && n==r.loaded));
            MoveProducts();UpdateFlag();
            foreach(var jet in streams){
                var loc=jet.localPosition;
                loc.y=7.88f+.067f*Mathf.Sin((r.chocolate.output+r.chocolate.phase)*16+loc.z*28);
                jet.localPosition=loc;
            }
            for(int n=0;n<trolleys.Count;n++){
                float shift=(t+7*n)%28;
                var visitor=staff[peopleOnCarts+n];
                float progress=Travel(0,14,shift)-Travel(14,28,shift);
                Vector3 at=new(31+14*progress,n*12,-8.2f);
                visitor.Pose(1.6f+(shift%2.8f),true,true,t,true);
                visitor.PushTrolley();
                visitor.Base.localPosition=at;
                trolleys[n].localPosition=at+new Vector3(.69f,0,0);
                trolleys[n].GetChild(0).gameObject.SetActive(shift<14);
            }
            foreach(var rotor in rotors)rotor.localRotation=Quaternion.Euler(0,180*(r.mixer.output+r.mixer.phase),0);
            foreach(var fan in fans)fan.localRotation=Quaternion.Euler(213*t,0,0);
            for(int i=0;i<pistons.Count;i++){
                var at=pistons[i].localPosition;
                var route=i==0?r.oven:i==1?r.packing:r.tinshop;
                at.y=(i==0?12:i==1?6:0)+1.86f-.37f*Mathf.Cos(route.phase*Mathf.PI*2);
                pistons[i].localPosition=at;
            }
            for(int i=0;i<forks.Count;i++){
                var pos=forks[i].localPosition;
                pos.x=51+4.54f*Mathf.Sin(.28f*t+Mathf.PI*i);forks[i].localPosition=pos;
            }
            for(int n=0;n<posts.Count;n++){
                if(Mathf.Abs(walkingHeight-posts[n].y)>7 && refresh>0)continue;
                var worker=staff[n];
                worker.Pose((t+n*2.17f)%12,true,false,t,true);
                worker.Base.localPosition=posts[n]+Vector3.right*worker.Base.localPosition.x;
            }
            if(t<refresh)return;
            refresh=t+.4f;
            MorningTime();ReadBoard();
            string[] info={ $"Lorries   {r.deliveries}    /    Grain   {r.grain}",$"Milled    {r.mill.output} lots",$"Mixed    {r.mixer.output} lots",$"Baked   {r.oven.output}    /    Pans   {r.pans}",$"Cooled    {r.cool.output} trays",$"Coated    {r.glazed} trays",$"Packed   {r.packed}    /    Rejected   {r.rejected}",$"Pressed    {r.stamped} tins",$"Cased   {r.boxed}    /    Stored   {r.warehouse.Count}",$"Loaded   {r.loaded} / 6    /    Departures   {r.departures}"};
            for(int i=0;i<info.Length;i++)SetWorkText(readings[i],info[i],3.96f,.175f);
        }
    }
}
