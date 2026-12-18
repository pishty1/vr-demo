using System.Linq;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        const int GripLayer=12,CartLayer=13;
        int gripOwner=-1;
        Transform heldStock,labelStrip;
        TextMesh stripText;
        Vector3 restPosition;
        Quaternion restRotation;
        StockUnit selectedPack;
        float handleOffset;
        void MakeHandles(){
            labelStrip=WorkPart("Printer output",new(13.84f,1.46f,-12.79f));
            HallBox("Label paper",Vector3.zero,new(.4f,.178f,.004f),BayModel.Ivory,false,labelStrip);
            stripText=WorkText(labelStrip,"Door 02",new(0,.032f,.004f),.065f,.37f,BayModel.Ink);
            for(int n=0;n<20;n++)
                HallBox("Barcode",new(-.152f+n*.016f,-.04f,.004f),new(n%3==0?.011f:.005f,.053f,.003f),BayModel.Ink,false,labelStrip);
            HitZone.Add(labelStrip,"lift","label",Vector3.zero,new(.4f,.18f,.012f),GripLayer);
            HitZone.Add(packedBox,"drop","labelHere",Vector3.zero,new(.58f,.4f,.47f),CartLayer);
            HitZone.Add(arrival,"lift","inbound",Vector3.zero,new(.56f,.39f,.46f),GripLayer);
            HitZone.Add(packedBox,"lift","parcel",Vector3.zero,new(.56f,.39f,.46f),GripLayer);
            HitZone.Add(cart,"drop","tub",new(0,1.09f,0),new(1.04f,.51f,.64f),CartLayer);
            foreach(float x in new[]{-.48f,.48f})
                HallBox("Handle upright",new(x,.97f,-.34f),new(.034f,.16f,.034f),Steel,false,cart);
            HallBox("Trolley handle",new(0,1.045f,-.34f),new(1.01f,.063f,.062f),Amber,false,cart);
            HitZone.Add(cart,"lift","handle",new(0,1.045f,-.34f),new(1.04f,.12f,.105f),GripLayer);
            var hint=WorkText(cart,"GRIP BAR TO SLIDE",new(0,.82f,-.288f),.042f,.8f,BayModel.Gold);
            hint.transform.localRotation=Quaternion.identity;
        }
        void ReleaseStock(){
            if(gripOwner<0)return;
            if(heldStock)heldStock.SetPositionAndRotation(restPosition,restRotation);
            gripOwner=-1;heldStock=null;selectedPack=null;
            Physics.SyncTransforms();
        }
        void SlideCart(HandPose pose,Vector3 ray){
            var at=cart.localPosition;
            var plane=new Plane(cart.forward,cart.TransformPoint(0,1.045f,-.34f));
            if(!plane.Raycast(new Ray(pose.origin,ray),out float distance)||distance>3.5f)return;
            float x=workcell.InverseTransformPoint(pose.origin+ray*distance).x+handleOffset;
            float target=Mathf.Clamp(x,8.6f,13.85f);
            var eye=workcell.InverseTransformPoint(head.position);
            if(Mathf.Abs(eye.z-at.z)<.65f){
                if(Mathf.Abs(eye.x-at.x)<.85f)return;
                target=eye.x<at.x?Mathf.Max(target,eye.x+.85f):Mathf.Min(target,eye.x-.85f);
            }
            // Travel stays in the clear picking lane. Check the entire swept volume.
            float delta=target-at.x;
            if(Mathf.Abs(delta)<.001f)return;
            var centre=cart.TransformPoint(delta*.5f,.74f,0);
            foreach(var hit in Physics.OverlapBox(centre,new(.54f+Mathf.Abs(delta)*.5f,.67f,.35f),cart.rotation,1<<WaitingFloor.SurfaceLayer))
                if(!hit.transform.IsChildOf(cart))return;
            cart.localPosition=at+Vector3.right*delta;
            RefreshGoods();Physics.SyncTransforms();
        }
        bool HandleStock(int i,HandPose pose,bool grab,bool drop){
            if(team!=null||WorkModal)return false;
            if(gripOwner>=0&&gripOwner!=i)return true;
            var ray=pose.aim*Vector3.forward;
            int surfaces=1<<WaitingFloor.SurfaceLayer;
            if(gripOwner<0){
                if(!grab||!Physics.Raycast(pose.origin,ray,out var hit,3.5f,surfaces|1<<GripLayer))return false;
                var zone=hit.collider.GetComponent<HitZone>();
                if(!zone||zone.kind!="lift")return false;
                var prop=zone.transform.parent;
                if(zone.id=="handle"){
                    handleOffset=-cart.InverseTransformPoint(hit.point).x;
                }else{
                    if(prop==arrival){if(shift.duty!=Duty.PutAway)return false;}
                    else if(prop==labelStrip){if(shift.duty!=Duty.Print)return false;}
                    else if(prop==dockCarton){if(shift.duty!=Duty.Palletize)return false;}
                    else if(prop==packedBox){if(shift.duty!=Duty.Load)return false;}
                    else {
                        if(shift.duty!=Duty.Pick)return false;
                        selectedPack=shift.units.Find(u=>u.barcode==prop.name);
                        if(selectedPack==null||(!shift.openBasket&&selectedPack.location!=StockLocation.Rack)){selectedPack=null;return false;}
                    }
                    heldStock=prop;restPosition=prop.position;restRotation=prop.rotation;
                }
                EndFloorAim();gripOwner=i;scannerHand=i;
                foreach(var h in hands)h.pressed=null;
                hands[i].Pulse();FollowTools();
            }
            if(!heldStock){
                SlideCart(pose,ray);
                hands[i].Paint(pose,cart.TransformPoint(0,1.045f,-.34f),true,true);
                if(drop)ReleaseStock();
                return true;
            }
            heldStock.SetPositionAndRotation(pose.position+ray*.31f-Vector3.up*.17f,pose.rotation*Quaternion.Euler(0,selectedPack==null?180:0,0));
            bool labelling=heldStock==labelStrip;
            bool picking=selectedPack?.location==StockLocation.Rack;
            string action=null;
            var end=pose.origin+ray*3.5f;
            if(Physics.Raycast(pose.origin,ray,out var target,3.5f,surfaces|(picking||labelling?1<<CartLayer:1<<9))){
                end=target.point;
                var zone=target.collider.GetComponent<HitZone>();
                if(zone){
                    if(labelling&&zone.id=="labelHere")action="print";
                    else if(picking&&zone.id=="tub")action=selectedPack.code;
                    else if(heldStock==dockCarton&&(zone.id=="Pallet A"||zone.id=="Pallet B"))action=zone.id;
                    else if(heldStock==packedBox&&zone.id=="load")action="load";
                    else if(heldStock==arrival&&WarehouseShift.Codes.Contains(zone.id))action=zone.id;
                    else if(selectedPack!=null&&!picking&&zone.id==selectedPack.code)action="return";
                }
            }
            hands[i].Paint(pose,end,action!=null,true);
            if(drop){
                string barcode=selectedPack?.barcode;
                ReleaseStock();
                if(action!=null)WorkAction(action,i,end,barcode);
                else{
                    shift.feedback="Returned to start. Release on a gold target.";
                    hands[i].Pulse(.18f,.08f);Show("work");
                }
            }
            return true;
        }
    }
}
