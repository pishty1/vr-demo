using System;
using System.Linq;

namespace FirstShift
{
    public sealed partial class WarehouseShift
    {
        public int unloaded;
        public float departedAt;
        public float inboundWork,outboundWork;
        public int inboundJobs,outboundJobs;
        public bool ManifestLeft=>new Random(seed^(index*619)).Next(2)==0;
        void RunTransfers(float delta){
            // A queued transfer is one trip to the next table and a walk back.
            inboundWork=Math.Min(inboundJobs*12,inboundWork+delta);
            outboundWork=Math.Min(outboundJobs*12,outboundWork+delta);
        }
        public bool Scheduled=>mode==ShiftMode.Day||mode==ShiftMode.Extended;
        public string ShiftLabel=>Scheduled?(mode==ShiftMode.Day?"Two deliveries":"Three deliveries"):mode.ToString();
        public float ArrivalTime=>unloaded==0?6:departedAt+32;
        public bool AtBay=>unloaded<orders.Count&&seconds>=ArrivalTime;
        public int Manifest(int load)=>100+(int)(((uint)seed%900+load*173)%900);
        public string Docket(int load)=>"IN-"+Manifest(load);
        public int LoadCount(int load)=>units.Count(u=>u.load==load&&u.location==StockLocation.Vehicle);
        public string OtherDocket=>"IN-"+(Manifest(index)%10==9?Manifest(index)-1:Manifest(index)+1);
        public string ClockTime=>TimeSpan.FromMinutes(6*60+Math.Min(719,(int)(seconds/6))).ToString(@"hh\:mm");
        public string BayStatus=>unloaded==orders.Count?"All loads received":
            AtBay?(duty==Duty.Unload?"Match the lorry ID":"Next load waiting"):
            "Due in "+(int)Math.Ceiling(ArrivalTime-seconds)+" s";
        bool ReleaseLoad(string docket,out string message){
            if(docket!=Docket(index)){message="Check the ID on the rear doors.";return false;}
            int count=LoadCount(index);
            foreach(var u in units)
                if(u.location==StockLocation.Vehicle&&u.load==index)u.location=StockLocation.Inbound;
            inboundJobs+=count;unloaded++;departedAt=seconds;duty=Duty.Receive;
            message=docket+" released · "+count+" cartons at Goods In";
            return true;
        }
    }
}
