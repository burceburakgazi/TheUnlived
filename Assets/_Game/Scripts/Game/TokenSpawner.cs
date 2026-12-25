using UnityEngine;

// Builds the throwable coins at the points listed in the settings asset.
public sealed class TokenSpawner : MonoBehaviour
{
    Material brass, rim, enamel, gold;

    public void Spawn(ThrowableSettings settings, Material source, CharacterController player)
    {
        brass = MuseumProps.Tinted(source, new Color32(176, 126, 58, 255), .18f, .75f);
        rim = MuseumProps.Tinted(source, new Color32(232, 190, 104, 255), .4f, .8f);
        gold = MuseumProps.Tinted(source, new Color32(255, 222, 150, 255), .6f, .8f);
        enamel = MuseumProps.Tinted(source, new Color32(20, 96, 92, 255), .35f, .85f);
        int layer = LayerMask.NameToLayer("Throwable");
        foreach (var point in settings.spawnPoints)
        {
            var go = new GameObject("Brass coin");
            go.transform.SetParent(transform, false);
            go.transform.position = point;
            if (layer >= 0) go.layer = layer;
            var shape = go.AddComponent<BoxCollider>();
            // A little larger than the coin, so it is easy to aim at on the floor.
            shape.size = new Vector3(.3f, .12f, .3f);
            shape.center = new Vector3(0f, .041f, 0f);
            var token = go.AddComponent<ThrowableToken>();
            token.Setup(settings, player);
            if (player) Physics.IgnoreCollision(shape, player, true);
            Build(go.transform);
        }
    }

    // An Art Deco coin lying flat: reeded edge, raised rim, enamel field and a sunrise on each face.
    void Build(Transform coin)
    {
        Disc(coin, brass, .098f, .024f, 0f);
        for (int i = 0; i < 36; i++)
        {
            var turn = Quaternion.Euler(0, i * 10f, 0);
            MuseumProps.Piece(coin, PrimitiveType.Cube, rim, turn * new Vector3(0, 0, .098f),
                new Vector3(.008f, .022f, .006f), turn.eulerAngles);
        }
        foreach (float side in new[] { 1f, -1f })
        {
            Disc(coin, rim, .09f, .004f, side * .013f);
            Disc(coin, enamel, .074f, .004f, side * .015f);
            float y = side * .018f;
            // Rays rising from a half sun, with a small diamond above.
            for (int ray = -4; ray <= 4; ray++)
            {
                var turn = Quaternion.Euler(0, ray * 21f, 0);
                float length = ray % 2 == 0 ? .046f : .032f;
                MuseumProps.Piece(coin, PrimitiveType.Cube, gold,
                    new Vector3(0, y, -.018f) + turn * new Vector3(0, 0, .016f + length * .5f),
                    new Vector3(.005f, .002f, length), turn.eulerAngles);
            }
            Disc(coin, gold, .019f, .003f, y, -.018f);
            MuseumProps.Piece(coin, PrimitiveType.Cube, gold, new Vector3(0, y, -.048f),
                new Vector3(.017f, .002f, .017f), new Vector3(0, 45, 0));
        }
    }

    // A round, 28-sided plate in the X/Z plane.
    static void Disc(Transform parent, Material material, float radius, float depth, float y, float z = 0f)
    {
        var outline = new Vector2[28];
        for (int i = 0; i < outline.Length; i++)
        {
            float angle = Mathf.PI * 2f * i / outline.Length;
            outline[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        MuseumProps.Prism(parent, material, outline, depth, new Vector3(0, y, z), new Vector3(90, 0, 0));
    }
}
