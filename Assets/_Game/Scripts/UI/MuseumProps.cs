using System.Collections.Generic;
using UnityEngine;

// Small flat-shaded mesh toolkit for furniture made at run time.
public static class MuseumProps
{
    public static Material Tinted(Material source, Color color, float glow = 0f, float smooth = .25f)
    {
        if (!source) return null;
        var material = new Material(source) { mainTexture = null, color = color };
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smooth);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_EmissionColor"))
        {
            material.SetTexture("_EmissionMap", null);
            material.SetColor("_EmissionColor", color * glow);
            material.EnableKeyword("_EMISSION");
        }
        return material;
    }

    public static Transform Piece(Transform parent, PrimitiveType type, Material material,
        Vector3 at, Vector3 size, Vector3 turn = default)
    {
        var part = GameObject.CreatePrimitive(type);
        Object.Destroy(part.GetComponent<Collider>());
        var t = part.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        t.localScale = size;
        t.localRotation = Quaternion.Euler(turn);
        if (material) part.GetComponent<Renderer>().sharedMaterial = material;
        return t;
    }

    // A convex outline in X/Y (counter-clockwise), given thickness along Z.
    public static Transform Prism(Transform parent, Material material, Vector2[] outline, float depth,
        Vector3 at, Vector3 turn = default)
    {
        var points = new List<Vector3>();
        var triangles = new List<int>();
        int n = outline.Length;
        float half = depth * .5f;

        Vector3 P(int i, float z) => new Vector3(outline[i].x, outline[i].y, z);
        int Add(Vector3 p) { points.Add(p); return points.Count - 1; }

        foreach (float z in new[] { -half, half })
        {
            int first = points.Count;
            for (int i = 0; i < n; i++) Add(P(i, z));
            for (int i = 1; i < n - 1; i++)
            {
                triangles.Add(first);
                triangles.Add(first + (z < 0 ? i + 1 : i));
                triangles.Add(first + (z < 0 ? i : i + 1));
            }
        }
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            int a = Add(P(i, -half)), b = Add(P(j, -half)), c = Add(P(j, half)), d = Add(P(i, half));
            triangles.AddRange(new[] { a, b, c, a, c, d });
        }

        var mesh = new Mesh { name = "Prism" };
        mesh.SetVertices(points);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject("Shape", typeof(MeshFilter), typeof(MeshRenderer));
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = material;
        var t = go.transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        t.localRotation = Quaternion.Euler(turn);
        return t;
    }

    public static Vector2[] RoundedRect(float width, float height, float radius)
    {
        var list = new List<Vector2>();
        var corners = new[]
        {
            new Vector3(width * .5f - radius, -height * .5f + radius, -90f),
            new Vector3(width * .5f - radius, height * .5f - radius, 0f),
            new Vector3(-width * .5f + radius, height * .5f - radius, 90f),
            new Vector3(-width * .5f + radius, -height * .5f + radius, 180f)
        };
        foreach (var c in corners)
            for (int i = 0; i <= 3; i++)
            {
                float angle = (c.z + i * 30f) * Mathf.Deg2Rad;
                list.Add(new Vector2(c.x + Mathf.Cos(angle) * radius, c.y + Mathf.Sin(angle) * radius));
            }
        return list.ToArray();
    }

    // Straight sides with a half-round top; the base sits at y = 0.
    public static Vector2[] Arch(float width, float shoulder)
    {
        float r = width * .5f;
        var list = new List<Vector2> { new Vector2(-r, 0), new Vector2(r, 0) };
        for (int i = 0; i <= 14; i++)
        {
            float angle = Mathf.PI * i / 14f;
            list.Add(new Vector2(Mathf.Cos(angle) * r, shoulder + Mathf.Sin(angle) * r));
        }
        return list.ToArray();
    }

    // Narrow at the bottom, wide at the top; used for furniture legs.
    public static Vector2[] Taper(float bottom, float top, float height) => new[]
    {
        new Vector2(-bottom * .5f, 0), new Vector2(bottom * .5f, 0),
        new Vector2(top * .5f, height), new Vector2(-top * .5f, height)
    };
}
