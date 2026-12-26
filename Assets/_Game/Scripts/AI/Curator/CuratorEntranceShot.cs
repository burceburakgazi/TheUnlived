using System.Collections.Generic;
using UnityEngine;

// The camera move that introduces the Curator. Picks the clearest side, then closes in.
public sealed class CuratorEntranceShot
{
    public const float Seconds = 4.2f;

    readonly Vector3 centre, axis;
    readonly float length;
    readonly List<Renderer> hidden = new List<Renderer>();
    readonly Light keyLight;
    readonly Camera lens;
    readonly Transform shot;
    readonly Vector3 camPos;
    readonly Quaternion camRot;
    readonly float originalFov;
    readonly bool originalOcclusion;

    public CuratorEntranceShot(Transform curator, Transform player)
    {
        lens = Camera.main;
        if (!lens) lens = player.GetComponentInChildren<Camera>();
        shot = lens ? lens.transform : null;
        centre = curator.position + Vector3.up * 1.16f;
        var forward = Vector3.ProjectOnPlane(curator.forward, Vector3.up).normalized;
        axis = forward;
        Physics.SyncTransforms();
        foreach (float angle in new float[] { 0, 25, -25, 50, -50, 75, -75, 110, -110, 150, -150, 180 })
        {
            Vector3 direction = Quaternion.Euler(0, angle, 0) * forward;
            float space = Mathf.Min(Clearance(curator, centre, direction),
                Clearance(curator, centre + Vector3.up * .43f, direction));
            if (space > length) { length = space; axis = direction; }
            if (length >= 3.3f) break;
        }
        length = Mathf.Clamp(length, .75f, 3.35f);
        curator.rotation = Quaternion.LookRotation(axis);
        if (shot)
        {
            camPos = shot.localPosition;
            camRot = shot.localRotation;
            originalFov = lens.fieldOfView;
            originalOcclusion = lens.useOcclusionCulling;
            lens.useOcclusionCulling = false;
            foreach (var r in player.GetComponentsInChildren<Renderer>())
                if (r.enabled) { hidden.Add(r); r.enabled = false; }
        }
        keyLight = new GameObject("Curator portrait light").AddComponent<Light>();
        keyLight.type = LightType.Point;
        keyLight.color = new Color(1, .76f, .48f);
        keyLight.range = 4;
        keyLight.transform.position = centre + axis * 1.25f + Vector3.up * .95f + curator.right * .55f;
    }

    static float Clearance(Transform curator, Vector3 aim, Vector3 direction)
    {
        float clear = 4.2f;
        foreach (var hit in Physics.SphereCastAll(aim, .22f, direction, clear, Physics.DefaultRaycastLayers,
                     QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(curator))
                clear = Mathf.Min(clear, Mathf.Max(0, hit.distance - .12f));
        return clear;
    }

    public void Step(float time)
    {
        float u = Mathf.SmoothStep(0, 1, time / Seconds);
        keyLight.intensity = Mathf.Lerp(.4f, 4.4f, Mathf.Clamp01(time * 1.8f));
        if (!shot) return;
        Vector3 aim = centre + Vector3.up * Mathf.Lerp(-.09f, .39f, u);
        Vector3 position = aim + axis * (length * Mathf.Lerp(1, .61f, u));
        shot.SetPositionAndRotation(position, Quaternion.LookRotation(aim - position));
        lens.fieldOfView = Mathf.Lerp(54, 36, u);
    }

    public void End()
    {
        if (keyLight) Object.Destroy(keyLight.gameObject);
        if (lens)
        {
            lens.fieldOfView = originalFov;
            lens.useOcclusionCulling = originalOcclusion;
        }
        foreach (var r in hidden)
            if (r) r.enabled = true;
        hidden.Clear();
        if (shot) shot.SetLocalPositionAndRotation(camPos, camRot);
    }
}
