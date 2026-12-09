using System.Collections.Generic;
using UnityEngine;

public enum TaskPlane { Horizontal, Frontal, Sagittal }

public class TargetDef
{
    public string id;
    public TaskPlane plane;
    public Vector3 local;   // position in the task frame (x right, y up, z forward), metres
    public bool trained, tested;
}

// 3 horizontal training targets + 4 diagonal test targets out of the table plane.
public static class TargetLayout
{
    public static List<TargetDef> Build(float r)
    {
        float c = r / Mathf.Sqrt(2f);
        return new List<TargetDef> {
            new TargetDef { id = "H_FR", plane = TaskPlane.Horizontal, local = new Vector3( c,  0,  c), trained = true },
            new TargetDef { id = "H_F",  plane = TaskPlane.Horizontal, local = new Vector3( 0,  0,  r), trained = true, tested = true },
            new TargetDef { id = "H_FL", plane = TaskPlane.Horizontal, local = new Vector3(-c,  0,  c), trained = true },
            new TargetDef { id = "F_UR", plane = TaskPlane.Frontal,    local = new Vector3( c,  c,  0), tested = true },
            new TargetDef { id = "F_UL", plane = TaskPlane.Frontal,    local = new Vector3(-c,  c,  0), tested = true },
            new TargetDef { id = "F_U",  plane = TaskPlane.Frontal,    local = new Vector3( 0,  r,  0) },   // two-plane mode only
            new TargetDef { id = "S_UF", plane = TaskPlane.Sagittal,   local = new Vector3( 0,  c,  c), tested = true },
            new TargetDef { id = "S_DF", plane = TaskPlane.Sagittal,   local = new Vector3( 0, -c,  c), tested = true },
        };
    }
}
