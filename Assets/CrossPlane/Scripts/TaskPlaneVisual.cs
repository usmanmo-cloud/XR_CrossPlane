using UnityEngine;
using UnityEngine.Rendering;

// The plane the cursor is locked to, drawn as a glass panel with a bright border, a faint 5 cm grid
// and a ring at the target distance. Built at runtime under the task frame; its local XZ is the task plane.
public class TaskPlaneVisual : MonoBehaviour
{
    const float Thick = 0.002f;   // panel thickness (m)
    const float Grid  = 0.05f;    // grid spacing (m)
    const float Lift  = 0.0015f;  // lines sit just above the panel surface

    Material panelMat, gridMat, borderMat, ringMat;

    public static TaskPlaneVisual Create(Transform taskFrame, Material source, float size, float offset, float ringRadius)
    {
        var go = new GameObject("TaskPlaneVisual");
        go.transform.SetParent(taskFrame, false);
        var v = go.AddComponent<TaskPlaneVisual>();
        v.Build(source, size, offset, ringRadius);
        return v;
    }

    void Build(Material source, float a, float off, float ringR)
    {
        if (source == null)   // fallback: the default material of a primitive (opaque)
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            source = tmp.GetComponent<Renderer>().sharedMaterial;
            Destroy(tmp);
        }
        panelMat  = new Material(source) { renderQueue = 3000 };
        gridMat   = new Material(source) { renderQueue = 3001 };
        borderMat = new Material(source) { renderQueue = 3002 };
        ringMat   = new Material(source) { renderQueue = 3002 };

        var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = "Panel";
        Destroy(p.GetComponent<Collider>());
        p.transform.SetParent(transform, false);
        p.transform.localPosition = new Vector3(0f, 0f, off);
        p.transform.localScale = new Vector3(a, Thick, a);
        var r = p.GetComponent<Renderer>();
        r.sharedMaterial = panelMat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;

        float h = a / 2f, y = Thick / 2f + Lift;
        Line("Border", borderMat, 0.004f, true,
             new Vector3(-h, y, off - h), new Vector3(h, y, off - h),
             new Vector3(h, y, off + h), new Vector3(-h, y, off + h));

        for (int i = 1; i * Grid < a - 1e-4f; i++)   // inner grid lines only
        {
            float g = -h + i * Grid;
            Line("GridA", gridMat, 0.0012f, false, new Vector3(g, y, off - h), new Vector3(g, y, off + h));
            Line("GridB", gridMat, 0.0012f, false, new Vector3(-h, y, off + g), new Vector3(h, y, off + g));
        }

        const int N = 96;
        var ring = new Vector3[N];
        for (int i = 0; i < N; i++)
        {
            float t = i * 2f * Mathf.PI / N;
            ring[i] = new Vector3(ringR * Mathf.Cos(t), y, ringR * Mathf.Sin(t));
        }
        Line("TargetRing", ringMat, 0.0025f, true, ring);
    }

    void Line(string name, Material m, float width, bool loop, params Vector3[] pts)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = loop;
        lr.positionCount = pts.Length;
        lr.SetPositions(pts);
        lr.widthMultiplier = width;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;
        lr.sharedMaterial = m;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
    }

    static void Tint(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    // Turns the visual into the given plane and colours it (glass panel, faint grid, bright border, white ring).
    public void Show(TaskPlane plane, Color c)
    {
        transform.localPosition = Vector3.zero;
        transform.localRotation = plane == TaskPlane.Horizontal ? Quaternion.identity
                                : plane == TaskPlane.Frontal    ? Quaternion.Euler(-90f, 0f, 0f)   // forward -> up
                                                                : Quaternion.Euler(0f, 0f, 90f);   // sagittal
        Tint(panelMat,  new Color(c.r, c.g, c.b, 0.16f));
        Tint(gridMat,   new Color(c.r, c.g, c.b, 0.35f));
        Tint(borderMat, new Color(Mathf.Lerp(c.r, 1f, 0.5f), Mathf.Lerp(c.g, 1f, 0.5f), Mathf.Lerp(c.b, 1f, 0.5f), 0.95f));
        Tint(ringMat,   new Color(1f, 1f, 1f, 0.55f));
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);
}
