using UnityEngine;

namespace FirstShift
{
    public sealed class PackingBench
    {
        public readonly Transform tote, scanner;
        public readonly GameObject toteTarget;
        readonly WarehouseCrew picker;
        readonly GameObject scanLight,scanLine;
        readonly BayModel model;
        float cycle;
        static readonly Color Blue=new Color32(54,130,193,255), Navy=new Color32(48,68,78,255),
            Steel=new Color32(132,145,160,255), Vest=new Color32(234,173,60,255);

        public PackingBench(Transform bay,BayModel model){
            this.model=model;
            tote=Group("Blue dispatch tote",bay,new(2.65f,1.005f,4.18f));
            Box(tote,"Bin floor",new(0,.018f,0),new(.48f,.036f,.32f),Navy);
            foreach(float side in new[]{-1f,1f}){
                Box(tote,"Bin wall",new(side*.232f,.122f,0),new(.025f,.205f,.32f),Blue);
                Box(tote,"End wall",new(0,.103f,side*.153f),new(.46f,.18f,.024f),Blue);
                Box(tote,"Grip rim",new(0,.223f,side*.157f),new(.50f,.028f,.034f),Blue);
                foreach(float end in new[]{-.17f,.17f})
                    Box(tote,"Handle bridge",new(end,.198f,side*.152f),new(.106f,.044f,.023f),Blue);
            }
            Box(tote,"Tote label",new(0,.105f,-.169f),new(.18f,.08f,.006f),BayModel.Ivory);
            model.Text(tote,"BENCH B",new(0,.105f,-.175f),.030f,BayModel.Ink,TextAnchor.MiddleCenter);
            BlockFloorRay(tote,new(0,.12f,0),new(.50f,.24f,.34f));
            toteTarget=HitZone.Add(tote,"tote","collectTote",new(0,.12f,0),new(.51f,.26f,.35f),9).gameObject;
            toteTarget.SetActive(false);

            var island=Group("Packing station",bay,new(3.87f,0,2.09f));
            foreach(float z in new[]{-.91f,.82f}){
                Box(island,"Guard post",new(-.44f,.50f,z),new(.07f,1,.07f),Vest);
                Box(island,"Guard foot",new(-.44f,.04f,z),new(.14f,.08f,.14f),Navy);
            }
            foreach(float y in new[]{.50f,.94f})
                Box(island,"Pedestrian guard rail",new(-.44f,y,-.045f),new(.055f,.062f,1.79f),Vest);
            Box(island,"Packing table",new(0,.85f,-.54f),new(.65f,.075f,.59f),Steel);
            foreach(float x in new[]{-.255f,.255f})foreach(float z in new[]{-.76f,-.32f})
                Box(island,"Table leg",new(x,.42f,z),new(.045f,.84f,.045f),Navy);
            Box(island,"Parcel",new(.035f,1.03f,-.53f),new(.41f,.285f,.34f),new Color32(190,150,106,255));
            Box(island,"Parcel tape",new(.03f,1.178f,-.53f),new(.062f,.009f,.34f),new Color32(217,185,134,255));
            Box(island,"Shipping label",new(-.09f,1.18f,-.53f),new(.13f,.008f,.113f),BayModel.Ivory);
            for(int n=0;n<6;n++)Box(island,"Barcode",new(-.138f+.017f*n,1.186f,-.53f),new(n%2==0?.006f:.010f,.003f,.069f),Navy);
            BlockFloorRay(island,new(0,.54f,-.04f),new(.87f,1.08f,1.78f));

            var person=Group("Parcel picker",island,new(0,0,.10f));person.localRotation=Quaternion.identity;
            BlockFloorRay(person,new(0,1.22f,0),new(.42f,.48f,.29f));
            BlockFloorRay(person,new(0,1.58f,-.035f),new(.225f,.28f,.21f));
            scanLine=Box(island,"Barcode read",new(-.09f,1.189f,-.53f),new(.122f,.002f,.006f),Color.red);
            scanLine.GetComponent<Renderer>().sharedMaterial=model.Flat(new Color32(250,66,34,255));
            scanLine.SetActive(false);
            picker=new WarehouseCrew(person,model.Flat(Color.white,true),0,0,false,true);
            picker.Scan(0);
            scanner=Group("Handheld scanner",picker.ScanningHand,new(0,.055f,0));
            Equipment.Install(scanner,model.Flat(Color.white,true),"Reader",Vector3.zero,Vector3.one);
            scanLight=Box(scanner,"Scan indicator",new(0,.074f,-.016f),new(.033f,.007f,.026f),new Color32(149,247,183,255));
            scanLight.SetActive(false);
        }
        internal void Release()=>picker.Release();
        static Transform Group(string name,Transform parent,Vector3 pos){
            var group=new GameObject(name).transform;group.SetParent(parent,false);group.localPosition=pos;return group;
        }
        static void BlockFloorRay(Transform item,Vector3 centre,Vector3 size){
            var collider=item.gameObject.AddComponent<BoxCollider>();
            collider.center=centre;collider.size=size;item.gameObject.layer=WaitingFloor.SurfaceLayer;
        }
        GameObject Box(Transform p,string name,Vector3 pos,Vector3 size,Color col)=>model.Shape(PrimitiveType.Cube,name,p,pos,size,col,true);
        public bool Tick(float elapsed){
            float before=cycle;cycle=(cycle+elapsed)%4.8f;
            float reach=.5f-.5f*Mathf.Cos(cycle/4.8f*Mathf.PI*2);
            picker.Scan(reach);
            // Aim the optical window at the printed barcode throughout the scan.
            Vector3 label=scanLine.transform.position;
            var aim=Quaternion.LookRotation(label-scanner.position,Vector3.up);
            float pitchOffset=Mathf.Atan2(.048f,(label-scanner.position).magnitude)*Mathf.Rad2Deg;
            scanner.rotation=Quaternion.Slerp(scanner.parent.rotation,aim*Quaternion.Euler(pitchOffset,0,0),Mathf.SmoothStep(0,1,reach));
            scanLight.SetActive(cycle>=2.1f&&cycle<2.38f);
            scanLine.SetActive(scanLight.activeSelf);
            return before<2.1f&&cycle>=2.1f;
        }
    }
}
