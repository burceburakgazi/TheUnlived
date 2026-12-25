using System;
using UnityEngine;

// Shared helpers for creating hidden objects at run time.
public static class EggKit
{
    // One clickable object with a single box around its parts.
    public static Transform Spot(Transform parent, string name, Vector3 position, float yaw, Vector3 size, Vector3 centre, string prompt, Action use)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        var box = go.AddComponent<BoxCollider>();
        box.size = size;
        box.center = centre;
        var spot = go.AddComponent<MuseumEggSpot>();
        spot.prompt = prompt;
        spot.use = use;
        return go.transform;
    }

    // First candidate where nothing solid is in the way.
    public static Vector3 Free(Vector3 half, params Vector3[] candidates)
    {
        foreach (var p in candidates)
            if (!Physics.CheckBox(p + Vector3.up * (half.y + .04f), half, Quaternion.identity,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return p;
        return candidates[0];
    }

}
