import Foundation

struct TeamPacket {
    struct Metadata:Decodable {
        struct Sender:Decodable { let station:Int }
        let session:String
        let sender:Sender
    }
    let link:QuestLink
    let encoded:String
    let info:Metadata

    init?(_ link:QuestLink, _ response:String) {
        guard let key=response.range(of:"frame="),response.hasSuffix("}]") else{return nil}
        let encoded=String(response[key.upperBound...].dropLast(2))
        guard !encoded.isEmpty,encoded.count<=64000,let bytes=Data(base64Encoded:encoded),
              let meta=try? JSONDecoder().decode(Metadata.self,from:bytes),(0...3).contains(meta.sender.station)
        else{return nil}
        self.link=link;self.encoded=encoded;info=meta
    }
    func forward(to recipient:TeamPacket) throws {
        // The payload has been strictly decoded as base64. No device-supplied shell syntax.
        _=try recipient.link.run(["shell",recipient.link.endpoint+"relay --arg "+encoded])
    }
}

enum WarehouseTarget:String,CaseIterable {
    case auto="Auto", simulator="Simulator", course="Warehouse"
    static let simulatorID="studio.firstshift.warehouse.simulator"
    static let courseID="studio.firstshift.warehouse"
    func resolve(_ active:String)throws->String {
        if self == .simulator{return Self.simulatorID}
        if self == .course{return Self.courseID}
        let running=Set(active.split(whereSeparator:{$0.isWhitespace}))
        if running.contains("simulator") && running.contains("course"){
            throw LinkError.message("Choose Simulator or Warehouse.")
        }
        return running.contains("simulator") ? Self.simulatorID:Self.courseID
    }
    func link(_ base:QuestLink,serial:String?)throws->QuestLink {
        var device=base;device.serial=serial
        var running=""
        if self == .auto {
            let query="if pidof "+Self.simulatorID+" >/dev/null; then echo simulator; fi; if pidof "+Self.courseID+" >/dev/null; then echo course; fi"
            running=String(decoding:try device.run(["shell",query]),as:UTF8.self)
        }
        var selected=try QuestLink(package:resolve(running));selected.serial=serial
        return selected
    }
}

struct TeamHub {
    struct Display {let link:QuestLink;let feed:Feed;let status:String}
    static func routes(_ packets:[TeamPacket]) throws -> (TeamPacket,[TeamPacket]) {
        let hosts=packets.filter{$0.info.sender.station==0}
        guard hosts.count==1,let host=hosts.first else{
            throw LinkError.message("Choose one Shared shift host on a connected Quest.")
        }
        let peers=packets.filter{$0.info.sender.station != 0}
        guard Set(peers.map{$0.info.sender.station}).count==peers.count else{
            throw LinkError.message("Choose a different warehouse role on each Quest.")
        }
        guard peers.allSatisfy({$0.info.session.isEmpty || $0.info.session==host.info.session}) else{
            throw LinkError.message("A guest belongs to another shift. Leave and rejoin on that Quest.")
        }
        return (host,peers)
    }
    func poll(_ target:WarehouseTarget = .auto) throws ->Display {
        let base=try QuestLink()
        let listing=String(decoding:try base.run(["devices","-l"]),as:UTF8.self)
        let serials=listing.split(separator:"\n").compactMap{ row -> String? in
            let fields=row.split(whereSeparator:{$0.isWhitespace})
            guard fields.count>1,fields[1]=="device",row.contains("usb:"),row.contains("model:Quest") else{return nil}
            return String(fields[0])
        }
        if serials.count<=1 {
            let link=try target.link(base,serial:serials.first)
            let feed=try link.read()
            return Display(link:link,feed:feed,status:feed.work?.mode=="Team" ? "Shared shift · One Quest connected":(link.package==WarehouseTarget.simulatorID ? "Simulator connected":"Warehouse connected"))
        }
        var devices=[TeamPacket]()
        for serial in serials {
            let link=try target.link(base,serial:serial)
            guard let data=try? link.run(["shell","pidof "+link.package+" >/dev/null && "+link.endpoint+"team"]),
                  let packet=TeamPacket(link,String(decoding:data,as:UTF8.self).trimmingCharacters(in:.whitespacesAndNewlines)) else{continue}
            devices.append(packet)
        }
        let (host,peers)=try Self.routes(devices)
        for peer in peers {
            try peer.forward(to:host)
            try host.forward(to:peer)
        }
        return Display(link:host.link,feed:try host.link.read(),status:"Shared shift · \(1+peers.count) headsets")
    }
}
