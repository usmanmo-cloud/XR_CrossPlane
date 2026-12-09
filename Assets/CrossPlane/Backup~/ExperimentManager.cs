using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Trial
{
    public int n;
    public string phase;
    public TargetDef target;
    public bool feedback;
    public float angle;
}

// Builds the 40-trial list and runs each trial: WaitAtStart -> Moving -> Return.
// Experimenter keys (Game view must have focus): C = calibrate start, Space = start the session.
public class ExperimentManager : MonoBehaviour
{
    public enum State { Idle, WaitAtStart, Moving, Return, Done }

    [Header("Participant (change before each session)")]
    public string participantId = "P01";
    public int seed = 1;                 // use the participant number: P01 -> 1, P02 -> 2 ...

    [Header("References (filled by CrossPlane > Build Experiment Scene)")]
    public ExperimentConfig cfg;
    public Transform taskFrame, realHand, head, target;
    public RotationPerturbation rot;
    public TrialLogger log;

    List<Trial> trials;
    int k = -1;
    float t0;
    bool sampled, calibrated;
    State state = State.Idle;

    public State CurrentState => state;
    public bool HasTrial => trials != null && k >= 0 && k < trials.Count;
    public Trial Current => trials[k];
    public int TrialCount => trials == null ? 0 : trials.Count;

    void Start()
    {
        trials = BuildTrials(seed);
        target.gameObject.SetActive(false);
        rot.angleDeg = 0;
        log.Open(participantId);
    }

    List<Trial> BuildTrials(int s)
    {
        var rng = new System.Random(s);
        var all = TargetLayout.Build(cfg.targetDist);
        var trained = all.FindAll(t => t.trained);
        var tested = all.FindAll(t => t.tested);
        var list = new List<Trial>();

        void Block(string ph, List<TargetDef> set, int n, bool fb, float ang)
        {
            var b = new List<Trial>();
            for (int i = 0; i < n; i++)
                b.Add(new Trial { phase = ph, target = set[i % set.Count], feedback = fb, angle = ang });
            for (int i = b.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (b[i], b[j]) = (b[j], b[i]); }
            list.AddRange(b);
        }

        Block("fam",      trained, cfg.famTrials,                    true,  0);
        Block("baseline", tested,  tested.Count * cfg.baselineReps, false, 0);
        Block("adapt",    trained, cfg.adaptTrials,                  true,  cfg.rotationDeg);
        Block("test1",    tested,  cfg.probeBlock,                   false, 0);
        Block("topup",    trained, cfg.topUp,                        true,  cfg.rotationDeg);
        Block("test2",    tested,  cfg.probeBlock,                   false, 0);
        for (int i = 0; i < list.Count; i++) list[i].n = i + 1;
        return list;   // 2 + 10 + 16 + 5 + 2 + 5 = 40
    }

    // The participant holds the controller where the start should be (about 30 cm in front of the chest).
    void Calibrate()
    {
        taskFrame.position = realHand.position;
        taskFrame.rotation = Quaternion.Euler(0, head.eulerAngles.y, 0);   // yaw only: up stays world up
        calibrated = true;
    }

    void NextTrial()
    {
        k++;
        if (k >= trials.Count)
        {
            state = State.Done;
            target.gameObject.SetActive(false);
            rot.angleDeg = 0;
            log.Close();
            return;
        }
        rot.angleDeg = Current.angle;
        target.localPosition = Current.target.local;
        log.BeginTrial(Current);
        state = State.WaitAtStart;
        t0 = Time.time;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && state == State.Idle)
        {
            if (kb.cKey.wasPressedThisFrame) Calibrate();
            if (kb.spaceKey.wasPressedThisFrame && calibrated) NextTrial();
        }
        if (!HasTrial || state == State.Done) return;

        Vector3 real = rot.RealLocal;
        float d = real.magnitude;
        switch (state)
        {
            case State.WaitAtStart:
                if (d > cfg.startRadius) { t0 = Time.time; break; }   // must rest inside the start sphere
                if (Time.time - t0 >= cfg.holdTime)
                {
                    target.gameObject.SetActive(true);
                    state = State.Moving;
                    t0 = Time.time;
                    sampled = false;
                    log.MarkGo();
                }
                break;

            case State.Moving:
                if (!sampled && d >= cfg.sampleDist) { log.MarkSample(real); sampled = true; }
                if (d >= cfg.targetDist || Time.time - t0 > cfg.maxMoveTime)
                {
                    log.EndTrial(real);
                    target.gameObject.SetActive(false);
                    state = State.Return;
                }
                break;

            case State.Return:
                if (d < cfg.startRadius) NextTrial();
                break;
        }
        if (HasTrial)
            log.Frame(Current, state, real, rot.ShownLocal, taskFrame.InverseTransformPoint(head.position));
    }

    // Shown on the PC monitor (Game view), not in the headset.
    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 22 };
        string s;
        if (state == State.Done) s = $"{participantId}: DONE - data saved in XR_CrossPlane/Data/{participantId}";
        else if (HasTrial) s = $"{participantId}  trial {Current.n}/{TrialCount}  {Current.phase}  {Current.target.id}  {state}";
        else s = calibrated ? $"{participantId}: calibrated - press Space to start"
                            : $"{participantId}: hold the controller ~30 cm in front of the chest, press C to calibrate";
        GUI.Label(new Rect(20, 20, 1200, 40), s, style);
    }
}
