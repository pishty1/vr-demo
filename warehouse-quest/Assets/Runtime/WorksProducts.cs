using System.Collections.Generic;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        readonly Mesh[,] batchModels=new Mesh[4,6];
        readonly Mesh[] wraps=new Mesh[4],filled=new Mesh[4],casesByKind=new Mesh[4];
        readonly Color32[] lacquer={new(142,42,40,255),new(20,111,96,255),new(47,82,146,255),new(184,91,24,255)};
        Mesh sack,openTin,sheet;
        Transform rejects,roller,closer;
        readonly List<Transform> creamJets=new();
        // Flat shaded, vertex-coloured stacks. All trays of the same bake share one mesh.
        sealed class BakeryMesh{
            readonly List<Vector3> points=new();
            readonly List<Color32> colors=new();
            readonly List<int> indices=new();
            internal void Layer(Vector3 at,float x,float z,float height,Color32 color,int sides=12,bool scallop=false){
                int first=points.Count;
                for(int j=0;j<sides;j++){
                    float a=2*Mathf.PI*(j+.5f)/sides;
                    float size=sides==4?1.414214f:scallop && j%2==0?.89f:1;
                    var p=at+new Vector3(Mathf.Cos(a)*x,0,Mathf.Sin(a)*z)*size;
                    points.Add(p);points.Add(p+Vector3.up*height);
                    colors.Add(new Color32((byte)(color.r*.65f),(byte)(color.g*.65f),(byte)(color.b*.65f),255));colors.Add(color);
                    int k=first+2*j,next=first+2*((j+1)%sides);
                    indices.Add(k);indices.Add(k+1);indices.Add(next);
                    indices.Add(next);indices.Add(k+1);indices.Add(next+1);
                    if(j>0 && j<sides-1){indices.Add(first+1);indices.Add(next+1);indices.Add(k+1);}
                }
            }
            internal Mesh Bake(string title){
                var mesh=new Mesh{name=title};
                mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();mesh.UploadMeshData(true);return mesh;
            }
        }
        Mesh BatchMesh(int kind,int stage){
            var b=new BakeryMesh();
            bool tin=stage==4;
            float scale=tin?.67f:1;
            b.Layer(Vector3.zero,tin?.425f:.565f,tin?.325f:.42f,tin?.24f:.07f,tin?lacquer[kind]:Iron,4);
            b.Layer(new(0,tin?.24f:.07f,0),tin?.4f:.55f,tin?.31f:.41f,.009f,tin?Ivory:Aluminium,4);
            Color32 gold=kind switch{1=>new(251,190,84,255),2=>new(218,151,77,255),3=>new(173,86,40,255),_=>new(222,154,72,255)};
            var crust=stage==0?new Color32(255,225,167,255):stage==1?new Color32(238,182,108,255):gold;
            for(int i=-2;i<=2;i++)for(int j=-1;j<=1;j++){
                var p=new Vector3(i*.208f*scale,tin?.25f:.079f,j*.243f*scale);
                float r=.094f*scale;
                int sides=kind switch{1=>20,2=>4,3=>8,_=>12};
                if(stage==5 && i==0 && j==0){
                    foreach(float dx in new[]{-.05f,.052f})b.Layer(p+new Vector3(dx,0,dx*.37f),.041f,.075f,.039f,Cacao,5);
                    continue;
                }
                b.Layer(p,r,r,.036f,crust,sides,kind==1);
                if(stage>=3 && kind==0){
                    b.Layer(p+Vector3.up*.036f,r*.99f,r*.99f,.018f,Cacao);
                    for(int k=-1;k<=1;k++)b.Layer(p+new Vector3(k*r*.42f,.054f,0),.004f,r*.74f,.004f,new(138,78,49,255),4);
                }else if(stage>=3 && kind==2){
                    b.Layer(p+Vector3.up*.036f,r*.93f,r*.93f,.025f,Ivory,4);
                    b.Layer(p+Vector3.up*.061f,r,r,.03f,crust,4);
                }else{
                    for(int k=-1;k<=1;k++)b.Layer(p+new Vector3(k*r*.43f,.036f,0),.009f,.009f,.003f,stage==0?Gold:Copper,4);
                }
            }
            return Keep(b.Bake(WorksFlow.Recipes[kind].name+" "+stage));
        }
        Mesh Keep(Mesh m){millMeshes.Add(m);return m;}
        void ProductModels(){
            for(int k=0;k<4;k++){
                for(int stage=0;stage<6;stage++)batchModels[k,stage]=BatchMesh(k,stage);
                filled[k]=batchModels[k,4];
                wraps[k]=Assembly("Millbrook tin",(lacquer[k],new(0,.16f,0),new(.85f,.32f,.65f)),
                    (Gold,new(0,.327f,0),new(.876f,.044f,.677f)),(lacquer[k],new(0,.352f,0),new(.79f,.014f,.59f)),
                    (Ivory,new(0,.362f,0),new(.63f,.012f,.39f)),(Ivory,new(0,.16f,.327f),new(.58f,.18f,.011f)));
                casesByKind[k]=Assembly("Order case",(Chestnut,new(0,.36f,0),new(.93f,.72f,.82f)),
                    (Ivory,new(0,.39f,.415f),new(.54f,.36f,.018f)),(lacquer[k],new(0,.62f,0),new(.94f,.08f,.83f)),
                    (Brass,new(-.32f,.36f,0),new(.05f,.74f,.84f)),(Brass,new(.32f,.36f,0),new(.05f,.74f,.84f)));
            }
            openTin=Assembly("Open tin",(Aluminium,new(0,.024f,0),new(.85f,.048f,.65f)),
                (Aluminium,new(0,.14f,.31f),new(.85f,.28f,.03f)),(Aluminium,new(0,.14f,-.31f),new(.85f,.28f,.03f)),
                (Aluminium,new(.41f,.14f,0),new(.03f,.28f,.6f)),(Aluminium,new(-.41f,.14f,0),new(.03f,.28f,.6f)));
            var bag=new BakeryMesh();
            bag.Layer(Vector3.zero,.45f,.31f,.08f,Porcelain,8);bag.Layer(new(0,.08f,0),.49f,.36f,.61f,Ivory,8);
            bag.Layer(new(0,.69f,0),.39f,.18f,.07f,Ivory,8);bag.Layer(new(0,.76f,0),.41f,.032f,.029f,Chestnut,4);
            bag.Layer(new(0,.32f,0),.5f,.37f,.14f,Enamel,8);
            sack=Keep(bag.Bake("Mill sack"));
            sheet=Assembly("Rolled dough",(Iron,new(0,.035f,0),new(1.13f,.07f,.84f)),(new Color32(255,220,150,255),new(0,.102f,0),new(1.05f,.067f,.76f)));
        }
        void ProductStations(){
            roller=Drum("Rotary cutter",new(31,13.45f,-31),.63f,1.16f,Brass);
            roller.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4;
                Detail("Die bar",new(.5f*Mathf.Cos(a),0,.5f*Mathf.Sin(a)),new(.063f,.99f,.063f),Copper,roller);
            }
            foreach(float side in new[]{-1f,1f})Fit(Enamel,31,12.74f,-31+side*.68f,.18f,1.48f,.17f);
            // The last vessel is a separate cream depositor.
            foreach(float z in new[]{-7.24f,-7f,-6.76f})creamJets.Add(Detail("Cream pipe",new(40,7.85f,z),new(.07f,1.51f,.07f),Ivory,works));
            Fit(Enamel,18,6.47f,-5.49f,1.21f,.94f,.83f);
            Fit(Iron,18,6.944f,-5.49f,1.04f,.04f,.68f);
            WorkText(works,"REWORK",new(18,6.62f,-5.065f),.12f,.94f,Ivory);
            var crumbs=new BakeryMesh();
            for(int i=0;i<15;i++)crumbs.Layer(new((i%5-2)*.178f,0,(i/5-1)*.194f),.076f,.081f,.046f,i%2==0?Cacao:Gold,6);
            rejects=Moving(Keep(crumbs.Bake("Rework biscuits")),works,Vector3.zero);
            Fit(Enamel,18,8.36f,-13,1.74f,.32f,.65f);
            foreach(float side in new[]{-1f,1f})Fit(Enamel,18+side*.75f,7.15f,-13,.12f,2.3f,.12f);
            closer=Moving(Assembly("Lid press",(Brass,Vector3.zero,new(.94f,.18f,.77f)),(Iron,new(0,.45f,0),new(.16f,.9f,.16f))),works,new(18,7.68f,-13));
            foreach(var label in new[]{("FLOUR",14.4f),("BUTTER",19.5f),("SUGAR",24.7f)}){
                Fit(Enamel,label.Item2,12.77f,-28.42f,1.66f,.35f,.08f);
                WorkText(works,label.Item1,new(label.Item2,12.77f,-28.364f),.158f,1.48f,Ivory);
            }
            for(int j=0;j<4;j++){
                Moving(sack,works,new(12.9f+j,12,-30));
                Fit(Chestnut,17.89f+j*1.08f,12.36f,-29.23f,1.03f,.72f,.93f);
                Fit(new Color32(255,217,108,255),17.89f+j*1.08f,13.01f,-29.23f,.96f,.58f,.84f);
            }
            for(int i=0;i<3;i++){
                float x=23.4f+i*1.3f;
                Drum("Sugar barrel",new(x,12.67f,-29.3f),1.12f,1.34f,Chestnut);
                foreach(float y in new[]{12.12f,13.19f})Drum("Hoop",new(x,y,-29.3f),1.15f,.069f,Iron);
                Drum("Caster sugar",new(x,13.34f,-29.3f),1.03f,.04f,Ivory);
            }
        }
        Mesh ProductAt(WorksFlow.Route b,int id,Vector3 p){
            var f=factory;int k=f.Get(id).kind;
            if(b==f.mill)return sack;
            if(b==f.mixer)return p.x<17?sack:sheet;
            if(b==f.oven)return p.x<33?sheet:batchModels[k,p.x<40?0:p.x<51?1:2];
            if(b==f.down||b==f.cool)return batchModels[k,2];
            if(b==f.chocolate)return batchModels[k,p.x<(k==2?40:48)?3:2];
            if(b==f.inspect)return batchModels[k,id%17==0?5:3];
            if(b==f.packing)return p.z>-13?filled[k]:wraps[k];
            if(b==f.cases||b==f.warehouse)return casesByKind[k];
            return b==f.returns?emptyPan:openTin;
        }
        static void SwapProduct(Transform item,Mesh mesh){
            var filter=item.GetComponent<MeshFilter>();
            if(filter.sharedMesh!=mesh)filter.sharedMesh=mesh;
        }
        bool AtValve(float x,int kind){
            var f=factory;var line=f.chocolate;
            for(int i=0;i<line.slots.Length;i++){
                int id=line.slots[i];
                if(id!=0 && f.Get(id).kind==kind && Mathf.Abs(63-2*(i+line.phase)-x)<.51f)return true;
            }
            return false;
        }
        void MoveProducts(){
            var f=factory;
            roller.localRotation=Quaternion.Euler(90,0,0)*Quaternion.Euler(0,360*f.oven.phase,0);
            float u=(f.elapsed-f.rejectTime)/1.6f;
            float stamp=Mathf.Clamp01(1-Mathf.Abs(f.packing.phase-3f/23)*5);
            closer.localPosition=new(18,7.77f-(f.packing.slots[3]==0?0:.31f*stamp),-13);
            if(rejects.gameObject.activeSelf!=(u<1))rejects.gameObject.SetActive(u<1);
            if(u<1){
                rejects.localPosition=new(18,7.11f-.15f*u*u,-7+1.52f*u);
                rejects.localScale=Vector3.one*(1-.45f*u);
            }
            bool creamOn=AtValve(40,2);
            foreach(var jet in creamJets)if(jet.gameObject.activeSelf!=creamOn)jet.gameObject.SetActive(creamOn);
            bool flow=AtValve(48,0);
            foreach(var jet in streams)if(jet.gameObject.activeSelf!=flow)jet.gameObject.SetActive(flow);
            if(f.hook>0)SwapProduct(crane.load,casesByKind[f.Get(f.hook).kind]);
            for(int i=0;i<6;i++){
                int id=i==f.loaded && f.hoist>=0?f.hook:f.wagon[i];
                if(id!=0)SwapProduct(crane.cargo[i],casesByKind[f.Get(id).kind]);
            }
        }
    }
}
