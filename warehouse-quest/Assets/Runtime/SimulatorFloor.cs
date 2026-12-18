using System;
using System.Collections.Generic;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        Transform workcell,beltBox,arrival,damage,packedBox,printed,cart;
        TextMesh parcelLabel,inboundCode,scaleReadout,cartCount;
        readonly Dictionary<string,TextMesh> stockLabels=new();
        readonly Dictionary<string,Transform> simActions=new();
        readonly List<TextMesh> terminals=new(),statusLines=new();
        readonly List<Transform> rollers=new();
        Transform WorkPart(string name,Vector3 at,Transform parent=null){
            var part=new GameObject(name).transform;
            part.SetParent(parent??workcell,false);part.localPosition=at;return part;
        }
        TextMesh WorkText(Transform parent,string message,Vector3 at,float height,float width,Color color){
            var t=model.Text(parent,message,at,height,color,TextAnchor.MiddleCenter);
            t.transform.localRotation=Quaternion.Euler(0,180,0);
            FitDispatchText(t,width,height);return t;
        }
        void SetWorkText(TextMesh t,string message,float width,float height){
            if(t.text==message)return;
            t.text=message;
            var bounds=t.GetComponent<MeshRenderer>().localBounds;
            t.transform.localScale=Vector3.one*Mathf.Min(width/Mathf.Max(.001f,bounds.size.x),height/Mathf.Max(.001f,bounds.size.y));
        }
        Transform WorkKey(string key,string title,Vector3 at,float width,Color colour,Transform parent=null){
            var root=WorkPart("Station "+key,at,parent);
            SignColour(HallBox("Touch plate",Vector3.zero,new(width,.22f,.036f),colour,false,root),colour);
            WorkText(root,title,new(0,0,.023f),.107f,width*.88f,Color.white);
            HitZone.Add(root,"work",key,new(0,0,.035f),new(width,.23f,.045f),9);
            simActions.Add(key,root);
            return root;
        }
        readonly List<Transform> stationMarkers=new();
        // Sign faces stay at a fixed brightness in both shifts. Gold marks the active bench.
        static readonly Color Graphite=new Color32(35,43,55,255);
        static readonly Color Aluminium=new Color32(177,186,197,255);
        static readonly Color FrameSteel=BayModel.FrameSteel;
        static readonly Color InboundSign=BayModel.InboundSign;
        static readonly Color StockSign=new Color32(0,110,87,255);
        static readonly Color PackingSign=new Color32(171,67,12,255);
        static readonly Color OutboundSign=new Color32(103,61,156,255);
        Renderer progressBand;
        static Color TaskColour(Duty duty)=>duty switch {
            Duty.Receive or Duty.Unload=>InboundSign,
            Duty.PutAway or Duty.Pick or Duty.Count=>StockSign,
            Duty.Weigh or Duty.Pack or Duty.Print or Duty.Load=>PackingSign,
            _=>OutboundSign
        };
        void SignColour(Transform panel,Color colour){
            panel.GetComponent<Renderer>().sharedMaterial=model.Flat(colour);
        }
        void Terminal(string title,float x,float z,float w,Color colour){
            var board=WorkPart(title,new(x,2.02f,z));
            HallBox("Terminal",Vector3.zero,new(w,.62f,.06f),Graphite,false,board);
            SignColour(HallBox("Header band",new(0,.207f,.033f),new(w,.186f,.012f),colour,false,board),colour);
            WorkText(board,title,new(0,.204f,.044f),.109f,w-.12f,Color.white);
            var marker=HallBox("Active station",new(0,.303f,.034f),new(w,.026f,.018f),BayModel.Gold,false,board);
            marker.GetComponent<Renderer>().sharedMaterial=model.Flat(BayModel.Gold);
            stationMarkers.Add(marker);
            terminals.Add(WorkText(board,"Ready",new(0,.01f,.04f),.12f,w-.14f,BayModel.Ivory));
            statusLines.Add(WorkText(board,"Scan",new(0,-.185f,.04f),.073f,w-.14f,BayModel.Gold));
        }
        Transform Carton(string title,Vector3 at){
            var box=WorkPart(title,at);
            HallBox("Kraft",Vector3.zero,new(.56f,.39f,.44f),Color.white,false,box,"carton");
            FixtureMesh(WorkPart("Seal",Vector3.zero,box),cartonTape,model.Flat(new Color32(213,158,92,255),true));
            HallBox("Waybill",new(0,0,.224f),new(.43f,.24f,.008f),BayModel.Ivory,false,box);
            FixtureMesh(WorkPart("Carton print",Vector3.zero,box),cartonPrint,model.Flat(BayModel.Ink,true));
            return box;
        }
        Collider[] stationControls;
        TextMesh missionProgress;
        float idleSeconds,nextIdlePose;
        void SetFloorState(){
            foreach(var control in stationControls)control.enabled=Working;
            int active=Working&&shift.mission>0&&!shift.rehearsal?shift.duty switch {
                Duty.Receive=>0,Duty.PutAway or Duty.Pick=>1,Duty.Weigh or Duty.Pack or Duty.Print=>2,_=>-1
            }:-1;
            for(int i=0;i<stationMarkers.Count;i++)stationMarkers[i].gameObject.SetActive(i==active);
            SetYard(OnShift&&shift.Scheduled);
            bool mission=Working&&shift.mission>0&&!shift.rehearsal;
            progressBand.sharedMaterial=model.Flat(mission?TaskColour(shift.duty):StockSign);
            if(!mission)
                SetWorkText(missionProgress,"STOCK CONTROL",3.24f,.123f);
            if(OnShift&&!shift.Done)return;
            RestoreShutters();
            foreach(var prop in new[]{arrival,packedBox,labelStrip,beltBox,loadingBay,routeBarrier,detourMarks,simActions["01"],simActions["02"]})
                prop.gameObject.SetActive(false);
            foreach(var prop in stockProps)prop.gameObject.SetActive(false);
            foreach(var label in stockLabels.Values)SetWorkText(label,"0 units",.51f,.066f);
            foreach(var label in terminals)SetWorkText(label,"Standby",2.21f,.115f);
            foreach(var label in statusLines)SetWorkText(label,"Start at reception",2.2f,.084f);
            SetWorkText(cartCount,"Empty",.88f,.094f);
            SetWorkText(scaleReadout,"0 g",.65f,.068f);
            FollowTools();
            StageAt(idleSeconds);
        }
        void BuildWorkcell(){
            workcell=WorkPart("Simulator floor",Vector3.zero,dispatchHall);
            MakeTools();BuildStaging();BuildYard();BuildLoading();
            foreach(var child in dispatchHall.GetComponentsInChildren<Transform>())
                if(child.name=="Steel roller")rollers.Add(child);
            foreach(float x in new[]{7.2f,10.25f,13.27f}){
                float w=x==10.25f?3.46f:2.36f;
                HallBox("Bench",new(x,.93f,-13.2f),new(w,.13f,.85f),Aluminium,true,workcell,"tread");
                foreach(float dx in new[]{-.46f,.46f}){
                    HallBox("Post",new(x+dx*w,1.18f,-13.51f),new(.08f,2.36f,.08f),FrameSteel,true,workcell);
                    HallBox("Foot",new(x+dx*w,.45f,-12.88f),new(.08f,.9f,.08f),FrameSteel,true,workcell);
                }
                HallBox("Apron",new(x,.65f,-12.82f),new(w,.42f,.146f),Aluminium,true,workcell);
            }
            Terminal("01   /   GOODS IN",7.2f,-13.46f,2.36f,InboundSign);
            Terminal("02   /   STOCK CONTROL",10.25f,-13.46f,3.46f,StockSign);
            Terminal("03   /   PACK & WEIGH",13.27f,-13.46f,2.36f,PackingSign);
            arrival=Carton("Inbound parcel",new(7.2f,1.19f,-13.17f));
            inboundCode=WorkText(arrival,"A-12",new(0,.04f,.234f),.092f,.39f,BayModel.Ink);
            damage=WorkPart("Split seam",new(.14f,.11f,.24f),arrival);
            for(int i=0;i<3;i++){
                var split=HallBox("Tear",new(i%2*.035f,-.092f*i,0),new(.045f,.128f,.009f),new Color32(143,50,30,255),false,damage);
                split.localRotation=Quaternion.Euler(0,0,i%2==0?-30:30);
            }
            WorkKey("accept","Accept",new(6.63f,.81f,-12.73f),.87f,InboundSign);
            WorkKey("hold","Hold",new(7.77f,.81f,-12.73f),.87f,InboundSign);
            int col=0;
            foreach(string code in WarehouseShift.Codes){
                float x=9.01f+col++*.62f;
                var bin=WorkPart("Stock "+code,new(x,.995f,-13.14f));
                bin.localRotation=Quaternion.Euler(0,180,0);
                FixtureMesh(bin,toteMesh,model.Flat(new Color32(49,112,143,255),true));
                WorkKey(code,code,new(x,1.16f,-12.86f),.56f,StockSign);
                stockLabels[code]=WorkText(workcell,"0 units",new(x,.95f,-12.77f),.066f,.51f,BayModel.Ivory);
            }
            HallBox("Scale",new(12.7f,1.045f,-13.15f),new(.83f,.1f,.61f),Graphite,true,workcell);
            scaleReadout=WorkText(workcell,"0 g",new(12.7f,1.056f,-12.836f),.068f,.65f,BayModel.Gold);
            WorkKey("weigh","Weigh",new(12.54f,.802f,-12.73f),.63f,PackingSign);
            WorkKey("Small","Small",new(13.26f,.802f,-12.73f),.63f,PackingSign);
            WorkKey("Large","Large",new(13.98f,.802f,-12.73f),.63f,PackingSign);
            packedBox=Carton("Packed order",new(12.7f,1.29f,-13.15f));
            printed=WorkPart("Shipping label",new(0,.04f,.234f),packedBox);
            parcelLabel=WorkText(printed,"Door 02",Vector3.zero,.08f,.39f,BayModel.Ink);
            HallBox("Thermal printer",new(13.84f,1.21f,-13.16f),new(.75f,.43f,.54f),Aluminium,true,workcell);
            HallBox("Printer lid",new(13.84f,1.43f,-13.16f),new(.768f,.043f,.552f),Graphite,false,workcell);
            HallBox("Label spindle",new(13.84f,1.46f,-13.144f),new(.459f,.02f,.041f),Steel,false,workcell);
            foreach(float dx in new[]{-.308f,.308f})
                HallBox("Latch",new(13.84f+dx,1.371f,-12.882f),new(.054f,.062f,.022f),Amber,false,workcell);
            HallBox("Printer foot",new(13.84f,1.006f,-13.16f),new(.762f,.026f,.55f),Graphite,false,workcell);
            WorkKey("print","Print label",new(13.84f,1.23f,-12.87f),.73f,PackingSign);
            HallBox("Label chute",new(13.84f,1.37f,-12.86f),new(.46f,.038f,.16f),Graphite,false,workcell);
            foreach(float x in new[]{14.66f,15.34f})
                HallBox("Send bracket",new(x,.957f,-12.7f),new(.048f,.4f,.14f),Steel,false,workcell);
            WorkKey("load","Send",new(15,1.14f,-12.62f),.86f,PackingSign);
            beltBox=Carton("Conveyor parcel",new(15,1.178f,-13.1f));
            WorkKey("collect","Collect",new(0,.035f,.25f),.59f,OutboundSign,beltBox);
            foreach(var door in new[]{"01","02"}){
                var panel=WorkKey(door,"Hand over",new(door=="01"?-3.5f:3.5f,1.32f,-19.4f),1.36f,OutboundSign);
                HallBox("Handover mount",new(0,-.16f,-.044f),new(.27f,.3f,.064f),Steel,false,panel);
            }
            cart=WorkPart("Picking trolley",new(11.33f,0,-10.02f));
            HallBox("Cart deck",new(0,.72f,0),new(1.05f,.09f,.61f),Aluminium,true,cart);
            foreach(float x in new[]{-.41f,.41f})foreach(float z in new[]{-.21f,.21f}){
                HallBox("Caster",new(x,.1f,z),new(.12f,.19f,.08f),Graphite,false,cart);
                HallBox("Strut",new(x,.45f,z),new(.045f,.55f,.05f),Aluminium,false,cart);
            }
            HallBox("Cart tub",new(0,.92f,0),new(.96f,.33f,.56f),new Color32(84,114,153,255),true,cart);
            HallBox("Trolley rim",new(0,1.066f,0),new(.994f,.038f,.591f),FrameSteel,false,cart);
            HallBox("Trolley label",new(0,.889f,-.282f),new(.90f,.209f,.006f),Graphite,false,cart);
            cartCount=WorkText(cart,"Empty",new(0,.93f,-.287f),.094f,.88f,BayModel.Ivory);
            cartCount.transform.localRotation=Quaternion.identity;
            MakeHandles();
            stationControls=Array.ConvertAll(workcell.GetComponentsInChildren<HitZone>(true),zone=>zone.GetComponent<Collider>());
        }
    }
}
