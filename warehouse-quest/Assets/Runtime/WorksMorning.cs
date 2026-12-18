using System.Collections.Generic;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        readonly Dictionary<Material,Material> millPaint=new();
        readonly List<(Transform hour,Transform minute)> factoryClocks=new();
        void DressMorning(){
            InstallMillSounds();
            ClockAt(23,12,-28.42f);
            ClockAt(28,6,-27.45f);
            ClockAt(64,0,-18.05f);
            foreach(var person in staff)fixtures.Shadow(person.Base,new(0,.021f,0),.8f,.61f);
            // Enamel department signs face both directions along the aisle.
            foreach(float x in new[]{16f,31f,56f}){
                foreach(float side in new[]{-1f,1f}){
                    int stage=(x==16?2:x==31?3:4)+(side<0?1:0);
                    string title=stage switch{2=>"FLOUR MILL",3=>"MIXING",4=>"BAKEHOUSE",_=>"COOLING LIFT"};
                    string number="0"+stage;
                    void Inscription(string value,float y,float size,Color c){
                        var text=WorkText(works,value,new(x+side*.134f,y,-27.90f),size,3.62f,c);
                        text.transform.localRotation=Quaternion.Euler(0,-90*side,0);
                    }
                    Inscription("M I L L B R O O K",17.28f,.152f,Ivory);
                    Inscription(title,16.66f,.398f,Ivory);
                    Inscription(number,15.89f,.322f,Gold);
                }
                foreach(float y in new[]{16.19f,17.01f})Fit(Brass,x,y,-27.9f,.261f,.029f,3.46f);
            }
            // Small paperwork stations on the packing tables. Keep the gangways clear.
            for(int i=0;i<4;i++){
                float x=21+5.1f*i;
                for(int j=0;j<4;j++){
                    float a=x+j*.76f;
                    Fit(Chestnut,a,7.282f,-31.1f,.08f,.017f,.516f);
                    Fit(Ivory,a,7.284f,-31.1f,.666f,.016f,.048f);
                    Fit(lacquer[i],a,7.191f,-30.835f,.245f,.101f,.025f);
                }
                // Stacked samples from the four recipes.
                Moving(wraps[i],works,new(x+2.90f,7.045f,-31.12f)).localScale=Vector3.one*.48f;
            }
            // The foreman's half-finished ledger, pencil and enamel mug.
            const float tx=18.42f,tz=-27.78f;
            Fit(Chestnut,18.555f,.898f,tz,1.195f,.104f,.632f);
            Fit(Brass,18.555f,.88f,tz+.319f,1.195f,.025f,.023f);
            foreach(float leg in new[]{18.06f,19.05f})
                foreach(float z in new[]{tz-.25f,tz+.25f})Fit(Enamel,leg,.425f,z,.077f,.85f,.077f);
            Barrier("Writing desk",new(18.555f,.48f,tz),new(1.195f,.96f,.632f));
            fixtures.Shadow(works,new(18.555f,.012f,tz),1.22f,.68f);
            Fit(Chestnut,tx,.981f,tz,.62f,.062f,.33f);
            foreach(float x in new[]{tx-.14f,tx+.14f}){
                Fit(Ivory,x,1.019f,tz,.27f,.03f,.307f);
                for(int j=0;j<6;j++)Fit(SlateBlue,x,1.036f,tz-.094f+j*.039f,.209f,.003f,.004f);
            }
            Fit(Gold,tx-.08f,1.046f,tz-.01f,.017f,.016f,.225f);
            Fit(Berry,tx-.08f,1.046f,tz+.108f,.017f,.016f,.018f);
            Drum("Enamel mug",new(18.83f,1.029f,tz),.153f,.158f,Porcelain);
            Drum("Enamel rim",new(18.83f,1.11f,tz),.161f,.018f,SlateBlue);
            Drum("Morning tea",new(18.83f,1.121f,tz),.134f,.008f,Chestnut);
            foreach(float y in new[]{.99f,1.07f})Fit(Porcelain,18.932f,y,tz,.062f,.017f,.016f);
            Fit(Porcelain,18.963f,1.03f,tz,.017f,.096f,.016f);
            // Supply notices on the office side walls.
            foreach(int side in new[]{-1,1}){
                float x=21.5f+side*3.553f;
                Fit(Chestnut,x,1.96f,-29.36f,.094f,1.51f,2.32f);
                Fit(Brass,x-side*.055f,2.63f,-29.36f,.028f,.036f,2.18f);
                for(int j=0;j<3;j++){
                    float z=-30.06f+j*.69f;
                    Fit(Ivory,x-side*.056f,2.01f,z,.022f,1.007f,.57f);
                    Fit(lacquer[(j+1+side)%4],x-side*.073f,2.31f,z,.016f,.098f,.46f);
                    Fit(Berry,x-side*.084f,2.45f,z,.034f,.041f,.041f);
                    for(int k=0;k<6;k++)Fit(SlateBlue,x-side*.072f,2.16f-k*.087f,z,.013f,.015f,.42f-(k%3)*.053f);
                }
            }
            // Cast iron doors and pulls below the glowing oven slits.
            for(int j=0;j<3;j++)for(int k=-1;k<=1;k++){
                float x=39+7*j+2.19f*k;
                Fit(Brass,x,13.9f,-29.52f,.69f,.058f,.062f);
                foreach(float dx in new[]{-.3f,.3f})Fit(Iron,x+dx,13.9f,-29.57f,.078f,.093f,.13f);
                foreach(float dx in new[]{-.81f,.81f})foreach(float dy in new[]{-.42f,.42f})
                    Fit(Brass,x+dx,14.16f+dy,-29.576f,.066f,.066f,.045f);
                Fit(Brass,x,14.53f,-29.57f,.43f,.17f,.044f);
                WorkText(works,"0"+(2+j*3+k),new(x,14.53f,-29.54f),.113f,.36f,Iron);
            }
            foreach(float x in new[]{19f,23f,27f}){
                Fit(Iron,x,15.65f,-32.055f,.92f,.35f,.27f);
                Fit(Brass,x,15.65f,-31.91f,.87f,.3f,.04f);
                WorkText(works,"MILLBROOK",new(x,15.65f,-31.876f),.111f,.76f,Iron);
            }
            // Fluted shades and suspension rails above the four packing benches.
            foreach(float z in new[]{-11f,-16f,-21f,-26f}){
                Fit(Enamel,16.5f,8.29f,z,1.52f,.113f,3.42f);
                foreach(float dx in new[]{-.71f,.71f})Fit(Enamel,16.5f+dx,8.17f,z,.091f,.217f,3.42f);
                foreach(float dz in new[]{-1.32f,1.32f})Fit(Brass,16.5f,10.05f,z+dz,.042f,3.46f,.042f);
            }
            // Painted wagon trim, locomotive steps and headlamps stay with the moving train.
            foreach(float side in new[]{-1f,1f}){
                Detail("Wagon lining",new(71.5f+1.527f*side,1.47f,-20),new(.033f,.051f,11.46f),Brass,train);
                Detail("Cab step",new(71.5f+1.364f*side,.923f,-27),new(.25f,.133f,1.91f),Iron,train);
                Detail("Cab lining",new(71.5f+1.29f*side,1.75f,-27),new(.042f,.079f,1.94f),Brass,train);
                Detail("Lamp",new(71.5f+.92f*side,1.36f,-30.16f),new(.26f,.26f,.11f),Glow,train);
            }
            Detail("Cab roof",new(71.5f,3.16f,-27),new(2.86f,.17f,2.28f),Iron,train);
            FinishSection();
            // Only remap the tour's opaque surfaces. The menu, type, shadows and other
            // activities retain their original shaders, even when sharing a palette.
            var shader=Resources.Load<Shader>("MillMorning");
            foreach(var renderer in works.GetComponentsInChildren<MeshRenderer>(true)){
                var original=renderer.sharedMaterial;
                if(!original || original.shader!=surface.shader)continue;
                if(!millPaint.TryGetValue(original,out var lit)){
                    lit=new Material(original){shader=shader};
                    lit.SetVector("_Origin",works.position);
                    if(original==model.Flat(Daylight,false))lit.SetFloat("_Glass",1);
                    millPaint.Add(original,lit);
                }
                renderer.sharedMaterial=lit;
            }
        }
        void ClockAt(float x,float floor,float z){
            var c=new Vector3(x,floor+4.33f,z);
            foreach(float dx in new[]{-.32f,.32f})Fit(Iron,x+dx,floor+4.76f,z,.061f,2.44f,.067f);
            void Disk(string id,float width,float depth,Color32 tint){
                var part=Drum(id,c+Vector3.forward*depth,width,.054f,tint);
                part.localRotation=Quaternion.Euler(90,0,0);
            }
            Disk("Station clock",1.43f,0,Iron);
            Disk("Clock bezel",1.34f,.047f,Brass);
            Disk("Clock dial",1.25f,.085f,Ivory);
            for(int k=0;k<12;k++){
                float angle=k*Mathf.PI/6;
                Vector3 axis=new(-Mathf.Sin(angle),Mathf.Cos(angle),0);
                Parts(Iron).Beam(c+Vector3.forward*.122f+axis*.58f,c+Vector3.forward*.122f+axis*(k%3==0?.45f:.5f),k%3==0?.046f:.024f);
            }
            Transform Hand(float length,float width,float d){
                var pivot=WorkPart("Clock hand",c+Vector3.forward*d,works);
                Detail("Hand",new(0,length*.42f,0),new(width,length,.022f),Iron,pivot);
                return pivot;
            }
            factoryClocks.Add((Hand(.35f,.065f,.156f),Hand(.5f,.038f,.19f)));
            Disk("Clock spindle",.091f,.212f,Berry);
        }
        void MorningTime(){
            float minutes=7*60+15+factory.elapsed/60;
            foreach(var clock in factoryClocks){
                clock.hour.localRotation=Quaternion.Euler(0,0,minutes*.5f);
                clock.minute.localRotation=Quaternion.Euler(0,0,minutes*6);
            }
        }
    }
}
