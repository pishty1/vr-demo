using System.Collections.Generic;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        readonly List<Transform> stockProps=new();
        readonly List<TextMesh> packLabels=new();
        Transform scannerTool,handParcel;
        TextMesh scannerDisplay,carriedLabel;
        int scannerHand=1;
        void DockScanner(){
            foreach(var controller in hands)controller.ShowController(true);
            scannerTool.localPosition=new(7.88f,1.123f,-13.12f);
            scannerTool.localRotation=Quaternion.Euler(0,180,0);
        }
        void MakeTools(){
            var finish=model.Flat(Color.white,true);
            Equipment.Install(workcell,finish,"Cradle",new(7.88f,.995f,-13.12f),Vector3.one,180);
            fixtures.Shadow(workcell,new(7.88f,.996f,-13.12f),.166f,.215f);
            scannerTool=WorkPart("Hand scanner",Vector3.zero);
            Equipment.Install(scannerTool,finish,"Reader",Vector3.zero,Vector3.one);
            HallBox("Scanner display",new(0,.038f,-.049f),new(.058f,.031f,.018f),BayModel.Ink,false,scannerTool);
            scannerDisplay=model.Text(scannerTool,"READY",new(0,.038f,-.059f),.014f,BayModel.Ivory,TextAnchor.MiddleCenter);
            handParcel=Carton("Parcel in hand",Vector3.zero);
            carriedLabel=WorkText(handParcel,"Door 02",new(0,.04f,.234f),.078f,.405f,BayModel.Ink);
            handParcel.localScale=Vector3.one*.63f;
        }
        void FollowTools(){
            if(!scannerTool)return;
            if(heldStock||!Working||WorkModal||pausedBySystem){
                DockScanner();SetWorkText(scannerDisplay,"READY",.056f,.015f);handParcel.gameObject.SetActive(false);return;
            }
            var hand=hands[scannerHand].grip;
            if(!hand.gameObject.activeSelf)hand=hands[1-scannerHand].grip;
            bool visible=hand.gameObject.activeSelf && (hand.position-head.position).sqrMagnitude>.04f;
            bool carrying=shift.duty==Duty.Deliver&&!AwaitTeam;
            if(!visible||carrying)DockScanner();
            handParcel.gameObject.SetActive(visible&&carrying);
            if(!visible)return;
            if(carrying)handParcel.SetPositionAndRotation(hand.TransformPoint(0,-.195f,.035f),hand.rotation*Quaternion.Euler(0,180,0));
            else{
                foreach(var controller in hands)controller.ShowController(controller.grip!=hand);
                scannerTool.SetPositionAndRotation(hand.position,hand.rotation);
            }
        }
        void RefreshGoods(){
            var counts=new int[WarehouseShift.Codes.Length];
            int inCart=0,visible=0;
            foreach(var u in shift.units){
                bool rack=u.location==StockLocation.Rack;
                if(!rack && u.location!=StockLocation.Cart)continue;
                int i=System.Array.IndexOf(WarehouseShift.Codes,u.code);
                int n=rack?counts[i]++:inCart++;
                if(visible==stockProps.Count){
                    var parcel=WorkPart("Stock pack",Vector3.zero);
                    HallBox("Carton",Vector3.zero,new(.149f,.302f,.25f),Color.white,false,parcel,"carton");
                    HallBox("Tape",new(0,.152f,0),new(.044f,.003f,.25f),Amber,false,parcel);
                    HitZone.Add(parcel,"lift","pack",Vector3.zero,new(.149f,.31f,.25f),GripLayer);
                    HallBox("Stock label",new(0,0,-.126f),new(.142f,.1f,.003f),BayModel.Ivory,false,parcel);
                    var codeText=WorkText(parcel,"A-12",new(0,0,-.129f),.04f,.13f,BayModel.Ink);
                    codeText.transform.localRotation=Quaternion.identity;packLabels.Add(codeText);
                    stockProps.Add(parcel);
                }
                SetWorkText(packLabels[visible],u.code,.13f,.04f);
                var prop=stockProps[visible++];prop.gameObject.SetActive(true);prop.name=u.barcode;
                prop.localPosition=rack?new Vector3(9.01f+i*.62f+(n%3-1)*.159f,1.198f+n/3*.308f,-13.14f):
                    shift.duty==Duty.Pack?new Vector3(12.7f+(n-2)*.154f,1.246f,-13.15f):
                    cart.localPosition+new Vector3((n-2)*.17f,1.24f,0);
            }
            for(int n=visible;n<stockProps.Count;n++)stockProps[n].gameObject.SetActive(false);
            for(int i=0;i<counts.Length;i++){
                string code=WarehouseShift.Codes[i];
                SetWorkText(stockLabels[code],shift.duty==Duty.Count?"Count":counts[i]+(counts[i]==1?" unit":" units"),.51f,.066f);
            }
            SetWorkText(cartCount,shift.duty==Duty.Pack?"On scale":inCart+" in cart",.88f,.094f);
            SetWorkText(carriedLabel,"Door "+shift.Order.door,.405f,.078f);
            string scan=shift.duty switch{
                Duty.PutAway=>shift.Incoming.code,Duty.Pack=>shift.Weight+"g",
                Duty.Load=>shift.Order.door,_=>"READY"
            };
            SetWorkText(scannerDisplay,scan,.056f,.015f);
            FollowTools();
        }
    }
}
