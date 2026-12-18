using UnityEngine;

namespace FirstShift
{
    public sealed class ReceptionDesk
    {
        public readonly Transform station, root, badge, reader;
        readonly Transform post, foot;
        readonly TextMesh readerText;
        readonly Renderer lamp;
        readonly Material ready, accepted;
        readonly Vector3 resting = new(-.16f,.048f,-.035f);
        public ReceptionDesk(Transform parent,BayModel model)
        {
            station=new GameObject("Reception station").transform;station.SetParent(parent,false);
            root=new GameObject("Reception desk").transform;root.SetParent(station,false);
            root.localPosition=new Vector3(0,-.43f,.43f);
            void Box(string name,Transform p,Vector3 pos,Vector3 size,Color col)=>model.Shape(PrimitiveType.Cube,name,p,pos,size,col);
            var steel=BayModel.FrameSteel;var wood=(Color)new Color32(160,127,92,255);
            Box("Reception top",root,new(0,-.023f,0),new(.59f,.046f,.32f),wood);
            Box("Front edge",root,new(0,-.031f,-.16f),new(.59f,.027f,.009f),BayModel.Slate);
            post=model.Shape(PrimitiveType.Cube,"Pedestal",root,Vector3.zero,new(.105f,1,.12f),steel).transform;
            foot=model.Shape(PrimitiveType.Cube,"Pedestal foot",root,Vector3.zero,new(.41f,.045f,.28f),steel).transform;
            Box("Badge cradle",root,new(-.16f,.009f,-.03f),new(.173f,.018f,.112f),BayModel.Ink);
            badge=new GameObject("Visitor pass").transform;badge.SetParent(root,false);
            Box("Pass",badge,Vector3.zero,new(.143f,.084f,.006f),BayModel.Ivory);
            Box("Pass band",badge,new(0,.024f,-.004f),new(.141f,.035f,.002f),BayModel.Slate);
            model.Text(badge,"VISITOR",new(-.058f,.024f,-.006f),.022f,BayModel.Ivory);
            model.Text(badge,"FIRST SHIFT",new(-.057f,-.012f,-.006f),.012f,BayModel.Ink);
            for(int i=0;i<10;i++)
                Box("Pass barcode",badge,new(-.050f+i*.011f,-.029f,-.004f),new(i%3==0?.007f:.003f,.011f,.002f),BayModel.Ink);
            reader=new GameObject("Badge reader").transform;reader.SetParent(root,false);reader.localPosition=new(.14f,.03f,.025f);
            var face=new GameObject("Reader face").transform;face.SetParent(reader,false);face.localRotation=Quaternion.Euler(48,0,0);
            Box("Reader housing",face,Vector3.zero,new(.165f,.16f,.034f),steel);
            Box("Reader glass",face,new(0,0,-.018f),new(.142f,.138f,.005f),BayModel.Ink);
            ready=model.Flat(BayModel.Gold);accepted=model.Flat(new Color32(104,227,195,255));
            lamp=model.Shape(PrimitiveType.Cube,"Reader light",face,new(0,.052f,-.022f),new(.109f,.007f,.003f),BayModel.Gold).GetComponent<Renderer>();
            readerText=model.Text(face,"TAP PASS",new(0,.005f,-.023f),.023f,BayModel.Ivory,TextAnchor.MiddleCenter);
            root.gameObject.SetActive(false);
        }
        public void Place(Vector3 eye,Quaternion direction,bool signedIn)
        {
            if(!root.gameObject.activeSelf)Position(eye,direction);
            root.gameObject.SetActive(true);Rest(signedIn);
        }
        public void Position(Vector3 eye,Quaternion direction)
        {
            station.SetPositionAndRotation(eye,direction);
            float tableHeight=station.parent.InverseTransformPoint(root.position).y;
            float postHeight=Mathf.Max(.01f,tableHeight-.046f-.045f);
            post.localPosition=new Vector3(0,-.046f-postHeight/2,.048f);
            post.localScale=new Vector3(.105f,postHeight,.12f);
            foot.localPosition=new Vector3(0,-tableHeight+.0225f,.048f);
        }
        public void Rest(bool signedIn=false)
        {
            badge.SetParent(root,false);badge.localPosition=signedIn?reader.localPosition+new Vector3(0,.046f,-.012f):resting;
            badge.localRotation=Quaternion.Euler(signedIn?48:57,0,signedIn?0:-8);
            readerText.text=signedIn?"SIGNED IN":"TAP PASS";lamp.sharedMaterial=signedIn?accepted:ready;
        }
        public void Hold(Transform hand)
        {
            badge.SetParent(hand,false);badge.localPosition=new(0,0,.047f);badge.localRotation=Quaternion.Euler(68,0,0);
        }
        public bool TouchesReader()
        {
            var p=reader.InverseTransformPoint(badge.position);
            return Mathf.Abs(p.x)<.085f && Mathf.Abs(p.z)<.091f && p.y>=-.012f && p.y<.086f;
        }
        public void Hide(){Rest();root.gameObject.SetActive(false);}
    }
}
