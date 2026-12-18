import Combine
import SwiftUI
import AppKit
import UniformTypeIdentifiers

struct SimulatorView: View {
    @ObservedObject var model: Supervisor
    let work: WorkFeed
    @State private var selected: Int?
    @State private var page=0
    @State private var exportError=""
    @State private var cursor:Double?
    @State private var playing=false
    @State private var confirmEnd=false
    @State private var endToken=""
    private let clock=Timer.publish(every:0.1,on:.main,in:.common).autoconnect()
    var focus:WorkEvent? {
        if let selected {return work.history.first{$0.sequence==selected}}
        if let cursor {return work.decision(at:cursor)}
        return nil
    }
    var currentTime:Double {cursor ?? work.duration}
    var replayControls:some View {
        HStack {
            Button(playing ? "Pause replay":"Replay"){
                if cursor==nil || currentTime>=work.duration {cursor=work.trail?.first?.seconds ?? 0}
                selected=nil
                playing.toggle()
            }.disabled(work.duration<=0)
            Slider(value:Binding(get:{currentTime},set:{cursor=$0;selected=nil;playing=false}),in:0...max(0.1,work.duration))
            Text(String(format:"%02d:%02d",Int(currentTime)/60,Int(currentTime)%60)).monospacedDigit()
            Button(finished ? "End":"Live"){cursor=nil;playing=false;selected=nil}.disabled(cursor==nil)
        }.onReceive(clock){ _ in
            guard playing else{return}
            cursor=min(work.duration,currentTime+0.2)
            if currentTime>=work.duration {playing=false}
        }
    }
    var paused:Bool { model.feed?.stage=="workPause" }
    var finished:Bool { work.task=="Complete" || work.task=="Stopped" }
    let names=["damage":"Damaged carton","scanner":"Scanner offline","priority":"Urgent order","dock":"Change door","route":"Close rear aisle","belt":"Stop conveyor","missing":"Missing stock"]
    var body: some View {
        HStack(alignment:.top,spacing:22){
            VStack(alignment:.leading,spacing:12){
                HStack {
                    Text(cursor == nil ? "Warehouse map":"Route replay · 2×").font(.title2.bold())
                    Spacer()
                    Text(String(format:"%02d:%02d",work.elapsed/60,work.elapsed%60)).monospacedDigit()
                }
                Canvas { ctx,size in
                    let whole=(work.trail ?? []).contains{$0.z > -60} || work.z > -6
                    let sx=(size.width-38)/28
                    let sy=(size.height-12)/(whole ? 30:16)
                    func pt(_ x:Double,_ z:Double)->CGPoint {
                        CGPoint(x:size.width/2+(x-7)*sx,y:size.height/2-(z+(whole ? 7:14))*sy)
                    }
                    let inbound=Color(red:0.106,green:0.345,blue:0.671)
                    let stock=Color(red:0,green:0.431,blue:0.341)
                    let packing=Color(red:0.671,green:0.263,blue:0.047)
                    let outbound=Color(red:0.404,green:0.239,blue:0.612)
                    func area(_ text:String,_ x:Double,_ z:Double,_ w:Double,_ h:Double,_ colour:Color = .white.opacity(0.13)){
                        let r=CGRect(origin:pt(x-w/2,z+h/2),size:CGSize(width:w*sx,height:h*sy))
                        ctx.fill(Path(roundedRect:r,cornerRadius:3),with:.color(colour))
                        ctx.draw(Text(text).font(.system(size:whole ? 9:11,weight:.medium)).foregroundColor(.white),at:pt(x,z))
                    }
                    for x in [-3.5,3.5] {
                        area("",x,-14,1.6,9.2)
                        area(x<0 ? "Door 01":"Door 02",x,-19.7,3.7,1.8,outbound)
                    }
                    if work.arrivals?.isEmpty==false {
                        area("Bay 03",20.45,-10.55,2.95,2.85,inbound)
                    }
                    area("Shelf B",0,-9.7,4,1.8,stock)
                    area("In",7.2,-13.2,2.2,1.6,inbound)
                    area("Stock",10.25,-13.2,3.2,1.6,stock)
                    area("Pack",13.27,-13.2,2.3,1.6,packing)
                    area("Belt",15.3,-15.5,1.5,5.6,outbound)
                    area("Staging",10,-16,8.2,3.4,outbound)
                    area("Cart",11.33,-9.2,3,1.4,stock)
                    area("Racks",10,-20.3,8.2,1.4,stock)
                    if whole {
                        area("Training",0,0,13.5,13)
                        area("Receiving",14,0,13,13,inbound)
                    }
                    if let closed=work.closure(at:cursor){
                        var barrier=Path()
                        barrier.move(to:pt(closed,-18));barrier.addLine(to:pt(closed,-19.9))
                        ctx.stroke(barrier,with:.color(.orange),lineWidth:5)
                        var bypass=Path()
                        bypass.move(to:pt(16.65,-17.9));bypass.addLine(to:pt(16.65,-11.56))
                        bypass.addLine(to:pt(3.5,-11.56));bypass.addLine(to:pt(3.5,-17.9))
                        ctx.stroke(bypass,with:.color(.yellow),style:StrokeStyle(lineWidth:2,dash:[4,3]))
                    }
                    var trace=Path()
                    var last:CGPoint?
                    for sample in work.trail ?? [] where sample.seconds<=currentTime {
                        let p=pt(sample.metres.0,sample.metres.1)
                        if let previous=last, sample.jump {
                            var jump=Path();jump.move(to:previous);jump.addLine(to:p)
                            ctx.stroke(jump,with:.color(.white.opacity(0.6)),style:StrokeStyle(lineWidth:1,dash:[3,4]))
                        }
                        if last==nil || sample.jump {trace.move(to:p)} else {trace.addLine(to:p)}
                        last=p
                    }
                    ctx.stroke(trace,with:.color(.mint),lineWidth:2)
                    for e in work.history where e.located==true && !e.accepted && e.seconds<=currentTime {
                        if let x=e.x,let z=e.z {
                            let p=pt(x,z)
                            ctx.stroke(Path(ellipseIn:CGRect(x:p.x-7,y:p.y-7,width:14,height:14)),with:.color(.orange),lineWidth:2)
                        }
                    }
                    var player=cursor==nil ? pt(work.x,work.z):last
                    if selected != nil, let e=focus,e.located==true,let x=e.x,let z=e.z {player=pt(x,z)}
                    if let player {
                        ctx.fill(Path(ellipseIn:CGRect(x:player.x-5,y:player.y-5,width:10,height:10)),with:.color(.yellow))
                    }
                }.frame(minHeight:135).background(Color(red:0.09,green:0.12,blue:0.17)).clipShape(RoundedRectangle(cornerRadius:10))
                if work.trail?.isEmpty == false {
                    replayControls
                    Text((work.trailTrimmed==true ? "Recent route · ":"")+"Solid walk   /   Dashed jump   /   Orange correction").font(.caption)
                }
                HStack {
                    Text("Decision history").font(.headline)
                    Spacer()
                    if work.history.count>4 {
                        Button("Older"){page+=1}.disabled((page+1)*4>=work.history.count)
                        Text("\(page+1) / \((work.history.count+3)/4)").font(.caption)
                        Button("Newer"){page-=1}.disabled(page==0)
                    }
                    Button("Save report…"){save()}
                }
                if !exportError.isEmpty{Text(exportError).foregroundColor(.red)}
                if let event = focus {
                    Text(event.order+"  ·  "+event.task+"  ·  "+event.message).font(.callout).lineLimit(2)
                }
                VStack(alignment:.leading,spacing:1){
                    if work.history.isEmpty {Text("Waiting for the first action…").foregroundStyle(.secondary)}
                    ForEach(Array(work.history.reversed().dropFirst(page*4).prefix(4)),id:\.sequence){ e in
                            Button { selected=e.sequence;cursor=e.seconds;playing=false } label:{
                                HStack {
                                    Text(String(format:"%02d:%02d",Int(e.seconds)/60,Int(e.seconds)%60)).font(.caption.monospaced())
                                    Image(systemName:e.accepted ? "checkmark.circle":"exclamationmark.triangle").foregroundStyle(e.accepted ? Color.teal:Color.orange)
                                    Text((e.actor?.isEmpty==false ? (e.actor ?? "")+" · ":"")+(e.accepted ? e.message:e.task+" · "+e.action+" · "+e.message)).lineLimit(1)
                                    Spacer()
                                    Text(e.order).font(.caption)
                                }.padding(4).background(selected==e.sequence ? Color.yellow.opacity(0.3):Color.clear)
                            }.buttonStyle(.plain)
                        }
                }.frame(height:104,alignment:.top)
            }
            VStack(alignment:.leading,spacing:13){
                Text(work.mode.uppercased()+"   /   "+(work.role ?? "Operative")+"   /   "+work.order).font(.caption.bold())
                Text(work.task=="Stopped" ? "Ended early":finished ? "Shift complete":paused ? "Shift paused":work.task).font(.title.bold())
                if !finished, let arrivals=work.arrivals,!arrivals.isEmpty {Text(arrivals).font(.callout.monospacedDigit())}
                if !finished {Text(work.objective).fixedSize(horizontal:false,vertical:true)}
                GeometryReader { geo in
                    Capsule().fill(Color.gray.opacity(0.16))
                    Capsule().fill(Color.teal).frame(width:geo.size.width*CGFloat(work.delivered)/CGFloat(max(1,work.total)))
                }.frame(height:8)
                Text("\(work.delivered) of \(work.total) delivered")
                if work.scored{Text("\(work.correct) correct actions · \(work.errors) "+(work.errors==1 ? "correction":"corrections"))}
                Divider()
                if !work.scored {Text("Unscored practice").font(.headline)}
                if finished, work.scored, let rows=work.skills, !rows.isEmpty {
                    Text("Right on the first try").font(.headline)
                    VStack(spacing:6){
                        ForEach(rows,id: \.skill){ row in
                            HStack {
                                Image(systemName:row.corrections==0 ? "checkmark.circle":"arrow.counterclockwise.circle")
                                    .foregroundStyle(row.corrections==0 ? Color.teal:Color.orange)
                                Text(row.skill)
                                Spacer()
                                Text("\(row.firstTry) / \(row.decisions)").monospacedDigit()
                            }
                        }
                    }
                    let recovered=rows.reduce(0){$0+$1.recovered}
                    Text("\(recovered) "+(recovered==1 ? "decision corrected":"decisions corrected")+" after a retry.").font(.callout)
                } else if finished && work.scored {
                    Text("Accepted actions / attempts").font(.headline)
                    ForEach(work.breakdown,id: \.0){ item in
                        HStack {
                            Text(item.0);Spacer();Text("\(item.1) / \(item.2)").monospacedDigit()
                        }
                    }
                }
                if !finished && cursor==nil && work.mode != "Practice" {
                    Button(paused ? "Resume shift":"Pause shift"){model.instruct(paused ? "resume":"pause")}
                    if paused && work.canEnd==true {
                        Button("End shift…"){endToken=work.token;confirmEnd=true}
                        .alert("End this shift early?",isPresented:$confirmEnd){
                            Button("Cancel",role:.cancel){}
                            Button("End shift",role:.destructive){
                                if model.feed?.work?.token==endToken{model.instruct("end")}
                            }
                        } message:{ Text("The report will show an incomplete shift. Career progress is retained.") }
                    }
                    if work.closure(at:nil) != nil {
                        Text("Rear aisle closed. Yellow dashes show the front route.").font(.callout)
                    }
                    if !work.options.isEmpty {
                        Text("Introduce an event").font(.headline)
                        ForEach(work.options,id:\.self){ key in
                            Button(names[key] ?? key){model.instruct(key)}
                        }
                    } else if !work.incident.isEmpty { Text("Waiting for a radio reply.") }
                }
                Spacer()
            }.frame(width:270,alignment:.leading).disabled(!model.online || model.sending)
        }
    }
    func save(){
        let panel=NSSavePanel()
        panel.allowedContentTypes=[.json]
        panel.nameFieldStringValue="Warehouse-"+String(work.id.prefix(8))+".json"
        guard panel.runModal() == .OK, let url=panel.url else{return}
        do {
            try work.report().write(to:url,options:.atomic)
            exportError=""
        } catch { exportError=error.localizedDescription }
    }
}
