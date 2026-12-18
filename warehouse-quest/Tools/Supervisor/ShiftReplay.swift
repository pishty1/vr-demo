import Foundation

struct TrailPoint: Codable {
    let t,x,z,heading:Int
    let jump:Bool
    var seconds:Double { Double(t)/10 }
    var metres:(Double,Double) { (Double(x)/10,Double(z)/10) }
}

extension WorkFeed {
    var duration:Double { max(Double(elapsed),history.last?.seconds ?? 0,trail?.last?.seconds ?? 0) }
    func sample(at time:Double)->TrailPoint? {
        trail?.last { $0.seconds <= time }
    }
    func decision(at time:Double)->WorkEvent? {
        history.last { $0.seconds <= time && $0.located == true }
    }
}
