using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Gallery dressing done at run time: Lucia's paintings for each reality, and upholstered benches
// where the sculptures stood. The scene file is not changed.
public sealed class MuseumDecor : MonoBehaviour
{
    // Frames in the scene, in the same order as the picture files 1-6.
    static readonly string[] Frames =
    {
        "Mona Lisa", "The Scream", "The Kiss", "Girl with a Pearl Earring", "The Great Wave", "The Starry Night"
    };
    static readonly string[] Statues =
    {
        "David - Renaissance Study", "Venus - Marble Study",
        "Winged Victory - Marble Study", "The Philosopher - Bronze Bust"
    };

    readonly List<Material> canvases = new List<Material>();
    readonly List<int> pictureOf = new List<int>();
    Texture2D[] writer, bookseller;
    RealityManager manager;
    bool shownA, shown;

    public void Install(RealityManager reality)
    {
        manager = reality;
        writer = new Texture2D[6];
        bookseller = new Texture2D[6];
        for (int i = 0; i < 6; i++)
        {
            writer[i] = Resources.Load<Texture2D>("Art/A" + (i + 1));
            bookseller[i] = Resources.Load<Texture2D>("Art/B" + (i + 1));
        }
        var all = FindObjectsByType<Transform>(FindObjectsInactive.Include);
        foreach (var t in all)
        {
            int frame = System.Array.IndexOf(Frames, t.name);
            if (frame >= 0) Hang(t, frame);
        }
        foreach (var t in all)
            if (System.Array.IndexOf(Statues, t.name) >= 0 && t.gameObject.activeInHierarchy)
                Replace(t);
    }

    void Hang(Transform frame, int index)
    {
        var canvas = frame.Find("Low poly painting");
        if (canvas && canvas.TryGetComponent<Renderer>(out var view))
        {
            canvases.Add(view.material);
            pictureOf.Add(index);
        }
        // Old name plates no longer match the pictures.
        foreach (Transform child in frame)
            if (child.name == "Museum label" || child.name == "Inscription") child.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (!manager) return;
        bool a = manager.CurrentReality == RealityType.A;
        if (shown && a == shownA) return;
        shown = true;
        shownA = a;
        for (int i = 0; i < canvases.Count; i++)
        {
            var picture = (a ? writer : bookseller)[pictureOf[i]];
            if (!picture) continue;
            var material = canvases[i];
            material.mainTexture = picture;
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", picture);
            if (material.HasProperty("_EmissionMap") && material.GetTexture("_EmissionMap"))
                material.SetTexture("_EmissionMap", picture);
        }
    }

    void Replace(Transform statue)
    {
        var wood = Find(statue, "Plinth foot");
        var brass = Find(statue, "Banded capital") ?? Find(statue, "Plinth brass");
        var stone = Find(statue, "Gallery plinth") ?? Find(statue, "Plinth");
        statue.gameObject.SetActive(false);
        if (!wood) return;
        if (!brass) brass = MuseumProps.Tinted(wood, new Color32(196, 156, 84, 255), .08f, .6f);
        var cloth = stone ? stone : wood;
        var velvet = MuseumProps.Tinted(cloth, new Color32(30, 104, 100, 255), .06f, .08f);
        var piping = MuseumProps.Tinted(cloth, new Color32(16, 62, 62, 255), 0f, .1f);

        var bench = new GameObject("Gallery bench").transform;
        bench.SetParent(transform, false);
        bench.SetPositionAndRotation(statue.position, statue.rotation);
        Bench(bench, wood, brass, velvet, piping);

        var size = new Vector3(1.86f, .72f, .66f);
        var box = bench.gameObject.AddComponent<BoxCollider>();
        box.size = size;
        box.center = new Vector3(0, size.y * .5f, 0);
        var obstacle = bench.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.size = size;
        obstacle.center = box.center;
        obstacle.carving = true;
    }

    static Material Find(Transform root, string name)
    {
        var child = root.Find(name);
        return child && child.TryGetComponent<Renderer>(out var r) ? r.sharedMaterial : null;
    }

    // Art Deco gallery bench: tapered walnut legs with brass shoes, inlaid apron, three tufted
    // velvet cushions and rolled ends finished with brass sunbursts. Length runs along local X.
    static void Bench(Transform t, Material wood, Material brass, Material velvet, Material piping)
    {
        foreach (float x in new[] { -.74f, .74f })
        foreach (float z in new[] { -.22f, .22f })
        {
            MuseumProps.Prism(t, wood, MuseumProps.Taper(.055f, .1f, .27f), .08f, new Vector3(x, .045f, z));
            MuseumProps.Prism(t, brass, MuseumProps.Taper(.074f, .062f, .05f), .094f, new Vector3(x, 0, z));
            MuseumProps.Piece(t, PrimitiveType.Cube, brass, new Vector3(x, .295f, z), new Vector3(.12f, .022f, .1f));
        }
        // Low stretcher between the legs.
        MuseumProps.Piece(t, PrimitiveType.Cube, wood, new Vector3(0, .13f, 0), new Vector3(1.48f, .035f, .05f));
        foreach (float x in new[] { -.74f, .74f })
            MuseumProps.Piece(t, PrimitiveType.Cube, wood, new Vector3(x, .13f, 0), new Vector3(.04f, .035f, .44f));

        // Apron with a brass line and three inlaid diamonds on both long sides.
        MuseumProps.Prism(t, wood, MuseumProps.RoundedRect(1.66f, .11f, .025f), .56f, new Vector3(0, .36f, 0));
        foreach (float side in new[] { -1f, 1f })
        {
            float z = side * .283f;
            MuseumProps.Piece(t, PrimitiveType.Cube, brass, new Vector3(0, .398f, z), new Vector3(1.58f, .012f, .008f));
            MuseumProps.Piece(t, PrimitiveType.Cube, brass, new Vector3(0, .322f, z), new Vector3(1.58f, .006f, .008f));
            foreach (float x in new[] { -.5f, 0f, .5f })
                MuseumProps.Piece(t, PrimitiveType.Cube, brass, new Vector3(x, .36f, z),
                    new Vector3(.042f, .042f, .008f), new Vector3(0, 0, 45));
        }

        // Seat cushions, rounded across their depth, with piping and buttons.
        var profile = MuseumProps.RoundedRect(.58f, .12f, .05f);
        for (int i = -1; i <= 1; i++)
        {
            float x = i * .47f;
            MuseumProps.Prism(t, velvet, profile, .455f, new Vector3(x, .475f, 0), new Vector3(0, 90, 0));
            foreach (float z in new[] { -.291f, .291f })
                MuseumProps.Piece(t, PrimitiveType.Cylinder, piping, new Vector3(x, .475f, z),
                    new Vector3(.014f, .222f, .014f), new Vector3(0, 0, 90));
            foreach (float bx in new[] { -.11f, .11f })
            foreach (float bz in new[] { -.11f, .11f })
                MuseumProps.Piece(t, PrimitiveType.Sphere, piping, new Vector3(x + bx, .534f, bz),
                    new Vector3(.034f, .016f, .034f));
        }

        // Rolled arm cushions with brass discs and fan-shaped rays on their ends.
        foreach (float x in new[] { -.8f, .8f })
        {
            MuseumProps.Piece(t, PrimitiveType.Cylinder, velvet, new Vector3(x, .575f, 0),
                new Vector3(.19f, .29f, .19f), new Vector3(90, 0, 0));
            foreach (float side in new[] { -1f, 1f })
            {
                float z = side * .295f;
                MuseumProps.Piece(t, PrimitiveType.Cylinder, brass, new Vector3(x, .575f, z),
                    new Vector3(.2f, .008f, .2f), new Vector3(90, 0, 0));
                MuseumProps.Piece(t, PrimitiveType.Cylinder, wood, new Vector3(x, .575f, z + side * .006f),
                    new Vector3(.155f, .006f, .155f), new Vector3(90, 0, 0));
                for (int ray = -3; ray <= 3; ray++)
                {
                    var turn = Quaternion.Euler(0, 0, ray * 26f);
                    MuseumProps.Piece(t, PrimitiveType.Cube, brass,
                        new Vector3(x, .545f, z + side * .013f) + turn * new Vector3(0, .036f, 0),
                        new Vector3(.01f, .068f, .006f), turn.eulerAngles);
                }
                MuseumProps.Piece(t, PrimitiveType.Sphere, brass, new Vector3(x, .545f, z + side * .014f),
                    Vector3.one * .03f);
            }
            MuseumProps.Prism(t, wood, MuseumProps.Taper(.11f, .14f, .1f), .5f, new Vector3(x, .39f, 0));
        }
    }
}
