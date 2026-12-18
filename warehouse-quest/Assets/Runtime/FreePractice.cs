using System;
using System.Linq;
using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseShift
    {
        public bool openBasket;
        public static WarehouseShift Practice(int seed,Duty station){
            var s=Create(seed,ShiftMode.Free,1);
            if(station==Duty.Receive)return s;
            if(station==Duty.Pick){
                s.units.Clear();s.Order.products.Clear();s.openBasket=true;
                for(int i=0;i<Codes.Length;i++)
                    for(int j=0;j<3;j++)
                        s.units.Add(new StockUnit{location=StockLocation.Rack,code=Codes[i],grams=Weights[i],
                            barcode=s.id.Substring(0,8)+"-"+(s.units.Count+1).ToString("000")});
                s.duty=Duty.Pick;
                return s;
            }
            // Stage real stock through each preceding operation without crediting the learner.
            while(s.duty!=station){
                if(s.duty==Duty.Transit)s.Advance(4);
                else if(!s.Apply(s.Next))throw new ArgumentException("Unavailable practice station");
            }
            s.events.Clear();s.seconds=0;s.inspected=s.quarantined=0;s.feedback="";
            return s;
        }
    }

    public sealed partial class WarehouseTrainer
    {
        void PracticePanel(){
            Text("Free practice",-.55f,.248f,.05f,BayModel.Ivory);
            Text("Choose a station to start fresh with sample stock.",-.55f,.171f,.029f,BayModel.Ivory);
            void Key(Duty stage,string label,float x,float y)=>Button("try"+stage,label,x,y,.52f,.088f,false);
            Key(Duty.Receive,"Goods in",-.275f,.075f);Key(Duty.Pick,"Pick any items",.275f,.075f);
            Key(Duty.Weigh,"Weigh & pack",-.275f,-.038f);Key(Duty.Print,"Print label",.275f,-.038f);
            Key(Duty.Load,"Conveyor",-.275f,-.151f);Key(Duty.Collect,"Dispatch",.275f,-.151f);
            if(!shift.Done)Button("continueWork","Resume",-.275f,-.28f,.52f,.09f,true);
            Button("reception","Reception",.275f,-.28f,.52f,.09f,false);
            model.DrawControlPanel(ui);
        }
    }
}
