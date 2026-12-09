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

    [Header("Timing (seconds)")]
    public float holdTime    = 0.5f;     // rest at start before the target appears
    public float maxMoveTime = 2.0f;     // reach timeout

    [Header("Trials (total 40)")]
    public int famTrials    = 2;
    public int baselineReps = 2;         // x 5 tested targets = 10
    public int adaptTrials  = 16;
    public int probeBlock   = 5;
    public int topUp        = 2;
}
