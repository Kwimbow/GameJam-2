# PERSON2_SETUP_GUIDE.md — Unity Setup & Integration Guide

This guide documents how to wire Person 2's gameplay, camera, and anomaly scripts (`Assets/Scripts/`) in Unity `6000.6.0f1` without duplicating other team members' responsibilities.

> **Important Scene State Note:**  
> Currently, `Assets/Scenes/SampleScene.unity` contains **Goks hallway** and **Goks classroom** (plus their hallucination rooms), `Assets/Scenes/LS_Hall.unity` contains **LS hall** (plus its hallucination room), and `Assets/Scenes/UI Test.unity` contains Person 3's **Canvas**. Only `SampleScene.unity` is enabled in Build Settings.  
> Complete the scene merge (bringing **LS hall** and the **UI Canvas** into `SampleScene.unity`, or loading them via your agreed scene setup) before assigning cross-room references in `SampleScene.unity`.

---

## 1. Suggested `GameSystems` Hierarchy (Manual Creation Required)

Create a new root empty GameObject in `SampleScene.unity` named `GameSystems` with the following child objects:

```text
SampleScene
├── GameplayCamera            (Single active Camera + AudioListener)
├── GameSystems               (Empty root)
│   ├── GameManager           (GameManager)
│   ├── TimeManager           (TimeManager)
│   ├── AnomalyManager        (AnomalyManager)
│   ├── SecurityCameraRig     (SecurityCameraRig)
│   └── JumpscareController   (JumpscareController + Jumpscare AudioSource)
│       └── JumpscareVisualRoot (Optional visual rig, disabled at start)
├── LS hall                   (Existing room root from LS_Hall.unity once merged)
├── LS hall hallucination       (Existing hallucination root from LS_Hall.unity once merged)
├── Goks hallway              (Existing room root in SampleScene.unity)
├── Goks hallway hallucination(Existing hallucination root in SampleScene.unity)
├── Goks classroom            (Existing room root in SampleScene.unity)
└── Goks classroom hallucination (Existing hallucination root in SampleScene.unity)
```

---

## 2–3. New Empty GameObjects & Attached Person 2 Scripts

| Object to Create | Parent | Script(s) to Attach | Notes |
|---|---|---|---|
| `GameSystems` | Scene root | *(none)* | Organizational container |
| `GameManager` | `GameSystems` | `GameManager` (`GameJam.Core`) | Evaluates shift end & overload |
| `TimeManager` | `GameSystems` | `TimeManager` (`GameJam.Core`) | 270s (12:00 AM–6:00 AM) unscaled timer |
| `AnomalyManager` | `GameSystems` | `AnomalyManager` (`GameJam.Anomalies`) | Spawning, threat level, report validation |
| `SecurityCameraRig` | `GameSystems` | `SecurityCameraRig` (`GameJam.CameraSystem`) | Moves single active `Camera` between anchors |
| `JumpscareController` | `GameSystems` | `JumpscareController` (`GameJam.Core`) + `AudioSource` | Plays scream SFX + optional visual rig |
| `GameplayCamera` | Scene root (or `GameSystems`) | `Camera` + `AudioListener` | Single active gameplay camera (see Section 11) |

---

## 4. Existing Room Roots That Need `RoomController`

Attach `RoomController` (`GameJam.CameraSystem`) to each of the **3 physical room roots** (NOT to the hallucination rooms—those supply the `Hallucination Camera Anchor` references):

1. **`LS hall`** *(currently in `Assets/Scenes/LS_Hall.unity`; merge into `SampleScene.unity` first)*
   - `Room Id`: `ls_hall`
   - `Display Name`: `LS Hall` (or `La Salle Corridor`)
2. **`Goks hallway`** *(existing in `Assets/Scenes/SampleScene.unity`)*
   - `Room Id`: `goks_hallway`
   - `Display Name`: `Gokongwei Hall` (or `Gokongwei Corridor`)
3. **`Goks classroom`** *(existing in `Assets/Scenes/SampleScene.unity`)*
   - `Room Id`: `goks_classroom`
   - `Display Name`: `Gokongwei G207` (or `Gokongwei Classroom`)

---

## 5. Active Anomaly-Hook GameObjects Required

> **Critical Rule:** Never attach `EntityAnomaly` or `MimicAnomaly` directly to an inactive (`active=0`) GameObject. If the host GameObject is inactive, `AnomalyManager` will not spawn it and Unity will not run `Awake()` on it.

Inside each room's existing **`Anomalies`** container (`LS hall/Anomalies`, `Goks hallway/Anomalies`, `Goks classroom/Anomalies`), keep the container **active** (`active=1`) and create **active empty child GameObjects** as anomaly hooks:

| Room (`Anomalies/` parent) | Active Hook GameObjects to Create | Script to Attach |
|---|---|---|
| `LS hall/Anomalies` | `Hook_Audio`, `Hook_Entity`, `Hook_Displacement`, `Hook_Mimic_Pipe`, `Hook_Mimic_Extinguisher`, `Hook_Mimic_PhotoFrame`, `Hook_Electronic`, `Hook_Hallucination` | Corresponding `AnomalyBase` subclass |
| `Goks hallway/Anomalies` | `Hook_Audio`, `Hook_Entity`, `Hook_Displacement`, `Hook_Mimic_FESign`, `Hook_Mimic_TrashCan`, `Hook_Mimic_FrontDoor`, `Hook_Electronic`, `Hook_Hallucination` | Corresponding `AnomalyBase` subclass |
| `Goks classroom/Anomalies` | `Hook_Audio`, `Hook_Entity`, `Hook_Displacement`, `Hook_Mimic_Chair`, `Hook_Mimic_Monitor`, `Hook_Mimic_Projector`, `Hook_Electronic`, `Hook_Hallucination` | Corresponding `AnomalyBase` subclass |

*(Note: You can create multiple displacement/electronic hooks per room if desired—just add each `AnomalyBase` to its room's `Room Anomalies` list.)*

---

## 6. Existing Inactive Entity & Mimic Targets to Assign

All of these already exist in the scenes with `active=0`. Leave them disabled in the scene and assign them to the active hook scripts above:

### Entity Targets (`EntityAnomaly.entityVisualObject`)
- **LS Hall (`LS_Hall.unity`):** `LS hall/Anomalies/Karl Omandac` (`Assets/Prefabs/entity prefab variant/Base Mesh  skin3 Variant.prefab`)
- **Goks Hallway (`SampleScene.unity`):** `Goks hallway/Anomalies/entity anomaly` (`Base Mesh  skin3 Variant.prefab`)
- **Goks Classroom (`SampleScene.unity`):** `Goks classroom/Anomalies/Entity` (`Base Mesh  skin3 Variant.prefab`)

### Mimic Targets (`MimicAnomaly.mimicDuplicateObject`)
- **LS Hall (`LS_Hall.unity`):**
  - `LS hall/Anomalies/Mimic Pipe`
  - `LS hall/Anomalies/Mimic Fire Extinguisher`
  - `LS hall/Anomalies/Mimic Photo Frame`
- **Goks Hallway (`SampleScene.unity`):**
  - `Goks hallway/Anomalies/fire extinguisher sign mimic`
  - `Goks hallway/Anomalies/trash can mimic`
  - `Goks hallway/Anomalies/frontdoor mimic`
- **Goks Classroom (`SampleScene.unity`):**
  - `Goks classroom/Anomalies/Chair Mimic`
  - `Goks classroom/Anomalies/Monitor Mimic`
  - `Goks classroom/Anomalies/Projector Mimic`

---

## 7. Alternate `Transform` Targets to Create for `DisplacementAnomaly`

Zero displacement target transforms currently exist in the scenes. For each `DisplacementAnomaly` hook:

1. Pick an existing visible prop in the room (`Target Transform`):
   - **LS Hall:** e.g., one `PhotoFrame` or `Fire Extinguisher`.
   - **Goks Hallway:** e.g., a `waste bin_004` under `trashbins` or `left fe` / `'right fe '`.
   - **Goks Classroom:** e.g., `Teacher's table/Bege Dining Chair`, `Projector`, `Fan`, or `Right room chairs` / `Leftroom chairs`.
2. Create an **empty GameObject** inside the room (e.g., `LS hall/Anomalies/Alt_PhotoFrame`).
3. Position and rotate that empty GameObject to the desired unnatural anomaly pose.
4. On `DisplacementAnomaly`:
   - `Target Transform`: the existing scene prop.
   - `Alternate Transform`: the new empty target Transform.
   - `Move Duration Seconds`: `0` for instant snap (or e.g. `0.5` for smooth slide).
   - `Use Local Space`: leave unchecked (`false`) unless `Target Transform` and `Alternate Transform` share the exact same parent.

---

## 8. `AudioSource`s and Audio Clips to Assign

Zero `AudioSource` components currently exist in `SampleScene.unity` or `LS_Hall.unity`.

### Per-Room Audio (`RoomController` + `AudioAnomaly`)
1. On each of the 3 rooms (either on the room root or on `Hook_Audio`), add an **`AudioSource`** component:
   - Uncheck `Play On Awake`.
   - Set `Spatial Blend` to `0` (2D) so the security feed volume is clear regardless of camera distance—`SecurityCameraRig` automatically mutes non-viewed rooms!
2. Assign that `AudioSource` to:
   - `RoomController.roomAudioSource` (on the room root).
   - `AudioAnomaly.targetAudioSource` (on `Hook_Audio`).
3. Assign anomaly clips from `Assets/Sounds/anomaly/`:
   - `Assets/Sounds/anomaly/knocking.mp3`
   - `Assets/Sounds/anomaly/static.mp3`
   - `Assets/Sounds/anomaly/whispers.mp3`
   *(Optional additional clips: `Assets/Sounds/coreentity.mp3`, `Assets/Prefabs/entity prefab variant/Karl_Snore.mp3`)*
   - Populate `AudioAnomaly.anomalyClips` (array) for randomized selection per spawn, or `fixedClip` for a dedicated room sound.

### Jumpscare Audio (`JumpscareController`)
1. On `GameSystems/JumpscareController`, add an **`AudioSource`** (`Play On Awake = false`, `Spatial Blend = 0`).
2. Assign:
   - `Jumpscare Audio Source`: that `AudioSource`.
   - `Jumpscare Clip`: `Assets/Sounds/atmosphere/jumpscare.wav`.

---

## 9. Lights to Assign for `ElectronicAnomaly`

Assign existing scene `Light` components into each room's `ElectronicAnomaly.targetLights` list:

- **LS Hall (`LS_Hall.unity`):**
  - Active spot lights inside `CeilingLight`, `CeilingLight (1)`, `CeilingLight (2)`, `CeilingLight (3)/Spot Light (2)`.
  - *(Note: `LS hall/Lighting` containing 8 Point Lights is currently disabled in `LS_Hall.unity`; only assign active lights or confirm with Person 1 before enabling `LS hall/Lighting`.)*
- **Goks Hallway (`SampleScene.unity`):**
  - `Spot Light` children inside the `Light` prefab instances under `Goks hallway/lights`.
- **Goks Classroom (`SampleScene.unity`):**
  - `Spot Light` children inside the `Light` prefab instances under `Goks classroom/Lights`.

---

## 10. Configuring Normal & Hallucination Camera Anchors

Each `RoomController` has two `Transform` fields:
- `Normal Camera Anchor`
- `Hallucination Camera Anchor`

### Existing Anchors in `SampleScene.unity` (Ready to Assign)
- **Goks Hallway:**
  - `Normal Camera Anchor`: `Goks hallway/CameraAnchor_GoksHall`
  - `Hallucination Camera Anchor`: `Goks hallway hallucination/CameraAnchor_GoksHallHallucination`
- **Goks Classroom:**
  - `Normal Camera Anchor`: `Goks classroom/CameraAnchor_GoksClassroom`
  - `Hallucination Camera Anchor`: `Goks classroom hallucination/CameraAnchor_GoksClassroomHallucination`

### Existing Anchors in `LS_Hall.unity` (Alignment Needed!)
- `LS hall/CameraAnchor_LSHall` and `LS hall hallucination/CameraAnchor_LSHallHallucination` are currently at `localPosition (0, 0, 0)`, whereas the placed cameras `LS hall/LSHall` (`(-1.231, 0.356, -0.088)`) and `LS hall hallucination/LSHall hallucination` (`(-1.231, 0.356, -0.2641561)`) have the actual sightline offsets/rotations.
- **Manual step:** Copy the world/local position and rotation from `LSHall` onto `CameraAnchor_LSHall` (and from `LSHall hallucination` onto `CameraAnchor_LSHallHallucination`) — or assign the `LSHall` / `LSHall hallucination` Transforms after disabling their `Camera` and `AudioListener` components.

---

## 11. Configuring the Single Active Gameplay `Camera` & `AudioListener`

Both `SampleScene.unity` and `LS_Hall.unity` currently have **multiple enabled `Camera` components** inside the rooms (`Goks hallway/hallway`, `Goks classroom/room`, `Goks hallway hallucination/hallway hallucination`, `Goks classroom hallucination/room hallucination`, `LS hall/LSHall`, `LS hall hallucination/LSHall hallucination`) and **multiple `AudioListener`s** (4 disabled in `SampleScene`, 2 enabled in `LS_Hall`).

To use the single-camera architecture cleanly:
1. Create (or designate) **one** `Main Camera` (`GameplayCamera`) at the scene root with:
   - `Camera` component **enabled**, `Target Texture = None`, `Tag = MainCamera`.
   - `AudioListener` component **enabled**.
2. On **all 6 room/hallucination camera GameObjects** (`hallway`, `room`, `hallway hallucination`, `room hallucination`, `LSHall`, `LSHall hallucination`):
   - **Disable or remove** their `Camera` and `AudioListener` components so only `GameplayCamera` renders and listens.
3. If using Person 3's `Canvas` in `Screen Space - Camera` mode (`RenderMode = 1` in `UI Test.unity`), assign `GameplayCamera` to `Canvas.worldCamera` (or keep `Screen Space - Overlay` if Person 3 prefers).
4. On `SecurityCameraRig`:
   - `Gameplay Camera` = `GameplayCamera` (`Camera`)
   - `Audio Listener` = `GameplayCamera` (`AudioListener`)
   - `Rooms` = `[LS hall, Goks hallway, Goks classroom]` (order matches your UI feed cycling order).

---

## 12. Exact Inspector Reference Summary

### `GameManager`
- `Time Manager`: `GameSystems/TimeManager`
- `Anomaly Manager`: `GameSystems/AnomalyManager`
- `Jumpscare Controller`: `GameSystems/JumpscareController`
- `Security Camera Rig`: `GameSystems/SecurityCameraRig`
- `Required Anomaly Quota`: `10`
- `Start Shift On Start`: `true`

### `TimeManager`
- `Shift Duration Seconds`: `270`
- `Total Shift Hours`: `6`
- `Starting Hour Display`: `12`

### `SecurityCameraRig`
- `Gameplay Camera`: `GameplayCamera` (`Camera`)
- `Audio Listener`: `GameplayCamera` (`AudioListener`)
- `Rooms`: `[LS hall (RoomController), Goks hallway (RoomController), Goks classroom (RoomController)]`
- `Starting Room Index`: `0`

### `AnomalyManager`
- `Security Camera Rig`: `GameSystems/SecurityCameraRig`
- `Registered Anomalies`: *(Optional if `Gather Anomalies From Camera Rig Rooms` is checked, since all anomalies in each `RoomController.roomAnomalies` list are collected automatically)*
- `Gather Anomalies From Camera Rig Rooms`: `true`
- `Spawn Interval Seconds`: `18`
- `Max Concurrent Anomalies`: `4`
- `Critical Overload Warning Seconds`: `3`
- `False Report Lockout Seconds`: `5`

### `JumpscareController`
- `Jumpscare Visual Root`: *(Optional; leave `null` until Person 4 supplies a jumpscare rig, or assign a camera-front instance of `Base Mesh  skin3 Variant.prefab`)*
- `Jumpscare Animator`: *(Optional; `null` until an Animator Controller with a jumpscare clip exists)*
- `Trigger Parameter Name`: `Jumpscare`
- `Jumpscare Audio Source`: `AudioSource` on `JumpscareController`
- `Jumpscare Clip`: `Assets/Sounds/atmosphere/jumpscare.wav`
- `Jumpscare Duration Seconds`: `2`

---

## 13. Person 3 Event Subscription Contract

Person 2 scripts do **not** reference Person 3's scripts. Person 3's `MonitorUIManager`, `StaticOverlayController`, and `MaintenanceSystem` should serialize references to `GameManager`, `TimeManager`, `SecurityCameraRig`, `AnomalyManager`, and `JumpscareController` and subscribe in `OnEnable()` (unsubscribing in `OnDisable()`):

### Public Events Reference

| Source Script | Event Signature | Payload / Purpose |
|---|---|---|
| `TimeManager` | `event Action<string, string> OnClockUpdated` | `(formattedTime, period)` e.g. `("12:00", "AM")` -> update `Time/Clock` and `Time/AM` TMP texts |
| `TimeManager` | `event Action<int> OnHourChanged` | `displayHour` (`12, 1, 2, 3, 4, 5, 6`) |
| `TimeManager` | `event Action OnShiftEnded` | Fired at `6:00 AM` |
| `SecurityCameraRig` | `event Action<int, RoomController> OnCameraChanged` | `(roomIndex, room)` -> update `CameraName/Name` via `room.DisplayName` |
| `AnomalyManager` | `event Action<AnomalyBase, bool> OnAnomalySpawned` | `(anomaly, isViewedRoom)` -> `true`: play heavy spawn static (`1.5s`), `false`: play subtle glitch (`0.25–0.3s`) |
| `AnomalyManager` | `event Action<AnomalyBase> OnAnomalyResolved` | Fired when an anomaly is resolved |
| `AnomalyManager` | `event Action<ThreatLevel, int> OnThreatLevelChanged` | `(threatLevel, activeCount)` -> update `ThreatLevel` bars (`Level1`–`Level4`) & text/audio cues |
| `AnomalyManager` | `event Action<AnomalyBase> OnReportSucceeded` | Trigger `1.0s` purge static wipe + relay clunk SFX |
| `AnomalyManager` | `event Action<float, ReportFailureReason> OnReportFailed` | `(lockoutSeconds, reason)` -> trigger `5.0s` jammed Report button + error buzz |
| `AnomalyManager` | `event Action<float> OnCriticalWarningStarted` | `(warningDurationSeconds)` -> start `3.0s` critical alarm cue |
| `AnomalyManager` | `event Action OnCriticalWarningCancelled` | Stop critical alarm cue if count drops below 4 in time |
| `AnomalyManager` | `event Action OnThreatOverload` | Critical overload triggered |
| `GameManager` | `event Action<GameState> OnGameStateChanged` | `Playing`, `Won`, `Lost` |
| `GameManager` | `event Action<int, int> OnReportCountChanged` | `(reportedCount, requiredQuota)` |
| `GameManager` | `event Action<int, int> OnGameWon` | `(reportedCount, requiredQuota)` -> show Win screen |
| `GameManager` | `event Action<string> OnGameLost` | `(reason)` -> hide monitor HUD / show Game Over after jumpscare |
| `JumpscareController` | `event Action<string> OnJumpscareStarted` | `(reason)` -> hide Monitor HUD |
| `JumpscareController` | `event Action<string> OnJumpscareFinished` | `(reason)` -> show Game Over screen |

### UI Button & Maintenance Calls to Person 2
- `PrevCam.onClick` -> `securityCameraRig.PreviousCamera()`
- `NextCam.onClick` -> `securityCameraRig.NextCamera()`
- `Report.onClick` -> `ReportResult result = anomalyManager.SubmitReport(selectedAnomalyType);`
- Person 3 Audio Maintenance broken/fixed -> `securityCameraRig.SetAudioSabotaged(true / false)`

### Example Subscription Snippet (For Person 3)
```csharp
private void OnEnable()
{
    timeManager.OnClockUpdated += HandleClockUpdated;
    securityCameraRig.OnCameraChanged += HandleCameraChanged;
    anomalyManager.OnAnomalySpawned += HandleAnomalySpawned;
    anomalyManager.OnThreatLevelChanged += HandleThreatLevelChanged;
    anomalyManager.OnReportSucceeded += HandleReportSucceeded;
    anomalyManager.OnReportFailed += HandleReportFailed;
    gameManager.OnGameWon += HandleGameWon;
    jumpscareController.OnJumpscareStarted += HandleJumpscareStarted;
    jumpscareController.OnJumpscareFinished += HandleJumpscareFinished;
}
```

---

## 14–18. Testing Procedures (Once Scene Wiring Is Complete)

### 14. Testing Each Anomaly
1. Temporarily set `AnomalyManager.spawnIntervalSeconds` to `2`–`3` seconds (or register only one anomaly in `registeredAnomalies` and uncheck `Gather Anomalies From Camera Rig Rooms`) and enter Play Mode:
   - **Audio:** Switch to the target room; verify the clip plays. Switch to another room; verify it mutes immediately. Call `SetAudioSabotaged(true)`; verify it mutes even in the viewed room.
   - **Entity:** Verify the inactive entity (`Karl Omandac`, `entity anomaly`, `Entity`) activates on spawn and disappears on resolution while its hook stays active.
   - **Displacement:** Verify the prop moves to `Alternate Transform` on spawn and returns to its exact original position/rotation on resolution.
   - **Mimic:** Verify the inactive mimic object activates on spawn and deactivates on resolution.
   - **Electronic:** Verify assigned `Light`s flicker while active and return to exact initial `enabled` + `intensity` on resolution.
   - **Hallucination:** While viewing the room, verify `GameplayCamera` snaps to the off-map hallucination anchor on spawn and snaps back to `Normal Camera Anchor` on resolution.

### 15. Testing Timer Progression
- Set `TimeManager.shiftDurationSeconds` to `12` (2 seconds per in-game hour) and enter Play Mode.
- Verify `OnClockUpdated` progresses from `12:00 AM` through `6:00 AM`, `OnHourChanged` fires at `12, 1, 2, 3, 4, 5, 6`, and `OnShiftEnded` stops the timer automatically at `6:00 AM` (even if `Time.timeScale = 0`).

### 16. Testing Correct & Incorrect Reports
- While viewing a room with an active anomaly of type `T`:
  - Call `SubmitReport(T)` -> returns `Succeeded = true`, resolves only that matching anomaly, increments `GameManager.ReportedAnomaliesCount`, and fires `OnReportSucceeded`.
  - Call `SubmitReport(otherType)` -> returns `Succeeded = false` (`NoMatchingAnomaly`), triggers 5-second `IsReportLockedOut = true`, and fires `OnReportFailed(5f, NoMatchingAnomaly)`. Any report during those 5 seconds returns `LockedOut` without resetting the timer.

### 17. Testing Threat Levels & Critical Overload
- Let anomalies accumulate without reporting:
  - `0–1` active -> `ThreatLevel.Low`
  - `2` active -> `ThreatLevel.Medium`
  - `3` active -> `ThreatLevel.High`
  - `4` active -> `ThreatLevel.Critical`, `OnCriticalWarningStarted(3f)` fires, spawning pauses.
- **Cancel path:** Resolve 1 anomaly before 3 seconds elapse -> `OnCriticalWarningCancelled` fires and `ThreatLevel` returns to `High`.
- **Overload path:** Leave 4 active for 3 seconds -> `OnThreatOverload` fires, `GameManager` transitions to `Lost`, stops `TimeManager`/`AnomalyManager`, and triggers `JumpscareController`.

### 18. Testing Winning & Losing
- **Win:** Set `requiredAnomalyQuota = 1` and short `shiftDurationSeconds = 15`; report 1 anomaly before shift end -> `OnGameWon` fires at `6:00 AM`.
- **Quota Loss:** Leave `requiredAnomalyQuota = 10` with short shift; survive without reaching quota -> `OnGameLost` + `JumpscareController.TriggerJumpscare` fire at `6:00 AM`.
- **Overload Loss:** Allow 4 active anomalies for 3 seconds -> `OnGameLost` + `JumpscareController.TriggerJumpscare` fire immediately after warning.

---

## 19. Remaining Team Dependencies

- **Person 1:** Merge/prefab `LS hall` + `LS hall hallucination` into `SampleScene.unity`; align `CameraAnchor_LSHall` / `CameraAnchor_LSHallHallucination` to match the placed camera viewpoints; disable redundant room `Camera` / `AudioListener` components; confirm whether `LS hall/Lighting` should stay disabled.
- **Person 3:** Merge `UI Test.unity` `Canvas` + `EventSystem` into `SampleScene.unity`; implement `StaticOverlayController`, `MonitorUIManager`, `MaintenanceSystem`, and `MalwareSpawner` subscribing to Section 13 events; add static overlay `RawImage`, jammed Report state, and Win/Game Over UI panels.
- **Person 4:** Provide Displacement alternate transforms, room `AudioSource` placements, and a jumpscare visual rig/animator (or confirm `Base Mesh  skin3 Variant.prefab` usage) plus run `git lfs pull` so the 23 `.fbx`/`.psd` pointers in `Assets/External Store Assets/` resolve to real meshes in Unity.
