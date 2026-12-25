using UnityEngine;

// Columns and pillars were built as scenery only. This gives them colliders at load time, so the
// player and the camera cannot go into them.
public sealed class SolidDecor : MonoBehaviour
{
    static readonly string[] Architecture = { "MuseumEnvironment", "MuseumCover107", "MuseumWalls108" };

    public void Build()
    {
        foreach (var rootName in Architecture)
        {
            var root = GameObject.Find(rootName);
            if (!root) continue;
            foreach (var part in root.GetComponentsInChildren<Transform>())
                if (part.name.StartsWith("Column_")) Column(part);
            foreach (var view in root.GetComponentsInChildren<MeshRenderer>())
                if (IsPost(view)) view.gameObject.AddComponent<BoxCollider>();
        }
        Physics.SyncTransforms();
    }

    // One box as wide as the widest part near the floor, the full height of the column.
    void Column(Transform column)
    {
        if (column.GetComponentInChildren<Collider>()) return;
        Bounds? all = null;
        foreach (var view in column.GetComponentsInChildren<MeshRenderer>())
        {
            var b = view.bounds;
            if (b.min.y > 1f) continue;
            if (all == null) all = b;
            else { var grown = all.Value; grown.Encapsulate(b); all = grown; }
        }
        if (all == null) return;
        var box = new GameObject("Column solid").AddComponent<BoxCollider>();
        box.transform.SetParent(transform, false);
        var size = all.Value.size;
        size.y = 4f;
        box.transform.position = new Vector3(all.Value.center.x, all.Value.min.y + size.y * .5f, all.Value.center.z);
        box.size = size;
    }

    // Tall, narrow, opaque scenery standing on the floor: pillars, borders and pilasters.
    static bool IsPost(MeshRenderer view)
    {
        if (!view.enabled || view.GetComponentInParent<Collider>()) return false;
        if (view.sharedMaterial && view.sharedMaterial.renderQueue >= 3000) return false;
        var b = view.bounds;
        return b.size.y > 1.8f && b.min.y < .7f && Mathf.Max(b.size.x, b.size.z) < 1.8f;
    }
}
