import UIKit
import ARKit
import AVFoundation
import CoreImage

@main
class AppDelegate: UIResponder, UIApplicationDelegate {}

final class SceneDelegate: UIResponder, UIWindowSceneDelegate {
    var window: UIWindow?
    func scene(_ scene: UIScene, willConnectTo session: UISceneSession, options connectionOptions: UIScene.ConnectionOptions) {
        guard let windowScene = scene as? UIWindowScene else { return }
        let window = UIWindow(windowScene: windowScene)
        window.rootViewController = Scanner()
        self.window = window
        window.makeKeyAndVisible()
    }
}

struct ViewRecord: Codable {
    let file_path: String
    let transform_matrix: [[Float]]
    let fl_x, fl_y, cx, cy: Float
    let w, h: Int
    let timestamp: Double
}

struct Dataset: Encodable {
    let camera_model = "OPENCV"
    var frames: [ViewRecord]
    var capture_mode: String?
    var ply_file_path: String?

    func finishWriting(in dir: URL, landmarks points: [UInt64: SIMD3<Float>]) throws {
        guard !points.isEmpty && !frames.isEmpty else { return }
        let header = "ply\nformat binary_little_endian 1.0\nelement vertex \(points.count)\nproperty float x\nproperty float y\nproperty float z\nproperty uchar red\nproperty uchar green\nproperty uchar blue\nend_header\n"
        var data = Data(header.utf8)
        data.reserveCapacity(data.count + 15 * points.count)
        for point in points.values {
            for value in [point.x, point.y, point.z] {
                var bits = value.bitPattern.littleEndian
                withUnsafeBytes(of: &bits) { data.append(contentsOf: $0) }
            }
            data.append(contentsOf: [128,128,128])
        }
        try data.write(to: dir.appendingPathComponent("init.ply"), options: .atomic)
        var seeded = self
        seeded.ply_file_path = "init.ply"
        try JSONEncoder().encode(seeded).write(to: dir.appendingPathComponent("transforms.json"), options: .atomic)
    }
}

struct RoomRoute {
    struct Viewpoint {
        let location: SIMD2<Float>
        let direction: SIMD2<Float>
    }
    private(set) var points: [Viewpoint] = []
    private(set) var distance: Float = 0
    private var furthest: Float = 0
    private(set) var returnedToStart = false

    mutating func append(_ pose: simd_float4x4) {
        let location = SIMD2(pose.columns.3.x, pose.columns.3.z)
        let forward = -SIMD2(pose.columns.2.x, pose.columns.2.z)
        let length = simd_length(forward)
        let direction = length > 0.25 ? forward / length : .zero
        if let previous = points.last, let first = points.first {
            distance += simd_distance(previous.location, location)
            let fromStart = simd_distance(first.location, location)
            furthest = max(furthest, fromStart)
            if furthest >= 1.25 && distance >= 3 && fromStart < 0.65 {
                returnedToStart = true
            }
        }
        points.append(Viewpoint(location: location, direction: direction))
    }

    var guidance: String {
        if returnedToStart { return "Start revisited. Make a second pass at another height and see the furniture from both sides." }
        if points.count > 10 && furthest < 0.45 { return "Walk sideways so the same surfaces are seen from different positions." }
        return "Walk a loop. Keep the same wall or corner in view as you step sideways."
    }
}

final class RouteMap: UIView {
    var route = RoomRoute() { didSet { setNeedsDisplay() } }

    override func draw(_ rect: CGRect) {
        guard let ctx = UIGraphicsGetCurrentContext() else { return }
        ("Camera path" as NSString).draw(at: CGPoint(x: 8, y: 5), withAttributes: [
            .font: UIFont.systemFont(ofSize: 12, weight: .semibold), .foregroundColor: UIColor.white
        ])
        guard let first = route.points.first, let last = route.points.last else { return }
        var low = first.location
        var high = first.location
        for p in route.points {
            low = simd_min(low, p.location)
            high = simd_max(high, p.location)
        }
        let origin = (low + high) / 2
        let area = bounds.inset(by: UIEdgeInsets(top: 25, left: 12, bottom: 13, right: 12))
        let scale = min(area.width / CGFloat(max(1, high.x - low.x)),
                        area.height / CGFloat(max(1, high.y - low.y)))
        func screen(_ v: SIMD2<Float>) -> CGPoint {
            CGPoint(x: area.midX + CGFloat(v.x - origin.x) * scale,
                    y: area.midY + CGFloat(v.y - origin.y) * scale)
        }
        func heading(_ sample: RoomRoute.Viewpoint, length: CGFloat) {
            let p = screen(sample.location)
            ctx.move(to: p)
            ctx.addLine(to: CGPoint(x: p.x + CGFloat(sample.direction.x) * length,
                                    y: p.y + CGFloat(sample.direction.y) * length))
        }
        ctx.setStrokeColor(UIColor.systemTeal.cgColor)
        ctx.setLineWidth(1.5)
        ctx.move(to: screen(first.location))
        for p in route.points { ctx.addLine(to: screen(p.location)) }
        ctx.strokePath()
        ctx.setLineWidth(1)
        ctx.setStrokeColor(UIColor.white.withAlphaComponent(0.58).cgColor)
        for i in stride(from: 0, to: route.points.count, by: max(3, route.points.count / 50)) {
            heading(route.points[i], length: 6)
        }
        ctx.strokePath()
        let start = screen(first.location)
        ctx.setStrokeColor(UIColor.white.cgColor)
        ctx.strokeEllipse(in: CGRect(x: start.x - 4, y: start.y - 4, width: 8, height: 8))
        ctx.setStrokeColor(UIColor.systemYellow.cgColor)
        ctx.setLineWidth(2.5)
        heading(last, length: 10)
        ctx.strokePath()
        let dot = screen(last.location)
        ctx.setFillColor(UIColor.systemYellow.cgColor)
        ctx.fillEllipse(in: CGRect(x: dot.x - 2.5, y: dot.y - 2.5, width: 5, height: 5))
    }
}

final class Scanner: UIViewController, ARSessionDelegate {
    let camera = ARSCNView()
    let status = UILabel()
    let mode = UISegmentedControl(items: ["Whole room", "Detail"])
    let routeMap = RouteMap()
    var route = RoomRoute()
    var exporting = false
    var wholeRoom: Bool { mode.selectedSegmentIndex == 0 }
    var modeName: String { wholeRoom ? "whole_room" : "detail" }
    let capture = UIButton(type: .system)
    let share = UIButton(type: .system)
    let writer = DispatchQueue(label: "room.capture.writer")
    let context = CIContext()
    let docs = FileManager.default.urls(for: .documentDirectory, in: .userDomainMask)[0]
    var folder: URL?
    var latest: URL?
    var frames = [ViewRecord]()
    // ARKit feature positions share the metric world frame of the saved camera poses.
    var landmarks: [UInt64: SIMD3<Float>] = [:]
    var previous: simd_float4x4?
    var lastTime = -Double.infinity
    var writing = false
    var finishing = false
    var timer: Timer?
    var active = false

    override func viewDidLoad() {
        super.viewDidLoad()
        camera.frame = view.bounds
        camera.autoresizingMask = [.flexibleWidth,.flexibleHeight]
        view.addSubview(camera)
        camera.session.delegate = self
        camera.session.delegateQueue = .main
        status.numberOfLines = 0
        status.textColor = .white
        status.font = .preferredFont(forTextStyle: .headline)
        capture.configuration = .filled()
        share.configuration = .tinted()
        share.setTitle("Share latest capture", for: .normal)
        capture.addTarget(self, action: #selector(toggle), for: .touchUpInside)
        share.addTarget(self, action: #selector(exportCapture), for: .touchUpInside)
        mode.selectedSegmentIndex = 0
        mode.addTarget(self, action: #selector(showInstructions), for: .valueChanged)
        mode.accessibilityLabel = "Capture mode"
        let buttons = UIStackView(arrangedSubviews: [capture, share])
        buttons.distribution = .fillEqually
        buttons.spacing = 8
        let panel = UIStackView(arrangedSubviews: [mode, status, buttons])
        panel.overrideUserInterfaceStyle = .dark
        panel.axis = .vertical
        panel.spacing = 8
        panel.backgroundColor = UIColor.black.withAlphaComponent(0.78)
        panel.isLayoutMarginsRelativeArrangement = true
        panel.directionalLayoutMargins = .init(top: 12, leading: 16, bottom: 12, trailing: 16)
        panel.layer.cornerRadius = 12
        panel.translatesAutoresizingMaskIntoConstraints = false
        view.addSubview(panel)
        NSLayoutConstraint.activate([
            panel.leadingAnchor.constraint(equalTo: view.safeAreaLayoutGuide.leadingAnchor, constant: 12),
            panel.trailingAnchor.constraint(equalTo: view.safeAreaLayoutGuide.trailingAnchor, constant: -12),
            panel.bottomAnchor.constraint(equalTo: view.safeAreaLayoutGuide.bottomAnchor, constant: -8)
        ])
        routeMap.translatesAutoresizingMaskIntoConstraints = false
        routeMap.backgroundColor = UIColor.black.withAlphaComponent(0.72)
        routeMap.layer.cornerRadius = 10
        routeMap.clipsToBounds = true
        routeMap.isOpaque = false
        routeMap.isUserInteractionEnabled = false
        view.addSubview(routeMap)
        NSLayoutConstraint.activate([
            routeMap.trailingAnchor.constraint(equalTo: view.safeAreaLayoutGuide.trailingAnchor, constant: -12),
            routeMap.topAnchor.constraint(equalTo: view.safeAreaLayoutGuide.topAnchor, constant: 8),
            routeMap.widthAnchor.constraint(equalToConstant: 138),
            routeMap.heightAnchor.constraint(equalToConstant: 99)
        ])
        let saved = (try? FileManager.default.contentsOfDirectory(at: docs, includingPropertiesForKeys: nil)) ?? []
        latest = saved.filter { FileManager.default.fileExists(atPath: $0.appendingPathComponent("transforms.json").path) }.sorted { $0.lastPathComponent > $1.lastPathComponent }.first
        showInstructions()
        controls()
        NotificationCenter.default.addObserver(self, selector: #selector(inactive), name: UIApplication.willResignActiveNotification, object: nil)
        NotificationCenter.default.addObserver(self, selector: #selector(ready), name: UIApplication.didBecomeActiveNotification, object: nil)
        AVCaptureDevice.requestAccess(for: .video) { _ in DispatchQueue.main.async { self.ready() } }
    }

    @objc func showInstructions() {
        status.text = wholeRoom
            ? "Start where you want the VR view to open. Frame a corner with part of both walls and the floor."
            : "Frame a detail and its surroundings. Walk slowly in an arc around it."
    }

    @objc func ready() {
        guard UIApplication.shared.applicationState == .active, !active else { return }
        guard ARWorldTrackingConfiguration.isSupported, AVCaptureDevice.authorizationStatus(for: .video) == .authorized else {
            status.text = "Room Scanner needs a supported iPhone and Camera access in Settings."
            controls()
            return
        }
        camera.session.run(ARWorldTrackingConfiguration(), options: [.resetTracking,.removeExistingAnchors])
        active = true
        controls()
    }
    @objc func inactive() {
        active = false
        if folder != nil { finish() }
        camera.session.pause()
        controls()
    }
    func sessionWasInterrupted(_ session: ARSession) { inactive() }
    func sessionInterruptionEnded(_ session: ARSession) { ready() }
    func session(_ session: ARSession, didFailWithError error: Error) {
        inactive()
        status.text = error.localizedDescription
    }
    func controls() {
        capture.setTitle(folder == nil ? "Start capture" : "Finish capture", for: .normal)
        capture.isEnabled = active && !finishing && !exporting
        share.isEnabled = folder == nil && latest != nil && !exporting && !finishing
        mode.isHidden = folder != nil
        mode.isEnabled = !exporting
        share.isHidden = folder != nil
        routeMap.isHidden = folder == nil || !wholeRoom
    }
    @objc func toggle() {
        if folder != nil { finish(); return }
        let name = "Room-" + ISO8601DateFormatter().string(from: Date()).replacingOccurrences(of: ":", with: "-") + "-" + UUID().uuidString.prefix(6)
        let dir = docs.appendingPathComponent(name)
        do {
            try FileManager.default.createDirectory(at: dir.appendingPathComponent("images"), withIntermediateDirectories: true)
            folder = dir
            frames = []
            route = RoomRoute()
            routeMap.route = route
            landmarks.removeAll()
            previous = nil
            lastTime = -.infinity
            status.text = wholeRoom ? route.guidance : "Move sideways and keep the detail in view."
            UIApplication.shared.isIdleTimerDisabled = true
            timer = Timer.scheduledTimer(withTimeInterval: 0.35, repeats: true) { [weak self] _ in self?.sample() }
        } catch { status.text = error.localizedDescription }
        controls()
    }
    func sample() {
        guard !writing, let folder, let frame = camera.session.currentFrame else { return }
        guard case .normal = frame.camera.trackingState else {
            status.text = "Tracking paused. Move slowly near a textured surface."
            return
        }
        let pose = frame.camera.transform
        guard frame.timestamp > lastTime + 0.3 else { return }
        var movementHint: String?
        if let previous {
            let distance = simd_distance(previous.columns.3, pose.columns.3)
            let direction = simd_dot(previous.columns.2, pose.columns.2)
            if distance < 0.07 && direction > 0.994 { return }
            let elapsed = Float(frame.timestamp - lastTime)
            let turn = acos(max(-1, min(1, direction)))
            if distance / elapsed > 0.65 || turn / elapsed > 0.9 {
                movementHint = "Slow down to keep edges sharp and nearby views overlapping."
            }
        }
        if let cloud = frame.rawFeaturePoints {
            for (id, point) in zip(cloud.identifiers, cloud.points) { landmarks[id] = point }
        }
        let image = frame.capturedImage
        let k = frame.camera.intrinsics
        let path = String(format: "images/%05d.jpg", frames.count)
        let record = ViewRecord(file_path: path, transform_matrix: (0..<4).map { row in (0..<4).map { pose[$0][row] } },
                                fl_x: k[0][0], fl_y: k[1][1], cx: k[2][0], cy: k[2][1],
                                w: CVPixelBufferGetWidth(image), h: CVPixelBufferGetHeight(image), timestamp: frame.timestamp)
        let steadyMotionHint = movementHint
        let records = frames + [record]
        let captureMode = modeName
        writing = true
        writer.async {
            do {
                // Preserve native sensor orientation so pose and intrinsics match every pixel.
                try self.context.writeJPEGRepresentation(of: CIImage(cvPixelBuffer: image), to: folder.appendingPathComponent(path),
                    colorSpace: CGColorSpace(name: CGColorSpace.sRGB)!,
                    options: [.init(rawValue: kCGImageDestinationLossyCompressionQuality as String): 0.92])
                try JSONEncoder().encode(Dataset(frames: records, capture_mode: captureMode)).write(to: folder.appendingPathComponent("transforms.json"), options: .atomic)
                DispatchQueue.main.async {
                    self.frames = records
                    self.latest = folder
                    self.previous = pose
                    self.lastTime = record.timestamp
                    self.writing = false
                    if self.wholeRoom {
                        self.route.append(pose)
                        self.routeMap.route = self.route
                        self.status.text = String(format: "%d views · %.1f m walked\n%@", records.count,
                                                  self.route.distance, steadyMotionHint ?? self.route.guidance)
                    } else {
                        self.status.text = "\(records.count) views saved. Keep the detail in view from both sides."
                    }
                    if self.finishing { self.finish() }
                }
            } catch {
                DispatchQueue.main.async {
                    self.writing = false
                    self.finish(message: "Capture stopped. " + error.localizedDescription)
                }
            }
        }
    }
    func finish(message: String? = nil) {
        timer?.invalidate()
        timer = nil
        finishing = true
        controls()
        guard !writing, let dir = folder else { return }
        writing = true
        status.text = "Saving capture…"
        let points = landmarks
        let records = frames
        let captureMode = modeName
        writer.async {
            var seedWarning: String?
            do {
                try Dataset(frames: records, capture_mode: captureMode).finishWriting(in: dir, landmarks: points)
            } catch { seedWarning = " Photos and poses saved. The optional point export was incomplete." }
            let detail = message ?? (records.isEmpty ? "Try another pass." : "Share this capture to your Mac.")
            let summary = "\(records.count) views saved. " + detail + (seedWarning ?? "")
            DispatchQueue.main.async {
                self.folder = nil
                self.writing = false
                self.finishing = false
                self.landmarks.removeAll()
                UIApplication.shared.isIdleTimerDisabled = false
                self.status.text = summary
                self.controls()
            }
        }
    }
    @objc func exportCapture() {
        guard !exporting, folder == nil, let latest else { return }
        exporting = true
        controls()
        let name = latest.lastPathComponent + ".zip"
        let zip = FileManager.default.temporaryDirectory.appendingPathComponent(name)
        share.isEnabled = false
        status.text = "Preparing " + name
        writer.async {
            var failure: NSError?
            var copyError: Error?
            NSFileCoordinator().coordinate(readingItemAt: latest, options: .forUploading, error: &failure) { archive in
                do {
                    if FileManager.default.fileExists(atPath: zip.path) { try FileManager.default.removeItem(at: zip) }
                    try FileManager.default.copyItem(at: archive, to: zip)
                } catch { copyError = error }
            }
            DispatchQueue.main.async {
                self.exporting = false
                self.controls()
                if let error = copyError ?? failure { self.status.text = error.localizedDescription; return }
                self.status.text = "Capture saved in Files → On My iPhone → Room Scanner."
                let sheet = UIActivityViewController(activityItems: [zip], applicationActivities: nil)
                sheet.popoverPresentationController?.sourceView = self.share
                self.present(sheet, animated: true)
            }
        }
    }
}
