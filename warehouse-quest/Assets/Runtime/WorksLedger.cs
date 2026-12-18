using System;
using System.Collections.Generic;

namespace FirstShift
{
    internal sealed partial class WorksFlow
    {
        // Quantities are illustrative grams for one 15-piece tray.
        internal const int Pieces=15;
        internal sealed class Recipe
        {
            internal readonly string name,process;
            internal readonly int flour,butter,sugar,cocoa,cream,ginger,syrup;
            internal readonly float bakePitch;
            internal Recipe(string title,string process,int flour,int butter,int sugar,float pitch,
                int cocoa=0,int cream=0,int ginger=0,int syrup=0){
                name=title;this.process=process;this.flour=flour;this.butter=butter;this.sugar=sugar;
                this.cocoa=cocoa;this.cream=cream;this.ginger=ginger;this.syrup=syrup;bakePitch=pitch;
            }
            internal string Formula=>$"{flour}g flour   {butter}g butter   {sugar}g sugar"+
                (cocoa>0?$"   {cocoa}g chocolate":cream>0?$"   {cream}g cream":ginger>0?$"   {ginger}g ginger   {syrup}g syrup":"");
        }
        internal static readonly Recipe[] Recipes={
            new("Choc digestives","Chocolate curtain",150,45,30,2.05f,cocoa:60),
            new("Butter rounds","Rotary stamp",135,75,30,1.85f),
            new("Cream sandwiches","Pipe & sandwich",165,45,45,2.3f,cream:45),
            new("Ginger biscuits","Spiced dough",150,30,15,1.95f,ginger:6,syrup:45)
        };
        internal enum Step { Mill,Mixing,Baking,Lift,Cooling,Finishing,Inspection,Packing,Case,Stores,Loading,Wagon,Sent,Rejected }
        internal struct Lot{
            internal int id,delivery,kind,order,serial,tin,crate;
            internal Step step;
            internal float born;
            internal string Date=>new DateTime(1952,6,2).AddDays((int)(born/86400)).ToString("dd MMM yyyy",System.Globalization.CultureInfo.InvariantCulture);
            internal Recipe Product=>Recipes[kind];
        }
        // FIFO production has at most 14 routes, 26 cases in transit and one wagon.
        // A bounded journal keeps the live lots plus recent fulfilled orders.
        readonly Lot[] book=new Lot[512];
        readonly int[] manifest=new int[512];
        internal readonly int[] wagon=new int[6],byKind=new int[4],sold=new int[4];
        internal int flour,butter=1800,sugar=1200,cream=450,ginger=60,syrup=450,paper=36,labels=36,wood=9;
        internal int flourUsed,butterUsed,sugarUsed,creamUsed,cocoaUsed,gingerUsed,syrupUsed;
        internal int lastSent,lastReject,lastTin,hook,lastCase,grainLeft=24;
        internal float rejectTime=-10;
        internal bool withholdButter;
        readonly Queue<(int load,int amount)> grainLoads=new();
        int currentLoad;
        internal int EmptyTins=>stamped-packed;
        internal int Unfilled=>cut==0?0:Get(cut).order-shipped/6;
        internal float Yield=>100f*packed/Math.Max(1,packed+rejected);
        internal float Efficiency=>100f*packed*packing.period/Math.Max(1,elapsed);
        internal static string Customer(int order)=>((order-1)%3) switch{0=>"Reading Stores",1=>"Bristol Tea Co.",_=>"Oxford Grocers"};
        internal ref Lot Get(int id)=>ref book[id%book.Length];
        internal int TinAt(int serial)=>manifest[serial%manifest.Length];
        internal static int Kind(int id){
            // Each order calls for 2 chocolate, 1 butter, 1 cream and 2 ginger cases.
            // A failed tray is followed by a replacement for the same position.
            int accepted=id-1-(id-1)/17;
            int index=(accepted%24+8*((accepted/24)%3))%24;
            return index<8?0:index<12?1:index<16?2:3;
        }
        void StartLot(int id){
            if(grainLeft==0)(currentLoad,grainLeft)=grainLoads.Dequeue();
            grainLeft--;grain--;
            Get(id)=new Lot{id=id,delivery=currentLoad,kind=Kind(id),born=elapsed,
                order=1+(id-1-(id-1)/17)/24,step=Step.Mill};
        }
        void Receive(){
            deliveries++;
            int add=Math.Min(20,48-grain);
            if(add>0){grainLoads.Enqueue((deliveries,add));grain+=add;}
            if(!withholdButter)butter=Math.Min(3600,butter+1200);
            sugar=Math.Min(2400,sugar+900);ginger=Math.Min(120,ginger+48);syrup=Math.Min(900,syrup+360);
        }
        bool Move(int id,Route target,Step step){
            if(!target.Put(id))return false;
            Get(id).step=step;return true;
        }
        bool Grind(int id){
            if(!Move(id,mixer,Step.Mixing))return false;
            flour+=Get(id).Product.flour;return true;
        }
        string Missing(Recipe r)=>flour<r.flour?"flour":butter<r.butter?"butter":sugar<r.sugar?"sugar":
            ginger<r.ginger?"ginger":syrup<r.syrup?"syrup":cocoa<r.cocoa?"chocolate":cream<r.cream?"cream":null;
        internal string Delay{
            get{
                if(stopRail||warehouse.Count==warehouse.slots.Length)return "Rail queue";
                if(wood==0)return "Awaiting cases";
                if(paper==0||labels==0)return "Awaiting wrappers";
                if(inspect.End!=0 && tinFeed.End==0)return "Awaiting tins";
                if(mixer.End!=0 && Missing(Get(mixer.End).Product) is string need)return "Awaiting "+need;
                return pans==0?"Awaiting pans":"Running";
            }
        }
        bool Mix(int id){
            var r=Get(id).Product;
            if(pans==0 || Missing(r)!=null || !Move(id,oven,Step.Baking))return false;
            flour-=r.flour;flourUsed+=r.flour;butter-=r.butter;butterUsed+=r.butter;
            sugar-=r.sugar;sugarUsed+=r.sugar;ginger-=r.ginger;gingerUsed+=r.ginger;syrup-=r.syrup;syrupUsed+=r.syrup;
            // Reserve the finishing material before starting a bake.
            cream-=r.cream;creamUsed+=r.cream;cocoa-=r.cocoa;cocoaUsed+=r.cocoa;
            oven.period=r.bakePitch;pans--;return true;
        }
        bool OvenOut(int id)=>Move(id,down,Step.Lift);
        bool Lower(int id)=>Move(id,cool,Step.Cooling);
        bool Cooled(int id)=>Move(id,chocolate,Step.Finishing);
        bool Finish(int id){
            if(!Move(id,inspect,Step.Inspection))return false;
            if(Get(id).kind==0)glazed++;
            return true;
        }
        void CaseStep(int id,Step step){
            int end=Get(id).serial;
            for(int i=end-3;i<=end;i++){
                ref var l=ref Get(TinAt(i));l.crate=end/4;l.step=step;
            }
        }
        bool Store(int id){
            if(!warehouse.Put(id))return false;
            CaseStep(id,Step.Stores);return true;
        }
        void Ship(){
            foreach(int id in wagon){
                CaseStep(id,Step.Sent);sold[Get(id).kind]+=4;
            }
            lastSent=wagon[5];shipped+=loaded;loaded=0;
        }
    }
}
