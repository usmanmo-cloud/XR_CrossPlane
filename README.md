# XR_CrossPlane

A Unity VR experiment on **cross-plane generalization of visuomotor adaptation**. It runs on a **Meta Quest 3** connected to a Windows PC over **Quest Link** (OpenXR).
The participant reaches with the right controller to targets on a visible plane. During adaptation, the white ball (the cursor) is rotated by 30° on the table plane. The question is whether that adaptation transfers to the wall plane.

> Status as of **9 Dec 2026** (Mohamad). This file lists what is done, what is still missing, and how to get the project running on your own PC.
> `RUN_ME.md` is the older run protocol for the **original** design. Parts of it are out of date (see *What still needs to be done*).

---

## 1. Getting started on a new PC

**You need:**
- **Unity Hub** with **Unity 6000.6.9f1**, the exact version. Open it with the same version to avoid upgrading the project. Android Build Support is only needed for a standalone Quest build.
- The **Meta Horizon Link** PC app (formerly Oculus / Meta Quest Link). In the app, go to **Settings → General** and:
  - set *OpenXR Runtime* to **Meta Horizon Link is active**
  - turn **Unknown sources** on
- A Meta Quest 3 with a Link cable. **USB 3** is recommended; on USB 2 the Link app shows a warning but it still works.
- **GitHub Desktop** or git.

**Steps:**
1. Clone this repository with GitHub Desktop (*File → Clone repository*).
2. In Unity Hub, choose **Add → Add project from disk** and pick the cloned `XR_CrossPlane` folder.
   The first open takes several minutes because Unity rebuilds its `Library` cache, which is not stored in git.
3. Open `Assets/CrossPlane/Scenes/CrossPlane.unity`.
4. Check the following under **Edit → Project Settings → XR Plug-in Management**, on the Windows (monitor icon) tab. They should already be set by the repo.
   - OpenXR is ticked.
   - "Initialize XR on Startup" is ticked.
   - *OpenXR → Enabled Interaction Profiles* contains Oculus Touch and Meta Quest Touch Plus.
   - *Project Validation* shows no red errors. 3 yellow warnings are expected; see section 6.
5. Put the headset on and start **Link** in the headset (*Quick Settings → Quest Link → Launch*).
6. Run a test with a test ID so no real participant folder is written. Select the **Experiment** object and set *ExperimentManager → Participant Id* to `TEST`. Then:
   - Press **Play** and click once inside the **Game** view so it has keyboard focus.
   - Hold the right controller still, about 30 cm in front of the chest, looking forward, and press **C** (calibrate).
   - Press **Space** to start.
   - The top-left text on the PC monitor shows `ID  trial n/N  phase  target  state`, then `DONE`.
   - Stop Play.

To check that the headset is really running, look in `Logs/Editor.log` for `XR_SESSION_STATE_FOCUSED`. If the session stays at `IDLE`, Link isn't running in the headset or the headset is asleep.

If the scene is ever missing or broken, use the menu **CrossPlane → Build Experiment Scene**. It recreates the scene, the materials and the config asset, and writes `CrossPlane_build_report.txt`.

---

## 2. Current design (two-plane mode, default)

The cursor (white ball) is **locked to the plane shown**: only the hand's in-plane movement moves the ball. The ball is **always visible**.
The plane is drawn as a glass panel with a border, a 5 cm grid and a ring at the target distance. The table plane (XZ) is blue and the wall plane (XY) is violet.

| # | Phase | Plane | Targets | Trials | Rotation |
|---|---|---|---|---|---|
| 1 | `fam` | XZ (table) | H_FR, H_F, H_FL | 2 | 0° |
| 2 | `baseline` | XZ | H_FR, H_F, H_FL | 6 | 0° |
| 3 | `baseline` | XY (wall) | F_UR, F_U, F_UL | 6 | 0° |
| 4 | `adapt` | XZ | H_FR, H_F, H_FL | 16 | **30°** |
| 5 | `test1` | XY | F_UR, F_U, F_UL | 5 | 0° |
| 6 | `topup` | XZ | H_FR, H_F, H_FL | 2 | **30°** |
| 7 | `test2` | XY | F_UR, F_U, F_UL | 5 | 0° |

That's **42 trials** with the default config. Trials are shuffled inside each block using the participant's **Seed**.

How each trial runs:
- **WaitAtStart:** the ball must stay within `startRadius` (1 cm) of the start for `holdTime` (0.5 s). The yellow target then appears 15 cm away.
- **Moving:** the reach ends when the ball is within `reachTolerance` (1 cm) of the target distance, or after `maxMoveTime` (2 s).
- **Return:** bring the ball back to the start.

Distances are measured **on the plane**.

The task frame is set when you press **C**:
- **Origin:** the controller tip.
- **Orientation:** the head's yaw only. x is right, y is up, z is forward.

The design can be switched in `Assets/CrossPlane/ExperimentConfig.asset`:
- `twoPlaneMode = false`: the **original** design. 40 trials, a horizontal training plane, tests on frontal and sagittal targets, the ball hidden on no-feedback trials, and the "distance bubble".
- `simplePlaneBlocks = true`: a practice version with an XZ block, then an XY block (`trialsPerPlane` each), and no rotation.

---

## 3. What is done ✅

**Base project (2–3 Dec):**
- Room scene (Blender `Room.fbx`, wood floor), XR rig with OpenXR, and URP.
- Scene builder editor script.
- `ExperimentConfig` asset holding all the numbers.
- Trial state machine, 30° rotation perturbation, cursor visibility logic, and CSV logging.
- MATLAB/Octave analysis in `Analysis/` (`analyze_crossplane.m`, `make_fake_data.m`).

**Setup and runtime checks (9 Dec):**
- The Meta Horizon Link app is the active OpenXR runtime ("Oculus", version 1.208.0) and Unknown sources is on.
- In the Link app, the Quest 3 shows as connected and active, at 72 Hz.
- XR Plug-in Management and the OpenXR interaction profiles are correct.
- The earlier problem where the session stayed at `IDLE` was on the headset side: Link wasn't started or the headset was asleep. It now reaches **FOCUSED**.
- Calibration (C), start (Space) and the status text all work.
- 72 fps, steady (Stats overlay and CSV timestamps).
- No exceptions in the Console or Editor.log.

**Test runs on 9 Dec (all in `Data/TEST/`):**
- **13:56, original design:** 10 clean trials, then stopped at trial 11 when the headset was taken off. Calibration was correct (head about 23 cm above and 38 cm behind the start).
- **15:13, two-plane v1** (20 XZ trials, then 20 XY, no rotation): reached **DONE**, 40/40 trials.
  - The ball was locked exactly to the plane: its off-plane coordinate is 0 in every frame.
  - The real hand drifted about 7 cm off the table plane and about 8 cm toward the body on the wall plane. This is recorded in the CSVs.
  - 13 of the 20 XZ reaches timed out just short of 15 cm. That led to the `reachTolerance` change.
- **15:24:** Play only. The headset was not put on, so the run was never started; the file pair contains only column headers.

**Two-plane redesign (9 Dec)**, in the current scripts:
- Visible plane: `TaskPlaneVisual.cs` (new).
- Cursor locked to the plane: `RotationPerturbation.lockToPlane` / `planeNormal`.
- New XY target `F_U` (straight up) in `TargetLayout.cs`.
- Full adapt-in-XZ / test-in-XY design: `ExperimentManager.BuildTwoPlaneTrials`.
- Reach ends when the ball "touches" the target: `reachTolerance`.
- Ball always visible.
- **This exact version compiles without errors but has NOT been tested in the headset yet.**
- The original scripts are kept in `Assets/CrossPlane/Backup~/`, and the first two-plane version is in `Backup~/v1_simple_two_plane/`. Unity ignores folders ending in `~`.

---

## 4. What still needs to be done ⏳ (rough priority)

1. **Headset test of the current design (42 trials).** Check:
   - the look of the plane (colours, grid, ring);
   - that the 30° rotation feels right on the table plane;
   - that the plane switches between blocks;
   - that the reach tolerance removes the 2 s timeouts;
   - the CSVs.
2. **Pause the task when the headset comes off or the controller loses tracking. This is a known bug.** Today:
   - C and Space work even when the controller isn't tracked.
   - The trial state machine and logging keep running with frozen positions.
   - When tracking drops, the positions reset to 0, which the code reads as "back at the start".

   Fix: in `ExperimentManager`, ignore C/Space, freeze the trial timers and skip `log.Frame()` unless the right controller and the headset are tracked. Use `InputDevices.GetDeviceAtXRNode(XRNode.RightHand)` with `CommonUsages.isTracked`, and `CommonUsages.userPresence` on the headset.
3. **Timestamps freeze while the headset is off.** `t` is `Time.time`. With *Use OpenXR Predicted Time*, it barely advances while the session is idle: rows are logged 0.00001 s apart, followed by a 0.333 s jump. Add a `Time.realtimeSinceStartupAsDouble` column and a `tracked` flag to the frames CSV.
4. **Update the MATLAB analysis for the two-plane design.** `analyze_crossplane.m` still expects the original test targets (`H_F, F_UR, F_UL, S_UF, S_DF`) and computes generalization relative to H_F. In the new design:
   - the tests are `F_UR, F_U, F_UL` on the XY plane;
   - H_F and the sagittal targets have no test trials;
   - the cursor was locked to the plane.

   Note that `s4` and `e` hold the **real 3D hand**, not the shown ball.
5. **Update `RUN_ME.md` and the participant script.** The ball no longer disappears and there is no distance bubble in two-plane mode. Mention the blue table plane and the violet wall plane, and say to keep the headset on the whole time.
6. **Design decisions still open:**
   - **Ball visible on the test trials.** The ball shows the true hand on the XY tests, so participants can correct mid-reach, and each test trial may partly wash out the adaptation. The direction at 4 cm (`s4`) still reflects the initial aim. The ball can be hidden on test trials only, if wanted.
   - `startRadius` (1 cm) and `holdTime`.
   - The trial counts (currently 42).
   - Whether to keep the sagittal plane.
7. **Project Validation warning:** "Run In Background must be enabled or Input System Background Behavior changed…". This is linked to item 2.
8. **Clean `Data/` before real participants.**
   - `Data/P01/` contains **only test runs** from 2–9 Dec (8 header-only pairs and 2 partial runs). Move it out before the real P01 session.
   - Consider adding `Data/` to `.gitignore` once real participants are recorded, so participant data does not go to GitHub.
9. **Hardware:** use a USB 3 port and cable for Link (the Link app's *Devices → Quest 3 → USB test*).
10. *(Optional)* A standalone Android/Quest build has not been tested. Player settings were set by the scene builder: IL2CPP, ARM64, minimum API 32.

---

## 5. Project layout

```
Assets/CrossPlane/
  Scripts/
    ExperimentManager.cs     trial list (BuildTrials / BuildTwoPlaneTrials), state machine, keys C/Space, plane switching
    ExperimentConfig.cs      all tunable numbers (ScriptableObject)
    TargetLayout.cs          target positions: H_* (XZ), F_* (XY), S_* (sagittal, original design only)
    RotationPerturbation.cs  cursor = rotation(angle) * hand, optionally projected onto the trial's plane
    FeedbackController.cs    cursor visibility / distance bubble (original design's no-feedback trials)
    TaskPlaneVisual.cs       the visible plane (glass panel, border, grid, target ring)
    TrialLogger.cs           writes the two CSV files
    TrackingOriginFloor.cs   sets the XR tracking origin to floor
  Editor/CrossPlaneSceneBuilder.cs   menu CrossPlane → Build Experiment Scene (also auto-builds if the scene is missing)
  ExperimentConfig.asset     the actual values used
  Scenes/CrossPlane.unity    the experiment scene
  Materials/, Models/        Room.fbx, wood floor, cursor/target/start/shell materials
  Backup~/                   original scripts (ignored by Unity)
Analysis/                    MATLAB/Octave analysis + fake-data generator
Data/<ID>/                   output CSVs (created on Play)
Packages/, ProjectSettings/  Unity package list and project settings (needed)
```

The `Library/`, `Temp/`, `Logs/` and `UserSettings/` folders, and the `.csproj` / `.slnx` files, are **not** in git. Unity recreates them.

---

## 6. Settings reference (`ExperimentConfig.asset`)

| Setting | Value | Meaning |
|---|---|---|
| `rotationDeg` | 30 | visuomotor rotation about vertical (adapt/topup) |
| `targetDist` | 0.15 m | start → target |
| `startRadius` | 0.01 m | "at start" radius |
| `sampleDist` | 0.04 m | where the reach direction is sampled (`s4`) |
| `reachTolerance` | 0.01 m | reach ends at `targetDist − reachTolerance` |
| `holdTime` / `maxMoveTime` | 0.5 s / 2 s | hold at start / reach timeout |
| `famTrials`, `baselineReps`, `adaptTrials`, `probeBlock`, `topUp` | 2, 2, 16, 5, 2 | trial counts |
| `twoPlaneMode` / `simplePlaneBlocks` | true / false | design switches (see section 2) |
| `planeSize`, `planeOffset`, `planeColorXZ`, `planeColorXY` | 0.40 m, 0.05 m, blue, violet | plane look |

The yellow Project Validation warnings are expected. One is *Run In Background* (item 7 above). The other two are optional OpenXR API suggestions about PoseControl and StickControl.

## 7. Data format

Files are written to `Data/<ID>/<ID>_trials_<yyyyMMdd_HHmmss>.csv` (one row per trial) and `…_frames_…csv` (one row per frame, 72 Hz).
Positions are in **metres in the task frame**: the origin is the start, x is right, y is up and z is forward.

- **trials:** `trial, phase, target, plane, feedback, angle, tx,ty,tz` (target), `t_go, t_end`, `s4x..z` (hand when 4 cm out), `ex..ez` (hand at reach end).
- **frames:** `t, trial, phase, target, plane, feedback, angle, state, rx..rz` (real hand), `sx..sz` (shown ball), `hx..hz` (head).

## 8. Working together

- **Pull** before you start, and **commit and push** small changes often.
- Don't both edit `CrossPlane.unity` or `ExperimentConfig.asset` at the same time. Unity YAML merges badly, so agree who changes the scene.
- Use your own test ID (for example `TEST_<name>`) for test runs.
