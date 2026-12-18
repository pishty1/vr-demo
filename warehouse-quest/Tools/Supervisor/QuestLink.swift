import Foundation

struct Bounds: Decodable {
    let minX, maxX, minZ, maxZ: Double
}

struct DispatchReceipt: Decodable {
    let firstPick, selected, firstRoute, firstDoor, reportedAt, condition: String
    let rejectedScans: Int
    let missedWestAttempts: Int?
    let lastMissedWestDoor: String?
    let scanned, reported, delivered: Bool
    let stopX, stopZ, reportX, reportZ: Double
    let stoppedToReport: Bool
}

struct Visitor: Decodable {
    let id, gate, first, started, finished: String
    let dispatch: DispatchReceipt?
    let hinted, hintBeforeChoice, placed, inside: Bool
    let x, z: Double
}

struct Feed: Decodable {
    let work: WorkFeed?
    let schema: Int
    let paused: Bool
    let run, stage: String
    let courseStep, nextActivityLabel: String?
    let canStartShort, canStartDispatch: Bool?
    let visitor: Visitor
    let waiting, vehicle, floor, load: Bounds

    var finished: Bool { stage == "dispatchDone" || stage == "demoResult" }
    var shortAvailable: Bool { canStartShort ?? (stage == "ready") }
    var dispatchAvailable: Bool { canStartDispatch ?? false }
    var canStart: Bool { shortAvailable || dispatchAvailable }
    var inDemo: Bool { stage.hasPrefix("demo") }
}

enum LinkError: LocalizedError {
    case message(String)
    var errorDescription: String? {
        switch self { case .message(let text): return text }
    }
}

struct QuestLink {
    let adb: URL
    let package: String
    var serial: String?
    var endpoint: String { "content call --uri content://\(package).live --method " }

    init(package: String = "studio.firstshift.warehouse") throws {
        self.package = package
        let unity = "/Applications/Unity/Hub/Editor"
        let versions = (try? FileManager.default.contentsOfDirectory(atPath: unity)) ?? []
        let candidates = [ProcessInfo.processInfo.environment["ADB"] ?? "",
                          "/opt/homebrew/bin/adb", "/usr/local/bin/adb",
                          NSHomeDirectory()+"/Library/Android/sdk/platform-tools/adb"] +
            versions.sorted(by: >).map { unity+"/"+$0+"/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb" }
        guard let path = candidates.first(where: FileManager.default.isExecutableFile(atPath:)) else {
            throw LinkError.message("Android platform tools could not be found on this Mac.")
        }
        adb = URL(fileURLWithPath: path)
    }

    func run(_ args: [String], input: String? = nil) throws -> Data {
        let p = Process(), output = Pipe(), source = Pipe()
        p.executableURL = adb
        p.arguments = (args.first=="devices" ? [] : serial.map{["-s",$0]} ?? ["-d"]) + args
        p.standardOutput = output
        p.standardError = output
        p.standardInput = source
        try p.run()
        let timeout = DispatchWorkItem { if p.isRunning { p.terminate() } }
        DispatchQueue.global().asyncAfter(deadline: .now()+5, execute: timeout)
        defer { timeout.cancel() }
        if let input { source.fileHandleForWriting.write(Data(input.utf8)) }
        try source.fileHandleForWriting.close()
        let bytes = output.fileHandleForReading.readDataToEndOfFile()
        p.waitUntilExit()
        guard p.terminationStatus == 0 else {
            let text = String(decoding: bytes, as: UTF8.self)
            if text.contains("unauthorized") { throw LinkError.message("Put on the Quest and allow USB debugging.") }
            if text.contains("more than one") { throw LinkError.message("Connect just the Warehouse Quest over USB.") }
            if text.contains("WAREHOUSE_CLOSED") { throw LinkError.message("Open the selected app on the Quest.") }
            if text.contains("No such file") { throw LinkError.message("Waiting for the warehouse reception to open.") }
            throw LinkError.message("Connect the Quest by USB and wake the headset.")
        }
        return bytes
    }

    func read() throws -> Feed {
        let data = try run(["shell","pidof "+package+" >/dev/null || { echo WAREHOUSE_CLOSED; exit 1; }; "+endpoint+"read"])
        let response = String(decoding: data, as: UTF8.self).trimmingCharacters(in: .whitespacesAndNewlines)
        guard let marker = response.range(of: "json="), response.hasSuffix("}]"),
              let feed = try? JSONDecoder().decode(Feed.self, from: Data(response[marker.upperBound...].dropLast(2).utf8)), feed.schema == 1 else {
            throw LinkError.message("Waiting for a compatible Warehouse demo.")
        }
        return feed
    }

    func next(_ feed: Feed, dispatch: Bool = false) throws {
        func validID(_ value: String) -> Bool {
            value.utf8.count == 32 && value.utf8.allSatisfy { (48...57).contains($0) || (97...102).contains($0) }
        }
        guard (dispatch ? feed.dispatchAvailable : feed.shortAvailable), validID(feed.run), feed.visitor.id.isEmpty || validID(feed.visitor.id) else {
            throw LinkError.message("Continue the current step on the Quest.")
        }
        let token = feed.run+":"+feed.visitor.id+(dispatch ? ":dispatch" : "")
        _ = try run(["shell",endpoint+"control --arg "+token])
    }
}

struct WorkEvent: Codable {
    let sequence: Int
    let seconds: Double
    let order, task, action, barcode, message: String
    let accepted: Bool
    let actor:String?
    let located:Bool?
    let x,z:Double?
    let closureX:Double?
}
struct SkillScore: Codable {
    let skill:String
    let firstTry,decisions,corrections,recovered:Int
}
struct WorkFeed: Codable {
    let skills:[SkillScore]?
    let blockedAt:Double?
    func closure(at time:Double?)->Double? {
        if let time {
            var location:Double?
            for item in history where item.seconds<=time {
                if item.task=="Radio" && item.action=="route" {location=item.closureX}
                if item.task=="Deliver" && item.accepted {location=nil}
            }
            return location
        }
        guard let x=blockedAt,x>0 else{return nil}
        return x
    }
    var scored:Bool { mode != "Free" && mode != "Practice" }
    let id, mode, task, order, objective, incident, token: String
    let role: String?
    let options: [String]
    let total, delivered, errors, correct, elapsed: Int
    let x, z: Double
    let history: [WorkEvent]
    let trail:[TrailPoint]?
    let trailTrimmed:Bool?
    let arrivals:String?
    let canEnd:Bool?

    var breakdown:[(String,Int,Int)] {
        let decisions=history.filter { !$0.task.hasPrefix("Team /") && $0.task != "Radio" }
        let groups=Dictionary(grouping:decisions){ item -> String in
            switch item.task {
            case "Unload":return "Delivery matching"
            case "Receive":return "Inspection"
            case "PutAway","Pick":return "Stock handling"
            case "Weigh","Pack","Print","Load":return "Packing"
            case "Collect","Deliver":return "Dispatch"
            case "Palletize","Release":return "Vehicle loading"
            case "Radio / route":return "Route planning"
            default:return item.task.hasPrefix("Stock check") ? "Counting":"Radio decisions"
            }
        }
        return groups.keys.sorted().map { key in
            let group=groups[key] ?? []
            return (key,group.filter{$0.accepted}.count,group.count)
        }
    }
    func report() throws -> Data {
        let data=try JSONEncoder().encode(self)
        var report=try JSONSerialization.jsonObject(with:data) as? [String:Any] ?? [:]
        report.removeValue(forKey:"token")
        report.removeValue(forKey:"options")
        report.removeValue(forKey:"canEnd")
        report["complete"]=task=="Complete"
        report["historyTruncated"]=(history.first?.sequence ?? 1)>1
        if scored {
            report["observedActions"]=breakdown.map {["category":$0.0,"accepted":$0.1,"attempts":$0.2] as [String:Any]}
        }
        return try JSONSerialization.data(withJSONObject:report,options:[.prettyPrinted,.sortedKeys])
    }
}
extension QuestLink {
    func instruct(_ feed:Feed, command:String) throws {
        let permitted=["damage","scanner","priority","dock","belt","missing","route","pause","resume","end"]
        guard let work=feed.work, work.mode != "Practice", feed.stage=="work" || feed.stage=="workPause",
              work.token.range(of:"^[0-9a-f]{32}$", options:.regularExpression) != nil,
              permitted.contains(command),
              command=="end" ? (feed.stage=="workPause" && work.canEnd==true) :
                (work.options.contains(command) || command == (feed.stage=="workPause" ? "resume":"pause")) else {
            throw LinkError.message("The task has changed. Check the current shift.")
        }
        _ = try run(["shell",endpoint+"control --arg "+work.token+":"+command])
    }
}
