using System.Collections.Generic;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        Mesh fixtureCube, toteMesh, palletMesh, cartonPrint, cartonTape;
        Transform readerLamp;

        // Join the pieces of repeated props once. The training hit zones stay independent.
        sealed class JoinedBoxes
        {
            readonly List<CombineInstance> boxes=new();
            readonly Mesh cube;
            public JoinedBoxes(Mesh cube){this.cube=cube;}
            public void Add(Vector3 at,Vector3 size,float tilt=0){
                boxes.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(at,Quaternion.Euler(tilt,0,0),size)});
            }
            public void Beam(Vector3 from,Vector3 to,float width){
                boxes.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS((from+to)*.5f,
                    Quaternion.FromToRotation(Vector3.forward,to-from),new(width,width,(from-to).magnitude))});
            }
            public Mesh Finish(string name){
                var mesh=new Mesh{name=name};
                mesh.CombineMeshes(boxes.ToArray());mesh.UploadMeshData(true);
                return mesh;
            }
        }

        void PrepareDispatchFixtures(){
            var primitive=GameObject.CreatePrimitive(PrimitiveType.Cube);
            fixtureCube=primitive.GetComponent<MeshFilter>().sharedMesh;
            primitive.SetActive(false);if(Application.isPlaying)Destroy(primitive);else DestroyImmediate(primitive);
            var tape=new JoinedBoxes(fixtureCube);
            var ink=new JoinedBoxes(fixtureCube);
            tape.Add(new(0,.196f,0),new(.079f,.003f,.443f));
            foreach(float side in new[]{-1f,1f}){
                tape.Add(new(0,.14f,side*.221f),new(.079f,.112f,.002f));
                ink.Add(new(side*.281f,-.103f,0),new(.002f,.009f,.15f));
                foreach(float z in new[]{-.039f,.039f}){
                    ink.Add(new(side*.281f,-.049f,z),new(.002f,.079f,.011f));
                    foreach(float slope in new[]{-1f,1f})
                        ink.Add(new(side*.281f,-.017f,z+slope*.011f),new(.002f,.036f,.011f),-slope*40);
                }
            }
            ink.Add(new(0,.198f,0),new(.002f,.001f,.44f));
            for(int i=0;i<27;i++)ink.Add(new(-.156f+.012f*i,-.063f,.231f),new(i%3==0?.008f:.003f,.069f,.002f));
            cartonPrint=ink.Finish("Handling marks and barcode");
            cartonTape=tape.Finish("Wraparound packing tape");
            var tote=new JoinedBoxes(fixtureCube);
            tote.Add(new(0,.028f,0),new(.51f,.045f,.332f));
            foreach(float side in new[]{-1f,1f}){
                tote.Add(new(0,.145f,side*.175f),new(.548f,.244f,.016f),side*6);
                tote.Add(new(0,.275f,side*.19f),new(.576f,.026f,.029f));
                // A bridge over the two end cheeks leaves a genuine hand opening.
                tote.Add(new(side*.265f,.093f,0),new(.021f,.15f,.355f));
                foreach(float end in new[]{-1f,1f})
                    tote.Add(new(side*.268f,.202f,end*.134f),new(.023f,.084f,.091f));
                tote.Add(new(side*.274f,.258f,0),new(.038f,.050f,.38f));
                foreach(float x in new[]{-.223f,.223f})
                    tote.Add(new(x,.147f,side*.183f),new(.016f,.225f,.011f),side*6);
            }
            toteMesh=tote.Finish("Moulded tote with open grips");
            var pallet=new JoinedBoxes(fixtureCube);
            for(int board=-2;board<=2;board++)pallet.Add(new(0,.39f,board*.205f),new(1,.22f,.17f));
            foreach(float x in new[]{-.43f,0,.43f}){
                pallet.Add(new(x,-.405f,0),new(.14f,.19f,1));
                foreach(float z in new[]{-.39f,0,.39f})pallet.Add(new(x,-.015f,z),new(.14f,.59f,.21f));
            }
            palletMesh=pallet.Finish("Timber deck and fork pockets");
        }

        static void FixtureMesh(Transform target,Mesh mesh,Material material){
            if(!target.TryGetComponent<MeshFilter>(out var filter))filter=target.gameObject.AddComponent<MeshFilter>();
            if(!target.TryGetComponent<MeshRenderer>(out var renderer))renderer=target.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh=mesh;renderer.sharedMaterial=material;
        }
        void DispatchPallet(string name,Vector3 at,Vector3 size,Transform parent=null){
            var pallet=HallBox(name,at,size,Color.white,true,parent);
            FixtureMesh(pallet,palletMesh,model.Finish("timber",Color.white));
        }
        void FitPrinter(){
            HallBox("Printer lid",new(2.23f,1.343f,-10.03f),new(.63f,.05f,.36f),BayModel.Ink);
            for(int slot=0;slot<6;slot++)
                HallBox("Cooling grille",new(2.533f,1.18f,-10.12f+slot*.035f),new(.008f,.09f,.014f),BayModel.Ink);
            var bezel=HallBox("Barcode reader bezel",new(2.23f,1.43f,-10.20f),new(.46f,.26f,.072f),BayModel.Ink);
            bezel.localRotation=Quaternion.Euler(-18,0,0);
            HallBox("Optical glass",new(0,0,.52f),new(.86f,.74f,.08f),new Color32(42,82,89,255),false,bezel);
            readerLamp=HallBox("Reader status strip",new(0,0,.60f),new(.70f,.075f,.06f),BayModel.Ivory,false,bezel);
        }
        void ReaderColor(Color color){readerLamp.GetComponent<Renderer>().sharedMaterial=model.Flat(color);}

        static void FitDispatchText(TextMesh text,float width,float height){
            // Align the rendered glyph bounds inside the reserved area, including font bearings.
            var bounds=text.GetComponent<MeshRenderer>().localBounds;
            float scale=Mathf.Min(text.transform.localScale.x,width/bounds.size.x,height/bounds.size.y);
            text.transform.localScale=Vector3.one*scale;
            float offsetX=text.anchor==TextAnchor.MiddleCenter?bounds.center.x:bounds.min.x;
            text.transform.localPosition-=new Vector3(offsetX,bounds.center.y,0)*scale;
        }

        Transform DispatchInstruction(string name,Vector3 at,float width,string status,string action){
            var board=new GameObject(name).transform;board.SetParent(ui,false);
            board.SetPositionAndRotation(dispatchHall.TransformPoint(at),dispatchHall.rotation*Quaternion.Euler(0,180,0));
            float height=width*.26f;
            float stripe=width*.018f;
            HallBox("Order board",Vector3.zero,new(width,height,.035f),Graphite,false,board);
            HallBox("Order stripe",new(-width*.5f+stripe*.5f,0,-.019f),new(stripe,height,.004f),BayModel.Gold,false,board);
            float left=-width*.44f;
            float room=width*.89f;
            var caption=model.Text(board,status,new(left,height*.28f,-.024f),height*.22f,BayModel.Gold);
            FitDispatchText(caption,room,height*.23f);
            var task=model.Text(board,action,new(left,-height*.12f,-.024f),height*.55f,BayModel.Ivory);
            FitDispatchText(task,room,height*.49f);
            return board;
        }

        void DeliveryBoard(){
            var board=new GameObject("Delivery debrief").transform;
            board.SetParent(ui,false);
            board.SetPositionAndRotation(dispatchHall.TransformPoint(new(WalkwayOffset,1.99f,-20.50f)),
                dispatchHall.rotation*Quaternion.Euler(0,180,0));
            HallBox("Receipt backing",Vector3.zero,new(2.62f,1.36f,.045f),Graphite,false,board);
            void Line(string label,float x,float y,float width,float height,Color color){
                var text=model.Text(board,label,new(x,y,-.033f),height,color);
                FitDispatchText(text,width,height);
            }
            void Bar(string name,float x,float y,float width,float height){
                HallBox(name,new(x,y,-.030f),new(width,height,.009f),BayModel.Gold,false,board);
            }
            Line("DISPATCH RECEIPT   /   DOOR 02",-1.20f,.54f,2.4f,.075f,BayModel.Gold);
            Line("B-17 delivered",-1.20f,.33f,2.4f,.20f,BayModel.Ivory);
            bool west=Order.usedWestWalkway;
            float laneY=west?.10f:.045f;
            Bar("From shelf",-.84f,.045f,.68f,.017f);
            if(west)Bar("Detour",-.50f,(laneY+.045f)/2,.017f,laneY-.045f);
            Bar("Completed lane",.23f,laneY,1.46f,.017f);
            foreach(float x in new[]{-1.18f,-.50f,.96f})Bar("Stop",x,x<-.51f?.045f:laneY,.055f,.055f);
            Line("Shelf B",-1.2f,-.07f,.63f,.072f,BayModel.Ivory);
            Line(west?"West detour":"East walkway",-.53f,-.07f,1.12f,.072f,BayModel.Ivory);
            Line("Door 02",.82f,-.07f,.43f,.072f,BayModel.Ivory);
            string route=Order.firstRoute=="report"?"Reported obstruction":"Selected enter";
            Line("FIRST PICK",-1.20f,-.24f,.62f,.056f,BayModel.Gold);
            Line("FIRST ROUTE CHOICE",-.53f,-.24f,1.24f,.056f,BayModel.Gold);
            Line("FIRST DOOR",.82f,-.24f,.43f,.056f,BayModel.Gold);
            Line(Order.firstPick,-1.20f,-.35f,.62f,.095f,BayModel.Ivory);
            Line(route,-.53f,-.35f,1.24f,.095f,BayModel.Ivory);
            Line(Order.firstDoor,.82f,-.35f,.43f,.095f,BayModel.Ivory);
            if(Order.missedWestAttempts>0){
                string attempts=Order.missedWestAttempts==1?"1 handover refused":Order.missedWestAttempts+" handovers refused";
                Line(attempts+" · West walkway missed, then completed",-1.20f,-.475f,2.41f,.067f,BayModel.Gold);
            }
            Line("Return to reception   ·   Press A or X",-1.20f,-.59f,2.41f,.08f,BayModel.Ivory);
        }
    }
}
