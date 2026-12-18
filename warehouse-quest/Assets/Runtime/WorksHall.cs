using UnityEngine;
using System.Collections.Generic;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        readonly Dictionary<Color,JoinedBoxes> architecture=new();
        JoinedBoxes Parts(Color c){
            if(!architecture.TryGetValue(c,out var set))architecture.Add(c,set=new JoinedBoxes(fixtureCube));
            return set;
        }
        void FinishSection(){
            foreach(var pair in architecture)MillMesh("Works fittings",pair.Value,pair.Key,works,pair.Key!=Daylight && pair.Key!=Glow);
            architecture.Clear();
        }
        static readonly Color32 Daylight=new(194,220,220,255),Glow=new(252,222,156,255);
        void Fit(Color c,float x,float y,float z,float a,float b,float d)=>Parts(c).Add(new(x,y,z),new(a,b,d));
        void Barrier(string title,Vector3 at,Vector3 size){
            var go=WorkPart(title,at,works).gameObject;go.layer=WaitingFloor.SurfaceLayer;
            go.AddComponent<BoxCollider>().size=size;
        }
        void Plate(string title,float x,float y,float z,float width,Color color){
            Fit(Brass,x,y,z,width,.6f,.09f);
            Fit(color,x,y,z+.05f,width-.07f,.53f,.03f);
            WorkText(works,title,new(x,y,z+.071f),.236f,width-.19f,Ivory);
            float ceiling=6*Mathf.Ceil(y/6);
            foreach(float dx in new[]{-.42f,.42f})Fit(Iron,x+width*dx,(y+ceiling)*.5f,z,.034f,ceiling-y,.034f);
        }
        float audioFloor;
        void Hum(string clip,float x,float z,float volume){
            var a=WorkPart(clip,new(x,audioFloor+1.3f,z),works).gameObject.AddComponent<AudioSource>();
            a.playOnAwake=false;a.loop=true;a.clip=Resources.Load<AudioClip>("Radio/"+clip);
            a.volume=volume;a.minDistance=2;a.maxDistance=12;a.spatialBlend=1;a.dopplerLevel=0;
            a.pitch=.92f+.013f*worksSounds.Count;worksSounds.Add(a);
        }
        // The two open stair flights share the west side of the light well.
        // Interpolate elevation continuously so the view never bobs on individual treads.
        bool StairStep(Vector3 from,ref Vector3 delta,out bool allowed){
            allowed=false;
            float x=from.x-WorksX+delta.x,z=from.z+delta.z;
            int n=flight;
            if(n<0){
                if(x<23 || x>35)return false;
                if(Mathf.Abs(z+18)<1.04f)n=0;
                else if(Mathf.Abs(z+22)<1.04f)n=1;
                else return false;
                int near=n==0?0:2;
                if((x<23.15f && storey==near)||(x>34.85f && storey==1))flight=n;
                else return true;
            }
            if(Mathf.Abs(z+18+n*4)>1.045f)return true;
            float h=n==0?(x-23)*.5f:12-(x-23)*.5f;
            h=Mathf.Clamp(h,n*6,n*6+6);
            delta.y=h-walkingHeight;walkingHeight=h;
            viewEyeHeight=VisitorEyeHeight+h;
            if(x<23||x>35){flight=-1;storey=Mathf.RoundToInt(h/6);}
            allowed=true;return true;
        }
        void Deck(float y,float x,float end,float back,float front){
            if(end<=x||front<=back)return;
            var slab=HallBox("Walkable floor",new((x+end)/2,y-.13f,(front+back)/2),
                new(end-x,.26f,front-back),Color.white,true,works,y==6?"mill-oak":"concrete");
            paving.Add(slab.GetComponent<Collider>());
        }
        void Rail(float x,float y,float z,float endX,float endZ,bool solid=true){
            float length=Vector2.Distance(new(x,z),new(endX,endZ));
            int count=Mathf.CeilToInt(length/2);
            for(int i=0;i<=count;i++)Fit(Enamel,Mathf.Lerp(x,endX,(float)i/count),y+.53f,Mathf.Lerp(z,endZ,(float)i/count),.074f,1.06f,.074f);
            foreach(float h in new[]{.48f,1.06f})Parts(Brass).Beam(new(x,y+h,z),new(endX,y+h,endZ),.056f);
            if(solid)Barrier("Guard rail",new((x+endX)/2,y+.65f,(z+endZ)/2),new(Mathf.Abs(endX-x)+.06f,1.3f,Mathf.Abs(endZ-z)+.06f));
        }
        void Floors(int n){
            float y=6*n;
            // Split the slabs around freight wells. The public perimeter stays continuous.
            if(n==0)Deck(y,0,75,-40,0);
            else{
                Deck(y,0,75,-40,-32);
                Deck(y,0,14,-32,-29);Deck(y,16,46,-32,-29);Deck(y,48,62,-32,-29);Deck(y,64,75,-32,-29);
                Deck(y,0,75,-29,-25);
                Deck(y,0,4,-25,-15);Deck(y,6,23,-25,-15);
                Deck(y,4,6,-25,-21);Deck(y,4,6,-19,-15);
                Deck(y,35,41,-25,-15);Deck(y,49,75,-25,-15);
                if(n==1){
                    Deck(y,0,75,-15,-8);Deck(y,0,4,-8,-6);Deck(y,6,75,-8,-6);Deck(y,0,75,-6,0);
                }else{
                    Deck(y,0,75,-15,-8);Deck(y,0,20,-8,-6);Deck(y,22,75,-8,-6);Deck(y,0,75,-6,0);
                }
                foreach(float x in new[]{23,41})foreach(float z in new[]{-15,-25})Rail(x,y,z,x+(x==23?12:8),z);
                foreach(float x in new[]{41,49})Rail(x,y,-25,x,-15);
                for(int side=0;side<2;side++){
                    float x=side==0?23:35;
                    bool first=n==1 && side==1,second=(n==1&&side==1)||(n==2&&side==0);
                    Rail(x,y,-25,x,-23.26f);
                    Rail(x,y,-20.74f,x,-19.26f);
                    Rail(x,y,-16.74f,x,-15);
                    if(!first)Rail(x,y,-19.26f,x,-16.74f);
                    if(!second)Rail(x,y,-23.26f,x,-20.74f);
                }
                // Close unused shaft openings on the uppermost floor.
                if(n==1)Deck(y,62,64,-32,-29);
                if(n==2){Deck(y,14,16,-32,-29);Deck(y,46,48,-32,-29);}
            }
            if(n==0){
                Barrier("Under stair",new(29.35f,2,-18),new(11.3f,4,2.56f));
                foreach(float z in new[]{-19.3f,-16.7f})Rail(23,0,z,35,z);
                Rail(35,0,-19.3f,35,-16.7f);
            }
            foreach(float z in new[]{-.12f,-39.88f}){
                Fit(Enamel,37.5f,y+.55f,z,75,1.1f,.18f);
                for(int j=0;j<15;j++){
                    float x=j*5+2.5f;
                    Fit(Daylight,x,y+3.22f,z,4.16f,3.53f,.07f);
                    for(int k=-2;k<=2;k++){
                        Fit(Iron,x+k*1.03f,y+3.22f,z,.05f,3.56f,.16f);
                        Fit(Iron,x,y+3.22f+k*.87f,z,4.2f,.05f,.16f);
                    }
                    Fit(Ivory,x,y+1.43f,z,4.39f,.13f,.35f);
                }
            }
            for(int k=0;k<10;k++){
                float x=3.7f+7.5f*k;
                if(x>23&&x<49 && (x<35||x>41) && n<2)continue;
                Fit(Enamel,x,y+5.5f,-20,.19f,.32f,40);
                foreach(float z in new[]{-4f,-13f,-26f,-36f}){
                    Fit(Iron,x,y+5.15f,z,.045f,.87f,.045f);
                    Fit(n==2?Copper:Enamel,x,y+4.76f,z,1.39f,.19f,.69f);
                    Fit(Glow,x,y+4.64f,z,1.24f,.06f,.57f);
                }
            }
            foreach(float z in new[]{-14.92f,-25.08f})
                foreach(float x in new[]{23f,35f,41f,49f}){
                    Fit(Enamel,x,y+2.9f,z,.26f,5.8f,.26f);
                    Fit(Brass,x,y+.49f,z,.32f,.22f,.32f);
                    Barrier("Column",new(x,y+1,z),new(.34f,2,.34f));
                }
            foreach(float z in new[]{-13.11f,-26.9f})Fit(Brass,37.4f,y+.004f,z,74,.008f,.057f);
            FinishSection();
        }
        void Flights(){
            for(int n=0;n<2;n++){
                float z=-18-4*n,lo=n*6;
                float X(float t)=>n==0?23+t:35-t;
                for(int j=0;j<36;j++){
                    float x=X((j+.5f)/3);
                    Fit(Chestnut,x,lo+(j+1)/6f-.065f,z,.337f,.13f,2.52f);
                    Fit(Brass,x,lo+(j+1)/6f,z,.035f,.012f,2.51f);
                    if(j%4==0)foreach(float dz in new[]{-1.23f,1.23f})Fit(Iron,x,lo+(j+.5f)/6+.5f,z+dz,.06f,1.14f,.06f);
                }
                foreach(float dz in new[]{-1.23f,1.23f}){
                    Parts(Enamel).Beam(new(X(0),lo-.11f,z+dz),new(X(12),lo+5.89f,z+dz),.17f);
                    Parts(Brass).Beam(new(X(0),lo+1.06f,z+dz),new(X(12),lo+7.06f,z+dz),.076f);
                }
            }
        }
        void BuildWorks(){
            works=WorkPart("Millbrook • Great Hall",new(WorksX,0,0),transform);
            foreach(float z in new[]{0f,-40f})HallBox("Brickwork",new(37.5f,9,z),new(75,18,.16f),Color.white,true,works,"mill-brick");
            foreach(float z in new[]{-8.5f,-31.5f})HallBox("West wall",new(0,9,z),new(.16f,18,17),Color.white,true,works,"mill-brick");
            HallBox("West lintel",new(0,11.4f,-20),new(.16f,13.2f,6),Color.white,true,works,"mill-brick");
            HallBox("East wall",new(75,9,-20),new(.16f,18,40),Color.white,true,works,"mill-brick");
            Fit(Iron,37.5f,18.05f,-20,75,.1f,40);
            for(int i=0;i<3;i++)Floors(i);
            Flights();BuildProps();BuildDock();BuildProduction();BuildRail();DressWorks();FinishSection();DressMorning();
        }
    }
}
