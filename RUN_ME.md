# XR_CrossPlane - how to open and run the experiment

## One-time setup (about 15 min)
1. **Unity Hub -> Add -> Add project from disk ->** choose this `XR_CrossPlane` folder. Open it with Unity **6000.6.9f1**.
   On the first open the scene is built automatically (see `CrossPlane_build_report.txt`, it should end with `RESULT: OK`).
   If not: menu **CrossPlane -> Build Experiment Scene**.
2. **Edit -> Project Settings -> XR Plug-in Management -> Install XR Plugin Management**.
   Then on the **Windows (monitor icon) tab** tick **OpenXR**.
3. **XR Plug-in Management -> OpenXR** (Windows tab): under *Enabled Interaction Profiles* press **+** and add
   **Oculus Touch Controller Profile** (and *Meta Quest Touch Plus Controller Profile* if listed).
   If *Project Validation* shows red items, press **Fix All**.
4. **Meta Quest Link app (PC)** -> Settings -> General -> **OpenXR Runtime: Set Meta Quest Link as active**.
   Headset: connect the USB-C cable (or Air Link) and start **Link**.
5. Open `Assets/CrossPlane/Scenes/CrossPlane.unity`.

## Each participant (about 20 min)
1. Select the **Experiment** object -> *ExperimentManager*: set **Participant Id** (P01...P10) and **Seed** (1...10).
2. Participant sits on an armless chair, puts on the headset, holds the **right** controller.
3. Press **Play**. Click once inside the **Game** view so it gets the keyboard.
4. Participant holds the white ball still about 30 cm in front of the chest -> press **C** (calibrate) -> **Space** (start).
5. The top-left text on the monitor shows `trial n/40`. At the end it shows **DONE**. Stop Play.
6. Ask: "Did you notice anything strange about the ball?" and write the answer in `Data/notes.csv`.

Read to the participant (same words for everyone):
- "The small white ball is your hand. Keep it inside the start sphere."
- "When a yellow target appears, move to it in one quick, straight movement, then come back."
- "Sometimes the ball disappears. Just reach straight to the target, don't aim off. The clear bubble shows how far you are from the start."

## Data
`XR_CrossPlane/Data/<ID>/<ID>_trials_<date>.csv` (40 rows) and `<ID>_frames_<date>.csv` (every frame).
Positions are in metres in the task frame (x right, y up, z forward, origin = start sphere).

## Analysis
MATLAB: `cd XR_CrossPlane/Analysis` then `R = analyze_crossplane;`
Test without data: `make_fake_data('../FakeData','P01','A',1); analyze_crossplane('../FakeData')`.

## Settings
All numbers (30 deg rotation, 15 cm targets, trial counts) are in `Assets/CrossPlane/ExperimentConfig.asset`.
Blender source: `VRXR/Blender/CrossPlane_Room.blend` (scene *Room* -> Room.fbx; scene *Figure* -> `VRXR/Figures/reaching_space_render.png`).
