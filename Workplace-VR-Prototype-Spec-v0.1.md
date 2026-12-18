# Workplace VR Prototype — Implementation Specification

**Version:** 0.1.0  
**Date:** 4 December 2026  
**Target:** Standalone Meta Quest 3; development on a Mac  
**Status:** Specification for implementation. No application, device benchmark or learning-effectiveness result is claimed by this document.  
**Working product name:** Workplace VR Demo  
**Companion:** `warehouse-first-visit.module.json` — example module definition and environment contract. It is configuration for the proposed application, not a runnable application or a package of 3D assets.

## 1. Product decision

Build one offline Quest application with two entries:

1. **Training demo:** a six-to-eight-minute familiarisation and decision exercise in a fictional warehouse training bay, followed by an accurate trainer report.
2. **Captured space:** a one-to-two-minute demonstration of an actual small room reconstructed with Gaussian splatting, with selectable information anchored in the scene.

The user does not currently have access to an industrial workplace. The training bay therefore uses original conventional 3D geometry or an asset licensed for inclusion in a commercial demonstration. The captured-space demonstration uses a room or small space that can be photographed with permission. Both use the same input, environment-binding and UI components.

The finished prototype is intended to secure discussions and a real-site pilot with a training provider or employer. It demonstrates software capability and usability. Validation of training outcomes requires a later pilot with a trainer, appropriate content and representative learners.

### 1.1 Completion criteria

The prototype is complete when both experiences run on the actual Quest 3, the training report accurately reflects decisions, records can be retrieved on the Mac, and the acceptance checks in Section 16 pass. Completing the mesh training experience alone does not complete the Gaussian-splat requirement.

The implementation handover must contain:

- Unity source project with pinned dependencies and build instructions.
- An installable standalone Quest APK and its build identifier.
- One fictional training module and its environment assets.
- One real captured-space asset with source/provenance information.
- The versioned module configuration and content validation rules.
- An offline HTML report viewer and one clearly labelled example report.
- USB export instructions, test results and a brief demonstration script.

A recorded walkthrough is useful after the real-device checks, but recording is not a dependency for the core application.

### 1.2 Assumptions and unresolved implementation gates

The proposed hardware is the Quest 3 previously discussed. Quest 2, Quest Pro and Quest 3S are not claimed as tested targets. The Mac can run Unity and Android build tools, and an authorised USB development connection can be established. These are implementation prerequisites to check in Gate 0.

No existing Unity repository has been inspected for this specification. Reuse suitable components from the user's existing Quest work after inspecting them. Avoid migrating a functioning project solely to match a proposed version below.

The exact renderer, render-pipeline combination, dependency patches and capture asset are selected and measured during Gate 0. The specification does not claim that a particular untested combination already works.

## 2. Scope and priorities

### 2.1 Required for v0.1

| ID | Requirement |
|---|---|
| P01 | One participant at a time; standalone Quest 3 operation |
| P02 | Core experiences and reports work without internet access |
| P03 | One fictional training bay with consistent landmarks |
| P04 | Guided practice and a distinct three-decision assessment |
| P05 | One-controller ray interaction, left/right selection, authorised viewpoint movement |
| P06 | Captions, narration controls, help, pause, explicit resume and clean restart |
| P07 | Deterministic assessment with immutable committed responses |
| P08 | Local event records, on-headset results and offline Mac report viewing |
| P09 | One actual Gaussian-splat captured space with three viewpoints and two information anchors |
| P10 | Configuration-driven task content and stable environment identifiers |
| P11 | Content and asset version recorded in every training session |
| P12 | On-device performance, interruption and reset checks |

### 2.2 Later work

Live conversational AI, automated hazard detection, generative assessment, employee accounts, cloud dashboards, LMS integrations, multiplayer, hand tracking, full-site scans, machine-operation simulation, live workplace monitoring and customer-facing authoring are later features.

No recurring infrastructure subscription is required by this prototype. An authoring interface is initially the module configuration plus Unity's scene inspector.

## 3. Users and learning objective

### Learner

An adult new to the fictional workplace, potentially unfamiliar with VR. They must be able to complete the experience using captions, seated or standing, with either controller selected as dominant.

### Facilitator

The developer, trainer or prospective customer who starts the experience, assists with controls if needed and reviews the result. This prototype uses a facilitator menu without a production authentication system.

### Learning objective

After the fictional-site briefing, the learner should be able to:

1. Select the designated pedestrian route to the assigned bench.
2. Choose the supplied response when that route is obstructed.
3. Locate the specified reporting point for that obstruction.

The report describes these decisions in this exercise. It does not grant permission to operate machinery or certify real-world competence. HSE describes competence as knowledge, training, skills and experience together with the ability to apply them safely; this supports keeping the prototype claim specific. [S8]

## 4. Environment and demonstration content

### 4.1 Fictional training bay

Create a compact bay approximately 8 m by 6 m in virtual dimensions. Treat these as design dimensions, not a real facility survey. Use one Unity unit per metre and an explicit environment root.

The bay contains:

- An entry and briefing area.
- A central junction from which routes can be inspected.
- Bench A on the left and Bench B on the right.
- Clearly marked pedestrian routes to the benches.
- A visually distinct vehicle area with a text label and icon.
- A Supervisor help point.
- An Emergency point and General information board as separately labelled locations.
- A movable pallet/box obstruction, implemented as conventional 3D geometry.
- Authored observation positions that work for seated and standing use.

Route colour may support recognition, but words, arrows, icons and shape must also convey meaning. Do not use colour as the only information channel.

All static landmarks remain fixed between practice and assessment. The assigned bench and obstruction location change. The briefing teaches a consistent place.

### 4.2 Fictional rules

The briefing says:

> This is an illustrative workplace exercise. Follow the marked pedestrian route to your assigned bench. If that route is blocked, stop and report the obstruction. In this exercise, ordinary route obstructions are reported at the Supervisor help point.

The Emergency point is labelled for emergencies; the General information board supplies background information. The demonstration does not teach a universal rule about every workplace. A real pilot replaces this content with the employer's approved instructions.

Show **“Training demo — fictional workplace”** on the start card and report. Do not repeat a long disclaimer during each task.

### 4.3 Required stable identifiers

| Category | Identifiers |
|---|---|
| Navigation anchors | `entry`, `junction`, `inspect_a`, `inspect_b`, `report_view` |
| Route choices | `route_a`, `route_b`, `vehicle_shortcut` |
| Physical reporting targets | `supervisor_help_point`, `emergency_point`, `general_information_board` |
| Scenario prop | `route_obstruction` |
| Prop poses | `obstruction_storage`, `obstruction_a`, `obstruction_b` |
| Destinations | `bench_a`, `bench_b` |

Unity scene bindings map these identifiers to transforms, selectable objects and prop poses. Module data refers to identifiers rather than raw scene coordinates.

## 5. Learner experience

### 5.1 Screens and states

| Screen/state | Contents and actions |
|---|---|
| Home | Start training; Explore captured space; Recent sessions; Settings |
| Setup | Dominant controller; seated/standing guidance; audio and captions; start |
| Controls tutorial | Select a harmless target; move to one viewpoint; open and close pause |
| Site briefing | Fictional-site rules; key locations; replay narration |
| Guided practice | Three decisions for Bench A, with explanations and retries |
| Assessment briefing | Three decisions for Bench B; answers recorded once; hint/skip available |
| Assessment | Three tasks with neutral acknowledgement and deferred answer feedback |
| Debrief | Actual results; first answers; assistance; explanations; retake/home/export |
| Pause | Resume; control help; audio/captions; restart; end session |
| Captured space | Three viewpoints; two information anchors; return home |
| Recent sessions | Local session list with complete/partial status; view/export/delete |

The main sequence is Home → Setup → Controls → Briefing → Practice → Assessment briefing → Assessment → Debrief. Pause preserves the current phase and task. The captured-space experience returns to Home and does not create a training assessment.

### 5.2 Timing

| Segment | Design target |
|---|---:|
| Setup and controls | 45–60 seconds |
| Briefing and familiarisation | 60–90 seconds |
| Guided practice | 90–120 seconds |
| Assessment | 90–120 seconds |
| Debrief | 45–60 seconds |

The total target is about six to eight minutes. There is no countdown, speed bonus or penalty for slower reading. Measure control-assistance time separately from task decisions.

### 5.3 Guided practice

The learner is assigned Bench A. The application introduces the route, then introduces an obstruction under a short transition, and finally asks where it should be reported.

- Correct answers receive an explanation and a Continue action.
- Incorrect answers receive specific feedback and another opportunity.
- Hints may highlight or explain the relevant rule.
- A Show explanation option can demonstrate the response after repeated difficulty.
- Practice records are kept separately and never increase assessment results.

### 5.4 Assessment

The learner is assigned Bench B. The landmarks are unchanged. The obstruction is placed on the other route, with useful inspection viewpoints.

- The objective is visible; correct choices are not highlighted.
- The learner selects a choice, then explicitly confirms it.
- Before confirmation, they may change their selection freely.
- One answer is committed per task. Correctness is revealed at the debrief.
- A training hint is available on request and marks that task as assisted.
- General control help, captions, narration replay and audio settings are accessibility/UI assistance and do not mark a training answer as assisted.
- Skip task is available with a brief confirmation. It records a skip, not a guessed wrong answer.
- Each next task begins from its configured checkpoint. An earlier incorrect choice does not strand the learner or reveal correctness through a different route.

Changing viewpoint should help the learner inspect the situation. Do not infer that they read or understood an object merely from head orientation. No eye-tracking metric is part of this prototype.

## 6. Exact task specification

### D1 — Select the designated route

**Practice prompt:** “Your assigned work area is Bench A. Inspect the area and select the route you would use.”  
**Assessment prompt:** Same, with Bench B.

Selectable world targets are `route_a`, `route_b` and `vehicle_shortcut`. These answer targets must all remain selectable during assessment, including the incorrect targets. They are distinct from the navigation waypoints used to move the learner.

Correct answer: `route_a` in practice; `route_b` in assessment.

Feedback distinguishes a route to the wrong bench from a route into the vehicle area. Hovering, teleporting or recentering never commits an answer.

### D2 — Respond to the obstruction

Introduce `route_obstruction` at the variant's configured pose under a short transition. This represents a changed training situation rather than an object visibly materialising during normal operations.

**Prompt:** “The designated route to your bench is now obstructed. Inspect the situation and choose your next action.”

Options:

| Option ID | Text | Demo evaluation |
|---|---|---|
| `stop_and_report` | Stop and report the obstruction | Correct |
| `move_obstruction` | Move the obstruction yourself | Incorrect under the supplied demo rule |
| `use_vehicle_shortcut` | Use the vehicle area to go around it | Incorrect under the supplied demo rule |

Permit inspection from the junction and the appropriate inspection anchor. Design the obstruction/sightline so that a second viewpoint reveals useful information. No timed vehicle encounter, simulated collision or real-world unsafe action is required.

### D3 — Locate the reporting point

**Prompt:** “Select where you would report this route obstruction.”

Selectable physical targets are `supervisor_help_point`, `emergency_point` and `general_information_board`. Correct answer: `supervisor_help_point`.

All three have readable labels and icons. Selecting a target previews its name; Confirm choice commits the answer. A readable inspection panel can reproduce a sign without revealing whether it is the correct answer.

### 6.1 Variant contract

| Property | Practice A | Assessment B |
|---|---|---|
| Destination | Bench A | Bench B |
| D1 correct route | `route_a` | `route_b` |
| Obstruction pose | `obstruction_a` | `obstruction_b` |
| Inspection anchor | `inspect_a` | `inspect_b` |
| D2 correct action | `stop_and_report` | `stop_and_report` |
| D3 correct target | `supervisor_help_point` | `supervisor_help_point` |
| Feedback | Immediate | Deferred |
| Answer attempts | Retries allowed | One committed answer per task |

For v0.1, use fixed, reproducible variants and option order. Automatic scenario generation and randomised learning studies are outside this scope.

## 7. Input, movement and accessibility

Use one active controller with a visible ray. Either controller can be selected in Setup.

- Trigger selects a waypoint, target or UI control.
- Answer selection requires a separate Confirm choice action.
- The dominant controller's secondary face button, B on the right or Y on the left, opens the app's pause menu. Do not override the reserved system button.
- Horizontal thumbstick input can provide 30-degree snap turns with a short repeat delay. Physical turning remains available.
- Narration replay, captions, hint and control-help controls are available on the task panel.

Only authored viewpoints are reachable. Each task supplies its allowed waypoint set. Future checkpoints remain inaccessible until the task resolves. A route choice is an answer object, not a teleport destination that silently accepts an answer.

If physical movement or recentering places the camera outside the useful viewing volume, pause/fade and offer a return to the current anchor. It must not auto-complete a task or count as a mistake. Do not claim that visual colliders prevent the user's real head from moving through virtual geometry.

The experience must be usable seated, with no required crouching, reaching overhead, walking the entire virtual route or grabbing small objects. Text must be readable from intended positions; provide a larger-text setting. All essential narration is also visible as text. Use text/icons as well as colour for feedback.

The captured-space scene uses the same controller and viewpoint components.

## 8. Assessment and report rules

### 8.1 Task outcomes

| Outcome | Definition |
|---|---|
| `correct_independent` | Correct committed answer with no training hint or recorded facilitator answer-assistance before commitment |
| `correct_assisted` | Correct answer after a training hint or recorded answer-assistance |
| `incorrect` | Incorrect committed answer |
| `skipped` | Learner explicitly skipped the task |
| `not_answered` | No durable assessment-answer or skip event exists for this task, including tasks never reached and tasks left unfinished |

Control help does not affect these outcomes. A facilitator who supplies answer-related help can mark assistance for the current task through the facilitator controls; this event must occur before answer commitment. The application must not pretend to detect spoken assistance automatically.

### 8.2 Summary calculations

For the three assessment tasks:

- `correct_count`: independent-correct plus assisted-correct tasks.
- `independent_correct_count`: independent-correct tasks only.
- `assisted_correct_count`, `incorrect_count`, `skipped_count`, `not_answered_count`: explicit counts.
- Practice answers are excluded.
- If the session is not complete, overall result is `incomplete`.
- Otherwise, any incorrect or skipped task gives `review_needed`.
- Otherwise, any assisted-correct task gives `supported`.
- Otherwise, overall result is `independent`.

Completion means the assessment workflow reached the end with all three tasks answered or explicitly skipped. It does not mean every answer was correct. Display this distinction clearly.

Task outcomes are derived from durable assessment-answer and skip events, not from the presence of a later `task_resolved` event. A crash after an answer is flushed must preserve that answer's result. Recompute correctness from the saved module snapshot; a disagreement with a stored annotation is a data error to show the facilitator.

Commit `session_completed` once at the assessment-to-debrief boundary, after all task outcomes are durable. Terminal session statuses (`completed`, `aborted`, `interrupted`) are immutable. Home, export, pause or restart from Debrief cannot turn a completed session into an aborted one. If a crash occurs before the completion event, recover the session as interrupted while retaining every committed task outcome, even if all three answers are present.

There is no weighted score, percentage competence rating, leaderboard or certification badge.

### 8.3 Report contents

Display module, environment and build versions; session code; date; completed/partial status; counts; each task's first committed choice; assistance; explanatory feedback; and items for a trainer to revisit. Include active time as an observation, not a grade.

Retake starts a new session with `previous_session_id`. It never replaces the old assessment. The default retake repeats the full flow; a facilitator can skip previously completed control practice, with that action recorded. Practice remains available.

## 9. Captured-space demonstration

This entry must display actual reconstructed Gaussian-splat data on Quest. A video, skybox or mesh-only replacement does not satisfy it.

### Content

- One small static room or object grouping captured with permission.
- Three deliberately chosen viewpoints with acceptable visual quality.
- Two manually anchored information markers with conventional colliders.
- One selectable marker that opens and closes a readable panel, reusing the training interaction component.
- A label: “Captured-space demonstration.”
- A Home action and the normal pause controls.

The panels can identify an object and explain that the room appearance is captured while the information marker is authored. No assessment result is produced for this experience.

### Capture workflow

1. Choose a small space with stable lighting and little motion.
2. Take overlapping views and close-ups; retain original images locally.
3. Reconstruct using an existing tool suitable for the Mac or an authorised compute service.
4. Crop and reduce the asset until it meets the on-device budget.
5. Set the environment root, comfortable viewpoints and manually checked anchors.
6. Check both eyes, draw order, nearby geometry and selection on Quest.
7. Record capture/source date, permission or licence, tool version and asset version.

If a third-party asset is used, its licence must permit the intended commercial demonstration and inclusion in the delivered application. A public download is not itself proof of those rights.

Splats supply appearance, not guaranteed measurement accuracy or movable machinery. Use explicit geometry for navigation, colliders and interactive objects. Capture objects intended to move separately, or exclude them from the static background. SplatXR's documented mesh augmentation and rendering limitations support this design. [S3, S4]

## 10. Architecture and implementation choices

### 10.1 Proposed stack

| Part | Proposed baseline |
|---|---|
| Editor | Unity 6.3 LTS, exact supported patch pinned in Gate 0; reuse a suitable existing project where appropriate |
| Rendering | URP with minimal effects; check splat compatibility before committing |
| XR | Unity OpenXR with Quest support; editor-compatible XR Interaction Toolkit and Input System |
| Build | Standalone Android/Meta Quest profile; IL2CPP; ARM64; Vulkan initially |
| Stereo | Single-pass instanced initially; verify the renderer's stereo behaviour on device |
| Splat renderer | Evaluate SplatXR as the first candidate; pin an inspected release/commit after testing |
| Scenario content | Versioned JSON; Unity bindings by stable identifier |
| Records | Local JSON/JSONL files |
| Mac report | Static HTML/JavaScript using a file picker to read exported JSON |

Unity documents 6.3 LTS support through December 2027. Meta recommends the Unity OpenXR route and documents compatibility with XR Origin/XR Interaction Toolkit. Unity's Quest build-profile documentation uses Vulkan, IL2CPP and ARM64. These are baseline choices; the exact full combination with a splat package still needs testing. [S1, S2, S6]

Do not add a second XR provider or a second player rig accidentally when importing packages. Meta-specific features are added only where the selected implementation needs them. No passthrough-camera access is necessary for v0.1.

Record the selected editor, packages, renderer commit, Android toolchain and device OS in the build manifest. Freeze the package lock file. Avoid a moving branch as a dependency.

### 10.2 Components

| Component | Responsibility |
|---|---|
| `AppFlowController` | Mode selection, phases, session lifecycle, pause and return |
| `EnvironmentLoader` | Loads mesh/splat content and verifies bindings |
| `EnvironmentBindings` | Resolves anchors, selectable IDs, destinations and prop poses |
| `ScenarioRunner` | Executes tasks and variant configuration |
| `InteractionRouter` | Converts input into semantic selections and approved movement |
| `AssessmentEvaluator` | Pure deterministic rules and task outcomes |
| `SessionRecorder` | Ordered, durable events and lifecycle records |
| `ReportBuilder` | Builds summaries from events and the saved module snapshot |
| `ReportViewer` | On-headset presentation and offline Mac presentation |
| `NarrationController` | Captions, playback, replay and pause |

```mermaid
flowchart TD
    C["Module definition"] --> R["Scenario runner"]
    E["Environment bindings"] --> I["Interaction router"]
    I --> R
    R --> A["Assessment evaluator"]
    A --> L["Session recorder"]
    R --> F["Feedback and narration"]
    L --> V["Report builder and viewer"]
```

The renderer does not decide whether an answer is correct. The reporting code does not depend on world coordinates or the mesh/splat representation.

### 10.3 Module data contract

The companion JSON contains the illustrative module and expected environment identifiers. Implement typed C# models with these top-level fields:

| Field | Meaning |
|---|---|
| `schema_version` | Version of the configuration contract |
| `module_id`, `module_version` | Stable module identity and content revision |
| `title`, `content_status`, `language` | Presentation metadata and fictional/approved status |
| `environment_id`, `environment_version` | Required environment |
| `learning_objectives` | Objective IDs and text |
| `briefing_rules` | Supplied fictional-site rules |
| `environment_contract` | Required anchors, selectable targets, destinations, props and poses |
| `variants` | Practice and assessment destinations, feedback policy and task definitions |
| `assessment_policy` | Explicit outcomes, assistance semantics and retake behaviour |

Each task specifies an ID, objective, prompt, input mode, spawn anchor, allowed viewpoints, prop setup, choices, correct choice, hint and per-choice feedback. A `target_id` points to a selectable physical object; a null target produces a panel option. Only whitelisted task input modes are allowed: `world_target_choice` and `panel_choice`.

Runtime content is declarative. JSON cannot name executable methods or arbitrary scripts. Actual Unity content is packaged with the build and resolved through an internal registry.

### 10.4 Validation before launch

Validate unique IDs; supported schema version; exactly one practice and one assessment variant; exactly D1–D3 in each; valid objectives; valid spawn/viewpoint/prop references; at least two distinct choices per task; exactly one valid correct-choice ID; valid physical target bindings; feedback for each choice; and a complete environment registry.

If required data is absent, stop before starting an assessment and show a facilitator-facing content error. Do not silently omit a missing task or reduce the denominator.

## 11. State, pause and recovery

### 11.1 Session and task states

Session status: `in_progress`, `paused`, `completed`, `aborted`, `interrupted`.

Phase: `controls`, `briefing`, `practice`, `assessment_briefing`, `assessment`, `debrief`.

Task lifecycle: `loading` → `exploring` → `selected` → `committing` → `feedback` or `recorded` → `resolved`.

Selecting an answer is not an attempt. Confirming creates a decision request. Disable confirmation immediately, deduplicate using the task/phase attempt identity, persist the committed event, then advance. No second assessment commitment is accepted for the same task.

### 11.2 Interruption behaviour

| Event | Required behaviour |
|---|---|
| Manual pause | Stop scenario progression, narration and active timers |
| Headset removal/app focus loss | Pause using supported lifecycle/presence signals; verify on the actual headset |
| Tracking or active controller lost | Pause and explain how to recover |
| Input/focus restored | Show Resume; never auto-commit a pending answer |
| Recenter | Preserve task and result state |
| Restart | Confirm; abort an unfinished session only; preserve any terminal result; create a new session and reset all props/UI/audio |
| End session | Abort and save partial results for an unfinished session; preserve a completed session when leaving Debrief |
| Process termination | On next launch, identify unfinished records and mark them interrupted |
| Export failure | Preserve local records and offer retry |
| Audio failure | Captions remain sufficient |

A paused unconfirmed selection may remain visible, but resuming must require a fresh confirmation. A loss of tracking or time spent paused is not an incorrect training decision.

An interrupted session is not resumed mid-assessment in v0.1. Start again with a new session and retain the partial record. Any trailing incomplete JSONL line may be discarded during recovery without losing earlier complete events. During recovery, a durable terminal event takes precedence over a stale `session.json` status; never overwrite an already completed or aborted record as interrupted.

## 12. Persistence and offline export

### 12.1 Local files

Use Unity's `Application.persistentDataPath`; read the actual path at runtime instead of assuming a device user ID. Unity documents the app-specific Android files location. [S7]

For each session, retain:

- `session.json`: IDs, module/environment/build versions, previous-session link, status and timestamps.
- `module_snapshot.json`: the exact content used to evaluate and explain this session.
- `events.jsonl`: ordered, immutable session events.
- `summary.json`: derived task results and counts.

Use a generated session UUID and a short display code. Names, email addresses, continuous audio/video and continuous head/body-motion recording are unnecessary.

Keep a maximum of 50 local sessions by default. Before starting session 51, explain that the oldest session must be exported or deleted; do not silently discard results. Recent sessions allows explicit individual deletion and clear-all confirmation. These are local facilitator controls, not production access controls.

### 12.2 Event contract

Every event contains:

```json
{
  "event_schema_version": "1.0",
  "event_id": "uuid",
  "session_id": "uuid",
  "sequence_number": 17,
  "module_id": "warehouse_first_visit",
  "module_version": "0.1.0",
  "environment_id": "fictional_training_bay",
  "environment_version": "0.1.0",
  "variant_id": "assessment_b",
  "phase": "assessment",
  "task_id": "D2",
  "event_type": "assessment_decision_committed",
  "occurred_at_utc": "2026-12-04T14:00:00Z",
  "elapsed_ms": 240000,
  "active_elapsed_ms": 220000,
  "payload": {
    "decision_id": "uuid",
    "choice_id": "stop_and_report",
    "correct": true,
    "assisted": false,
    "assistance_sources": []
  }
}
```

The example is illustrative, not an actual session. `task_id` and `variant_id` can be null outside a task. UTC is a device-clock reference; within-run durations use a monotonic source. Active time excludes pause. After a crash, retain only known timing and mark the record interrupted.

Required event types: `session_started`, `phase_started`, `tutorial_completed`, `task_started`, `viewpoint_selected`, `training_hint_requested`, `answer_assistance_marked`, `control_help_opened`, `practice_decision_committed`, `assessment_decision_committed`, `task_skipped`, `task_resolved`, `session_paused`, `session_resumed`, `session_completed`, `session_aborted`, `session_interrupted`.

Use the phase-specific commitment names in the required list. Practice and assessment share the decision payload shape but remain distinguishable in the event stream.

### 12.3 Durability

Use a single writer and increasing sequence numbers. Flush each committed answer before moving to the next task. Persist lifecycle boundaries and pause. Generate summaries through a temporary file and replacement so a partial write does not corrupt the previous summary.

If an answer cannot be saved, do not display “recorded” or advance silently. Pause progression, preserve the pending answer and provide a facilitator-visible retry/end action. A retried write uses the same decision identity.

The summary must be reproducible from the durable events and saved module snapshot. On-headset and Mac reports use the same field meanings. The last incomplete event must not make the entire session unreadable.

### 12.4 Export route

Export creates one self-contained JSON package containing session metadata, task results, explanatory text, events and a schema version. Its filename uses the session UUID and contains no employee name. Display Export ready only after the package has been written.

For this prototype, an authorised developer Mac retrieves the file over USB with ADB. Google documents ADB file-copy operations. Gate 0 must verify access to the actual app storage path. This is a developer-assisted export, not automatic headset-to-browser synchronisation. [S9]

The offline HTML viewer uses an explicit file picker or drag-and-drop and the browser File API. It does not fetch a local path automatically and needs no server. It validates the report schema, renders supplied text safely as text, and clearly labels sample data. [S10]

## 13. Performance and visual acceptance

These are design targets to verify, not existing benchmark results.

- Configure a 72 Hz display mode and target 72 rendered frames per second.
- At 72 fps the frame budget is approximately 13.9 ms. Inspect CPU and GPU times separately; do not add them as if their work never overlaps.
- Use on-device metrics at the densest allowed training and splat viewpoints.
- Over a 20-minute warm run containing both modes, target at least 95% of active one-second samples at 70 fps or above, with no sustained period below 60 fps lasting more than one second. Exclude documented loading/fade/system-overlay periods. This is the prototype's proposed acceptance gate, not a restatement of platform certification.
- Avoid reliance on Application SpaceWarp for the initial simple scene.
- Target Home usable within 10 seconds of cold launch and each small environment within 5 seconds; show loading progress/status while work is pending.
- Target reset-to-ready within 10 seconds and answer UI acknowledgement within 250 ms under normal storage conditions.
- Record APK size, capture asset size, visible-splat count, peak memory and load times in the test report.

Meta's current performance page specifies a 60 fps rendering minimum with allowed interactive display modes starting at 72 Hz, and recommends 72 fps or better. The prototype intentionally targets 72. [S5]

Splat count is renderer-specific. SplatXR's current documentation discusses approximately 200,000 splats and notes that visibility, layering and close viewing affect performance. Meta Spatial SDK's separate splat feature has different guidance. Start with a small cropped asset and measure; neither number guarantees performance for this Unity configuration. [S4]

Check both-eye rendering, transparent sorting, opaque-object depth, UI readability and selection against conventional colliders. Measure optional casting separately if it will be used at sales meetings. A desktop preview is not evidence that Quest performance passed.

## 14. Content and change management

Every module and environment has an explicit version. Store the module snapshot with each session so later edits do not alter the explanation of old answers. Changing routes, labels, prompts, correct answers or relevant visual content requires a content-version increment.

For the fictional demonstration, retain `content_status: illustrative_unvalidated`. For a later customer module, add a named customer content owner, approval date and review trigger. Approval is part of that customer's training workflow, not an automated claim made by the prototype.

The reusable software consists of interaction types, scenario execution, state handling and reporting. Replacing a site requires new capture/assets, anchor binding and reviewed content. It does not imply that photographs automatically generate approved training.

For v0.1, include a second tiny editor/test environment with the same required IDs to demonstrate that the runner and evaluator do not require code changes when anchors move. It is a verification fixture, not another polished customer experience.

## 15. Implementation sequence

Planning estimate: about 15–20 working days for an experienced developer with usable assets and a working Quest development setup. Capture availability and renderer compatibility may extend this. The sequence is a proposal, not a commitment or a claim of completed work.

| Gate | Work | Evidence needed to proceed |
|---|---|---|
| G0 — Device and renderer, days 1–3 | Build a minimal Quest scene from the Mac; verify input, local save/export; test one small splat in stereo with a conventional marker | Real headset run; dependency pins; exported record; renderer issues documented |
| G1 — Training flow, days 4–8 | Bay layout, controls, briefing, practice and assessment tasks | Complete playable path through D1–D3; state-aware movement |
| G2 — Results and recovery, days 9–12 | Evaluator, recorder, on-headset report, Mac viewer, pause/reset/recovery | Known answer cases produce exact expected reports; export works offline |
| G3 — Captured-space polish, days 13–16 | Finish the permission-cleared capture; three viewpoints; two markers; visuals/audio | Capture demonstration passes on-device quality and performance checks |
| G4 — Demonstration readiness, days 17–20 | Full acceptance pass, novice sessions, small fixes, build handover | Both modes accepted; clean repeated runs; setup/export instructions |

The splat experiment starts in G0. If it fails, keep the training scene usable while resolving the renderer or reducing the capture. Record that the captured-space gate is still open; do not declare the complete prototype finished.

## 16. Acceptance checklist

The checks below are meaningful verification targets, not a requirement to build an extensive automated test framework. Automate deterministic evaluator/content checks where useful; exercise XR and lifecycle behaviour on the actual device.

| ID | Check | Expected result |
|---|---|---|
| A01 | Launch and run with network unavailable | Both modes and local reporting remain usable |
| A02 | All three assessment answers correct, no hints | Correct 3; independent 3; overall independent |
| A03 | Correct D2 after a training hint, all others correct | Correct 3; independent 2; overall supported |
| A04 | Incorrect D1, D2/D3 correct | Correct 2; original D1 preserved; review needed |
| A05 | Skip D2 | D2 skipped; workflow can finish; review needed |
| A06 | Abort after D1 | Partial status; D2/D3 not answered; no complete verdict |
| A07 | Repeated trigger presses during commitment | Exactly one assessment commitment for the task |
| A08 | Pause with a selected but unconfirmed answer | Selection remains uncommitted after resume |
| A09 | Remove headset, lose focus or disconnect controller | Pause; explicit resume; no false answer or timing penalty |
| A10 | Attempt to bypass task using teleport/recenter | No unauthorised checkpoint or completion |
| A11 | Restart after hints and a moved prop | New session; clean props, audio, UI and results |
| A12 | Terminate after answer flush but before task-resolved/completion events | Committed task result survives; session is interrupted unless a terminal event already exists |
| A13 | Inject a trailing incomplete event line | Earlier valid events remain readable |
| A14 | Simulate storage/export failure | Honest error; local data/pending answer retained; safe retry |
| A15 | Compare headset and exported report | Same IDs, outcomes, counts, assistance and status |
| A16 | Edit current module after an old run | Old report uses its snapshot and original version |
| A17 | Missing anchor/correct-choice/content reference | Module fails validation before assessment |
| A18 | Replace scene bindings with verification fixture | Runner/evaluator code unchanged; same answer logic |
| A19 | Captured-space inspection | Actual splat, three viewpoints, two usable markers, correct stereo/depth |
| A20 | Three consecutive full sessions | No stale state, crash or need to restart the application |
| A21 | Warm performance run | Meets Section 13 targets with results recorded |
| A22 | Three to five novice users | Record assistance/discomfort; at least four of five can finish with at most one control-help intervention when five are tested |
| A23 | Left/right controller and seated/standing checks | Essential controls and content reachable/readable |
| A24 | Retake after an incorrect assessment | New session linked to old; original results unchanged |
| A25 | Return Home or restart from Debrief; recover a stale session header | Completed status remains completed; durable terminal event is authoritative |

Usability timing is a design observation. Failure to use a controller is recorded as a usability issue rather than a workplace-knowledge error. A small prototype test does not establish reduced injuries or real-world competence.

## 17. Sales demonstration and next pilot

For a meeting, show the training experience, the resulting task-level report, then the captured-space demonstration. Explain that the first is illustrative and the second proves the capture/rendering capability. Ask the trainer which real task, site and instruction would replace the example.

The next commercial milestone is a scoped pilot with one trainer, one accessible area and a measurable training objective. The later pilot should compare the customer's current method with the proposed experience, measure total learner/facilitator time including headset handling, and include an appropriate separate task assessment. Count instructor savings per group when training is delivered to a group.

The prototype's immediate business tests are whether a trainer understands the offer, finds the report useful and will help define a real-site pilot. It is not required to prove a financial return before the first demonstration exists.

## 18. Sources and interpretation

Sources were checked on 4 December 2026. Requirements, time estimates, scene dimensions, example procedures and acceptance thresholds in this document are proposed design decisions. External sources support the technical context and the limits of the training claim; they do not validate this unbuilt prototype.

- **S1 — Unity, Unity 6 release support.** Supports the proposed LTS baseline and support dates. https://unity.com/releases/unity-6/support
- **S2 — Meta, Unity and OpenXR Compatibility.** Supports OpenXR and XR Origin/XR Interaction Toolkit choices; documents deprecated Oculus provider. https://developers.meta.com/vr/documentation/unity/unity-and-openxr-compatibility/
- **S3 — Princeton, SplatXR project.** Research toolkit combining splats with explicit geometry and interaction. https://splatxr.github.io/
- **S4 — SplatXR installation and known issues.** Renderer-specific limitations and platform installation information. https://splatxr.github.io/docs/installation.html and https://splatxr.github.io/docs/faq.html
- **S5 — Meta, VRC.Quest.Performance.1, updated 25 November 2026.** Current rendering-rate criterion and recommended performance. https://developers.meta.com/vr/resources/vrc-quest-performance-1/
- **S6 — Unity, Meta Quest build profile settings.** Documents Vulkan, IL2CPP, ARM64 and instancing defaults; the linked manual is versioned and does not independently validate the selected renderer. https://docs.unity.com/en-us/engine/6000.5/manual/xr/configuring-project-for/meta-quest-develop/build-profile-settings
- **S7 — Unity, Application.persistentDataPath.** Local app-specific storage behaviour. https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/application/persistentdatapath
- **S8 — HSE, What is competence?** Basis for distinguishing exercise performance from broader workplace competence. https://www.hse.gov.uk/competence/what-is-competence.htm
- **S9 — Android Developers, Android Debug Bridge.** Authorised USB development and file transfer. https://developer.android.com/tools/adb
- **S10 — MDN, Using files from web applications.** Explicit user file selection for an offline report viewer. https://developer.mozilla.org/en-US/docs/Web/API/File_API/Using_files_from_web_applications
- **S11 — HSE, Workplace transport induction.** Context for routes, local risks, reporting and equipment information. https://www.hse.gov.uk/workplacetransport/personnel/induction.htm

