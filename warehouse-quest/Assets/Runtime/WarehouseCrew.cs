using System.Collections.Generic;
using UnityEngine;

namespace FirstShift
{
    // Rigid weights keep the uniform, gloves and boots crisp. Each worker uses
    // one skinned mesh, including the parcel that moves between worktops.
    internal sealed class WarehouseCrew
    {
        readonly Transform root,body,head,box;
        readonly Transform[] limbs=new Transform[12];
        readonly float start,offset;
        readonly List<Transform> bones=new();
        readonly List<Vector3> v=new();
        readonly List<Color32> colours=new();
        readonly List<int> tris=new();
        readonly List<BoneWeight> weights=new();
        readonly Mesh mesh;
        static readonly Color32 Blue=new(38,59,76,255), Dark=new(24,34,43,255), Silver=new(231,238,213,255);
        Transform Joint(string name,Transform parent){
            var t=new GameObject(name).transform;t.SetParent(parent,false);bones.Add(t);return t;
        }
        void Vertex(Transform joint,Vector3 p,Color32 col){
            v.Add(p);colours.Add(col);weights.Add(new BoneWeight{boneIndex0=bones.IndexOf(joint),weight0=1});
        }
        void Quad(int a,int b,int c,int d){tris.Add(a);tris.Add(b);tris.Add(c);tris.Add(a);tris.Add(c);tris.Add(d);}
        void Section(Transform joint,Vector3 at,Vector3 size,Color32 colour,float taper=1,int sides=10){
            float radius=sides==4?.7071068f:.5f;
            for(int k=0;k<sides;k++){
                int a=v.Count;
                for(int j=0;j<2;j++){
                    float angle=(k+j+.5f)*Mathf.PI*2/sides;
                    float x=Mathf.Cos(angle)*radius*size.x,z=Mathf.Sin(angle)*radius*size.z;
                    Vertex(joint,at+new Vector3(x,-size.y/2,z),colour);
                    Vertex(joint,at+new Vector3(x*taper,size.y/2,z*taper),colour);
                }
                Quad(a,a+1,a+3,a+2);
                Vertex(joint,at+Vector3.up*size.y*.5f,colour);
                Vertex(joint,at-Vector3.up*size.y*.5f,colour);
                tris.Add(a+4);tris.Add(a+3);tris.Add(a+1);
                tris.Add(a+5);tris.Add(a);tris.Add(a+2);
            }
        }
        void Block(Transform joint,Vector3 at,Vector3 size,Color32 colour)=>Section(joint,at,size,colour,1,4);
        // Cross-sections in local metres, ordered from bottom to top.
        // Share the ring vertices for rounded shading. Keep the flat trim separate.
        void Form(Transform joint,Color32 colour,params (float y,float width,float depth,float z)[] rings){
            const int sides=12;
            int first=v.Count;
            foreach(var r in rings){
                int row=v.Count;
                for(int k=0;k<sides;k++){
                    float angle=k*(Mathf.PI*2/sides);
                    Vertex(joint,new Vector3(.5f*r.width*Mathf.Sin(angle),r.y,r.z+.5f*r.depth*Mathf.Cos(angle)),colour);
                }
                if(row==first)continue;
                for(int k=0;k<sides;k++){
                    int a=row+k,b=row+(k+1)%sides;
                    Quad(a-sides,b-sides,b,a);
                }
            }
            int last=v.Count-sides;
            for(int k=1;k<sides-1;k++){
                tris.Add(first);tris.Add(first+k+1);tris.Add(first+k);
                tris.Add(last);tris.Add(last+k);tris.Add(last+k+1);
            }
        }
        // Vertex colours keep the fitted parts in the existing skinned draw.
        void Import(string asset,params Transform[] sections){
            var data=Resources.Load<TextAsset>("Crew/"+asset);
            using var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(data.bytes));
            foreach(var joint in sections){
                int start=v.Count,count=reader.ReadInt32(),indices=reader.ReadInt32();
                for(int i=0;i<count;i++)
                    Vertex(joint,new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle()),
                        new(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),255));
                for(int i=0;i<indices;i++)tris.Add(start+reader.ReadUInt16());
            }
        }
        void Face(bool orange,bool picker,Material material,bool bakery){
            Import(picker?"Picker":orange?"Dispatch":"Receiving",head);
            if(bakery){
                Form(head,new Color32(246,235,203,255),(.054f,.189f,.209f,0),(.088f,.205f,.226f,-.005f),(.146f,.19f,.195f,-.015f),(.155f,.148f,.167f,-.018f));
                Section(head,new(0,.066f,0),new(.194f,.014f,.215f),Blue,1,16);
            }else Equipment.Install(head,material,"Helmet",new(0,.062f,.002f),new(.96f,.96f,.84f));
            // Open frames keep the eyes visible without a transparency pass.
            var frame=new Color32(40,54,65,255);
            void Rim(Vector3 a,Vector3 b,float width,Color32 colour){
                int begin=v.Count;
                Block(head,Vector3.zero,new(width,width,(b-a).magnitude+width*.5f),colour);
                var turn=Quaternion.FromToRotation(Vector3.forward,b-a);
                for(int i=begin;i<v.Count;i++)v[i]=(a+b)*.5f+turn*v[i];
            }
            Rim(new(-.011f,.005f,.104f),new(.011f,.005f,.104f),.004f,frame);
            foreach(float s in new[]{-1f,1f}){
                Vector3 top=new(s*.009f,.013f,.104f),corner=new(s*.066f,.013f,.087f);
                Vector3 bottom=new(s*.014f,-.016f,.101f),edge=new(s*.064f,-.015f,.084f);
                Rim(top,corner,.004f,frame);
                Rim(bottom,edge,.0025f,SteelTrim);
                Rim(top,bottom,.003f,frame);
                Rim(corner,edge,.003f,frame);
                Rim(corner,new(s*.077f,.008f,-.003f),.006f,frame);
                Rim(new(s*.071f,.012f,.079f),new(s*.073f,.011f,.064f),.004f,new(248,175,35,255));
            }
        }
        void Jacket(Color32 vest,Color32 skin){
            Form(body,Blue,(-.09f,.29f,.20f,0),(-.032f,.366f,.259f,0),(.096f,.334f,.228f,0));
            Form(body,vest,(.062f,.381f,.278f,0),(.115f,.375f,.27f,0),(.235f,.363f,.258f,0),
                (.39f,.422f,.289f,0),(.474f,.437f,.268f,0),(.524f,.361f,.221f,0),(.554f,.186f,.178f,0));
            Section(body,new(0,.154f,0),new(.383f,.052f,.28f),Silver,.993f,12);
            Section(body,new(0,.055f,0),new(.386f,.044f,.283f),Dark,1,12);
            Section(body,new(0,.541f,0),new(.196f,.056f,.185f),Blue,.89f);
            Form(body,skin,(.54f,.122f,.13f,0),(.573f,.111f,.12f,0),(.615f,.099f,.104f,-.003f),(.665f,.105f,.101f,-.006f));
            Block(body,new(0,.476f,.154f),new(.019f,.042f,.009f),SteelTrim);
            Block(body,new(0,.056f,.144f),new(.06f,.036f,.012f),SteelTrim);
            foreach(float s in new[]{-1f,1f}){
                Block(body,new(s*.147f,.065f,.085f),new(.076f,.093f,.068f),Dark);
                Block(body,new(s*.147f,.088f,.123f),new(.079f,.034f,.012f),Blue);
                // Reflective braces wrap the shoulders rather than standing off the chest.
                foreach(float front in new[]{-1f,1f}){
                    int i=v.Count;
                    foreach(var r in new[]{(.165f,.105f,.119f),(.24f,.103f,.115f),(.39f,.127f,.133f),(.474f,.135f,.125f),(.525f,.113f,.097f),(.548f,.074f,.037f),(.551f,.067f,0f)}){
                        int a=v.Count;
                        foreach(float edge in new[]{-1f,1f}){
                            float depth=r.Item3==0?0:r.Item3-edge*.012f;
                            Vertex(body,new(s*(r.Item2+edge*.021f),r.Item1,front*depth),Silver);
                        }
                        if(a==i)continue;
                        if(s*front>0)Quad(a-2,a-1,a+1,a);else Quad(a-1,a-2,a,a+1);
                    }
                }
            }
            Block(body,new(0,.301f,.139f),new(.013f,.426f,.024f),Blue);
            Block(body,new(.089f,.382f,.145f),new(.093f,.072f,.018f),Dark);
            Block(body,new(.089f,.382f,.156f),new(.082f,.06f,.005f),Silver);
            Block(body,new(.11f,.382f,.16f),new(.028f,.041f,.004f),Blue);
            for(int n=0;n<3;n++)Block(body,new(.073f,.395f-.012f*n,.16f),new(.033f,.005f,.004f),SteelTrim);
            Block(body,new(-.092f,.36f,.15f),new(.071f,.115f,.047f),Dark);
            Block(body,new(-.112f,.456f,.148f),new(.009f,.084f,.009f),Blue);
            Block(body,new(-.092f,.389f,.175f),new(.045f,.018f,.005f),new(239,174,52,255));
            for(int n=0;n<4;n++)Block(body,new(-.092f,.358f-.009f*n,.175f),new(.048f,.004f,.004f),SteelTrim);
        }
        static readonly Color32 SteelTrim=new(116,135,150,255);
        public WarehouseCrew(Transform parent,Material material,float start,float offset,bool orange,bool picker=false,bool bakery=false){
            this.start=start;this.offset=offset;
            root=Joint(picker?"Bench colleague":orange?"Outbound colleague":"Inbound colleague",parent);
            body=Joint("Torso",root);head=Joint("Head",body);box=Joint("Transfer carton",root);
            var vest=orange?new Color32(246,112,29,255):new Color32(214,224,55,255);
            var skin=orange?new Color32(138,87,56,255):picker?new Color32(205,141,99,255):new Color32(212,149,98,255);
            if(bakery){
                var coat=orange?new Color32(65,97,94,255):new Color32(238,226,195,255);
                Form(body,coat,(-.12f,.391f,.266f,0),(.05f,.385f,.276f,0),(.24f,.372f,.28f,0),(.46f,.426f,.287f,0),(.51f,.39f,.225f,0),(.56f,.14f,.155f,0));
                Form(body,skin,(.54f,.122f,.13f,0),(.645f,.102f,.107f,0));
                Section(body,new(0,.54f,0),new(.19f,.05f,.176f),coat,.87f);
                for(int n=0;n<4;n++)Block(body,new(0,.42f-n*.084f,.144f),new(.015f,.015f,.009f),Dark);
                Block(body,new(-.098f,.36f,.127f),new(.078f,.069f,.016f),coat);
            }else Jacket(picker?new Color32(249,173,39,255):vest,skin);
            Face(orange,picker,material,bakery);
            for(int side=0;side<2;side++){
                float sign=side==0?-1:1;
                int j=side*6;
                var thigh=limbs[j]=Joint("Thigh",root);
                var shin=limbs[j+1]=Joint("Calf",root);
                var boot=limbs[j+2]=Joint("Boot",root);
                var upper=limbs[j+3]=Joint("Sleeve",root);
                var fore=limbs[j+4]=Joint("Forearm",root);
                var glove=limbs[j+5]=Joint("Glove",root);
                if(bakery){
                    var cloth=orange?new Color32(65,97,94,255):new Color32(238,226,195,255);
                    Section(thigh,new(0,.217f,0),new(.171f,.47f,.173f),Blue,.87f);
                    Section(shin,new(0,.21f,0),new(.139f,.45f,.152f),Blue,.92f);
                    Section(upper,new(0,.144f,0),new(.144f,.37f,.145f),cloth,.84f);
                    Section(fore,new(0,.143f,0),new(.115f,.323f,.119f),cloth,.77f);
                }else{
                Import(picker?"PickerWorkwear":"Workwear",thigh,shin,upper,fore);
                Block(thigh,new(sign*.077f,.209f,0),new(.044f,.153f,.13f),Dark);
                Block(thigh,new(sign*.079f,.166f,0),new(.053f,.053f,.14f),Blue);
                Section(shin,new(0,.304f,0),new(.14f,.042f,.15f),Silver);
                }
                Form(boot,Dark,(-.093f,.153f,.274f,.053f),(-.037f,.146f,.267f,.05f),(-.016f,.138f,.235f,.04f),(.021f,.129f,.155f,.003f),(.084f,.132f,.145f,0));
                Form(boot,SteelTrim,(-.099f,.144f,.273f,.052f),(-.078f,.155f,.281f,.052f));
                Block(boot,new(0,.028f,.074f),new(.06f,.045f,.013f),Blue);
                if(!bakery)Section(upper,new(0,.163f,0),new(.158f,.042f,.16f),Silver);
                Section(fore,new(0,.266f,0),new(.098f,.047f,.1f),Dark);
                Form(glove,Dark,(-.084f,.047f,.061f,0),(-.055f,.081f,.111f,0),(.036f,.093f,.104f,0),(.07f,.069f,.083f,0));
                Section(glove,new(-sign*.038f,.007f,.042f),new(.042f,.078f,.044f),Blue,.8f,6);
                for(int finger=0;finger<4;finger++)
                    Section(glove,new(-sign*.014f,-.06f,.036f-finger*.024f),new(.056f,.065f-finger*.005f,.023f),Blue,1,6);
            }
            if(bakery){
                var tin=new Color32(142,50,36,255);
                Block(box,new(0,-.052f,0),new(.36f,.14f,.284f),tin);
                Block(box,new(0,.016f,0),new(.366f,.018f,.29f),new(230,181,95,255));
                Block(box,new(0,-.05f,.143f),new(.194f,.067f,.004f),new(252,226,160,255));
                if(!orange)for(int col=-1;col<=1;col++)for(int row=-1;row<=1;row++)
                    Section(box,new(col*.111f,.03f,row*.086f),new(.08f,.028f,.08f),new(213,150,71,255),1,12);
            }else if(!picker){
                Block(box,Vector3.zero,new(.364f,.244f,.305f),new(189,132,77,255));
                var tape=new Color32(230,186,127,255);
                Block(box,new(0,.123f,0),new(.062f,.004f,.307f),tape);
                foreach(float s in new[]{1f,-1f})Block(box,new(0,.091f,s*.153f),new(.062f,.066f,.003f),tape);
                Block(box,new(-.068f,0,.154f),new(.139f,.077f,.004f),Silver);
                Block(box,new(-.09f,.021f,.157f),new(.08f,.008f,.002f),Blue);
                for(int k=0;k<13;k++)Block(box,new(-.126f+k*.009f,-.009f,.157f),new(k%3==0?.006f:.003f,.033f,.002f),Dark);
                for(int k=0;k<2;k++)Block(box,new(.098f+k*.036f,-.019f,.154f),new(.009f,.048f,.003f),Dark);
                Block(box,new(.116f,-.051f,.154f),new(.077f,.009f,.003f),Dark);
            }
            mesh=new Mesh{name="Warehouse uniform"};
            mesh.SetVertices(v);mesh.SetColors(colours);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
            mesh.boneWeights=weights.ToArray();
            var bind=new Matrix4x4[bones.Count];
            for(int i=0;i<bind.Length;i++)bind[i]=Matrix4x4.identity;
            mesh.bindposes=bind;
            var renderer=root.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.bones=bones.ToArray();renderer.rootBone=root;renderer.sharedMesh=mesh;renderer.sharedMaterial=material;
            renderer.localBounds=new Bounds(new(0,1,0),new(2,2.4f,2));renderer.quality=SkinQuality.Bone1;
            v.Clear();weights.Clear();tris.Clear();colours.Clear();
            if(!picker)Pose(0);
        }
        public void Release(){
            if(Application.isPlaying)Object.Destroy(mesh);else Object.DestroyImmediate(mesh);
        }
        void Segment(Transform t,Vector3 a,Vector3 b,float length){
            t.localPosition=a;t.localRotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward,b-a),b-a);
            t.localScale=new(1,(b-a).magnitude/length,1);
        }
        void Bend(int j,Vector3 a,Vector3 b,Vector3 pole,float length){
            var line=b-a;
            var axis=Vector3.ProjectOnPlane(pole,line).normalized;
            var mid=(a+b)*.5f+axis*Mathf.Sqrt(Mathf.Max(0,length*length-line.sqrMagnitude*.25f));
            Segment(limbs[j],a,mid,length);Segment(limbs[j+1],mid,b,length);
            limbs[j+2].localPosition=b;
        }
        // The bench picker uses the same rig, with a scanner in the dominant hand.
        public float Centre=>start+1.2f;
        public Transform Base=>root;
        public Transform ScanningHand=>limbs[5];
        public void Scan(float reach){
            root.localRotation=Quaternion.Euler(0,180,0);
            body.localPosition=new(0,.914f-.014f*reach,0);
            body.localRotation=Quaternion.Euler(5+5*reach,0,0);
            head.localPosition=new(0,.688f,.006f);
            head.localRotation=Quaternion.Euler(10+12*reach,Mathf.Lerp(-16,9,reach),0);
            for(int side=0;side<2;side++){
                int j=side*6;float s=side==0?-1:1;
                Bend(j,body.localPosition+Vector3.right*(s*.092f),new(s*.121f,.1f,s*.052f),Vector3.forward,.424f);
                limbs[j+2].localRotation=Quaternion.Euler(0,s*9,0);
                var shoulder=body.localPosition+body.localRotation*new Vector3(s*.209f,.464f,0);
                var hand=side==0?new Vector3(-.093f+.061f*reach,1.38f-reach*.03f,.325f+.061f*reach):new Vector3(.206f,1.07f,.546f);
                Bend(j+3,shoulder,hand,new(s*.28f,-1,-.46f),.302f);
                limbs[j+5].localRotation=side==0?Quaternion.Euler(13+reach*38,26,0):Quaternion.Euler(43,-8,-6);
            }
        }
        internal void PushTrolley(){
            root.localRotation=Quaternion.Euler(0,90,0);
            for(int side=0;side<2;side++){
                float sign=side==0?-1:1;
                var shoulder=body.localPosition+body.localRotation*new Vector3(sign*.216f,.464f,0);
                Bend(side*6+3,shoulder,new(sign*.215f,1.02f,.268f),new(sign*.3f,-1,-.41f),.302f);
                limbs[side*6+5].localRotation=Quaternion.Euler(48,sign*6,sign*8);
            }
        }
        public void Pose(float seconds,bool scheduled=false,bool idle=false,float clock=0,bool hideParcel=false){
            // The return walk in packing cover is empty. The conveyor owns that carton now.
            box.localScale=hideParcel?Vector3.zero:Vector3.one;
            float t=(seconds+(scheduled?0:offset))%12;
            bool returning=t>=6;
            float phase=t%6;
            float Smooth(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,phase));
            float travel=Mathf.Clamp01((phase-1.6f)/2.8f);
            float turn=Smooth(1,1.6f)-Smooth(4.4f,5);
            float yaw=(returning?-90:90)*turn;
            float glance=Smooth(.72f,1.18f)-Smooth(1.24f,1.72f)-Smooth(4.02f,4.55f)+Smooth(4.64f,5.12f);
            float x=start+2.4f*(returning?1-travel:travel);
            root.localPosition=new(x,0,-14.94f);
            root.localRotation=Quaternion.Euler(0,yaw,0);
            float gait=travel*4*Mathf.PI;
            float moving=Mathf.Clamp01(Mathf.Min(travel,1-travel)*16);
            float lift=Smooth(.15f,.99f)-Smooth(5,5.85f);
            // Approach and let go before turning away. Keep both palms on the
            // carton through the lift and set-down, including the loop boundary.
            float contact=idle?0:returning?1-Smooth(0,.65f)+Smooth(5.15f,6):1;
            float reach=contact*(1-lift);
            float hip=.916f+.014f*Mathf.Cos(gait*2)*moving-.087f*reach+.003f*Mathf.Sin(clock*2+offset);
            body.localPosition=new(0,hip,0);
            body.localRotation=Quaternion.Euler(12*reach+2,Mathf.Sin(gait)*moving*4,-1.8f*Mathf.Cos(gait)*moving);
            head.localPosition=new(0,.688f,.006f);
            head.localRotation=Quaternion.Euler(4+12*reach,idle?Mathf.Sin(clock*.74f+offset)*24:Mathf.Sin(t*2)*6+(returning?-1:1)*glance*25,0);
            var parcel=new Vector3(0,.974f+lift*.163f,.498f-lift*.128f);
            if(returning){
                // Park on each end table before and after crossing the powered roller bed.
                float across=Smooth(1.25f,4.60f);
                float feed=Smooth(.62f,1.26f)-Smooth(4.6f,5.18f);
                var worldOffset=new Vector3(start+2.4f*(1-across)-x,.974f,.498f+feed*.23f);
                parcel=Quaternion.Inverse(root.localRotation)*worldOffset;
            }
            box.localPosition=parcel;
            box.localRotation=returning?Quaternion.Inverse(root.localRotation):Quaternion.identity;
            for(int side=0;side<2;side++){
                float sign=side==0?-1:1;
                float step=gait+side*Mathf.PI;
                float stride=Mathf.Asin(Mathf.Sin(step))*(.3f/Mathf.PI)*2*moving;
                float sole=.1f+.089f*Mathf.Max(0,Mathf.Cos(step))*moving;
                Bend(side*6,new(sign*.09f,hip,0),new(sign*.101f,sole,stride),Vector3.forward,.424f);
                limbs[side*6+2].localRotation=Quaternion.Euler(8*moving*Mathf.Max(0,Mathf.Cos(step))*Mathf.Sin(step),sign*4,0);
                Vector3 shoulder=body.localPosition+body.localRotation*new Vector3(sign*.216f,.464f,0);
                Vector3 rest=new(sign*.266f,hip-.116f,.066f-stride*.61f);
                Vector3 hand=Vector3.Lerp(rest,parcel+new Vector3(sign*.218f,-.04f,.012f),contact);
                // Clear the edge of the transfer table while letting go and reaching back in.
                float clearance=Mathf.Sin(contact*Mathf.PI);
                hand.x+=sign*.055f*clearance;
                hand.y+=.096f*clearance;
                Bend(side*6+3,shoulder,hand,new(sign*.26f,-1,-.42f),.302f);
                limbs[side*6+5].localRotation=Quaternion.Euler(Mathf.Lerp(stride*67,48,contact),sign*6,sign*8);
            }
        }
    }
}
