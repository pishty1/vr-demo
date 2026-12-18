import SwiftUI
import AppKit

@MainActor
final class Supervisor: ObservableObject {
    @Published var feed: Feed?
    @Published var target:WarehouseTarget = .auto {
        didSet {
            activeLink=nil;feed=nil;online=false;pending=false;requested=nil
            status="Connecting…";poll()
        }
    }
    @Published var online = false
    @Published var status = "Looking for the Quest…"
    @Published var pending = false
    private let queue = DispatchQueue(label: "firstshift.usb")
    private var busy = false
    private let hub=TeamHub()
    private var activeLink:QuestLink?
    private var requested: (id: String, time: Date)?
    private var timer: Timer?

    func connect() {
        guard timer == nil else { return }
        timer = Timer(timeInterval: 0.48, repeats: true) { [weak self] _ in
            Task { @MainActor in self?.poll() }
        }
        RunLoop.main.add(timer!, forMode: .common)
        poll()
    }

    func poll() {
        guard !busy else { return }
        busy = true
        let selected=target
        queue.async {
            let result = Result { try self.hub.poll(selected) }
            DispatchQueue.main.async {
                self.busy = false
                guard selected==self.target else{self.poll();return}
                switch result {
                case .success(let packet):
                    let state=packet.feed
                    self.activeLink=packet.link
                    self.feed = state
                    self.online = true
                    self.status = state.paused ? "Warehouse paused" : packet.status
                    if let request = self.requested {
                        if state.visitor.id != request.id || !state.canStart {
                            self.requested = nil; self.pending = false
                        } else if Date().timeIntervalSince(request.time) > 8 {
                            self.status = "Wake Warehouse in the headset, then try again."
                            self.pending = false
                        }
                    }
                case .failure(let error):
                    self.feed = nil
                    self.online = false
                    self.status = error.localizedDescription
                    self.requested = nil; self.pending = false
                }
            }
        }
    }

    @Published var sending=false
    func instruct(_ command:String){
        guard let current=feed,let link=activeLink,online,!sending else{return}
        sending=true
        queue.async {
            do {
                try link.instruct(current,command:command)
                DispatchQueue.main.asyncAfter(deadline:.now()+0.8){self.sending=false;self.poll()}
            } catch {
                DispatchQueue.main.async {self.status=error.localizedDescription;self.sending=false}
            }
        }
    }

    func nextVisitor(dispatch: Bool = false) {
        guard online, let link=activeLink, let current = feed, current.canStart, !pending else { return }
        requested = (current.visitor.id, Date()); pending = true
        queue.async {
            do { try link.next(current, dispatch: dispatch) }
            catch {
                DispatchQueue.main.async {
                    self.status = error.localizedDescription; self.pending = false; self.requested = nil
                }
            }
        }
    }
}

private let ink = Color(red: 0.09, green: 0.12, blue: 0.17)
private let paper = Color(red: 0.967, green: 0.961, blue: 0.926)
private let signal = Color(red: 0.97, green: 0.78, blue: 0.38)
private let muted = Color(red: 0.30, green: 0.36, blue: 0.44)

struct BayMap: View {
    let feed: Feed?
    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            Text("WAREHOUSE FLOOR").font(.caption.monospaced().weight(.bold)).tracking(1.6).foregroundStyle(signal)
            Text(feed?.stage.hasPrefix("dispatch")==true ? "Dispatch hall" : "Bench B approach").font(.system(size: 29, weight: .semibold))
            Canvas { ctx, size in
                let dispatch = feed?.stage.hasPrefix("dispatch")==true
                let floor = dispatch ? Bounds(minX:-7,maxX:feed?.floor.maxX ?? 20.97,minZ:-21,maxZ:-5) : feed?.floor ?? Bounds(minX: -6.99, maxX: 20.97, minZ: -7.35, maxZ: 7.28)
                let scale = min((size.width-18)/(floor.maxX-floor.minX), (size.height-14)/(floor.maxZ-floor.minZ))
                let origin = CGPoint(x:size.width/2-(floor.minX+floor.maxX)*scale/2, y:size.height/2+(floor.minZ+floor.maxZ)*scale/2)
                func point(_ x: Double, _ z: Double) -> CGPoint {
                    CGPoint(x: origin.x+x*scale, y: origin.y-z*scale)
                }
                func rect(_ b: Bounds) -> CGRect {
                    CGRect(origin: point(b.minX,b.maxZ), size: CGSize(width:(b.maxX-b.minX)*scale,height:(b.maxZ-b.minZ)*scale))
                }
                func block(_ b: Bounds, _ fill: Color) { ctx.fill(Path(rect(b)), with: .color(fill)) }
                func label(_ s: String, _ x: Double, _ z: Double, _ color: Color = .white) {
                    ctx.draw(Text(s).font(.system(size: max(9,min(13,scale*0.47)),weight:.semibold,design:.monospaced)).foregroundColor(color),at:point(x,z))
                }
                let outline = Color.white.opacity(0.38)
                ctx.stroke(Path(rect(floor)),with:.color(outline),lineWidth:1.2)
                if dispatch, let order=feed?.visitor.dispatch {
                    for x in [-3.5,3.5] {
                        block(Bounds(minX:x-0.86,maxX:x+0.86,minZ:-19.2,maxZ:-8.4),Color.white.opacity(0.14))
                        label(x<0 ? "01" : "02",x,-19.7,signal)
                    }
                    label("PICK B",0,-9.7)
                    if order.condition=="blocked" { block(Bounds(minX:2.58,maxX:4.42,minZ:-14.7,maxZ:-13.7),signal.opacity(0.8)) }
                    if !order.firstRoute.isEmpty {
                        let p=order.stoppedToReport ? point(order.reportX,order.reportZ) : point(order.stopX,order.stopZ)
                        ctx.fill(Path(ellipseIn:CGRect(x:p.x-5,y:p.y-5,width:10,height:10)),with:.color(.white))
                    }
                    return
                }
                for x in [-5.0,5.0] {
                    let b = Bounds(minX:x-0.72,maxX:x+0.72,minZ:-3.7,maxZ:6.1)
                    block(b,Color.white.opacity(0.1))
                    for n in -3...5 {
                        let p = Path { path in path.move(to:point(b.minX,Double(n)));path.addLine(to:point(b.maxX,Double(n))) }
                        ctx.stroke(p,with:.color(outline),lineWidth:1)
                    }
                }
                let lane=feed?.vehicle ?? Bounds(minX:-1.37,maxX:1.37,minZ:-1.625,maxZ:4.625)
                block(lane,signal.opacity(0.17))
                label("LIFT",0,1.68,signal)
                block(Bounds(minX:1.89,maxX:3.23,minZ:-4.0,maxZ:4.1),Color.white.opacity(0.15))
                label("BENCH B",2.56,4.58)
                label("GATES",0,-4.78)
                if let f=feed, f.inDemo && f.stage != "demoGate" && f.stage != "demoReceive" {
                    block(f.load,Color(red:0.76,green:0.50,blue:0.34))
                    if f.finished {
                        let area=Path(rect(f.waiting))
                        ctx.fill(area,with:.color(signal.opacity(0.16)))
                        ctx.stroke(area,with:.color(signal),style:StrokeStyle(lineWidth:1.8,dash:[5,3]))
                        if f.visitor.placed {
                            let p=point(f.visitor.x,f.visitor.z)
                            ctx.fill(Path(ellipseIn:CGRect(x:p.x-9,y:p.y-9,width:18,height:18)),with:.color(ink))
                            ctx.fill(Path(ellipseIn:CGRect(x:p.x-6,y:p.y-6,width:12,height:12)),with:.color(.white))
                        }
                    }
                }
            }
            .frame(maxWidth: .infinity,maxHeight: .infinity)
            HStack(spacing:15) {
                if feed?.stage.hasPrefix("dispatch")==true { Text("Dispatch 01 / 02 · pedestrian routes") } else if feed?.finished == true {
                    Label("Briefed area", systemImage:"rectangle.dashed").foregroundStyle(signal)
                    if feed?.visitor.placed == true { Label("Visitor’s cone",systemImage:"circle.fill") }
                } else { Text("Plan view · fictional training bay").foregroundStyle(.white.opacity(0.72)) }
            }.font(.callout)
        }.padding(24).foregroundStyle(.white).background(ink)
    }
}

struct Dashboard: View {
    @ObservedObject var model: Supervisor
    var f: Feed? { model.feed }
    var active: Visitor? { f?.inDemo == true ? f?.visitor : nil }
    var title: String {
        switch f?.stage {
        case "dispatchPick": return "Pick tote B-17 from shelf B"
        case "dispatchScan": return "Checking the barcode"
        case "dispatchRoute", "dispatchReport": return "Inspecting the east route"
        case "dispatchWest": return "Follow the west walkway"
        case "dispatchDrop": return "Deliver to Door 02"
        case "dispatchDone": return "Order delivered"
        case "demoReceive": return "Checking in crate R-04"
        case "demoGate": return "Choosing a gate"
        case "demoRoute": return "Reading the walkway"
        case "demoSpot": return "Marking a waiting spot"
        case "demoResult": return "Finish short shift"
        case "explore": return "Exploring the warehouse"
        case "packingCover": return "Millbrook Biscuit Works"
        case "induction": return f?.courseStep=="Dispatch" ? "Induction complete" : "Full induction in progress"
        case "ready":
            switch f?.courseStep {
            case "Induction": return "Warehouse induction"
            case "Dispatch": return "Dispatch run"
            case "Finished": return "Course complete"
            default: return "Short shift"
            }
        default: return "Waiting for the Quest"
        }
    }
    var note: String {
        if f?.stage=="packingCover" { return "Cover six tins. Replace broken or burnt biscuits, pack the golden rounds and close each tin. Choose the tin shape before closing the first lid." }
        if f?.stage=="demoReceive" { return "Follow the Receiving sign and check in crate R-04." }
        if f?.stage=="demoResult" { return "Select Finish shift by the forklift, then check in for induction at reception." }
        if f?.stage=="dispatchPick" { return "The current order is posted on shelf B. Point at tote B-17 and pull the trigger." }
        if f?.stage=="dispatchScan" { return "The reader scans the tote automatically when it lands on the pedestal." }
        if f?.stage=="dispatchRoute" && f?.visitor.dispatch?.firstRoute=="" { return "B-17 confirmed. Inspect the east walkway." }
        if f?.stage.hasPrefix("dispatch")==true, let order=f?.visitor.dispatch,
           let count=order.missedWestAttempts, count>0 {
            let refusal=count==1 ? "1 handover refused" : "\(count) handovers refused"
            let door=order.lastMissedWestDoor.map { " (last at Door "+$0+")" } ?? ""
            return refusal+door+(f?.stage=="dispatchWest"
                ? ". West walkway missed. Return to the west entrance and pass the pallet."
                : ". West walkway missed, then completed.")
        }
        if f?.stage=="dispatchWest" { return "Report received. Take the tote through the marked west walkway and past the obstruction." }
        if f?.stage.hasPrefix("dispatch")==true { return f?.visitor.dispatch?.stoppedToReport==true ? "The dot marks where the visitor stopped to report." : "The dot marks the first route decision." }
        guard let v=active else {
            if f?.stage=="explore" { return "Press A or X in the headset to return to reception." }
            if f?.stage=="induction" && f?.courseStep=="Dispatch" { return "Choose Continue to dispatch on the shift summary. The next order is tote B-17 on shelf B." }
            if f?.stage=="induction" || f?.courseStep=="Induction" { return "Continue the induction on the Quest." }
            if f?.courseStep=="Finished" { return "Choose Start again at reception to begin the course again." }
            if f?.dispatchAvailable == true { return "The induction is complete. The dispatch run is ready." }
            return "Begin the short shift here or at reception on the Quest."
        }
        if v.first == "wait" { return "The waiting spot appears when the visitor confirms their cone." }
        return "Let the visitor make their first decision before discussing the route."
    }
    var gate: String {
        switch active?.gate { case "route_a": return "Bench A"; case "route_b": return "Bench B"; case "vehicle_shortcut": return "Vehicle aisle"; default: return "Awaiting choice" }
    }
    var body: some View {
        VStack(alignment:.leading,spacing:18) {
            HStack {
                VStack(alignment:.leading,spacing:3){
                    Text("FIRST SHIFT  /  WAREHOUSE").font(.caption.monospaced().bold()).tracking(1.7).foregroundStyle(muted)
                    Text("Supervisor view").font(.system(size:34,weight:.semibold))
                }
                Spacer()
                Picker("Quest app",selection:$model.target){
                    ForEach(WarehouseTarget.allCases,id: \.self){Text($0.rawValue).tag($0)}
                }.frame(width:192).disabled(model.sending||model.pending)
                HStack(spacing:7) {
                    Circle().fill(model.online ? Color.green : .orange).frame(width:8,height:8)
                    Text(model.status).font(.callout)
                }.padding(.horizontal,13).padding(.vertical,9).background(.white.opacity(0.7),in:Capsule())
            }
            if let work=f?.work, !work.id.isEmpty {
                SimulatorView(model:model,work:work).id(work.id)
            } else {
            HStack(alignment:.top,spacing:27) {
                BayMap(feed:f).frame(maxWidth:.infinity,maxHeight:.infinity).clipShape(RoundedRectangle(cornerRadius:12))
                VStack(alignment:.leading,spacing:0) {
                    Text(!model.online && f != nil ? "LAST RECEIVED" : "VISITOR SESSION").font(.caption.monospaced().bold()).tracking(1.5).foregroundStyle(muted)
                    Text(title).font(.system(size:26,weight:.semibold)).padding(.top,5)
                    if f?.stage.hasPrefix("dispatch")==true, let order=f?.visitor.dispatch {
                        row("First tote",order.firstPick.isEmpty ? "Awaiting pick" : order.firstPick)
                        row("Barcode check",order.scanned ? (order.rejectedScans>0 ? "Corrected after mismatch" : "Matched first scan") : "\(order.rejectedScans) rejected scans")
                        row("East walkway · "+order.condition,order.firstRoute.isEmpty ? "Awaiting decision" : "First action · "+order.firstRoute)
                        row("First report / first door",(order.reportedAt.isEmpty ? "—" : order.reportedAt)+" / "+(order.firstDoor.isEmpty ? "—" : order.firstDoor))
                    } else {
                    row("First gate",gate)
                    row("First walkway choice",active?.first=="wait" ? "Wait here" : active?.first=="continue" ? "Continue" : "Awaiting choice")
                    row("Waiting spot",active?.placed==true ? (active!.inside ? "Inside the briefed area" : "Outside the briefed area") : active?.first=="continue" ? "No cone placed" : "Awaiting confirmation")
                    row("In-app hint",active==nil ? "—" : active!.hinted ? (active!.first.isEmpty || active!.hintBeforeChoice ? "Before the walkway choice" : "After the walkway choice") : "None used")
                    }
                    Text(note).font(.callout).foregroundStyle(muted).fixedSize(horizontal:false,vertical:true).padding(.top,13)
                    Spacer(minLength:12)
                    if let feed=f, feed.canStart {
                        Button { model.nextVisitor(dispatch:feed.dispatchAvailable) } label: {
                            Text(model.pending ? "Waiting for headset…" : feed.nextActivityLabel ?? "Start short shift")
                                .font(.headline).frame(maxWidth:.infinity).padding(.vertical,11)
                                .foregroundStyle(ink).background(signal,in:RoundedRectangle(cornerRadius:7))
                        }.buttonStyle(.plain).disabled(!model.online || model.pending)
                        .opacity(model.online ? 1 : 0.45)
                    }
                }.frame(width:315)
            }
            }
        }.padding(25).foregroundStyle(ink).background(paper).frame(minWidth:820,minHeight:550)
    }
    func row(_ label:String,_ value:String) -> some View {
        VStack(alignment:.leading,spacing:2) {
            Divider().padding(.vertical,8)
            Text(label).font(.caption).foregroundStyle(muted)
            Text(value).font(.system(size:17,weight:.medium))
        }
    }
}

@main
struct SupervisorApp: App {
    @StateObject private var model = Supervisor()
    var body: some Scene {
        WindowGroup("First Shift · Warehouse Supervisor") {
            Dashboard(model:model).preferredColorScheme(.light).onAppear { model.connect() }
        }.defaultSize(width:920,height:590)
    }
}
