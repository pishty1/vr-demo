using System;
using System.Collections.Generic;
using System.Linq;

namespace FirstShift
{
    public enum StockLocation { Inbound, Quarantine, Rack, Cart, Carton, Belt, Outbound, Shipped, Reserve, Vehicle, Staged, Pallet }
    public enum Duty { Receive, PutAway, Pick, Weigh, Pack, Print, Load, Transit, Collect, Deliver, Complete, Count, Unload, Palletize, Release }
    public enum ShiftMode { Training, Full, Free, Assessment, Career, Scenario, Team, Day, Extended = 8 }

    [Serializable] public sealed class StockUnit
    {
        public string barcode, code, order;
        public int grams,load;
        public StockLocation location;
        public bool damaged;
    }
    [Serializable] public sealed class WorkOrder
    {
        public string number,door;
        public List<string> products=new();
        public bool delivered;
    }
    [Serializable] public sealed class ShiftEvent
    {
        public int sequence;
        public float seconds;
        public string order,task,action,barcode,message,actor;
        public bool accepted,located;
        public float x,z,closureX;
    }

    // All state transitions are independent of controller, scene and display code.
    [Serializable] public sealed partial class WarehouseShift
    {
        public static readonly string[] Codes={"A-12","A-21","C-04","C-40","D-08"};
        static readonly int[] Weights={310,480,240,560,360};
        public string id;
        public ShiftMode mode;
        public int seed,index,errors,correct,inspected,quarantined;
        public float seconds,beltTime;
        public Duty duty;
        public string feedback="",incident="";
        public List<StockUnit> units=new();
        public List<WorkOrder> orders=new();
        public List<ShiftEvent> events=new();

        public bool routeClosed;
        public float barrierX=10;
        public string Lane=>(Order.number[Order.number.Length-3]+Order.number[Order.number.Length-1])%2==0?"A":"B";
        public string PalletKey=>"Pallet "+Lane;
        public bool Loading=>duty==Duty.Palletize||duty==Duty.Release;
        public WorkOrder Order=>orders[index];
        public StockUnit Incoming=>units.FirstOrDefault(u=>u.location==StockLocation.Inbound);
        public int Available(string code)=>units.Count(u=>u.location==StockLocation.Rack && u.code==code);
        public int Needed(string code)=>Order.products.Count(c=>c==code)-units.Count(u=>u.order==Order.number && u.code==code);
        public int Weight=>units.Where(u=>u.order==Order.number).Sum(u=>u.grams);
        public string Box=>Weight<=1000?"Small":"Large";
        public int Delivered=>orders.Count(o=>o.delivered);
        public bool Done=>duty==Duty.Complete;
        public string Remaining=>string.Join("   ",Codes.Where(c=>Needed(c)>0).Select(c=>c+" x"+Needed(c)));
        public string Next=>duty switch {
            Duty.Unload=>Docket(index),
            Duty.Count=>Available(AuditCode).ToString(),
            Duty.Receive=>Incoming.damaged?"hold":"accept",
            Duty.PutAway=>Incoming.code,
            Duty.Pick when openBasket=>"weigh",
            Duty.Pick=>Codes.First(c=>Needed(c)>0),
            Duty.Weigh=>"weigh", Duty.Pack=>Box,Duty.Print=>"print",Duty.Load=>"load",
            Duty.Collect=>"collect",Duty.Deliver=>Order.door,
            Duty.Palletize=>PalletKey,Duty.Release=>"dispatchLoad",_=>""
        };

        public static WarehouseShift Create(int seed,ShiftMode mode,int count)
        {
            if(count<1||count>20)throw new ArgumentOutOfRangeException(nameof(count));
            var random=new Random(seed);
            var shift=new WarehouseShift{id=Guid.NewGuid().ToString("N"),mode=mode,seed=seed};
            int load=0;
            void Add(string code,bool damaged=false){
                shift.units.Add(new StockUnit{load=load,location=shift.Scheduled?StockLocation.Vehicle:StockLocation.Inbound,code=code,grams=Weights[Array.IndexOf(Codes,code)],
                    barcode=shift.id.Substring(0,8)+"-"+(shift.units.Count+1).ToString("000"),damaged=damaged});
            }
            for(int i=0;i<count;i++){
                load=i;
                var order=new WorkOrder{number="FS-"+(random.Next(100,1000)*100+i),door=random.Next(2)==0?"01":"02"};
                var choices=Codes.OrderBy(_=>random.Next()).ToArray();
                int size=mode==ShiftMode.Training?2:3+random.Next(3);
                for(int j=0;j<size;j++){
                    int start=j<2?j:random.Next(choices.Length);
                    string code=choices[start];
                    // Limit each pick face to one row of three visible cartons.
                    if(count<=3 && shift.units.Count(u=>u.code==code&&!u.damaged)>=3)
                        code=choices.First(c=>shift.units.Count(u=>u.code==c&&!u.damaged)<3);
                    order.products.Add(code);
                    if(i==0 && j==1)Add(code,true);
                    Add(code);
                }
                shift.orders.Add(order);
            }
            if(mode==ShiftMode.Scenario)shift.units[0].damaged=true;
            if(mode==ShiftMode.Scenario)Add(shift.units[0].code);
            if(shift.Scheduled)shift.duty=Duty.Unload;
            return shift;
        }

        void MoveBatch(StockLocation destination){
            foreach(var u in units)if(u.order==Order.number)u.location=destination;
        }

        public bool Apply(string action,string barcode=null)
        {
            if(Done||(duty==Duty.Transit&&incident=="")||string.IsNullOrEmpty(action))return false;
            var entry=new ShiftEvent{sequence=events.Count+1,seconds=seconds,order=Order.number,task=duty.ToString(),action=action};
            bool Result(bool ok,string text){
                entry.accepted=ok;feedback=entry.message=text;events.Add(entry);
                if(!ok)Remember(entry);
                if(mode!=ShiftMode.Free&&!rehearsal){if(ok)correct++;else errors++;}
                return ok;
            }
            if(incident!=""){
                entry.task="Radio / "+incident;
                if(!Respond(action))return Result(false,RadioCorrection);
                return Result(true,feedback);
            }
            if(duty==Duty.Unload){
                if(!AtBay){feedback="Wait for the lorry to reach the bay.";return false;}
                return Result(ReleaseLoad(action,out var message),message);
            }
            if(duty==Duty.Count){
                entry.task="Stock check / "+AuditCode;
                if(action!=Next)return Result(false,action+" entered. Recount "+AuditCode+".");
                audits++;
                if(audits==Codes.Length){counted=true;duty=Duty.Pick;}
                return Result(true,"Stock count matched");
            }
            if(duty==Duty.Receive)entry.barcode=Incoming.barcode;
            if(duty==Duty.Pick && Codes.Contains(action)){
                if(openBasket && Order.products.Count>=5)return Result(false,"Trolley full. Weigh or return a pack.");
                if(!openBasket && Needed(action)<=0)return Result(false,action+(Order.products.Contains(action)?" already picked.":" is off the order.")+" Need "+Remaining);
                var item=units.FirstOrDefault(u=>u.code==action && u.location==StockLocation.Rack && (barcode==null||u.barcode==barcode));
                if(item==null)return Result(false,"No stock available at this location.");
                if(openBasket)Order.products.Add(action);
                item.location=StockLocation.Cart;item.order=Order.number;entry.barcode=item.barcode;
                if(!openBasket && Order.products.All(c=>Needed(c)==0))duty=Duty.Weigh;
                return Result(true,action+" scanned into cart");
            }
            if(openBasket && duty==Duty.Pick){
                if(action=="return"){
                    var pack=units.FirstOrDefault(u=>u.location==StockLocation.Cart&&u.barcode==barcode);
                    if(pack==null)return Result(false,"Choose a pack from the trolley.");
                    pack.location=StockLocation.Rack;pack.order=null;Order.products.Remove(pack.code);
                    entry.barcode=barcode;return Result(true,pack.code+" returned to rack");
                }
                if(action!="weigh"||Weight==0)return Result(false,"Pick 1 to 5 packs, then select Weigh.");
                openBasket=false;duty=Duty.Weigh;
            }
            if(action!=Next){
                if(duty==Duty.Receive && (action=="hold"||action=="accept"))
                    return Result(false,Incoming.damaged?"Damaged carton. Select Hold.":"Carton intact. Select Accept.");
                if(duty==Duty.PutAway && Codes.Contains(action))return Result(false,"Bin "+action+" selected. Match "+Incoming.code+".");
                if(duty==Duty.Pack && (action=="Small"||action=="Large"))
                    return Result(false,Weight+" g needs "+Box+". Small holds up to 1000 g.");
                if(duty==Duty.Palletize)return Result(false,"Check the parcel label. Use "+PalletKey+".");
                if(duty==Duty.Release)return Result(false,"Parcel loaded. Select Dispatch load.");
                if(duty==Duty.Deliver)return Result(false,"Check the label. Use Door "+Order.door+".");
                return Result(false,WrongStep);
            }
            switch(duty){
                case Duty.Receive:
                    inspected++;
                    if(Incoming.damaged){
                        Incoming.location=StockLocation.Quarantine;quarantined++;
                        if(Incoming==null)duty=Duty.Pick;
                        return Result(true,"Damaged item held for review");
                    }
                    duty=Duty.PutAway;return Result(true,"Accepted. Scan the matching rack.");
                case Duty.PutAway:
                    entry.barcode=Incoming.barcode;Incoming.location=StockLocation.Rack;
                    duty=Incoming==null?Duty.Pick:Duty.Receive;
                    return Result(true,"Stock added to rack");
                case Duty.Weigh:duty=Duty.Pack;return Result(true,"Scale reading "+Weight+" g");
                case Duty.Pack:MoveBatch(StockLocation.Carton);duty=Duty.Print;return Result(true,Box+" carton packed");
                case Duty.Print:duty=Duty.Load;return Result(true,"Label printed for Door "+Order.door);
                case Duty.Load:if(Scheduled)outboundJobs++;MoveBatch(StockLocation.Belt);beltTime=0;duty=Duty.Transit;return Result(true,"Conveyor started");
                case Duty.Collect:MoveBatch(StockLocation.Outbound);duty=Duty.Deliver;return Result(true,"Parcel collected");
                case Duty.Deliver:
                    routeClosed=false;
                    MoveBatch(StockLocation.Staged);duty=Duty.Palletize;
                    return Result(true,Order.number+" staged at Door "+Order.door);
                case Duty.Palletize:
                    MoveBatch(StockLocation.Pallet);duty=Duty.Release;
                    return Result(true,Order.number+" on "+PalletKey);
                case Duty.Release:
                    MoveBatch(StockLocation.Shipped);Order.delivered=true;
                    if(index+1==orders.Count)duty=Duty.Complete;
                    else {index++;duty=Scheduled?Duty.Unload:Duty.Pick;}
                    return Result(true,entry.order+" delivered");
                default:return false;
            }
        }
        public void Advance(float delta){
            if(Done||delta<=0)return;
            seconds+=delta;
            if(Scheduled)RunTransfers(delta);
            if(duty!=Duty.Transit||incident!="")return;
            beltTime=Math.Min(4,beltTime+delta);
            if(beltTime>=4){duty=Duty.Collect;feedback="Parcel ready at conveyor exit";}
        }
    }
}
