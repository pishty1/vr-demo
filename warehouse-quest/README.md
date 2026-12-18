# First Shift Warehouse for Meta Quest

The [Warehouse Simulator guide](SIMULATOR.md) covers the separate 1.36.0 simulator. Select **Start mission 1** there, or open **More activities → Original course** for the course below. The following instructions describe the original course and Meta pilot.

Install the standalone Android APK on a developer-enabled headset with USB debugging authorised.

```sh
adb install -r ../output/quest/First-Shift-Warehouse-Meta.apk
adb shell am start -a android.intent.action.MAIN -c android.intent.category.LAUNCHER -p studio.firstshift.warehouse
```

Open **First Shift Warehouse** in the Quest Library. Every launch opens at reception with **Start short shift**. Progress and settings last only while the app is open. Each visitor plays the short shift, warehouse induction and dispatch run in that order. Reception shows the next activity. After dispatch, **Start again** starts a fresh course.

Play seated in your normal posture. The warehouse sets your resting eye height to **1.65 m** and tracks your head and hands together as you lean. At reception, press **A or X** to recalibrate after changing posture.

To teleport, point at open floor, push **either stick forward**, and release on the blue ring. Your heading stays the same. Push the **right stick firmly sideways** for one **15° turn** with a brief blink. Centre it before turning again. Under **Movement**, select **30° steps** or **Head only** if you prefer. Turning returns to 15° on the next launch. **Switch to slow walking** enables the left stick for this session. You can open Movement at reception or during a short shift with **B or Y → Movement**.

In Simulator 1.36, press **A or X** to display and hear the task. During a task, press **B or Y** and select **Restart task** to retry the current step. Completed steps and recorded first choices stay with the visit.

At Bench A, practise choosing a gate, placing the cone on a circle and filing a ticket. All three gestures work with either controller.

1. On assignment to Bench B, aim at a gate or its sign, hold the front trigger and release on the gate you choose.
2. Two dispatches give the same instruction, **Collect the blue tote from Bench B**. One walkway is clear and one is blocked. The order alternates on repeats within the same run. **Side view** and **Return** let the learner inspect freely. **Continue** and **Wait here** save their first decision immediately. On a clear continuation, lift the blue tote using the grip or point at it and pull the trigger.
3. If the learner waits, grip the small cone, aim at the floor and release to preview a spot. Grip it again to adjust. Trigger the placed cone or **Confirm spot** to save its location. Closing the app during placement ends the session. Both visits have the same packing activity, spatial scanner sound, camera positions and route controls.
4. At handover, point at a reporting station and pull the trigger. Select the walkway and what you saw. Grip the ticket and release it over the tray. The supervisor reads back your selections. Choose **Open shift summary**, then **Continue to dispatch**. Your next task is to pick tote **B-17** from **shelf B**. The order is posted at the shelf and announced over the radio.

The supervisor’s instructions are captioned and **Replay** repeats them. During induction, open task help for controller instructions, a hint, the work order, or **Restart task**.

At the debrief, **Revisit my decisions** restores each visit's actual walkway condition. The blocked route shows the briefed waiting area and any confirmed cone. The clear route shows the blue tote. The four scored decisions are the gate, each of the two route visits, and the filed report. The blocked visit scores the route choice and waiting position together. The report scores the station and its contents together. The records also retain those components separately.

## Short demo and Mac supervisor

Keep the Quest connected by USB. Open **First Shift Supervisor** from `output/mac` on the Mac. The companion connects locally through Android platform tools. At the beginning of a course, select **Start short shift** at reception or in the Mac supervisor. Press B or Y to open the shift radio.

1. Find Receiving and select the label matching **R-04**. A red cross marks a mismatch. Check the code on the radio panel and try again. A green tick, controller pulse and radio confirmation acknowledge the delivery. Find the gate for Bench B. Pull the trigger on its sign. The Mac keeps the first gate even if you retry.
2. Inspect the walkway. Select the tote to continue or the cone to wait. When waiting, point at the floor and pull the trigger to mark a spot. Select your cone to confirm. There is no selection panel in the normal short shift.
3. After collecting the tote or confirming the cone, select **Finish shift** by the parked forklift. You can also open **B or Y → Finish shift**. The supervisor sees the first gate, route choice, waiting spot and hint timing.
4. At reception choose **Check in for induction**. During the short shift, **A or X** repeats the radio and **B or Y** opens shift controls.

The USB supervisor shows the first tote, scanner corrections, route choice, reporting location and first handover door. The supervisor and Door 02 receipt count handovers refused for missing the west walkway, even after restarting the task. The receipt shows the completed lane and your first tote, route choice and door. After delivery, press **A or X** to return to reception.

## Five-visitor pilot

Give the assessor the [warehouse pedestrian induction sheet](../output/pdf/Warehouse-Pedestrian-Induction-Assessor-Sheet.pdf). It covers the gate, clear and blocked routes, and reporting. At debrief, **Trainer field check** prompts the supervisor to observe the learner on the real site using its traffic plan.

For a Welsh site, the duty to provide adequate training at recruitment comes from [regulation 13](https://www.legislation.gov.uk/uksi/1999/3242/regulation/13). The employer's duty to organise safe traffic routes comes from [regulation 17](https://www.legislation.gov.uk/uksi/1992/3004/regulation/17). The fictional bay exercises the route recognition and induction described in [HSE's pedestrian guidance](https://www.hse.gov.uk/workplacetransport/separating.htm). Its waiting point and reporting contact are local scenario rules. The site lead should check both against the actual traffic plan before using the exercise with staff.

For employers using ISO 45001, the first-action record and supervised field check can support their review of competence and awareness under clauses 7.2 and 7.3. For each learner the employer needs to determine the required competence, evaluate performance against its own criteria and retain the evidence. The prototype has been tested in the fictional bay. Site validation and any certification assessment are separate steps. [ISO 45001 guide](https://www.iso.org/files/live/sites/isoorg/files/store/en/PUB100451_preview.pdf)

Select **Start again** after the current visitor completes dispatch. Keep the order of conditions undisclosed. Let each visitor try both assessment runs, and give controller help if requested. At debrief, **Record controller coaching** prompts the assessor to record what they observed on each visit.

Review the decisions together before closing the app. Each launch starts a new course without a learner profile or score history.

## Using a customer's bay

The installed environment is an illustrative warehouse. Bench B's waiting bounds and camera positions live in `Assets/Resources/Bay/waiting-area.json`. A confirmed visit saves the rule ID and a snapshot of the bounds so that its debrief can reproduce the decision.

For a site pilot, capture one clear aisle from the entry to the destination bench and reporting point. Include the floor markings from the approach and the side, the bench label and the reporting sign. Keep the changeable pallet and tote out of the background scan so that either shift can use it. Have the site's induction lead mark the permitted waiting area, obstruction footprint, route and reporting point on the same capture. Register the site appearance and its picking geometry in one metre-based frame and check the sightlines in the headset before scoring that site.

## Build and verify

The project uses Unity 6000.3.28f1, Android ARM64 and OpenXR. In Unity, select Android and use **First Shift → Build Quest APK** or run Unity in batch mode with `-projectPath /path/to/warehouse-quest -buildTarget Android -executeMethod WarehouseBuild.Build -quit`. The build reads the shared warehouse module and writes **output/quest/First-Shift-Warehouse.apk** beside this project.

**Meta pilot release.** On the signing Mac, run `bash Tools/build-meta-release.sh` from this project. It builds for Quest 3, signs with the dedicated First Shift Warehouse key, and checks the signed APK's certificate, package ID, ARM64 payload and fixed-landscape VR launcher. Upload `../output/quest/First-Shift-Warehouse-Meta.apk` to the private **ALPHA** channel for **First Shift Warehouse** (Meta app ID `1742417487594127`) in **pishty studios**. Use a higher Android version code for the next release after Meta accepts a build. [Warehouse Alpha dashboard](https://developers.meta.com/vr/manage/applications/1742417487594127/release-channels/1879125819774663/)

The encrypted release key is in `~/Library/Application Support/First Shift/Signing/warehouse-release.p12`. Its password is in the login Keychain under `studio.firstshift.warehouse.release-signing` for account `firstshift-warehouse`. Keep a secure backup of both for future updates. On a headset with the USB development build, Android requires removing that installation before installing the differently signed Meta copy. Removing it also removes saved visits. Use a separate headset for pilot installs or export any needed records first.

Run Unity with `-executeMethod WarehouseAcceptance.Run` to exercise the colliders, tracking, assessment and walkthrough with synthetic controller poses. Add `-warehousePreview /path/to/previews` with graphics enabled to render the views.

For a separate playable install, use `-executeMethod WarehouseBuild.BuildSimulator`. This outputs `../output/quest/First-Shift-Simulator.apk` with its own application ID and saved data.

For on-device verification, `-executeMethod WarehouseBuild.BuildDeviceCheck` builds a separate APK under the Mac's temporary directory using package `studio.firstshift.warehouse.devicecheck`. It runs the same scenario against the Android player and checks audio output samples. The release uses `studio.firstshift.warehouse`.

The Unity resources contain the authored warehouse geometry, props and signs. To rebake them after editing the bay, run `node Tools/bake-bay.mjs` here with the adjacent stop-demo dependencies installed. Set `PLAYWRIGHT_PATH` to a Playwright installation and optionally `CHROMIUM_PATH` to Chrome. This tool paints and exports assets at authoring time.

Radio captions live in `Assets/Resources/Radio/lines.json`. Run `python3 Tools/voice-radio.py --cache Library/RadioTakes` with FFmpeg to rebuild from local takes. Append one or more cue IDs to limit the selection. For new speech, set `ELEVENLABS_API_KEY` outside Unity and add `--generate` to send uncached lines to ElevenLabs and use credits. Keep a copy of the cache outside Library before clearing it. Audio playback uses bundled WAV files without a network connection. `Tools/render-radio.py` recreates only the effects with NumPy. Keep the recorded briefing in step with the site's training rules. Audio credits ship in `Assets/StreamingAssets/Supervisor-radio.txt` and are available from the task menu.
