using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        const float MixX=2.96f, RailX=16.98f;
        static readonly Color32 Copper=new(193,104,56,255), Porcelain=new(231,223,191,255);
        static readonly string[] ingredient={"Flour","Sugar","Butter"};
        readonly TextMesh[] scoopLabels=new TextMesh[3];
        readonly Transform[] stocks=new Transform[3];
        readonly Transform[] coolTrays=new Transform[2];
        Transform mixerArm,mixture,gaugeHand,caseHook,caseRope,railDoor;
        TextMesh mixHead,mixJob,mixHint,mixAction,mixStock,railCount,railInfo,railHead,railSummary;
        Renderer mixLamp,railLamp;
        AudioSource mixerMotor;
        int lastMixed,lastLoaded;

        Transform Turned(string name,Vector3 at,float diameter,float height,Color colour,Transform parent=null){
            return model.Shape(PrimitiveType.Cylinder,name,parent??coverBench,at,
                new(diameter,height*.5f,diameter),colour,true).transform;
        }
        TextMesh MillKey(string id,string label,float x,float y,float width,Color face,float depth=-12.65f){
            var at=new Vector3(x,y,depth);
            Detail("Switch surround",at,new(width+.021f,.213f,.062f),Brass);
            Detail(label,at+Vector3.forward*.033f,new(width,.19f,.029f),face);
            HitZone.Add(coverBench,"cover",id,at+Vector3.forward*.054f,new(width,.206f,.04f),9);
            return WorkText(coverBench,label,at+Vector3.forward*.051f,.086f,width-.059f,Ivory);
        }

        bool atGallery;
        void VisitGallery(){
            RequireCenteredSticks();
            atGallery=true;
            Move(new(6.65f,0,-11.45f),new(10.4f,0,-16.97f),VisitorEyeHeight+4.195f);
#if UNITY_EDITOR
            if(previewCover)head.localRotation=Quaternion.Euler(21,0,0);
#endif
            Show("cover");
        }

        void VisitMill(float x){
            atGallery=false;
            // Same level floor for each stop, clear of the operating machinery.
            RequireCenteredSticks();
            Move(new(x,VisitorEyeHeight,-10.08f),new(x,1.55f,-13));
#if UNITY_EDITOR
            if(previewCover)head.localRotation=Quaternion.Euler(2,0,0);
#endif
            Show("cover");
        }

        void BuildMillStations(){
            void Desk(float x,string title){
                HallBox("Oak worktop",new(x,1.037f,-13.13f),new(3.08f,.092f,.83f),Color.white,true,coverBench,"mill-oak");
                HallBox("Station cupboard",new(x,.51f,-13.12f),new(3.01f,1.02f,.8f),Enamel,true,coverBench);
                Detail("Switchboard",new(x,.732f,-12.69f),new(3.04f,.626f,.058f),Iron);
                Detail("Office sign",new(x,2.665f,-13.42f),new(3.19f,.814f,.076f),Brass);
                Detail("Painted panel",new(x,2.665f,-13.374f),new(3.155f,.779f,.026f),Enamel);
                Detail("Chalk face",new(x,2.54f,-13.353f),new(3.09f,.47f,.018f),Iron);
                WorkText(coverBench,title,new(x,2.916f,-13.348f),.124f,2.9f,Ivory);
                foreach(int s in new[]{-1,1}){
                    float px=x+s*1.414f;
                    HallBox("Post",new(px,1.68f,-13.42f),new(.073f,1.31f,.072f),Enamel,false,coverBench);
                    Detail("Ferrule",new(px,1.147f,-13.42f),new(.108f,.136f,.107f),Brass);
                }
                fixtures.Shadow(coverBench,new(x,.013f,-13.03f),3.59f,1.41f);
            }
            Desk(MixX,"M I X I N G    ·    B U T T E R   R O U N D S");
            mixHead=WorkText(coverBench,"Weigh",new(MixX,2.656f,-13.332f),.111f,2.97f,Ivory);
            mixJob=WorkText(coverBench,"Recipe",new(MixX,2.506f,-13.332f),.082f,2.97f,Gold);
            mixHint=WorkText(coverBench,"Method",new(MixX,2.376f,-13.332f),.076f,2.96f,Ivory);
            for(int i=0;i<3;i++){
                float x=MixX+(1-i)*.986f;
                scoopLabels[i]=MillKey(i==0?"flour":i==1?"sugar":"butter",ingredient[i],x,.853f,.934f,Enamel);
            }
            mixAction=MillKey("weighBatch","Take over",MixX+.917f,.589f,1.064f,Berry);
            MillKey("mix","Mix",MixX-.025f,.589f,.72f,Enamel);
            MillKey("mixMap","Works map",MixX-.95f,.589f,1.016f,Enamel);

            // Two cast iron feet, copper bowl, raised stirrer and drive belt.
            Turned("Stand",new(MixX,1.148f,-13.15f),.838f,.125f,Enamel);
            Turned("Copper mixing pan",new(MixX,1.325f,-13.15f),.784f,.272f,Copper);
            Turned("Folded rim",new(MixX,1.46f,-13.15f),.835f,.043f,Brass);
            Turned("Pan liner",new(MixX,1.485f,-13.15f),.756f,.018f,Iron);
            mixture=Turned("Dough",new(MixX,1.5f,-13.15f),.70f,.025f,Gold);
            HallBox("Mixer spine",new(MixX,1.61f,-13.544f),new(.162f,1.08f,.2f),Enamel,false,coverBench);
            HallBox("Motor housing",new(MixX,2.058f,-13.25f),new(.27f,.178f,.818f),Enamel,false,coverBench);
            mixerArm=WorkPart("Rotary beater",new(MixX,1.754f,-13.15f),coverBench);
            Turned("Chrome drive",Vector3.zero,.048f,.50f,Aluminium,mixerArm);
            var beater=new JoinedBoxes(fixtureCube);
            beater.Add(new(0,-.088f,0),new(.55f,.036f,.033f));
            foreach(float s in new[]{-1f,1f})beater.Add(new(s*.24f,-.169f,0),new(.043f,.173f,.078f));
            MillMesh("Beater paddles",beater,Aluminium,mixerArm);
            var dial=new Vector3(MixX,2.045f,-12.82f);
            Turned("Dial rim",dial,.29f,.062f,Brass).localRotation=Quaternion.Euler(90,0,0);
            Turned("Dial",dial+Vector3.forward*.035f,.25f,.02f,Ivory).localRotation=Quaternion.Euler(90,0,0);
            gaugeHand=WorkPart("Scale needle",dial+Vector3.forward*.048f,coverBench);
            Detail("Needle",new(0,.049f,0),new(.013f,.108f,.009f),Berry,gaugeHand);
            var graduations=new JoinedBoxes(fixtureCube);
            for(int i=-4;i<=4;i++){
                var dir=Quaternion.Euler(0,0,i*28)*Vector3.up;
                graduations.Beam(dial+Vector3.forward*.048f+dir*.093f,dial+Vector3.forward*.048f+dir*.118f,.009f);
            }
            MillMesh("Graduations",graduations,Iron);
            // Reserve measures are dispensed from the same stock the automatic crew uses.
            float[] bins={MixX+.92f,MixX-.682f,MixX-1.123f};
            for(int i=0;i<3;i++){
                float x=bins[i],w=i==0?.628f:.38f;
                Turned("Hopper",new(x,1.505f,-13.181f),w,.831f,Porcelain);
                Turned("Cap",new(x,1.934f,-13.181f),w+.023f,.061f,Enamel);
                Turned("Knob",new(x,1.99f,-13.181f),.085f,.058f,Brass);
                float front=-13.181f+w*.5f;
                Detail("Nameplate",new(x,1.79f,front),new(w*.92f,.137f,.033f),Enamel);
                WorkText(coverBench,ingredient[i].ToUpperInvariant(),new(x,1.79f,front+.021f),.064f,w*.8f,Ivory);
                Detail("Stock window",new(x,1.442f,front),new(.099f,.455f,.029f),Iron);
                stocks[i]=Detail("Stock gauge",new(x,1.442f,front+.02f),new(.063f,.421f,.017f),i==2?Gold:Ivory);
            }
            mixLamp=Detail("Mixer lamp",new(MixX+.827f,2.05f,-13.18f),new(.119f,.06f,.065f),Gold).GetComponent<Renderer>();
            Detail("Lamp mount",new(MixX+.827f,2.012f,-13.18f),new(.142f,.093f,.106f),Iron);
            Detail("Supply slate",new(MixX+.91f,1.166f,-12.842f),new(.909f,.157f,.05f),Iron);
            mixStock=WorkText(coverBench,"Stores",new(MixX+.91f,1.166f,-12.811f),.068f,.85f,Ivory);
            mixerMotor=Machinery("mill-drive",new(MixX,1.55f,-13.2f));

            Desk(RailX,"R A I L W A Y    ·    G O O D S   O F F I C E");
            railHead=WorkText(coverBench,"Rail",new(RailX,2.635f,-13.332f),.115f,2.9f,Ivory);
            railInfo=WorkText(coverBench,"Transit",new(RailX,2.431f,-13.332f),.087f,2.9f,Gold);
            Detail("Waybill frame",new(RailX,.729f,-12.642f),new(2.94f,.542f,.045f),Brass);
            Detail("Manifest",new(RailX,.729f,-12.61f),new(2.90f,.503f,.021f),Ivory);
            WorkText(coverBench,"MILLBROOK    /    CARRIAGE BOOK",new(RailX+.473f,.873f,-12.587f),.088f,1.86f,Iron);
            railCount=WorkText(coverBench,"--",new(RailX+.473f,.724f,-12.587f),.077f,1.85f,Iron);
            railSummary=WorkText(coverBench,"--",new(RailX+.473f,.584f,-12.587f),.077f,1.85f,Berry);
            MillKey("railMap","Works map",RailX-1,.739f,.772f,Enamel,-12.575f);
            // Bound ledgers, blotter, ink bottle and hand stamp.
            var books=new JoinedBoxes(fixtureCube);
            for(int i=0;i<4;i++){
                var at=new Vector3(RailX+.91f,1.114f+i*.078f,-13.146f);
                books.Add(at,new(.53f,.061f,.382f));
                Detail("Leather binding",at+Vector3.up*.037f,new(.562f,.012f,.407f),i%2==0?Chestnut:Berry);
            }
            MillMesh("Ledger leaves",books,Porcelain);
            Detail("Blotter",new(RailX,1.093f,-13.113f),new(1.09f,.02f,.642f),Enamel);
            Detail("Consignment sheet",new(RailX,1.111f,-13.113f),new(.633f,.011f,.467f),Ivory);
            Turned("Ink bottle",new(RailX-.805f,1.16f,-13.176f),.136f,.147f,Iron);
            Turned("Ink stopper",new(RailX-.805f,1.246f,-13.176f),.093f,.041f,Brass);
            Detail("Stamp block",new(RailX-.44f,1.143f,-13.1f),new(.172f,.073f,.098f),Chestnut);
            Turned("Stamp handle",new(RailX-.44f,1.224f,-13.1f),.06f,.143f,Chestnut);
            Turned("Bell foot",new(RailX-1.129f,1.145f,-13.02f),.267f,.124f,Iron);
            railLamp=Turned("Bell",new(RailX-1.129f,1.261f,-13.02f),.211f,.117f,Brass).GetComponent<Renderer>();
            Turned("Bell button",new(RailX-1.129f,1.339f,-13.02f),.061f,.047f,Brass);
        }
    }
}
