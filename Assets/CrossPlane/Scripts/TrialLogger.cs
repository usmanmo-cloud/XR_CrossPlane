using System.Globalization;
using System.IO;
using UnityEngine;

// One per-frame and one per-trial CSV per participant. Editor: XR_CrossPlane/Data/<ID>/ ; APK: persistentDataPath.
public class TrialLogger : MonoBehaviour
{
    StreamWriter frames, trials;
    Trial cur;
    float tGo;
    Vector3 sample;
    public string Folder { get; private set; }

    static string F(float v) => v.ToString("F5", CultureInfo.InvariantCulture);
    static string V(Vector3 v) => $"{F(v.x)},{F(v.y)},{F(v.z)}";

    public void Open(string pid)
    {
        string root = Application.isEditor ? Path.Combine(Application.dataPath, "..", "Data") : Application.persistentDataPath;
        Folder = Path.GetFullPath(Path.Combine(root, pid));
        Directory.CreateDirectory(Folder);
        string stamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
        frames = new StreamWriter(Path.Combine(Folder, $"{pid}_frames_{stamp}.csv"));
        trials = new StreamWriter(Path.Combine(Folder, $"{pid}_trials_{stamp}.csv"));
        frames.WriteLine("t,trial,phase,target,plane,feedback,angle,state,rx,ry,rz,sx,sy,sz,hx,hy,hz");
        trials.WriteLine("trial,phase,target,plane,feedback,angle,tx,ty,tz,t_go,t_end,s4x,s4y,s4z,ex,ey,ez");
        Debug.Log($"[CrossPlane] Logging to {Folder}");
    }

    public void BeginTrial(Trial t) { cur = t; sample = Vector3.zero; tGo = 0; }
    public void MarkGo() => tGo = Time.time;
    public void MarkSample(Vector3 real) => sample = real;

    public void EndTrial(Vector3 real)
    {
        if (trials == null) return;
        trials.WriteLine($"{cur.n},{cur.phase},{cur.target.id},{cur.target.plane},{(cur.feedback ? 1 : 0)},{F(cur.angle)}," +
                         $"{V(cur.target.local)},{F(tGo)},{F(Time.time)},{V(sample)},{V(real)}");
        trials.Flush();
        frames.Flush();
    }

    public void Frame(Trial t, ExperimentManager.State s, Vector3 real, Vector3 shown, Vector3 headLocal)
    {
        if (frames == null) return;
        frames.WriteLine($"{F(Time.time)},{t.n},{t.phase},{t.target.id},{t.target.plane},{(t.feedback ? 1 : 0)},{F(t.angle)},{s}," +
                         $"{V(real)},{V(shown)},{V(headLocal)}");
    }

    public void Close()
    {
        frames?.Close(); trials?.Close();
        frames = null; trials = null;
    }

    void OnApplicationQuit() => Close();
    void OnDestroy() => Close();
}
