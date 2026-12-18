using UnityEngine;

namespace FirstShift
{
    public sealed class WarehouseFixtures
    {
        public readonly Transform fan,trainingLift;
        readonly Transform rotor;
        readonly Material contact;
        public WarehouseFixtures(Transform bay,Transform pallet,BayModel model)
        {
            contact=new Material(Resources.Load<Shader>("FloorContact"));
            BuildReceivingEntrance(bay,model);
            Shadow(bay,new(-4.98f,.025f,1.1f),2.25f,11.5f);
            Shadow(bay,new(4.98f,.025f,1.1f),2.25f,11.5f);
            // Fit the marked lane and keep the path across the fork tips open.
            trainingLift=Equipment.InstallLift(bay,model.Flat(Color.white,true),new(.61f,0,1.16f),.87f,188.6f);
            trainingLift.name="Training forklift";
            Shadow(bay,trainingLift.TransformPoint(0,0,-.625f)+Vector3.up*.033f,1.44f,2.55f);
            foreach(float x in new[]{-2.56f,2.56f})Shadow(bay,new(x,.030f,4.22f),1.65f,1.03f);
            Shadow(bay,new(18.85f,.025f,0),2.30f,12.75f);
            foreach(float z in new[]{4.5f,1.4f,-1.8f})Shadow(bay,new(12.8f,.025f,z),2.48f,1.90f);
            Shadow(pallet,new(0,.031f,0),1.65f,1.20f);
            // Keep the spaces between the pallet slats unavailable for a floor placement.
            PalletBlock(pallet,new(0,.109f,0),new(1.32f,.218f,.92f));
            PalletBlock(pallet,new(0,.51f,0),new(1.25f,.59f,.77f));
            PalletBlock(pallet,new(-.18f,.99f,.04f),new(.73f,.38f,.63f));
            foreach(float side in new[]{-1f,1f}){
                var paint=(Color)new Color32(224,217,179,255);
                for(int step=0;step<2;step++){
                    var at=new Vector3(side*(2.11f+step*.13f),.027f,1.73f+step*.19f);
                    model.Shape(PrimitiveType.Cylinder,"Route stencil sole",bay,at,new(.088f,.001f,.14f),paint);
                    model.Shape(PrimitiveType.Cylinder,"Route stencil heel",bay,at-Vector3.forward*.102f,new(.069f,.001f,.044f),paint);
                }
            }
            fan=new GameObject("Loading bay extractor").transform;fan.SetParent(bay,false);
            fan.localPosition=new(4.83f,4.14f,7.26f);
            var housing=BayModel.FrameSteel;
            model.Shape(PrimitiveType.Cube,"Extractor casing",fan,Vector3.zero,new(1.45f,1.45f,.20f),housing);
            var opening=model.Shape(PrimitiveType.Cylinder,"Extractor duct",fan,new(0,0,-.115f),new(1.28f,.032f,1.28f),BayModel.Ink);
            opening.transform.localRotation=Quaternion.Euler(90,0,0);
            rotor=new GameObject("Extractor rotor").transform;rotor.SetParent(fan,false);rotor.localPosition=new(0,0,-.157f);
            for(int i=0;i<5;i++){
                var blade=model.Shape(PrimitiveType.Sphere,"Fan blade",rotor,Vector3.zero,new(.22f,.51f,.040f),housing);
                var turn=Quaternion.Euler(0,0,i*72);blade.transform.localPosition=turn*new Vector3(.048f,.29f,0);
                blade.transform.localRotation=turn*Quaternion.Euler(0,0,-19);
            }
            model.Shape(PrimitiveType.Sphere,"Extractor hub",fan,new(0,0,-.19f),new(.215f,.215f,.075f),BayModel.Gold);
            for(int i=-2;i<=2;i++)
                model.Shape(PrimitiveType.Cube,"Duct guard",fan,new(i*.235f,0,-.214f),new(.019f,1.27f,.018f),housing);
        }
        static void SectionSign(BayModel model,Transform parent,string label,Vector3 at,float yaw,float width,Color colour){
            var board=new GameObject(label+" sign").transform;
            board.SetParent(parent,false);board.localPosition=at;board.localRotation=Quaternion.Euler(0,yaw,0);
            model.Shape(PrimitiveType.Cube,"Enamel face",board,Vector3.zero,new(width,.44f,.055f),colour);
            model.Text(board,label,new(0,0,-.032f),.20f,BayModel.Ivory,TextAnchor.MiddleCenter);
        }

        static void BuildReceivingEntrance(Transform bay,BayModel model){
            // Keep the old cross-aisle clear between z -6.95 and -4.35.
            const float x=7.34f;
            void Panel(float y,float z,float height,float length){
                var panel=model.Shape(PrimitiveType.Cube,"Receiving partition",bay,new(x,y,z),new(.16f,height,length),Color.white,true);
                panel.GetComponent<Renderer>().sharedMaterial=model.Finish("cladding",new Color32(148,170,173,255));
                panel.layer=WaitingFloor.SurfaceLayer;panel.GetComponent<Collider>().enabled=true;
            }
            Panel(2.9f,1.60f,5.8f,11.9f);
            Panel(2.9f,-7.21f,5.8f,.52f);
            Panel(4.30f,-5.65f,3f,2.6f);
            foreach(float z in new[]{-6.97f,-4.33f})
                model.Shape(PrimitiveType.Cube,"Receiving jamb",bay,new(x,1.4f,z),new(.24f,2.8f,.09f),BayModel.Gold);
            SectionSign(model,bay,"RECEIVING",new(x-.10f,3.17f,-5.65f),90,2.12f,BayModel.InboundSign);
            SectionSign(model,bay,"TRAINING",new(x+.10f,3.17f,-5.65f),-90,2.12f,BayModel.Slate);
        }
        static void PalletBlock(Transform pallet,Vector3 centre,Vector3 size)
        {
            var block=new GameObject("Delivery footprint");block.layer=WaitingFloor.SurfaceLayer;
            block.transform.SetParent(pallet,false);
            var box=block.AddComponent<BoxCollider>();box.center=centre;box.size=size;
        }
        internal void Shadow(Transform parent,Vector3 location,float width,float depth)
        {
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name="Contact shadow";
            quad.GetComponent<Collider>().enabled=false;quad.transform.SetParent(parent,false);
            quad.transform.localPosition=location;quad.transform.localRotation=Quaternion.Euler(90,0,0);
            quad.transform.localScale=new(width,depth,1);quad.GetComponent<Renderer>().sharedMaterial=contact;
        }
        public void Tick(float elapsed){rotor.Rotate(0,0,-105*elapsed,Space.Self);}
    }
}
