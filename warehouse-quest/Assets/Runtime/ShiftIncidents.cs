using System;
using System.Linq;

namespace FirstShift
{
    public sealed partial class WarehouseShift
    {
        public string IncidentText=>incident switch {
            "route"=>"The aisle behind Staging is blocked. Dispatch is waiting for this order.",
            "scanner"=>"Scanner offline. The last item has no scan confirmation.",
            "missing"=>"The next bin is empty. The stock system still lists the item.",
            "priority"=>"Dispatch needs the next order first. Nothing has been picked yet.",
            "belt"=>"The conveyor stopped with a parcel on it.",
            "dock"=>"Dispatch has changed the door. The old label is invalid.",
            _=>""
        };
        public string ResponseLabel(string response)=>response switch {
            "detour"=>"Report it and use the front aisle",
            "direct"=>"Take the rear aisle as usual",
            "spare"=>"Request a spare scanner",
            "guess"=>"Count the unconfirmed scan",
            "replenish"=>"Report shortage and request stock",
            "substitute"=>"Pick a similar code",
            "swap"=>"Bring the next order forward",
            "ignore"=>"Keep the current order",
            "service"=>"Report the stoppage and wait",
            "ship"=>"Mark the parcel as shipped",
            "relabel"=>"Request a replacement label",
            "old"=>"Use the old label",
            _=>""
        };
        public string[] Responses=>incident switch {
            "route"=>new[]{"direct","detour"},
            "scanner"=>new[]{"spare","guess"},
            "missing"=>new[]{"substitute","replenish"},
            "priority"=>new[]{"swap","ignore"},
            "belt"=>new[]{"ship","service"},
            "dock"=>new[]{"relabel","old"},
            _=>Array.Empty<string>()
        };
        public string[] Options(){
            if(rehearsal||mode==ShiftMode.Free||Done||incident!=""||mode==ShiftMode.Assessment)return Array.Empty<string>();
            return new[]{"damage","scanner","missing","priority","belt","dock","route"}.Where(k=>k switch{
                "damage"=>duty==Duty.Receive && !Incoming.damaged,
                "scanner"=>duty==Duty.Receive||duty==Duty.Pick||duty==Duty.PutAway,
                "missing"=>duty==Duty.Pick,
                "priority"=>!Scheduled&&duty==Duty.Pick && index+1<orders.Count && Weight==0,
                "route"=>duty==Duty.Collect&&!routeClosed&&mode!=ShiftMode.Team,
                "belt"=>duty==Duty.Transit,
                "dock"=>duty==Duty.Load||duty==Duty.Deliver,
                _=>false
            }).ToArray();
        }
        public bool Inject(string kind){
            if(!Options().Contains(kind))return false;
            var e=new ShiftEvent{sequence=events.Count+1,seconds=seconds,order=Order.number,task="Radio",action=kind,accepted=true};
            if(kind=="damage"){
                Incoming.damaged=true;e.barcode=Incoming.barcode;
                units.Add(new StockUnit{load=Incoming.load,code=Incoming.code,grams=Incoming.grams,barcode=id.Substring(0,8)+"-"+(units.Count+1).ToString("000")});
                e.message="Damage on inbound carton";
            }else{
                incident=kind;
                if(kind=="missing"){
                    string code=Next;
                    foreach(var u in units.Where(u=>u.code==code && u.location==StockLocation.Rack))u.location=StockLocation.Reserve;
                }
                if(kind=="route"){routeClosed=true;e.closureX=barrierX;}
                if(kind=="dock")Order.door=Order.door=="01"?"02":"01";
                e.message=IncidentText;
            }
            events.Add(e);return true;
        }
        bool Respond(string action){
            string expected=incident switch {
                "route"=>"detour","scanner"=>"spare","missing"=>"replenish","priority"=>"swap","belt"=>"service","dock"=>"relabel",_=>""
            };
            if(action!=expected)return false;
            switch(incident){
                case "route":feedback="Use the front aisle past Packing and Goods In.";break;
                case "missing":
                    foreach(var u in units.Where(u=>u.location==StockLocation.Reserve))u.location=StockLocation.Rack;
                    feedback="Replacement stock arrived";break;
                case "priority":
                    (orders[index],orders[index+1])=(orders[index+1],orders[index]);
                    feedback="Priority order released";break;
                case "dock":
                    if(duty==Duty.Load)duty=Duty.Print;
                    feedback="New destination · Door "+Order.door;break;
                case "scanner":feedback="Spare scanner ready";break;
                case "belt":feedback="Service complete · Belt restarted";break;
            }
            incident="";return true;
        }
    }
}
