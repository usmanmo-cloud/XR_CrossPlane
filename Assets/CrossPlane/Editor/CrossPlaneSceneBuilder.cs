using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Menu: CrossPlane > Build Experiment Scene. Builds Assets/CrossPlane/Scenes/CrossPlane.unity from scratch,
// creates the config asset and materials, wires every reference, and writes CrossPlane_build_report.txt.
public static class CrossPlaneSceneBuilder
{
    const string Root = "Assets/CrossPlane";
    public const string ScenePath = Root + "/Scenes/CrossPlane.unity";
    static StringBuilder report;

    [MenuItem("CrossPlane/Build Experiment Scene")]
    public static void Build()
    {
        report = new StringBuilder();
        Log($"Build started {DateTime.Now}");
        try { BuildInternal(); Log("RESULT: OK"); }
        catch (Exception e) { Log("RESULT: FAILED\n" + e); Debug.LogException(e); }
        File.WriteAllText(Path.Combine(Application.dataPath, "..", "CrossPlane_build_report.txt"), report.ToString());
    }

    static void Log(string s) { report.AppendLine(s); Debug.Log("[CrossPlane] " + s); }

    static void BuildInternal()
    {
        foreach (var d in new[] { "Scenes", "Materials" })
            if (!AssetDatabase.IsValidFolder($"{Root}/{d}")) AssetDatabase.CreateFolder(Root, d);

        // ---- config asset ----
        string cfgPath = Root + "/ExperimentConfig.asset";
        var cfg = AssetDatabase.LoadAssetAtPath<ExperimentConfig>(cfgPath);
        if (cfg == null) { cfg = ScriptableObject.CreateInstance<ExperimentConfig>(); AssetDatabase.CreateAsset(cfg, cfgPath); }
        Log("Config: " + cfgPath);

        // ---- materials ----
        var mStart  = Mat("Start",  new Color(0.85f, 0.85f, 0.85f), false);
        var mTarget = Mat("Target", new Color(1.00f, 0.80f, 0.10f), false);
        var mCursor = Mat("Cursor", Color.white, false);
        var mShell  = Mat("DistanceShell", new Color(0.4f, 0.7f, 1f, 0.12f), true);

        // ---- scene ----
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 0.6f;
        light.color = new Color(1f, 0.97f, 0.92f);
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
        var lamp = new GameObject("Ceiling Lamp Light").AddComponent<Light>();
        lamp.type = LightType.Point; lamp.range = 7f; lamp.intensity = 2.0f;
        lamp.color = new Color(1f, 0.95f, 0.85f);
        lamp.transform.position = new Vector3(0, 2.6f, 0.8f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.56f);

        // room from Blender
        var roomAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Models/Room.fbx");
        if (roomAsset != null)
        {
            var room = (GameObject)PrefabUtility.InstantiatePrefab(roomAsset);
            room.name = "Room";
            var wall = room.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.Contains("BackWall"));
            if (wall != null)
            {
                Vector3 c = wall.bounds.center;
                if (Mathf.Abs(c.x) > Mathf.Abs(c.z)) room.transform.Rotate(0, c.x > 0 ? -90 : 90, 0);
                c = wall.bounds.center;
                if (c.z < 0) room.transform.Rotate(0, 180, 0);
                Log($"Back wall center {wall.bounds.center} size {wall.bounds.size} (expect z~3, size ~4 x 2.5 x 0.05)");
            }
            var floor = room.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.Contains("Floor"));
            if (floor != null) Log($"Floor top y = {floor.bounds.max.y:F3} (expect ~0)");
        }
        else Log("WARNING: Room.fbx not found - scene has no room");

        // XR rig without XR Interaction Toolkit: camera + controllers driven by TrackedPoseDriver
        var rig = new GameObject("XR Rig");
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
        camGo.transform.SetParent(rig.transform, false);
        camGo.transform.localPosition = new Vector3(0, 1.2f, 0);
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.01f; cam.farClipPlane = 50f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.08f, 0.08f, 0.09f);
        camGo.AddComponent<AudioListener>();
        Tpd(camGo, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation", "<XRHMD>/trackingState");

        var right = new GameObject("Right Controller"); right.transform.SetParent(rig.transform, false);
        Tpd(right, "<XRController>{RightHand}/devicePosition", "<XRController>{RightHand}/deviceRotation", "<XRController>{RightHand}/trackingState");
        var tip = new GameObject("Tip"); tip.transform.SetParent(right.transform, false);
        tip.transform.localPosition = new Vector3(0, 0, 0.05f);   // a point in front of the grip; never rendered

        var left = new GameObject("Left Controller"); left.transform.SetParent(rig.transform, false);
        Tpd(left, "<XRController>{LeftHand}/devicePosition", "<XRController>{LeftHand}/deviceRotation", "<XRController>{LeftHand}/trackingState");

        // task frame: origin = start sphere (moved by calibration)
        var frame = new GameObject("TaskFrame");
        frame.transform.position = new Vector3(0, 0.9f, 0.35f);
        var start  = Ball("StartSphere",   frame.transform, 0.020f, mStart);
        var target = Ball("Target",        frame.transform, 0.030f, mTarget);
        var cursor = Ball("HandCursor",    frame.transform, 0.016f, mCursor);
        var shell  = Ball("DistanceShell", frame.transform, 0.100f, mShell);
        target.transform.localPosition = new Vector3(0, 0, cfg.targetDist);

        // experiment logic
        var exp = new GameObject("Experiment");
        var rot = exp.AddComponent<RotationPerturbation>();
        var mgr = exp.AddComponent<ExperimentManager>();
        var fbc = exp.AddComponent<FeedbackController>();
        var log = exp.AddComponent<TrialLogger>();
        exp.AddComponent<TrackingOriginFloor>();

        rot.realHand = tip.transform; rot.taskFrame = frame.transform; rot.cursor = cursor.transform;
        mgr.cfg = cfg; mgr.taskFrame = frame.transform; mgr.realHand = tip.transform; mgr.head = camGo.transform;
        mgr.target = target.transform; mgr.rot = rot; mgr.log = log;
        fbc.mgr = mgr; fbc.cfg = cfg; fbc.rot = rot; fbc.cursor = cursor.GetComponent<Renderer>(); fbc.distanceShell = shell.transform;
        shell.SetActive(false);
        foreach (var c in new Component[] { rot, mgr, fbc, log }) EditorUtility.SetDirty(c);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Log("Scene saved: " + ScenePath);

        // player settings for the Quest build (harmless if Android support is not installed)
        try
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.BGU.XRCrossPlane");
            Log("Android player settings: IL2CPP, ARM64, min API 32, Linear");
        }
        catch (Exception e) { Log("Android settings skipped: " + e.Message); }

        bool openxr = Type.GetType("UnityEngine.XR.OpenXR.OpenXRSettings, Unity.XR.OpenXR") != null;
        Log(openxr ? "OpenXR package: installed" : "OpenXR package: NOT installed yet (Project Settings > XR Plug-in Management)");
        AssetDatabase.SaveAssets();
    }

    static void Tpd(GameObject go, string pos, string rot, string state)
    {
        var t = go.AddComponent<TrackedPoseDriver>();
        t.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        t.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        t.positionInput = new InputActionProperty(new InputAction(go.name + " Position", InputActionType.Value, pos, expectedControlType: "Vector3"));
        t.rotationInput = new InputActionProperty(new InputAction(go.name + " Rotation", InputActionType.Value, rot, expectedControlType: "Quaternion"));
        t.trackingStateInput = new InputActionProperty(new InputAction(go.name + " Tracking State", InputActionType.Value, state, expectedControlType: "Integer"));
    }

    static GameObject Ball(string name, Transform parent, float diameter, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * diameter;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static Material Mat(string name, Color color, bool transparent)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.color = color;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (transparent)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);
        return m;
    }
}

// Builds the scene automatically the first time the project is opened, and again whenever a file named
// CrossPlane_rebuild.request appears in the project folder (lets the scene be rebuilt without using the menu).
[InitializeOnLoad]
static class CrossPlaneAutoBuild
{
    const string RequestFile = "CrossPlane_rebuild.request";
    static double nextCheck;

    static CrossPlaneAutoBuild()
    {
        EditorApplication.update += Poll;
        if (File.Exists(CrossPlaneSceneBuilder.ScenePath)) return;
        EditorApplication.delayCall += () =>
        {
            if (File.Exists(CrossPlaneSceneBuilder.ScenePath) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            RebuildAndOpen();
        };
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + 2.0;
        if (!File.Exists(RequestFile) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        File.Delete(RequestFile);
        AssetDatabase.Refresh();
        RebuildAndOpen();
    }

    static void RebuildAndOpen()
    {
        CrossPlaneSceneBuilder.Build();
        EditorSceneManager.OpenScene(CrossPlaneSceneBuilder.ScenePath);
    }
}
