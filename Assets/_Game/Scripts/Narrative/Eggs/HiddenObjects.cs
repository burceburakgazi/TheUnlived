using UnityEngine;

// The book, the folded note, the ticket and the badge.
public sealed class HiddenObjects : MonoBehaviour
{
    Material surface;

    public void Build(Material sample)
    {
        surface = sample;
        BuildBook();
        BuildArtistNote();
        BuildTicket();
        BuildBadge();
    }

    GameObject Part(Transform parent, PrimitiveType type, Vector3 at, Vector3 size, Color color)
    {
        var part = GameObject.CreatePrimitive(type);
        Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = at;
        part.transform.localScale = size;
        if (surface)
        {
            var material = new Material(surface);
            material.mainTexture = null;
            material.color = color;
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * .18f);
            material.EnableKeyword("_EMISSION");
            part.GetComponent<Renderer>().material = material;
        }
        return part;
    }

    // Sits in the row on the middle shelf, pulled out a little, in place of one of the plain books.
    void BuildBook()
    {
        foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
        {
            var p = renderer.transform.position;
            if (renderer.name == "Spine" && Mathf.Abs(p.z - 38.35f) < .04f && Mathf.Abs(p.y - 1.227f) < .1f &&
                Mathf.Abs(p.x - 9.127f) < .1f)
                renderer.enabled = false;
        }
        var t = EggKit.Spot(transform, "Signed book", new Vector3(9.066f, 1.078f, 38.35f), 90, new Vector3(.095f, .31f, .18f),
            new Vector3(0, .155f, -.077f), "[E] Take a closer look", () => MuseumEasterEggs.Found(MuseumEasterEggs.Egg.Shelf));
        var leather = MuseumProps.Tinted(surface, new Color32(124, 34, 46, 255), .08f, .35f);
        var gold = MuseumProps.Tinted(surface, new Color32(226, 188, 112, 255), .3f, .6f);
        var pages = MuseumProps.Tinted(surface, new Color32(232, 218, 184, 255), .05f, .1f);

        // Page block between two boards, with a rounded leather spine facing the room.
        MuseumProps.Piece(t, PrimitiveType.Cube, pages, new Vector3(0, .15f, .012f), new Vector3(.07f, .288f, .245f));
        foreach (float x in new[] { -.04f, .04f })
            MuseumProps.Piece(t, PrimitiveType.Cube, leather, new Vector3(x, .152f, .005f), new Vector3(.011f, .304f, .272f));
        MuseumProps.Prism(t, leather, MuseumProps.RoundedRect(.091f, .034f, .015f), .304f,
            new Vector3(0, .152f, -.128f), new Vector3(90, 0, 0));
        foreach (float y in new[] { .035f, .06f, .235f, .27f })
            MuseumProps.Piece(t, PrimitiveType.Cube, gold, new Vector3(0, y, -.146f), new Vector3(.082f, .007f, .004f));
        MuseumProps.Piece(t, PrimitiveType.Cube, gold, new Vector3(0, .15f, -.146f), new Vector3(.032f, .032f, .004f),
            new Vector3(0, 0, 45));
        MuseumProps.Piece(t, PrimitiveType.Cube, leather, new Vector3(0, .15f, -.149f), new Vector3(.015f, .015f, .003f),
            new Vector3(0, 0, 45));
    }

    void BuildArtistNote()
    {
        foreach (var renderer in FindObjectsByType<MeshRenderer>())
        {
            var canvas = renderer.transform;
            if (canvas.name != "Low poly painting" || !canvas.parent || canvas.parent.name != "The Kiss") continue;
            var front = canvas.parent.forward;
            var bounds = renderer.bounds;
            float width = Mathf.Max(bounds.size.x, bounds.size.z);
            var at = bounds.center + front * .08f + canvas.parent.right * (width * .42f) +
                     Vector3.down * (bounds.extents.y * .92f);
            var t = EggKit.Spot(transform, "Folded note", at, Quaternion.LookRotation(-front).eulerAngles.y,
                new Vector3(.2f, .2f, .08f), Vector3.zero, "[E] Pull out the folded paper", null);
            var note = Part(t, PrimitiveType.Cube, Vector3.zero, new Vector3(.11f, .14f, .008f),
                new Color32(240, 228, 196, 255));
            note.transform.localRotation = Quaternion.Euler(0, 0, 24);
            var spot = t.GetComponent<MuseumEggSpot>();
            spot.use = () =>
            {
                // The paper slides out of the frame and opens.
                note.transform.localPosition = new Vector3(0f, -.04f, -.07f);
                note.transform.localRotation = Quaternion.identity;
                note.transform.localScale = new Vector3(.19f, .14f, .006f);
                spot.prompt = "[E] Read the note again";
                MuseumFlow116.Sound("Press", .6f);
                MuseumEasterEggs.Found(MuseumEasterEggs.Egg.Artist);
            };
            return;
        }
    }

    void BuildTicket()
    {
        var at = EggKit.Free(new Vector3(.18f, .03f, .12f), new Vector3(7.9f, .11f, 31.2f), new Vector3(8.6f, .11f, 30.9f),
            new Vector3(7.4f, .11f, 32.6f), new Vector3(6.9f, .11f, 31.0f));
        var t = EggKit.Spot(transform, "Unused ticket", at, 68, new Vector3(.34f, .08f, .2f), new Vector3(0, .03f, 0),
            "[E] Pick up the ticket", () => MuseumEasterEggs.Found(MuseumEasterEggs.Egg.Ticket));
        Part(t, PrimitiveType.Cube, new Vector3(0, .006f, 0), new Vector3(.3f, .008f, .15f), new Color32(232, 214, 166, 255));
        Part(t, PrimitiveType.Cube, new Vector3(-.09f, .012f, 0), new Vector3(.012f, .004f, .14f), new Color32(128, 46, 52, 255));
        for (int i = 0; i < 3; i++)
            Part(t, PrimitiveType.Cube, new Vector3(.035f, .012f, .035f - i * .035f), new Vector3(.14f, .004f, .01f),
                new Color32(74, 58, 46, 255));
    }

    // Red enamel staff badge with a gold sunburst, resting tilted on a dark cushion.
    void BuildBadge()
    {
        var at = EggKit.Free(new Vector3(.2f, .08f, .2f), new Vector3(-7.9f, .11f, 42.7f), new Vector3(-9.2f, .11f, 41.8f),
            new Vector3(-6.8f, .11f, 43.0f), new Vector3(-7.4f, .11f, 41.0f));
        var t = EggKit.Spot(transform, "Curator badge", at, 180, new Vector3(.44f, .36f, .44f), new Vector3(0, .18f, 0),
            "[E] Examine the badge", () => MuseumEasterEggs.Found(MuseumEasterEggs.Egg.Curator));

        var red = MuseumProps.Tinted(surface, new Color32(190, 24, 36, 255), .55f, .8f);
        var deep = MuseumProps.Tinted(surface, new Color32(96, 10, 22, 255), .25f, .6f);
        var gold = MuseumProps.Tinted(surface, new Color32(232, 190, 104, 255), .4f, .7f);
        var cushion = MuseumProps.Tinted(surface, new Color32(30, 22, 36, 255), 0f, .05f);
        MuseumProps.Prism(t, cushion, MuseumProps.RoundedRect(.34f, .07f, .03f), .34f, new Vector3(0, .035f, 0));
        MuseumProps.Piece(t, PrimitiveType.Cube, gold, new Vector3(0, .072f, 0), new Vector3(.3f, .004f, .3f));
        MuseumProps.Piece(t, PrimitiveType.Cube, cushion, new Vector3(0, .074f, 0), new Vector3(.285f, .004f, .285f));

        // The medal faces its local -Z and leans back so it can be read from above.
        var medal = new GameObject("Medal").transform;
        medal.SetParent(t, false);
        medal.localPosition = new Vector3(0, .19f, 0);
        medal.localRotation = Quaternion.Euler(35, 0, 0);
        void Disc(Material material, float size, float depth, float z) =>
            MuseumProps.Piece(medal, PrimitiveType.Cylinder, material, new Vector3(0, 0, z),
                new Vector3(size, depth, size), new Vector3(90, 0, 0));
        for (int i = 0; i < 16; i++)
        {
            var turn = Quaternion.Euler(0, 0, i * 22.5f);
            float length = i % 2 == 0 ? .07f : .045f;
            MuseumProps.Piece(medal, PrimitiveType.Cube, gold, turn * new Vector3(0, .085f + length * .3f, 0),
                new Vector3(.018f, length, .012f), turn.eulerAngles);
        }
        Disc(gold, .2f, .012f, 0);
        Disc(red, .17f, .008f, -.012f);
        Disc(gold, .11f, .004f, -.019f);
        Disc(deep, .095f, .004f, -.022f);
        // A keyhole: the mark of the one who keeps the doors.
        MuseumProps.Piece(medal, PrimitiveType.Sphere, gold, new Vector3(0, .012f, -.027f), new Vector3(.032f, .032f, .01f));
        MuseumProps.Prism(medal, gold, MuseumProps.Taper(.03f, .012f, .042f), .006f, new Vector3(0, -.035f, -.028f));
        // Two ribbon tails.
        foreach (float side in new[] { -1f, 1f })
            MuseumProps.Piece(medal, PrimitiveType.Cube, red, new Vector3(side * .045f, -.13f, .012f),
                new Vector3(.045f, .09f, .008f), new Vector3(0, 0, side * 18f));

        var lamp = new GameObject("Badge glow").AddComponent<Light>();
        lamp.transform.SetParent(t, false);
        lamp.transform.localPosition = new Vector3(0, .42f, -.18f);
        lamp.color = new Color(1f, .32f, .28f);
        lamp.range = 1.3f;
        lamp.intensity = 1.6f;
    }
}
