using UnityEngine;

// Every tunable number of the experiment in one asset (Assets/CrossPlane/ExperimentConfig.asset).
[CreateAssetMenu(menuName = "CrossPlane/ExperimentConfig")]
public class ExperimentConfig : ScriptableObject
{
    [Header("Perturbation")]
    public float rotationDeg = 30f;      // visuomotor rotation about the vertical axis (CCW seen from above)

    [Header("Geometry (metres)")]
    public float targetDist   = 0.15f;   // start -> target
    public float startRadius  = 0.01f;   // hand counts as "at start"
    public float hideRadius   = 0.01f;   // no-feedback: cursor hidden beyond this
    public float reshowRadius = 0.03f;   // no-feedback: cursor shown again within this on the way back
    public float sampleDist   = 0.04f;   // direction sample point
    public float reachTolerance = 0.01f; // reach ends when the ball is within this of the target distance ("touches" the target)

    [Header("Timing (seconds)")]
    public float holdTime    = 0.5f;     // rest at start before the target appears
    public float maxMoveTime = 2.0f;     // reach timeout

    [Header("Trials (total 40)")]
    public int famTrials    = 2;
    public int baselineReps = 2;         // x 5 tested targets = 10
    public int adaptTrials  = 16;
    public int probeBlock   = 5;
    public int topUp        = 2;

    [Header("Two-plane task (adapt in XZ, test transfer in XY)")]
    public bool  twoPlaneMode      = true;    // false = original fam/baseline/adapt/test design
    public bool  simplePlaneBlocks = false;   // true = practice only: XZ block then XY block, no rotation
    public int   trialsPerPlane    = 20;      // used only by simplePlaneBlocks
    public float planeSize         = 0.40f;   // side of the visible square (m)
    public float planeOffset       = 0.05f;   // square shifted this far toward the targets (m)
    public Color planeColorXZ      = new Color(0.40f, 0.75f, 1.00f, 1f);   // table plane: blue
    public Color planeColorXY      = new Color(0.75f, 0.55f, 1.00f, 1f);   // wall plane: violet
}
