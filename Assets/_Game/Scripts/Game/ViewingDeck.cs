using TMPro;
using UnityEngine;
using UnityEngine.AI;

// A low viewing gallery against the west wall with a ramp at each end. It gives the player
// sloped ground to walk, a place to throw coins from and a longer look across the room.
public sealed class ViewingDeck : MonoBehaviour
{
    const float Height = .6f, Run = 2.2f, Width = 2f, Length = 3.6f;

    public void Build(Material source, TMP_FontAsset font)
    {
        var stone = MuseumProps.Tinted(source, new Color32(38, 52, 58, 255), .05f, .55f);
        var velvet = MuseumProps.Tinted(source, new Color32(22, 78, 70, 255), .08f, .2f);
        var brass = MuseumProps.Tinted(source, new Color32(205, 164, 92, 255), .2f, .75f);
        transform.position = new Vector3(-10.2f, 0f, 34.6f);

        Solid(MuseumProps.Piece(transform, PrimitiveType.Cube, stone,
            new Vector3(0, Height * .5f, 0), new Vector3(Width, Height, Length)));
        MuseumProps.Piece(transform, PrimitiveType.Cube, velvet,
            new Vector3(0, Height + .004f, 0), new Vector3(Width - .5f, .008f, Length - .2f));
        foreach (float side in new[] { -1f, 1f })
        {
            Ramp(side, stone, velvet);
            MuseumProps.Piece(transform, PrimitiveType.Cube, brass,
                new Vector3(side * (Width * .5f - .02f), Height + .012f, 0), new Vector3(.05f, .025f, Length));
        }

        // Lectern at the wall side of the deck.
        var post = new Vector3(-Width * .5f + .28f, Height, 0);
        Solid(MuseumProps.Piece(transform, PrimitiveType.Cube, stone, post + Vector3.up * .45f,
            new Vector3(.16f, .9f, .16f)));
        MuseumProps.Piece(transform, PrimitiveType.Cube, brass, post + Vector3.up * .93f,
            new Vector3(.34f, .04f, .62f), new Vector3(0, 0, -20f));
        var label = new GameObject("Plaque", typeof(RectTransform), typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        label.transform.SetParent(transform, false);
        label.transform.localPosition = post + new Vector3(.005f, .958f, 0);
        label.transform.localRotation = Quaternion.LookRotation(
            Quaternion.Euler(0, 0, -20f) * Vector3.down, Vector3.left);
        label.rectTransform.sizeDelta = new Vector2(.56f, .26f);
        if (font) label.font = font;
        label.fontSize = .55f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(40, 30, 20, 255);
        label.text = "THE LONG VIEW\n<size=65%>Two lives, one room</size>";

        // NPCs walk around it: the baked NavMesh does not know about run-time scenery.
        var obstacle = gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = new Vector3(0, .5f, 0);
        obstacle.size = new Vector3(Width, 1f, Length + Run * 2f);
        obstacle.carving = true;
        Physics.SyncTransforms();
    }

    void Ramp(float side, Material stone, Material velvet)
    {
        // Wedge profile in the (length, height) plane, high end against the deck.
        float half = Run * .5f;
        var outline = side < 0
            ? new[] { new Vector2(-half, 0), new Vector2(half, 0), new Vector2(half, Height) }
            : new[] { new Vector2(-half, 0), new Vector2(half, 0), new Vector2(-half, Height) };
        float z = side * (Length * .5f + half);
        var wedge = MuseumProps.Prism(transform, stone, outline, Width, new Vector3(0, 0, z), new Vector3(0, -90, 0));
        var shape = wedge.gameObject.AddComponent<MeshCollider>();
        shape.sharedMesh = wedge.GetComponent<MeshFilter>().sharedMesh;
        shape.convex = true;

        float angle = Mathf.Atan2(Height, Run) * Mathf.Rad2Deg;
        MuseumProps.Piece(transform, PrimitiveType.Cube, velvet, new Vector3(0, Height * .5f + .006f, z),
            new Vector3(Width - .5f, .008f, Mathf.Sqrt(Run * Run + Height * Height) - .1f),
            new Vector3(side * angle, 0, 0));
    }

    static void Solid(Transform piece) => piece.gameObject.AddComponent<BoxCollider>();
}
