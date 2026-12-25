using System;
using UnityEngine;

// Trigger volume for one part of the museum.
[RequireComponent(typeof(BoxCollider))]
public sealed class AreaZone : MonoBehaviour
{
    public static event Action<AreaZone> Entered;

    public string Title { get; private set; }
    public string Subtitle { get; private set; }
    Light glow;
    float target;

    public void Setup(AreaSettings.Area area, float intensity)
    {
        Title = area.title;
        Subtitle = area.subtitle;
        gameObject.layer = 2; // Ignore Raycast: the zone must not block interaction or NPC sight.
        transform.position = area.centre;
        var box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = area.size;

        glow = new GameObject("Area light").AddComponent<Light>();
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = new Vector3(0, area.size.y * .5f - .4f, 0);
        glow.color = area.light;
        glow.range = 11f;
        glow.intensity = 0f;
        target = intensity;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other is CharacterController && other.GetComponent<TokenThrower>()) Entered?.Invoke(this);
    }

    bool lit;
    void OnEnable() => Entered += Follow;
    void OnDisable() => Entered -= Follow;
    void Follow(AreaZone zone) => lit = zone == this;

    // The light of the area the player is in comes up, which also shows where one room ends.
    void Update()
    {
        if (glow) glow.intensity = Mathf.MoveTowards(glow.intensity, lit ? target : target * .15f, Time.deltaTime * 2f);
    }
}
