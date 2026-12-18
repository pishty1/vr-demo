#if UNITY_EDITOR || FIRST_SHIFT_DEVICE_QA
using System;
using System.Linq;
using System.IO;
using UnityEngine;
using FirstShift;

public static class ShiftChecks
{
    public static void Exercise(){
        void Check(bool ok,string message){if(!ok)throw new Exception("Simulator: "+message);}
        var path=new MissionPath();
        string file=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".json");
        try{
            for(int n=0;n<4;n++){
                var job=WarehouseShift.Create(123+n,MissionPath.Modes[n],new[]{1,2,2,3}[n]);
                job.mission=n+1;
                Check(path.Capture(job),"mission start");
                int actions=0;
                while(!job.Done){
                    Check(++actions<160,"mission stalled");
                    job.Handoff();
                    foreach(var key in WarehouseTrainer.TaskLines(job,false,false))
                        Check(Resources.Load<AudioClip>("TaskVoice/"+key),"missing mission audio "+key);
                    if(job.incident!="")Check(job.Apply(job.incident switch {
                        "priority"=>"swap","missing"=>"replenish","scanner"=>"spare","dock"=>"relabel","belt"=>"service","route"=>"detour",_=>""
                    }),"mission response");
                    else if(job.duty==Duty.Transit)job.Advance(4);
                    else{
                        if(job.duty==Duty.Unload)job.Advance(job.ArrivalTime-job.seconds);
                        Check(job.Apply(job.Next),"mission action");
                    }
                    Check(path.Capture(job),"mission checkpoint");
                    if(actions==2){
                        Check(!path.Capture(WarehouseShift.Practice(34,Duty.Pick)),"practice overwrite");
                        path.Write(file);path=MissionPath.Read(file);
                        var loaded=path.Restore();
                        Check(loaded.id==job.id&&loaded.Next==job.Next&&loaded.correct==job.correct,"mission resume");
                        job=loaded;
                    }
                }
                Check(!path.Capture(job)&&path.completed==n+1&&!path.Resuming,"duplicate completion");
                path.Write(file);path=MissionPath.Read(file);
            }
            Check(path.Finished&&path.Current==0,"replay");
        }finally{if(File.Exists(file))File.Delete(file);}
        Debug.Log("FIRST_SHIFT_MISSIONS PASS four missions, save and reload, practice isolation, single advancement, replay");
        var exercise=WarehouseShift.Create(43,ShiftMode.Career,1);
        exercise.Apply("hold");exercise.Apply("hold");exercise.Inject("scanner");
        exercise.Apply("guess");exercise.Apply("spare");exercise.Apply("accept");
        var inspection=exercise.Results().Single(r=>r.skill=="Inspection");
        Check(inspection.decisions==1&&inspection.firstTry==0&&inspection.corrections==2&&inspection.recovered==1,"retry accounting");
        var savedCareer=new ShiftCareer();
        savedCareer.Capture(exercise);
        var reviewSave=savedCareer.Restore();
        Check(reviewSave.missed.Count==2&&reviewSave.missed[0].Retry().Incoming.barcode==exercise.Incoming.barcode,"example persistence");
        string originalCareer=JsonUtility.ToJson(savedCareer);
        foreach(var m in reviewSave.missed){
            var copy=m.Retry();Check(copy.rehearsal&&copy.missed.Count==0&&copy.events.Count==0,"recursive example");
            if(copy.incident!="")copy.Apply("spare");
            while(!copy.Done){
                if(copy.duty==Duty.Transit)copy.Advance(4);else Check(copy.Apply(copy.Next),"retry stalled");
            }
            savedCareer.Capture(copy);
            Check(copy.Points==0&&copy.Results().Length==0&&originalCareer==JsonUtility.ToJson(savedCareer),"retry earned XP");
        }
        var longRun=WarehouseShift.Create(18,ShiftMode.Assessment,1);
        for(int n=0;n<128;n++)longRun.Apply("hold");
        longRun.Apply("accept");
        Check(longRun.Results().Single().corrections==128&&longRun.missed.Count==1,"long history lost");
        var allTasks=WarehouseShift.Create(36,ShiftMode.Extended,3);
        while(!allTasks.Done){
            if(allTasks.duty==Duty.Transit){allTasks.Advance(4);continue;}
            if(allTasks.duty==Duty.Unload)allTasks.Advance(allTasks.ArrivalTime-allTasks.seconds);
            Check(!allTasks.Apply("wrong"),"bad decision accepted");
            Check(allTasks.Apply(allTasks.Next),"valid decision rejected");
        }
        Check(allTasks.missed.Count==8&&allTasks.Results().All(r=>r.firstTry==0&&r.recovered==r.decisions),"station coverage");
        foreach(var m in allTasks.missed){
            var copy=m.Retry();
            Check(copy.Apply(copy.Next)&&copy.errors==0&&copy.correct==0,"exact retry failed "+m.skill);
        }
        Debug.Log("FIRST_SHIFT_SKILLS PASS first attempts, interruptions, retries, long history, saved career, no duplicate XP");
        var basket=WarehouseShift.Practice(124,Duty.Pick);
        Check(!basket.Apply("weigh")&&!basket.Apply("A-12","unknown"),"empty order or phantom stock");
        foreach(string code in WarehouseShift.Codes)Check(basket.Apply(code),"missing practice stock");
        Check(!basket.Apply("C-04")&&basket.Order.products.Count==5,"cart overload");
        Check(basket.Apply("weigh")&&basket.Weight==1950&&basket.Apply("Large"),"practice pack");
        Check(basket.Apply("print")&&basket.Apply("load"),"practice load");
        basket.Advance(4);
        Check(basket.Apply("collect")&&basket.Apply(basket.Order.door)&&basket.Apply(basket.PalletKey)&&basket.Apply("dispatchLoad")&&basket.Done&&basket.correct==0&&basket.errors==0,"practice result");
        Check(basket.units.Count(u=>u.location==StockLocation.Shipped)==5&&basket.units.Count(u=>u.location==StockLocation.Rack)==10,"practice inventory");
        foreach(var mode in new[]{ShiftMode.Day,ShiftMode.Extended})
        for(int run=0;run<60;run++){
            var shift=WarehouseShift.Create(-run-1,mode,mode==ShiftMode.Day?2:3);
            Check(shift.ClockTime=="06:00"&&(mode==ShiftMode.Day||(int)mode==8),"legacy schedule or daylight clock");
            Check(!shift.Apply(shift.Next)&&shift.errors==0&&shift.Incoming==null,"early release");
            int step=0;
            while(!shift.Done){
                Check(++step<130,"scheduled delivery stalled");
                shift.Handoff();
                if(shift.incident!=""){
                    Check(shift.incident!="priority"&&shift.Apply(shift.incident switch {"missing"=>"replenish","scanner"=>"spare","dock"=>"relabel","belt"=>"service","route"=>"detour",_=>""}),"invalid interruption");
                    continue;
                }
                if(shift.duty==Duty.Unload){
                    Check(shift.Incoming==null&&shift.unloaded==shift.index,"stock leaked between loads");
                    Check(shift.unloaded==0||Math.Abs(shift.ArrivalTime-shift.departedAt-32)<.01f,"delivery spacing");
                    shift.Advance(shift.ArrivalTime-shift.seconds);
                    Check(!shift.Apply(shift.OtherDocket)&&shift.Incoming==null,"wrong vehicle accepted");
                    int n=shift.LoadCount(shift.index);
                    Check(shift.Apply(shift.Next)&&shift.units.Count(u=>u.location==StockLocation.Inbound)==n,"manifest quantity");
                    Check(shift.units.All(u=>u.load<=shift.index||u.location==StockLocation.Vehicle),"future load released");
                    shift=JsonUtility.FromJson<WarehouseShift>(JsonUtility.ToJson(shift));
                    if(run%2==0)shift.Advance(40);
                    Check(shift.AtBay==(run%2==0&&shift.unloaded<shift.orders.Count),"queued lorry");
                    if(run%3==0)shift.Inject("damage");
                }else if(shift.duty==Duty.Transit)shift.Advance(4);
                else Check(shift.Apply(shift.Next),"scheduled action rejected");
            }
            Check(shift.outboundJobs==shift.Delivered&&shift.outboundWork>0,"outbound transfer queue");
            Check(shift.unloaded==shift.Delivered&&shift.errors==shift.Delivered,"scheduled results");
            Check(shift.units.All(u=>u.damaged?u.location==StockLocation.Quarantine:
                u.location==StockLocation.Shipped&&u.order==shift.orders[u.load].number),"mixed deliveries");
        }
        Debug.Log("FIRST_SHIFT_SCHEDULE PASS 120 shifts, 300 manifests, separate loads, queues, damage, reload, radio and shipment");
        var lanes=new System.Collections.Generic.HashSet<string>();
        for(int seed=0;seed<120;seed++){
            var s=WarehouseShift.Create(seed,ShiftMode.Full,3);
            Check(s.units.Select(u=>u.barcode).Distinct().Count()==s.units.Count,"duplicate barcode");
            int actions=0;
            while(!s.Done){
                Check(actions++<120,"stalled order");
                if(s.duty==Duty.Transit){
                    s.Advance(3);Check(!s.Apply("collect") && s.duty==Duty.Transit,"premature collection");
                    s.Advance(1);continue;
                }
                if(s.duty==Duty.Receive){
                    Check(!s.Apply(s.Incoming.damaged?"accept":"hold"),"bad inspection");
                }
                if(s.duty==Duty.Pick){
                    var before=s.Weight;
                    Check(!s.Apply("weigh") && s.Weight==before,"premature weigh");
                }
                if(s.duty==Duty.Pack)Check(!s.Apply(s.Weight<=1000?"Large":"Small"),"wrong carton");
                if(s.duty==Duty.Palletize){
                    lanes.Add(s.Order.door+s.Lane);
                    Check(!s.Apply("dispatchLoad")&&!s.Apply(s.Lane=="A"?"Pallet B":"Pallet A"),"skipped pallet check");
                    Check(s.units.Where(u=>u.order==s.Order.number).All(u=>u.location==StockLocation.Staged),"misrouted freight");
                }
                if(s.duty==Duty.Release){
                    Check(!s.Apply(s.PalletKey)&&!s.Order.delivered,"duplicate load");
                    Check(s.units.Where(u=>u.order==s.Order.number).All(u=>u.location==StockLocation.Pallet),"missing pallet");
                }
                if(s.duty==Duty.Deliver)Check(!s.Apply(s.Order.door=="01"?"02":"01"),"wrong door");
                Check(s.Apply(s.Next),"rejected valid "+s.duty);
                if(actions==4)s=JsonUtility.FromJson<WarehouseShift>(JsonUtility.ToJson(s));
            }
            Check(s.Delivered==3 && !s.Apply("02") && s.quarantined==1,"invalid close");
            foreach(var order in s.orders){
                var shipped=s.units.Where(u=>u.order==order.number && u.location==StockLocation.Shipped && !u.damaged);
                Check(order.products.OrderBy(c=>c).SequenceEqual(shipped.Select(u=>u.code).OrderBy(c=>c)),"incorrect shipment");
            }
            Check(s.units.All(u=>u.location==(u.damaged?StockLocation.Quarantine:StockLocation.Shipped)),"inventory leak");
        }
        Check(lanes.SetEquals(new[]{"01A","01B","02A","02B"}),"missing door and pallet combinations");
        foreach(var kind in new[]{"scanner","missing","priority","belt","damage","dock","route"}){
            var s=WarehouseShift.Create(32,ShiftMode.Full,3);
            bool applied=false;
            for(int i=0;i<200&&!s.Done;i++){
                if(!applied && s.Options().Contains(kind)){
                    Check(s.Inject(kind),"could not inject "+kind);applied=true;
                    if(s.incident!=""){
                        s.Advance(5);
                        Check(!s.Apply("ignore")&&s.incident==kind,"incorrect radio reply");
                        Check(s.Responses.Any(k=>s.Apply(k)),"no valid reply for "+kind);
                    }
                }
                if(s.duty==Duty.Transit)s.Advance(5);else Check(s.Apply(s.Next),"stalled after "+kind);
            }
            Check(applied && s.Delivered==3 && s.units.All(u=>u.location==(u.damaged?StockLocation.Quarantine:StockLocation.Shipped)),"lost inventory after "+kind);
        }
        foreach(Job role in Enum.GetValues(typeof(Job))){
            var sim=WarehouseShift.Create(18,ShiftMode.Training,2);sim.role=role;
            sim.Handoff();
            for(int n=0;n<150 && !sim.Done;n++){
                if(sim.incident!="")Check(sim.Responses.Any(k=>sim.Apply(k)),"missing reply");
                else if(sim.duty==Duty.Transit)sim.Advance(5);
                else Check(sim.Apply(sim.Next),"role stalled "+role);
                sim.Handoff();
            }
            Check(sim.Done && sim.correct>0,"no tasks completed for "+role);
        }
        var career=new ShiftCareer();
        var save=System.IO.Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N")+".json");
        try{
            var sim=WarehouseShift.Create(91,ShiftMode.Career,1);
            career.Capture(sim);career.Write(save);
            sim=ShiftCareer.Read(save).Restore();
            for(int n=0;n<150 && !sim.Done;n++){
                if(sim.incident!="")Check(sim.Apply(sim.incident switch {"route"=>"detour","scanner"=>"spare","missing"=>"replenish","belt"=>"service","dock"=>"relabel",_=>""}),"career reply");
                else if(sim.duty==Duty.Transit)sim.Advance(5);
                else Check(sim.Apply(sim.Next),"career task failed");
                sim.Handoff();
            }
            career.Capture(sim);career.Capture(sim);career.Write(save);
            var restored=ShiftCareer.Read(save);
            Check(restored.xp==125 && restored.completed==1 && restored.OrderCount==2 && restored.Restore()==null,"career reward or save error");
        }finally{System.IO.File.Delete(save);}
        Debug.Log("FIRST_SHIFT_JOBS PASS eight job roles, save, resume and career reward");
        Debug.Log("FIRST_SHIFT_INCIDENTS PASS scanner, missing stock, priority swap, belt, damage, door change, closed route");
        Debug.Log("FIRST_SHIFT_INVENTORY PASS 120 seeds, 360 shipments, unique barcodes, quantities, inspections, cartons and doors");
    }
}
#endif
