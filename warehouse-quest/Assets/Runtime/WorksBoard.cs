using UnityEngine;

namespace FirstShift
{
    public sealed partial class WarehouseTrainer
    {
        readonly TextMesh[,] gauges=new TextMesh[3,5];
        readonly TextMesh[] sales=new TextMesh[4];
        TextMesh docket;
        bool journal;
        internal int trackingLot;
        Transform batchFlag;
        TextMesh flagText;
        bool showFlag;
        readonly Transform[] waitingTins=new Transform[3];
        void BuildFlag(){
            batchFlag=WorkPart("Selected batch",Vector3.zero,works);
            Detail("Batch tag",Vector3.zero,new(1.12f,.31f,.032f),Iron,batchFlag);
            Detail("Batch pointer",new(0,-.27f,0),new(.032f,.23f,.032f),Gold,batchFlag);
            flagText=WorkText(batchFlag," ",new(0,0,.024f),.17f,1,Gold);
            for(int j=0;j<3;j++)waitingTins[j]=Moving(wraps[0],works,new(17.03f,7,-28.8f+j*.78f));
            Fit(Enamel,17.02f,6.5f,-28,1,1,2.45f);
        }
        Transform TrackedItem(){
            var f=factory;var l=f.Get(trackingLot);
            if(l.id!=trackingLot || l.step==WorksFlow.Step.Sent)return null;
            if(l.step==WorksFlow.Step.Rejected)return l.id==f.lastReject && rejects.gameObject.activeSelf?rejects:null;
            if(l.step==WorksFlow.Step.Loading && crane.load.gameObject.activeSelf)return crane.load;
            if(l.step==WorksFlow.Step.Wagon || l.step==WorksFlow.Step.Loading)return crane.cargo[(l.crate-1)%6];
            if(l.step==WorksFlow.Step.Packing && l.serial<=f.packing.output)return waitingTins[(l.serial-1)%4];
            int id=l.crate==0?trackingLot:f.TinAt(l.crate*4);
            foreach(var t in transfers){
                if(t.route==f.tinshop || t.route==f.tinLift || t.route==f.tinFeed || t.route==f.returns)continue;
                for(int i=0;i<t.items.Length;i++)if(t.route.slots[i]==id)return t.items[i];
            }
            return null;
        }
        void UpdateFlag(){
            int count=factory.packing.output%4;
            for(int i=0;i<3;i++){
                var item=waitingTins[i];
                if(item.gameObject.activeSelf!=(i<count))item.gameObject.SetActive(i<count);
                if(i<count)SwapProduct(item,wraps[factory.Get(factory.TinAt(factory.packing.output-count+i+1)).kind]);
            }
            var tracked=showFlag?TrackedItem():null;
            if(batchFlag.gameObject.activeSelf!=(tracked!=null))batchFlag.gameObject.SetActive(tracked!=null);
            if(!tracked)return;
            var l=factory.Get(trackingLot);
            var pos=tracked.position;
            bool mixer=l.step==WorksFlow.Step.Mixing && pos.x-WorksX>17;
            bool baking=l.step==WorksFlow.Step.Baking && pos.x-WorksX>35 && pos.x-WorksX<57;
            if(mixer||baking)pos.z+=1.62f;
            batchFlag.position=pos+Vector3.up*(l.crate!=0?1.25f:.8f);
            Vector3 direction=Vector3.ProjectOnPlane(head.position-pos,Vector3.up);
            if(direction.sqrMagnitude>.001f)batchFlag.rotation=Quaternion.LookRotation(direction);
        }
        void VisitSelected(){
            showFlag=true;
            SetWorkText(flagText,$"B{trackingLot}",1,.175f);
            VisitWorks(Locate(factory.Get(trackingLot).step),TrackedItem());
        }
        void PrintMark(Transfer r,int j,int id){
            var tag=r.labels[j];
            var show=(r.route!=factory.packing||r.items[j].localPosition.z< -13) &&
                (tag.transform.position-head.position).sqrMagnitude<64;
            if(tag.gameObject.activeSelf!=show)tag.gameObject.SetActive(show);
            if(!show || r.printed[j]==id)return;
            r.printed[j]=id;
            var l=factory.Get(id);
            string stamp=r.route==factory.packing?$"MILLBROOK   B{id}\n{l.Date}   T{l.tin}":$"MILLBROOK\n{l.Product.name}\nCase {l.crate}   /   Order {l.order}";
            SetWorkText(tag,stamp,.51f,r.route==factory.packing?.143f:.3f);
        }
        void BuildBoard(){
            BuildFlag();
            const float x=21.5f,z=-32;
            Barrier("Control board",new(x,1,z+.6f),new(7.3f,2,1.45f));
            foreach(int side in new[]{-1,1}){
                Fit(Enamel,x+side*3.64f,1.78f,z+2.5f,.15f,3.56f,5.13f);
                Barrier("Office wall",new(x+side*3.64f,1,z+2.5f),new(.17f,2,5.13f));
                Fit(Brass,x+side*3.64f,1.1f,z+2.5f,.19f,.05f,5.13f);
            }
            Fit(Enamel,x,1.79f,z,7.3f,3.58f,.19f);
            Fit(Chestnut,x,3.62f,z+2.49f,7.48f,.16f,5.35f);
            Fit(Glow,x,3.5f,z+2.49f,3.7f,.09f,.24f);
            Fit(Brass,x,3.13f,z+5.06f,7.32f,.72f,.14f);
            Fit(Enamel,x,3.13f,z+5.14f,7.23f,.64f,.05f);
            WorkText(works,"MILLBROOK    /    PRODUCTION OFFICE",new(x,3.13f,z+5.18f),.28f,6.9f,Ivory);
            Fit(Chestnut,x,.46f,z+.74f,7.14f,.92f,1.15f);
            Fit(Brass,x,.93f,z+.74f,7.16f,.04f,1.18f);
            WorkText(works,"M I L L B R O O K      /      SHIFT TOTALS",new(x,3.21f,z+.12f),.2f,6.66f,Ivory);
            for(int i=0;i<3;i++){
                float cx=x+2.34f*(i-1);
                Fit(Iron,cx,2.31f,z+.11f,2.26f,1.39f,.051f);
                var label=new[]{"PRODUCTION","INGREDIENTS","DESPATCH"}[i];
                WorkText(works,label,new(cx,2.85f,z+.15f),.135f,2.12f,Gold);
                for(int j=0;j<5;j++)gauges[i,j]=WorkText(works," ",new(cx,2.62f-.21f*j,z+.15f),.128f,2.09f,Ivory);
            }
            docket=WorkText(works," ",new(x,1.46f,z+.15f),.133f,6.85f,Gold);
            for(int i=0;i<4;i++){
                float dx=x+(i-1.5f)*1.72f;
                var tray=Moving(batchModels[i,3],works,new(dx-.25f,.952f,z+.9f));
                tray.localScale=Vector3.one*.82f;
                var tin=Moving(wraps[i],works,new(dx+.51f,.952f,z+.9f));
                tin.localScale=Vector3.one*.6f;
                WorkText(tin,"MILLBROOK",new(0,.16f,.34f),.072f,.52f,Iron);
                Fit(lacquer[i],dx,.752f,z+1.34f,1.69f,.34f,.047f);
                WorkText(works,WorksFlow.Recipes[i].name,new(dx,.798f,z+1.376f),.11f,1.53f,Ivory);
                sales[i]=WorkText(works," ",new(dx,.668f,z+1.376f),.084f,1.55f,Ivory);
            }
            FinishSection();
        }
        void ReadBoard(){
            var f=factory;
            void Row(int column,int row,string message)=>SetWorkText(gauges[column,row],message,2.1f,.132f);
            Row(0,0,$"{f.packed*WorksFlow.Pieces:N0} biscuits packed");
            Row(0,1,$"Yield   {f.Yield:F1}%");
            Row(0,2,$"Packing rate   {f.Efficiency:F0}%");
            Row(0,3,$"{f.rejected} trays rejected");
            Row(0,4,$"{staff.Count} staff   /   {f.Delay}");
            Row(1,0,$"Flour  {f.flour}g    Sugar  {f.sugar}g");
            Row(1,1,$"Butter   {f.butter}g");
            Row(1,2,$"Chocolate   {f.cocoa}g");
            Row(1,3,$"Cream   {f.cream}g");
            Row(1,4,$"Ginger {f.ginger}g   Syrup {f.syrup}g");
            Row(2,0,$"{f.EmptyTins} tins   /   {f.labels} labels");
            Row(2,1,$"{f.paper} liners   /   {f.wood} cases");
            Row(2,2,$"{f.Unfilled} open orders");
            Row(2,3,$"Wagon   {f.loaded} of 6");
            Row(2,4,$"{f.shipped} cases sent");
            for(int i=0;i<4;i++)SetWorkText(sales[i],$"{f.byKind[i]} packed   /   {f.sold[i]} sent",1.54f,.087f);
            var l=f.Get(f.lastTin);
            SetWorkText(docket,$"Latest tin   B{l.id}   /   {l.Product.name}   /   T{l.tin}   /   Order {l.order}   {WorksFlow.Customer(l.order)}",6.83f,.137f);
        }
        void PickLot(int kind){
            showFlag=false;
            for(int id=factory.cut;id>0 && id>factory.cut-512;id--){
                var l=factory.Get(id);
                if(l.kind==kind && id%17!=0){trackingLot=id;return;}
            }
        }
        static string Locate(WorksFlow.Step step)=>step switch{
            WorksFlow.Step.Mill=>"millRoom",WorksFlow.Step.Mixing=>"mixRoom",WorksFlow.Step.Baking=>"bake",
            WorksFlow.Step.Lift or WorksFlow.Step.Cooling=>"coolRoom",WorksFlow.Step.Finishing=>"chocRoom",
            WorksFlow.Step.Inspection or WorksFlow.Step.Rejected=>"inspectRoom",WorksFlow.Step.Packing=>"packTour",
            WorksFlow.Step.Case=>"caseRoom",WorksFlow.Step.Stores=>"stockRoom",_=>"railTour"
        };
        void BatchPanel(){
            var f=factory;
            if(f.Get(trackingLot).id!=trackingLot){showFlag=false;PickLot(0);}
            var l=f.Get(trackingLot);
            Text($"BATCH   B{l.id}    /    {l.Product.name}",-.55f,.342f,.038f,Gold);
            Button("backMap","Map",.43f,.342f,.225f,.074f,false);
            Text(l.Product.Formula,-.55f,.261f,.03f,Ivory);
            Text($"{l.Product.process}    /    {WorksFlow.Pieces} biscuits    /    {l.Date}",-.55f,.199f,.029f,Ivory);
            string grain=l.delivery==0?"Reserve grain":$"Delivery {l.delivery}";
            string pack=l.step==WorksFlow.Step.Rejected?"Broken biscuit":l.tin==0?"Awaiting tin":$"Tin {l.tin}"+(l.crate>0?$"    /    Case {l.crate}":"");
            Text($"{grain}    /    {l.step}    /    {pack}",-.55f,.122f,.031f,Gold);
            Text($"Order {l.order}    /    {WorksFlow.Customer(l.order)}    /    {f.Delay}",-.55f,.06f,.03f,Ivory);
            for(int i=0;i<4;i++)Button("pickLot"+i,new[]{"Chocolate","Butter","Cream","Ginger"}[i],-.4125f+.275f*i,-.046f,.258f,.084f,false);
            Button("tinLot","Last tin",-.368f,-.155f,.346f,.084f,false);
            Button("failLot","Rejected",0,-.155f,.346f,.084f,false);
            Button("sentLot","Last shipment",.368f,-.155f,.346f,.084f,false);
            Button("goLot","Visit station",-.28f,-.299f,.522f,.097f,true);
            Button("office","Production board",.28f,-.299f,.522f,.097f,false);
            model.DrawControlPanel(ui);
        }
    }
}
