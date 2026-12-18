# First Shift Warehouse

Practise a warehouse shift on Meta Quest or try a short induction in a desktop browser. The induction covers finding the pedestrian gate, choosing a safe stopping point and reporting a blocked route.

## Try the browser demo

With Node.js 22.12+ and npm installed, run these commands from the repository root.

```sh
cd stop-demo
npm ci
npm test
npm run build
npm start
```

Open [the local demo](http://localhost:4173/). The warehouse works without a room scan. See the [browser guide](stop-demo/README.md) for Quest Browser, assessment and trainer controls.

## Build for Quest

Open `warehouse-quest` in Unity 6000.3.28f1 with Android Build Support. Keep the [shared course module](warehouse-first-visit.module.json) in the repository root. Follow the [build instructions](warehouse-quest/README.md#build-and-verify) for the original course or the separate [warehouse simulator](warehouse-quest/SIMULATOR.md), which includes the Millbrook factory tour.

## Capture a room

The [iPhone scanner guide](room-scanner/README.md) covers recording a room with ARKit, reconstructing it on an Apple silicon Mac and staging it for the browser demo. Select your own signing team in Xcode. Captures and room alignment files stay local.

The [original prototype specification](Workplace-VR-Prototype-Spec-v0.1.md) describes the initial design. Links in the project guides under `output/` refer to local builds, recordings and test reports that are excluded from this repository.
