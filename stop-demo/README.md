# First Shift warehouse induction

Open [the warehouse induction](http://localhost:4173/) on the Mac. Run `npm ci`, `npm run build` and `npm start` here when the server is stopped. On a developer-enabled Quest with USB debugging authorised, run `./launch-quest.sh` and select **Enter VR** in Quest Browser. All three tasks work seated or standing with either Touch controller. The front trigger selects and the side grip holds objects. On the desktop and floor plan, select a location and confirm.

## Run a buyer demonstration

Start an anonymous session and practise at Bench A. Hand the headset to the visitor for the second run at Bench B.

1. **Find the pedestrian gate.** Aim at a gate or its sign. Hold and release the trigger on the same gate to enter it. Aim away before release to cancel.
2. **Mark where you would stop.** Pick up the miniature cone with the side grip. Keep holding it, aim at a floor circle and release to place it. In this bay the waiting position is on the walkway before the load.
3. **Report the blockage.** Point at a station and tap the trigger to visit. Grip the paper ticket, move your hand above the tray and let go. Use the task card’s **Menu** to choose a different station before filing.

The Menu is also available on A or X. It contains hints, viewpoint changes and pause. Practice gives immediate feedback. Assessment saves the first committed action and opens a trainer debrief after the last task. The record includes the selected location, gesture, hints and trainer assistance. A linked retake creates a fresh record. Resume a paused run on the same browser, site edition and device. Export CSV or the full JSON before clearing browser storage.

The authored bay is fictional. The local **Captured room** link opens the earlier iPhone capture. For the two-target doorway exercise use [the practice layout](http://localhost:4173/room.html?practice). To launch the staged capture directly on Quest use `./launch-quest.sh --room`.

## Share the sample

`npm run build:pilot` produces **First-Shift-Warehouse-Pilot.zip**, containing the standalone sample, printable buyer brief, runtime notices and launch instructions. Give this ZIP to prospects. The full local build also serves your private room assets. Use HTTPS hosting or localhost through USB for immersive VR. Wait for **Saved for offline use**, then reopen the same URL disconnected. Use `npm test` for the scoring and site-fitting checks.

## Build a customer edition

1. Capture the agreed visitor route, both walkway variants and reporting points under site-approved conditions. Keep the area clear of the exercise pallet so the software can place it on either walkway. Measure the distance from the visitor’s starting floor mark to a second mark straight ahead. Reconstruct a Gaussian PLY on the Mac or export a Gaussian SPZ.
2. Open [warehouse capture setup](http://localhost:4173/room-setup.html?warehouse), choose the splat, enter the site name and measured distance, and follow the point prompts. The first three set scale and floor. The next four locate observation points. Six attach selectable signs and two place the virtual pallet. Use **Save site.json**. The setup works locally with the selected file.
3. Put the scan and **site.json** together in the client folder. Copy the supplied **warehouse-first-visit.module.json** there as **module.json**. Keep the stable task, target and viewpoint IDs. Edit the briefing, prompts, choices, expected responses, feedback, objectives and hints to match the supervisor’s instructions. Set distinct module and environment versions. In **site.json**, name the two destinations, adjust landmark labels or poses as needed, and enter the actual review reference in **approval** once available. An empty reference displays **Draft site instructions**.
4. From this directory run `npm run build:site -- "/path/to/client/site.json"`. The build validates the module and spatial bindings and writes **First-Shift-Site-Edition.zip** next to the configuration. Only the named site scan is bundled. The package opens from its own HTTPS folder or the localhost setup described in its README. Each assessment answer records the surface used (immersive VR, desktop 3D or floor plan).
5. Have the site supervisor check sign placement and legibility, floor height, both pallet poses, available viewpoints and each decision in the headset. Complete a run and compare the exported record with the choices. Keep the reviewed module, scan and layout together for the next revision.

## iPhone capture

- Choose a static, evenly lit doorway you have permission to scan. Close the door. Make a high-contrast tape line across the approach about 1.4 m from the door. Put a large matte sign beside the door at eye level: **VISITORS / WAIT AT THE LINE / FOR AN ESCORT**. Check it can be read from the starting spot in an ordinary phone photo. Avoid people, mirrors, backlighting and moving screens.
- Stand about 3.6 m from the door facing it. Note this start point. Include the floor all the way from your feet to the threshold, the line and its ends, the entire door/frame/handle, the sign, and some adjoining wall on both sides. The scene should contain one plausible waiting spot just before the line and another beyond it, near the door. Leave those floor areas visible.
- In Scaniverse, capture a splat. Make one slow continuous pass from the start towards the line, moving sideways in a shallow arc. Keep shared features visible between views. Make the return pass from a slightly different height, tilting down to cover the floor. Approach the sign for detail and back out gradually. Capture the doorway and tape from both sides of the approach. Keep the scene arrangement fixed.
- Inspect the reconstruction at standing height from the starting spot and a small lean to each side. Check the sign is readable and the line continuous. Revisit any missing patch from multiple angles while the room is still staged.
- Deliver a Gaussian **SPZ or PLY**, the original scan/project if available, a reference photo from the starting spot, and actual start-to-line, line-to-door and door-width measurements. Note phone model, capture date, tool and permission. Place these in a local `capture-input/` directory here. Only processed assets deliberately copied into `public/` go into the viewer.

## Fit the captured room

Open [Captured room setup](http://localhost:4173/room-setup.html) on the Mac and choose the cropped Gaussian PLY or SPZ. Enter the measured distance from the starting floor mark to the centre of the threshold. Orbit the scan and double-click each requested floor location. The start, threshold and a point to the learner’s right set the scale, heading and floor. The last two clicks position the training targets. Undo a point if the marker lands on a stray splat.

Select **Try exercise** to check the alignment in a second tab. Keep the setup tab open during this local preview. To use the fitted room on the headset, save the downloaded **room.json** to `public/room.json` and copy the chosen scan to `public/scan/` with its original filename. Run `./launch-quest.sh --room` to rebuild and open the exercise. Verify floor height, sign legibility, both targets, stereo and smooth head turns in the actual headset.
