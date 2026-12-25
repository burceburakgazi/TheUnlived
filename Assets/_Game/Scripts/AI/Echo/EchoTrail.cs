using UnityEngine;
using UnityEngine.AI;

// Echo's way of showing the way: a few faint lights along the NavMesh path from the player
// towards the goal. It says where to walk, never what to do there.
public sealed class EchoTrail : MonoBehaviour
{
    [Min(.3f)] public float spacing = .9f;
    [Range(3, 30)] public int lights = 12;
    [Min(1f)] public float seconds = 7f;
    [Min(.02f)] public float size = .07f;

    Transform[] motes;
    float shownAt = -100f;
    int used;

    public void Show(Vector3 from, Vector3 to, int areaMask, Material source)
    {
        if (!NavMesh.SamplePosition(from, out var start, 2f, areaMask) ||
            !NavMesh.SamplePosition(to, out var end, 2.5f, areaMask)) return;
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(start.position, end.position, areaMask, path)) return;
        if (motes == null) Build(source);

        // Walk the path corners and drop a light every few steps.
        var corners = path.corners;
        used = 0;
        float next = spacing * 1.5f, travelled = 0f;
        for (int i = 1; i < corners.Length && used < motes.Length; i++)
        {
            float length = Vector3.Distance(corners[i - 1], corners[i]);
            while (next <= travelled + length && used < motes.Length)
            {
                motes[used++].position = Vector3.Lerp(corners[i - 1], corners[i], (next - travelled) / length) +
                                         Vector3.up * .12f;
                next += spacing;
            }
            travelled += length;
        }
        shownAt = Time.time;
    }

    void Build(Material source)
    {
        var glow = MuseumProps.Tinted(source, new Color32(140, 250, 225, 255), 1.6f);
        var root = new GameObject("Echo trail").transform;
        motes = new Transform[lights];
        for (int i = 0; i < motes.Length; i++)
        {
            motes[i] = MuseumProps.Piece(root, PrimitiveType.Sphere, glow, Vector3.zero, Vector3.zero);
            motes[i].gameObject.SetActive(false);
        }
    }

    // A soft pulse runs away from the player, then everything shrinks out.
    void Update()
    {
        if (motes == null) return;
        float age = Time.time - shownAt;
        for (int i = 0; i < motes.Length; i++)
        {
            bool visible = i < used && age < seconds && age > i * .06f;
            if (motes[i].gameObject.activeSelf != visible) motes[i].gameObject.SetActive(visible);
            if (!visible) continue;
            float pulse = .75f + .35f * Mathf.Sin(age * 6f - i * .8f);
            motes[i].localScale = Vector3.one * (size * pulse * Mathf.Clamp01((seconds - age) / 1.5f));
        }
    }
}
