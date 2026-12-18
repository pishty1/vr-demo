using System.Collections.Generic;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        readonly List<Renderer> shutterFaces=new();
        Transform loadingBay,dockCarton,palletChoices,routeBarrier,detourMarks;
        TextMesh dockLabel,loadingHeader,loadingNote;
        void BuildLoading(){
            loadingBay=WorkPart("Outbound trailer",Vector3.zero);
            void Panel(string name,Vector3 at,Vector3 size,Color colour)=>
                HallBox(name,at,size,colour,false,loadingBay);
            // Local +Z faces the counter. The original dock collision boundary stays in place.
            Panel("Trailer floor",new(0,.95f,-2.92f),new(3.44f,.18f,7.48f),Steel);
            Panel("Trailer roof",new(0,3.26f,-3.2f),new(3.44f,.12f,7.15f),Steel);
            Panel("Bulkhead",new(0,2.08f,-6.59f),new(3.44f,2.42f,.12f),Steel);
            foreach(int side in new[]{-1,1}){
                Panel("Lining",new(1.67f*side,2.1f,-3.21f),new(.12f,2.35f,7.14f),Steel);
                Panel("Dock seal",new(1.51f*side,2.1f,.19f),new(.24f,2.36f,.4f),BayModel.Ink);
                Panel("Reflector",new(1.51f*side,2.1f,.402f),new(.078f,2.29f,.014f),Amber);
                for(int n=0;n<5;n++)
                    Panel("Side rib",new(1.59f*side,2.1f,-.8f-1.26f*n),new(.08f,2.21f,.082f),FrameSteel);
                DispatchPallet("Freight",new(side*.67f,1.12f,-4.98f),new(1.21f,.16f,1.16f),loadingBay);
                HallBox("Rear freight",new(side*.67f,1.76f,-4.98f),new(1.15f,1.12f,1.09f),Color.white,false,loadingBay,"carton");
                Panel("Freight band",new(side*.67f,1.77f,-4.98f),new(.086f,1.14f,1.12f),BayModel.Slate);
                DispatchPallet("Loading pallet",new(side*.69f,1.12f,-.42f),new(1.24f,.16f,1.14f),loadingBay);
            }
            for(int n=0;n<3;n++)HallBox("Trailer lamp",new(0,3.18f,-1.1f-n*2),new(1.5f,.042f,.23f),BayModel.Ivory,false,loadingBay)
                .GetComponent<Renderer>().sharedMaterial=model.Flat(BayModel.Ivory);
            Panel("Loading terminal",new(0,2.56f,.44f),new(2.6f,.56f,.1f),BayModel.Ink);
            SignColour(HallBox("Loading header",new(0,2.694f,.496f),new(2.6f,.29f,.012f),OutboundSign,false,loadingBay),OutboundSign);
            loadingHeader=WorkText(loadingBay,"Loading",new(0,2.67f,.51f),.128f,2.43f,BayModel.Ivory);
            loadingNote=WorkText(loadingBay,"Check label",new(0,2.45f,.51f),.098f,2.44f,BayModel.Gold);
            dockCarton=Carton("Staged parcel",new(0,1.24f,1.47f));
            dockCarton.SetParent(loadingBay,false);
            dockLabel=WorkText(dockCarton,"Pallet A",new(0,.04f,.234f),.071f,.4f,BayModel.Ink);
            HitZone.Add(dockCarton,"lift","outbound",Vector3.zero,new(.56f,.39f,.46f),GripLayer);
            palletChoices=WorkPart("Pallet selection",Vector3.zero,loadingBay);
            WorkKey("Pallet A","Pallet A",new(.69f,1.36f,.23f),1.02f,OutboundSign,palletChoices);
            WorkKey("Pallet B","Pallet B",new(-.69f,1.36f,.23f),1.02f,OutboundSign,palletChoices);
            WorkKey("dispatchLoad","Dispatch load",new(0,1.19f,1.86f),1.48f,OutboundSign,loadingBay);

            routeBarrier=WorkPart("Closed rear aisle",Vector3.zero);
            HallBox("Barricade",new(0,.69f,0),new(.12f,1.35f,1.83f),Amber,true,routeBarrier);
            for(int n=0;n<6;n++)
                HallBox("Stripe",new(0,.68f,-.76f+n*.302f),new(.135f,1.29f,.146f),BayModel.Ink,false,routeBarrier);
            foreach(int side in new[]{-1,1}){
                var sign=WorkPart("Route sign",new(.085f*side,1.31f,0),routeBarrier);
                sign.localRotation=Quaternion.Euler(0,90*side,0);
                HallBox("Backing",Vector3.zero,new(1.7f,.51f,.05f),BayModel.Ink,false,sign);
                WorkText(sign,"AISLE CLOSED",new(0,.09f,.028f),.14f,1.51f,BayModel.Gold);
                WorkText(sign,"Use the front aisle",new(0,-.112f,.028f),.099f,1.51f,BayModel.Ivory);
            }
            detourMarks=WorkPart("Front aisle detour",Vector3.zero);
            void Arrow(float x,float z,float angle){
                var a=WorkPart("Detour arrow",new(x,.029f,z),detourMarks);
                a.localRotation=Quaternion.Euler(0,angle,0);
                foreach(int side in new[]{-1,1}){
                    var arm=HallBox("Chevron",new(side*.136f,0,0),new(.104f,.008f,.42f),BayModel.Gold,false,a);
                    arm.localRotation=Quaternion.Euler(0,-side*45,0);
                }
            }
            for(int i=0;i<4;i++)Arrow(16.66f,-16.5f+1.4f*i,0);
            for(int i=0;i<8;i++)Arrow(15.68f-i*1.46f,-11.56f,-90);
        }
        void PlaceBarrier(bool force=false){
            if(!force&&(shift.duty!=Duty.Collect||shift.routeClosed))return;
            shift.barrierX=workcell.InverseTransformPoint(head.position).x>10?8.1f:12.4f;
        }
        void RestoreShutters(){
            foreach(var face in shutterFaces)if(face)face.enabled=true;
        }
        void RefreshLoading(){
            RestoreShutters();
            routeBarrier.localPosition=new(shift.barrierX,0,-18.94f);
            routeBarrier.gameObject.SetActive(shift.routeClosed);
            detourMarks.gameObject.SetActive(shift.routeClosed&&shift.incident=="");
            loadingBay.gameObject.SetActive(shift.Loading);
            if(!shift.Loading)return;
            float x=shift.Order.door=="01"?-3.5f:3.5f;
            foreach(var face in shutterFaces)
                if(Mathf.Abs(face.transform.localPosition.x-x)<.1f)face.enabled=false;
            loadingBay.localPosition=new(x,0,-21);
            bool staged=shift.duty==Duty.Palletize;
            palletChoices.gameObject.SetActive(staged);
            simActions["dispatchLoad"].gameObject.SetActive(!staged);
            dockCarton.localPosition=staged?new(0,1.24f,1.47f):new(shift.Lane=="A"?.69f:-.69f,1.4f,-.42f);
            SetWorkText(dockLabel,shift.PalletKey,.4f,.071f);
            SetWorkText(loadingHeader,shift.Order.number+"   /   Door "+shift.Order.door,2.43f,.128f);
            SetWorkText(loadingNote,staged&&!shift.feedback.StartsWith("Check")?"Match the parcel label to a pallet":shift.feedback,2.44f,.098f);
        }
    }
}
