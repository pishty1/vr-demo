# First Shift — Warehouse Simulator

## Millbrook factory tour · 1.41.0

Choose **More activities → Millbrook / Factory tour** for the autonomous 75 × 40 m hall. [Watch the 40-second morning walkthrough](../output/quest/Simulator-1.41.0/Morning-Shift.mp4) with a mix of factory sounds. [See the map](../output/quest/Simulator-1.41.0/works-map.jpg).

- Stop at Mixing to see the station clock, then follow the two-sided signs to the bakehouse. Listen for the cutter, the lid press at Packing and the wagon landing at Rail yard. Sound follows the existing map toggle. The preview uses an edited mono mix of the factory sounds.
- Point at the floor, push a stick forward and release to teleport. Use the right stick sideways to turn.
- Press **A, B, X or Y** to pause and choose a stop. **Enable walking** gives the left stick slow movement. The right stick still teleports. Leaving restores your earlier travel setting.
- Select **Board** to enter the [production office](../output/quest/Simulator-1.41.0/works-office.jpg) on the ground floor. Walk up to the four samples. Counts below each sample are tins.
- Open **Batch book** and choose **Chocolate** for a recent batch of digestives. Choose **Visit station** and watch for the gold batch number. Use the book again after a minute to see where it went. Time passes while the map is closed. The marker follows the goods without moving the camera.
- **Last tin**, **Rejected** and **Last shipment** show recent examples. A dispatched batch has already left, so visiting it takes you to the rail yard. View the [recipe and accounting notes](MILLBROOK.md#autonomous-tour).
- Start at **Mixing** on the top floor. Choose **Gallery** for the upper stairs and **Bridge** for the middle landing. Walk the stairs or select a destination on the map to change floors. **Goods in** overlooks the lorry dock and **Rail yard** faces the wagon hoists. Stay in the aisles while the workers handle the machinery.
- In Unity, start Play Mode at reception and choose **First Shift → Preview Factory Tour**. Press **M** for the map and click a stop. **First Shift → Top Down View** frames the building in the Scene tab.

[Quest APK](../output/quest/First-Shift-Simulator-1.41.0.apk) · [Checksum](../output/quest/Simulator-1.41.0/SHA256.txt) · [Unity checks](../output/quest/Simulator-1.41.0/editor.log). Installed on Quest 3. Controller input and the new factory flow were tested in Unity. Headset comfort and frame pacing still need a worn test.

## Millbrook packing shift · 1.37.0 and later

[Watch the 51-second tour](../output/quest/Simulator-1.37.0/Millbrook.mp4) or [see the hall](../output/quest/Simulator-1.37.0/cover-wide.jpg). The tour uses simulated controller input, edited camera views, time cuts and a stereo mix of the game sounds. [Design and source notes](MILLBROOK.md) explain the historical inspiration.

At reception choose **More activities → Millbrook / Packing shift**. In Unity, start Play Mode at reception and select **First Shift → Preview Biscuit Works**. Use the mouse in the Game tab. **First Shift → Top Down View** frames the works in the Scene tab.

1. Open **Works map → Mixing** and select **Take over**. Add **Flour** twice, **Sugar** once and **Butter** once. Select **Mix**. The crew resumes automatically. **Hand back** cancels an unfinished measure without spending stock.
2. Choose **Works map → Gallery** to see the factory from above. This is an optional stationary viewpoint. Look for the red strips on your trays. Use the sign on the rail or press A, B, X or Y to open the station menu again.
3. Go to **Packing**. You can cover six tins for Elsie at any time. To inspect a batch you mixed, wait for **Your batch** before taking over. The line opens mid-shift with several trays ahead of yours. There is no deadline.
4. Select each burnt or broken biscuit to replace it. Keep the whole golden ones. Select **Pack**, then **Close tin**. Choose **Use oblong tins** before closing the first lid to load six tins in two cases. Square tins take three. The bench remembers the selection for the session.
5. After six lids, visit **Railway** to watch the loading hoist and check your consignment in the carriage book. Return to **Packing → Finish shift** when ready. Finishing immediately after the last lid ends the simulation before the final cases arrive.

**Queue** counts waiting tins. **First pass** counts the proportion of attempted tins that were right first time. Several mistakes on one tin count against that tin only. **Pace** measures the intervals between lids. The railway keeps the whole shift’s totals separate from your six-tin order.

**Pause**, **Works map** and the face buttons all stop the line while the menu is open. From there, change stations, toggle sound, resume or leave. Leaving discards the current batch and preserves the warehouse mission checkpoint.

[Unity checks](../output/quest/Simulator-1.37.0/editor.log) and [Mac supervisor checks](../output/quest/Simulator-1.37.0/mac.log) passed. The [APK checksum](../output/quest/Simulator-1.37.0/SHA256.txt) identifies the installer. Headset comfort, text size, audio balance and frame rate need a worn test.

## First run

Open **First Shift Simulator** on the Quest. The [separate 1.41.0 APK](../output/quest/First-Shift-Simulator-1.41.0.apk) uses the package `studio.firstshift.warehouse.simulator`. It runs alongside First Shift Warehouse and stores its own course visits, settings and career. On a developer-enabled Quest, look under Unknown Sources.

The existing First Shift Warehouse course uses `studio.firstshift.warehouse`. The separate simulator installer leaves that app in place.

Select **Start mission 1** at reception. Practise moving and turning, then press **A or X** to begin your order. The tutorial adapts to slow walking and head-only turning. **Skip controls** goes straight to work. Practice time and actions do not count towards your order. Resuming a saved mission bypasses control practice.

In mission 1, follow the gold arrow and listen for each task. After 15 seconds without a decision, the guide offers a control or direction hint. After 30 seconds it repeats the task. Mission 2 keeps a task-button reminder. Missions 3 and 4 leave you to request help yourself. [Preview the steps and listen to the guide](../output/quest/Simulator-1.36.0/index.html).

Look for blue at Goods In, teal at Stock Control and picking, burnt orange at Pack & Weigh, and purple at dispatch and loading. The controls and Mac supervisor map match their station headers. Reception, task cards and radio menus use slate with gold primary actions. Training benches share orange signs, and each reporting tray matches its sign. Green walkways and confirmation lights retain their meaning. The mission board matches the current task. A gold line highlights the active bench. [View the signs](../output/quest/Simulator-1.36.0/sim-controls.jpg). The stock control board and task card show your progress. After dispatch, choose **Next mission** or **Skill review**.

| Mission | Assignment |
| --- | --- |
| 1 · Your first order | Inspect cartons, put them away, pick the order, pack, label, dispatch and load it. |
| 2 · Two deliveries | Match two arriving lorries to the manifest at Bay 03. |
| 3 · Disrupted shift | Complete two orders with interruptions and extra damage. |
| 4 · Three deliveries | Complete three scheduled deliveries at Bay 03. |

Choose **Resume mission** to continue from the last saved decision. The mission path is shared on this installation and saves locally in `warehouse-missions-v1.json`. Position and trolley placement may change on return. After mission 4 you can replay the sequence. **More activities** opens **Practice and other shifts** and the original course. Finish or end a paused optional shift to return to the mission path. Practice and career leave the mission checkpoint intact.

The benches, dispatch scanner, trolley, crew and receiving yard stay present between visits. Idle stations show standby and ignore task input. Only current deliveries and task props appear. The handheld scanner rests in its charging cradle on the Goods In bench when idle or untracked.

Point at a station key within 3.5 metres and squeeze and release the trigger on the same target. Either controller works. Press **A or X** to pause and see and hear your task. Press again to resume. **Replay task** repeats the instructions. **Sound off** keeps the text visible and stops playback. **B or Y** pauses quietly or opens the station list in Free practice. Choose **Return to reception** to leave the floor and **Resume** to return to the task. Use the original teleport and snap-turn controls or enable slow walking under **Movement** at reception.

## Task narration

The guide reads the instruction on the card, including the remaining pick quantities and bin codes. An active radio interruption takes priority. The order number, weight readout and progress header remain visual. [Listen to an example](../output/quest/Simulator-1.36.0/sample.wav).

The simulator bundles 86 mono recordings at 24 kHz. No network connection or headset speech service is required. To regenerate the task guide, use Python 3.11 with kokoro-onnx 0.6.1 and run `python Tools/render-tasks.py MODEL_DIRECTORY` from the Unity project. The directory should contain `kokoro-v1.0.int8.onnx` and `voices-v1.0.bin` from the [Kokoro ONNX model release](https://github.com/thewh1teagle/kokoro-onnx/releases/tag/model-files-v1.0). The task voice is bf_emma. Existing course radio clips remain separate.

## Updated equipment

See the [model sources, licence notices and rebuild instructions](EQUIPMENT.md). Find the scanner at Goods In and follow the conveyor to see the parked forklift, loaded pallet and pallet truck. The vehicles are scenery. The Collect button appears once the parcel stops.

## Scheduled deliveries

Under **More activities → Practice and other shifts → Full shift**, choose **Two deliveries** or **Three deliveries**. Both start at 06:00 in daylight. **Three orders** keeps the original shift with all inbound stock already present. [View the simulator tour](../output/quest/Simulator-1.36.0/index.html).

1. Face Bay 03 beside Packing. The first lorry arrives after six seconds. Read the IN number on its rear doors and select the matching ID on the desk. A mismatch leaves the entire load on the vehicle and records one correction.
2. Go to Goods In and inspect each carton. Follow the order through dispatch. The next lorry arrives 32 seconds after release. A board above Stock Control shows its status. Six seconds of active play advance the shift clock one minute up to 17:59. The warehouse stays in daylight. Pausing freezes the schedule.
3. Finish the current order before returning to Bay 03. A waiting vehicle stays in place until its ID is matched. Only the current load can be released. Priority swaps remain available on shifts where the next order's stock is already present.

The yard is visible from the receiving desk. Vehicles follow a fixed route outside the playable area. Matching the manifest transfers the load to Goods In automatically.

## Free practice

Select **Free practice** for fully stocked bins. Pick any one to five packs, then select **Weigh** to continue through packing and dispatch. Before weighing, you can return a trolley pack to its matching bin. **B or Y** opens the station menu. **Resume** keeps the current stock. Selecting any station starts fresh, including after delivery. Returning to reception clears this practice session.

## Hands-on controls

During solo work, aim at the object within 3.5 metres and hold the side grip. Point at the destination until the pointer turns gold, then release. Misses and interruptions restore the object. You can still use the station buttons with the trigger.

| Grip this | Release here |
| --- | --- |
| Accepted inbound carton | Matching bin code |
| Pack visible above a bin | Trolley tub |
| Trolley pack during custom picking | Matching bin code |
| Paper above Print label | Packed carton |
| Labelled carton | Send |

Grip the amber trolley bar and sweep sideways to slide the load along the picking lane. Release to park. Movement is limited to the clear lane. Turn or walk before lifting a pack, as movement controls pause while holding one.

## Work an order

1. **Inspect the delivery.** At Goods In, check the carton. Select Hold for a red split seam and Accept for an intact carton. Stock on hold stays out of the shipment.
2. **Put stock away.** After each acceptance, scan the blue bin matching the carton code. Read both digits. A-12 and A-21 share a shelf. Repeat until the entire delivery has been inspected.
3. **Pick.** The terminal shows the remaining quantities. Select a bin once per unit. Pick in any order. Each scan moves one carton from the rack to the trolley.
4. **Weigh and pack.** Move along the bench towards the conveyor. Select Weigh. In this simulation Small takes up to 1000 g and Large takes heavier orders. Choose a carton, print the label and select Send.
5. **Dispatch.** Follow the conveyor to its far end. Select Collect. Turn towards the numbered dispatch doors and select Hand over at the door printed on the parcel. If the rear aisle is closed, report it on the radio and follow the yellow chevrons back along the conveyor, past Packing, Stock Control and Goods In. Continue to the indicated door.
6. **Load the trailer.** Read the label on the staged parcel. Grip it and release on the matching pallet button, or select the button with the trigger. Shared shifts use the trigger. Check the loaded pallet and choose **Dispatch load**. This confirms shipment. Scheduled shifts return to Bay 03 for the next vehicle. Other multi-order shifts return to Stock Control.
7. **Review.** Check your results before leaving. The Mac operator can save the current report while the summary is open.

## Modes and scoring

| Mode | What changes |
| --- | --- |
| Training | Two items plus a damaged delivery. Same exercise as mission 1. |
| Full shift | Two or three scheduled deliveries, or three generated orders with all stock present. |
| Free practice | Six station starts, custom baskets and unlimited restarts without scores or radio interruptions. |
| Job roles | Choose goods in, inspection, inventory, picking, packing, dispatch or supervision. The team completes other stages automatically. The normal shift combines roles. |
| Career | An anonymous career on this headset. Progress and the unfinished order survive app restarts. |
| Scenario | Two orders with extra damage and radio decisions. |
| Assessment | A fixed order with external event injection disabled. This is a repeatable exercise, with corrective feedback. |

Each successful player action adds one correct action. Each rejected action adds a correction. The exercise awards three stars for zero corrections, two for one or two, and one otherwise. Career adds 50 XP per completed order and 25 XP per star. At 100 XP two-order shifts unlock, at 220 XP three-order shifts unlock and at 500 XP the grade becomes Shift lead. Elapsed time earns no points. Team actions, travel and system events earn none.

The career is shared by users of this installation. Use temporary modes for visitors. The simulator does not assign qualifications or infer employee suitability from these counters.

## Skill review and individual retries

Finish a scored solo shift and select **Skill review**. Use Next and Previous to see the skills you used, starting with the most corrections. The review covers delivery matching, inspection, putaway, order picking, counting, weighing and packing, labelling and loading, dispatch, route planning, vehicle loading and radio decisions when those tasks occurred.

**Practise this decision** restores the first missed example for the selected skill. It uses a copy of the order, goods, label, queue and incident at that point. Complete one correct action to go back to the review. Press B or Y and select **Back to review** to cancel. Retries do not award XP or alter the completed shift. A newly opened career checkpoint from an earlier version may lack examples of past misses.

Each decision contributes once to the first-try score. For example, choosing a wrong carton twice and then the right carton adds one decision, zero first-try successes, two corrections and one recovery. A retry that has yet to succeed remains unresolved. Automatic team actions and incoming messages are excluded. Shared shifts show combined team results on the Mac. Free practice and individual retries have no score.

## Mac instructor

For a solo shift, connect one authorised Quest over USB and open [First Shift Supervisor](../output/mac/First%20Shift%20Supervisor.app). Start the simulator on the headset. Leave **Quest app** on Auto for a single running app. If both are open, select Simulator or Warehouse explicitly. The Mac displays a plan of the dispatch hall, the latest position, task, elapsed time, current order, action history and corrections.

The Mac shows the scheduled clock and Bay 03 on the map during daytime shifts. Delivery matching appears separately in the report. To finish a solo session early, select **Pause shift → End shift** and confirm. Save the report before the player returns to reception. An early ending is marked incomplete, awards no completion credit and keeps an existing career checkpoint. Shared shifts do not offer this control.

To test route planning in a solo run, wait for **Collect** and choose **Close rear aisle**. The instructor map marks the barrier in orange and the front route in yellow. The closure remains until the parcel reaches its door. During replay the recorded closure is shown when the event falls within the retained history.

The available event buttons depend on the task. Introduce a damaged carton at receiving, a scanner outage at stock stations, a shortage while picking, an urgent order before picking, a stoppage during transit or a new door after printing. A radio message asks the learner to choose a response. Both the headset and Mac can pause the shift. Select a decision to see its outcome and location. Choose Replay for 2× playback or drag the timeline. Solid segments show sampled walking and dashed segments show teleports or a return from reception. Orange rings show corrections. Select Live before using the instructor controls again. **Save report** exports local JSON with up to 120 recent events. The report flags truncated history. The skills array covers the entire shift. Each row includes decisions, firstTry, corrections and recovered. The observedActions breakdown covers only the included history. Save the original shift from its summary or review screen. A live retry appears separately as unscored practice.

The replay uses in-game positions rounded to a tenth of a metre. It records changes in position and direction up to about three times a second, plus jumps. The headset keeps up to 480 samples and drops the oldest 80 when full. The map and JSON mark partial trails. It does not record camera footage, microphone audio or physical room coordinates. Automated team actions have no learner location.

## Shared shifts over USB

Connect two to four developer-enabled Quest headsets to the same Mac. Use the same simulator build on each headset and authorise USB debugging. Open the Mac supervisor. Each player chooses **Warehouse simulator → Career, scenarios and assessment → Shared shift**.

- Choose **Host** on one headset. This player handles goods in, putaway and any department without a connected player.
- Choose **Picking**, **Packing** or **Dispatch** on each other headset. Choose a different department for each player. Every active shared-shift headset on this Mac joins the same group.
- The team fulfils three common orders. The host owns stock and accepts one scan at a time. Wait for the rack or order to update after a scan. The status line identifies the active department. The Mac can pause the host and introduce events. The host answers radio messages.
- A guest can pause locally. To release a role, choose Leave shared shift. The host covers disconnected roles after six seconds. If the host leaves, guests must leave and rejoin a new shift. Shared shifts are temporary.
- Peer markers are sampled over USB. They are approximate in-game locations. The report combines team actions with the submitting role. In a shared shift the route line follows the host. Selecting a guest decision shows the position from which that guest submitted the action.

## Staging area

[Watch the bench scanner and carton transfer](../output/quest/Simulator-1.36.0/crew.mp4) in a silent Unity preview. [Compare the worker models](../output/quest/Simulator-1.36.0/comparison.mp4) with 1.35 on the left and 1.36 on the right. [Asset sources and bake instructions](EQUIPMENT.md#crew-in-136) cover the character changes. The return conveyor carries the same demonstration carton back between trips.

The guarded line behind the workstations includes animated staff, transfer tables, storage racks and a pallet shuttle. It stops during a local pause. Follow the perimeter past the end of the conveyor to reach either delivery door. On daytime shifts, each released carton adds a transfer to the inbound worker's queue. Each parcel sent to the belt adds an outbound transfer. The workers wait when their queues are empty. The staging parcels illustrate that work and do not duplicate stock in the order.

## Verification

Version 1.36 passed the [Unity checks](../output/quest/Simulator-1.36.0/editor.log) and [Mac supervisor checks](../output/quest/Simulator-1.36.0/mac.log). The mission checks exercise all four assignments, disk save and reload, practice isolation and advancement. The controller simulation checks a complete first mission, return from reception and entry to mission 2. The [build report](../output/quest/Simulator-1.36.0/build.log) lists the eight equipment meshes and five character files. The [local checksum](../output/quest/Simulator-1.36.0/SHA256.txt) identifies the APK prepared for later installation. This build has not been installed on the Quest. The [audio checks](../output/quest/Simulator-1.36.0/voice.log) cover file length and signal level. No worn test was run for 1.36. Stereo tracking and frame timing with the full floor loaded remain unverified on this build.

The Unity editor checks cover 300 scheduled deliveries over 120 daytime shifts. They also generate 360 shipments across 120 seeds and exercise all roles, inventory conservation, career recovery, interruptions, controller targeting, teleport routes and the original course. See the [editor results](../output/quest/Simulator-1.36.0/editor.log) and [rendered views](../output/quest/Simulator-1.36.0/).

After an editor acceptance run, use `bash Tools/Supervisor/check.sh /path/to/editor.log` with the original Unity log while its temporary fixtures are present. The Mac checks load Unity snapshots, verify replay and export, and test routing with encoded host and guest messages. The shared-shift checks simulate four endpoints. A simultaneous run with multiple physical headsets is still needed.

Specialist roles use automatic handoffs. The shared shift uses human players at connected stations and trigger controls for transfers.
