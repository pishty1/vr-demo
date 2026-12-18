import Foundation

@main struct SupervisorChecks {
    static func main() throws {
        let folder=URL(fileURLWithPath:CommandLine.arguments[1])
        func data(_ path:String)throws->Data{try Data(contentsOf:folder.appendingPathComponent(path))}
        func feed(_ path:String)throws->Feed{try JSONDecoder().decode(Feed.self,from:data(path))}
        let ready=try feed("ready.json")
        precondition(ready.shortAvailable && ready.stage=="ready")
        let live=try feed("work.json").work!
        precondition(live.breakdown.count==1 && live.breakdown[0].1==1 && live.breakdown[0].2==2)
        let delivery=try feed("delivered.json").work!
        precondition(delivery.task=="Complete" && delivery.sample(at:delivery.duration) != nil)
        precondition(delivery.decision(at:delivery.duration)?.z ?? 0 < -17.8)
        precondition(delivery.trail!.filter{$0.jump}.count>=6)
        let doc=try JSONSerialization.jsonObject(with:delivery.report()) as! [String:Any]
        precondition(doc["token"]==nil && doc["options"]==nil && doc["observedActions"] != nil && doc["trail"] != nil)
        let rows=delivery.skills!
        precondition(rows.reduce(0){$0+$1.corrections}==delivery.errors)
        precondition(rows.reduce(0){$0+$1.firstTry+$1.recovered}==delivery.correct)
        precondition(rows.first{$0.skill=="Radio decisions"}?.recovered==1)
        precondition(rows.first{$0.skill=="Order picking"}?.firstTry==1)
        precondition((doc["skills"] as? [[String:Any]])?.count==rows.count)
        precondition(rows.first{$0.skill=="Vehicle loading"}?.recovered==1)
        let closure=try feed("closure.json").work!
        precondition(closure.closure(at:nil) != nil && closure.closure(at:closure.duration)==closure.blockedAt)
        precondition(closure.skills?.first{$0.skill=="Route planning"}?.recovered==1)
        let paused=try feed("paused.json")
        precondition(paused.stage=="workPause" && paused.work?.canEnd==true)
        let stopped=try feed("stopped.json").work!
        precondition(stopped.task=="Stopped" && stopped.arrivals?.contains("waiting")==true)
        let matching=stopped.breakdown.first{$0.0=="Delivery matching"}
        precondition(matching?.1==1 && matching?.2==2)
        let partial=try JSONSerialization.jsonObject(with:stopped.report()) as! [String:Any]
        precondition(partial["complete"] as? Bool==false && partial["canEnd"]==nil)
        let autoSimulator=try WarehouseTarget.auto.resolve("simulator")
        let autoCourse=try WarehouseTarget.auto.resolve("course")
        let explicit=try WarehouseTarget.simulator.resolve("course simulator")
        precondition(autoSimulator==WarehouseTarget.simulatorID && autoCourse==WarehouseTarget.courseID && explicit==autoSimulator)
        do{_=try WarehouseTarget.auto.resolve("course simulator");fatalError("ambiguous app")}catch is LinkError {}
        let link=try QuestLink()
        func packet(_ name:String)throws->TeamPacket {
            let b64=String(decoding:try data(name),as:UTF8.self)
            return TeamPacket(link,"Result: Bundle[{frame="+b64+"}]")!
        }
        let host=try packet("relay-host"),peer=try packet("relay-peer")
        let pair=try TeamHub.routes([peer,host])
        precondition(pair.0.info.sender.station==0 && pair.1.count==1)
        precondition(TeamPacket(link,"Result: Bundle[{frame=bad data}]")==nil)
        for invalid in [[host,host],[peer],[host,peer,peer]]{
            do { _=try TeamHub.routes(invalid);fatalError("invalid group accepted") }catch is LinkError {}
        }
        print("FIRST_SHIFT_MAC PASS legacy reception, live decisions, app selection, export, first attempts, recoveries, delivery matching, blocked route, loading, early exit, replay trail and team routing")
    }
}
