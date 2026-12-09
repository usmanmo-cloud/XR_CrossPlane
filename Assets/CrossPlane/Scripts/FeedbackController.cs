using UnityEngine;

// Cursor visibility. On no-feedback trials the cursor disappears once the hand leaves the start, and a
// transparent shell (radius = hand distance) helps the participant find the start without showing direction.
public class FeedbackController : MonoBehaviour
{
    public ExperimentManager mgr;
    public ExperimentConfig cfg;
    public RotationPerturbation rot;
    public Renderer cursor;
    public Transform distanceShell;   // unit Unity sphere (radius 0.5) with a transparent material

    void LateUpdate()
    {
        if (!mgr.HasTrial)
        {
            cursor.enabled = true;
            distanceShell.gameObject.SetActive(false);
            return;
        }
        float d = rot.RealLocal.magnitude;
        bool fb        = mgr.Current.feedback;
        bool waiting   = mgr.CurrentState == ExperimentManager.State.WaitAtStart;
        bool returning = mgr.CurrentState == ExperimentManager.State.Return;

        cursor.enabled = fb || (waiting && d < cfg.hideRadius) || (returning && d < cfg.reshowRadius);
        bool shell = !fb && (returning || waiting) && d >= cfg.reshowRadius;
        distanceShell.gameObject.SetActive(shell);
        distanceShell.localScale = Vector3.one * (2f * d);
    }
}
