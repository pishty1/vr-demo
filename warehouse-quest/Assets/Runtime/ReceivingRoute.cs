using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        static readonly Color ReceivedGreen = new Color32(85, 243, 164, 255);

        // Locations match the three timber skids in bay.js. Each has an aisle and end label.
        static readonly (string code, float z)[] ReceivingCrates = {
            ("R-06", -1.8f), ("R-04", 1.4f), ("R-09", 4.5f)
        };
        string rejectedCrate;

        void ShowCrateLabels()
        {
            foreach(var crate in ReceivingCrates){
                DrawCrateLabel(crate.code,new(11.78f,1.08f,crate.z),90);
                DrawCrateLabel(crate.code,new(12.8f,1.03f,crate.z-.72f),0);
            }
        }

        void DrawCrateLabel(string code,Vector3 position,float yaw)
        {
            var plaque=new GameObject("Crate "+code).transform;
            plaque.SetParent(ui,false);
            plaque.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            bool accepted=demo.visitor.received && code=="R-04";
            bool rejected=code==rejectedCrate;
            Box(plaque,Vector3.zero,new(.82f,.28f,.024f),rejected?new Color32(135,45,29,255):InboundSign);
            model.Text(plaque,code,new(0,0,-.016f),.19f,BayModel.Ivory,TextAnchor.MiddleCenter);
            if(!demo.visitor.received)HitZone.Add(plaque,"crate",code,Vector3.zero,new(.85f,.32f,.046f),9);
            if(!accepted && !rejected)return;

            var stamp=new GameObject(accepted?"R-04 accepted":"Mismatch "+code).transform;
            stamp.SetParent(plaque,false);
            stamp.localPosition=new(0,.36f,0);
            if(rejected){
                Box(stamp,Vector3.zero,new(.38f,.38f,.025f),new Color32(135,45,29,255));
                foreach(float angle in new[]{45f,-45f}){
                    var stroke=model.Shape(PrimitiveType.Cube,"Cross",stamp,new(0,0,-.018f),new(.33f,.047f,.008f),BayModel.Ivory);
                    stroke.transform.localRotation=Quaternion.Euler(0,0,angle);
                }
                return;
            }
            Box(stamp, Vector3.zero, new(.43f,.43f,.025f), BayModel.Slate);
            var shortStroke = model.Shape(PrimitiveType.Cube,"Tick",stamp,new(-.088f,-.038f,-.018f),new(.145f,.046f,.008f),ReceivedGreen);
            shortStroke.transform.localRotation = Quaternion.Euler(0,0,-45);
            var longStroke = model.Shape(PrimitiveType.Cube,"Tick",stamp,new(.055f,.012f,-.018f),new(.284f,.046f,.008f),ReceivedGreen);
            longStroke.transform.localRotation = Quaternion.Euler(0,0,48);
        }

        void CheckCrate(HitZone label,QuestHand hand)
        {
            if(screen!="demoReceive" || demo.visitor.received)return;
            if(label.id!="R-04"){
                rejectedCrate=label.id;
                hand.Pulse(.24f,.065f);
                radio.Select(null);
                Show("demoReceive");
                return;
            }
            rejectedCrate=null;
            demo.visitor.received=true;
            hand.Pulse(.52f,.14f);
            radio.Effect("reader",label.transform.position);
            EnterShortTask("demoGate");
        }
    }
}
