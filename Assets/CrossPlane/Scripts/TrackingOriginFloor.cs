using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

// Asks the headset for floor-level tracking so the virtual floor matches the real one.
public class TrackingOriginFloor : MonoBehaviour
{
    float nextTry;
    bool done;

    void Update()
    {
        if (done || Time.time < nextTry) return;
        nextTry = Time.time + 1f;
        var subsystems = new List<XRInputSubsystem>();
        SubsystemManager.GetSubsystems(subsystems);
        foreach (var s in subsystems)
            if (s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor)) done = true;
    }
}
