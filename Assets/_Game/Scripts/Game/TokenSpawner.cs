using UnityEngine;

// Builds the throwable tokens at the points listed in the settings asset.
public sealed class TokenSpawner : MonoBehaviour
{
    public void Spawn(ThrowableSettings settings, Material source, CharacterController player)
    {
        var brass = MuseumProps.Tinted(source, new Color32(214, 170, 90, 255), .35f, .7f);
        var enamel = MuseumProps.Tinted(source, new Color32(60, 190, 170, 255), .8f, .6f);
        int layer = LayerMask.NameToLayer("Throwable");
        foreach (var point in settings.spawnPoints)
        {
            var go = new GameObject("Brass token");
            go.transform.SetParent(transform, false);
            go.transform.position = point;
            if (layer >= 0) go.layer = layer;
            var shape = go.AddComponent<SphereCollider>();
            shape.radius = .09f;
            var token = go.AddComponent<ThrowableToken>();
            token.Setup(settings);
            if (player) Physics.IgnoreCollision(shape, player, true);

            MuseumProps.Piece(go.transform, PrimitiveType.Sphere, brass, Vector3.zero, Vector3.one * .14f);
            MuseumProps.Piece(go.transform, PrimitiveType.Cylinder, brass, Vector3.zero, new Vector3(.18f, .012f, .18f));
            MuseumProps.Piece(go.transform, PrimitiveType.Sphere, enamel, new Vector3(0, .065f, 0), Vector3.one * .05f);
        }
    }
}
