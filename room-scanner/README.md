# Room Scanner

Capture a room on an ARKit iPhone, train a Gaussian splat on an Apple silicon Mac, then align it for the browser-based Quest exercise. Source JPEGs, camera poses and intrinsics stay in each capture. ARKit feature points seed the reconstruction when available. The images retain their native sensor orientation.

## Install and capture

Open RoomScanner.xcodeproj in Xcode, select your iPhone and Run. Choose your team under Signing & Capabilities if using a different developer account. Alternatively run `./install-iphone.sh DEVICE_IDENTIFIER` in this folder. Xcode needs a signed-in developer account and a development-enabled, paired phone.

For a whole room, select **Whole room** (the default) and hold the iPhone in landscape. Use steady lighting and keep doors, furniture and people still during the scan.

1. Start where a visitor should stand in VR. Frame a corner with some floor and both adjoining walls. Tap **Start capture**.
2. Walk a slow loop through the room. Look across the space, keeping corners and furniture in overlapping views as you move sideways. Include the wall opposite your route. Revisit the starting view.
3. Make a second loop at a different height or distance. Include wall-to-floor and wall-to-ceiling joins, and see furniture from both sides where accessible. Connect close views to wide ones by moving gradually.
4. The overhead map shows the phone's saved positions and sampled viewing directions. The white ring marks the start, and the yellow dot marks the latest saved view. The map measures the camera route, not surface completeness. Check visually that all walls and important objects appear from multiple positions.
5. Tap **Finish capture** and wait for the saved-view count. Use **Share latest capture** to AirDrop the ZIP, or retrieve the saved folder from the connected phone. Switching away from the app ends the current capture; keep the app open across both loops.

For a doorway, sign or smaller object, select **Detail** and capture a wide and close arc with the subject in view.

## Reconstruct locally

Run `./reconstruct.py "/path/to/Room-capture.zip"` from this directory. A capture folder also works. The script uses the checksum-pinned Brush 0.3.0 Apple silicon release and downloads it on first use. Training defaults to 12,000 steps at up to 1,280 pixels with a 180,000-splat cap. Use `--steps 1000` for a quick alignment check. Each run creates a fresh directory under runs/ and prints the trained room.ply path. Keep the original ZIP to rerun at different settings.

## Use the captured room on Quest

1. Open the existing [room setup tool](http://localhost:4173/room-setup.html) on the Mac. If the server is stopped, run `npm ci && npm run build && npm start` in the adjacent stop-demo directory.
2. Open the printed PLY, enter the measured start-to-threshold distance, mark the five prompted positions, then use **Try exercise** to check scale and placement. Save **room.json**.
3. In room-scanner, run `./stage-room.py "/path/to/trained/room.ply" "/path/to/downloaded/room.json"`. This selects the fitted room in the demo. Earlier splat files are preserved; keep the downloaded alignment file for each capture.
4. Connect the Quest via USB and run `./launch-quest.sh --room` in stop-demo. Enter VR and check sign legibility, stereo, target selection and smooth head movement.
