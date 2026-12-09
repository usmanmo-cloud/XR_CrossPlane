using UnityEngine;

// Draws the hand cursor at start + R(angle) * (real - start). The task frame's origin is the start sphere.
// Unity is left-handed: a counter-clockwise turn seen from above is a NEGATIVE angle about up.
public class RotationPerturbation : MonoBehaviour
{
    public Transform realHand;    // "Tip" child of the right controller (never rendered)
    public Transform taskFrame;
    public Transform cursor;
    public float angleDeg;        // set per trial by ExperimentManager

    public Vector3 RealLocal  => taskFrame.InverseTransformPoint(realHand.position);
    public bool    lockToPlane;                // two-plane mode: cursor slides on the current plane
    public Vector3 planeNormal = Vector3.up;   // plane normal in the task frame, set per trial
    public Vector3 PlaneLocal => lockToPlane ? Vector3.ProjectOnPlane(RealLocal, planeNormal) : RealLocal;
    public Vector3 ShownLocal => Quaternion.AngleAxis(-angleDeg, Vector3.up) * PlaneLocal;

    void OnEnable()   => Application.onBeforeRender += Apply;
    void OnDisable()  => Application.onBeforeRender -= Apply;
    void LateUpdate() => Apply();

    void Apply()
    {
        if (realHand == null || taskFrame == null || cursor == null) return;
        cursor.position = taskFrame.TransformPoint(ShownLocal);
    }
}
