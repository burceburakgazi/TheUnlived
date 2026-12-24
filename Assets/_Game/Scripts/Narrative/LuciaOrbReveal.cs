using UnityEngine;

[DisallowMultipleComponent]
public sealed class LuciaOrbReveal : MonoBehaviour
{
    LuciaJournal journal;
    PickupObject pickup;
    Color tint;
    Texture2D texture;
    Sprite sprite;
    Transform halo;
    SpriteRenderer glow;
    Light lamp;
    float elapsed;

    public static void Arm(DecisionOrb orb, LuciaJournal owner, Color color)
    {
        if (!orb || orb.GetComponent<LuciaOrbReveal>()) return;
        if (owner && !owner.GetComponent<LuciaOrbLabels>()) owner.gameObject.AddComponent<LuciaOrbLabels>();
        var fx = orb.gameObject.AddComponent<LuciaOrbReveal>();
        fx.journal = owner;
        fx.pickup = orb.GetComponent<PickupObject>();
        fx.tint = color;
    }

    void Build()
    {
        const int n = 128;
        texture = new Texture2D(n,n,TextureFormat.RGBA32,false);
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[n*n];
        for(int y=0;y<n;y++)
        for(int x=0;x<n;x++)
        {
            float r = new Vector2(x-63.5f,y-63.5f).magnitude/64f;
            float rim = (r-.49f)*39;
            float alpha = Mathf.Clamp01(1-r);
            pixels[y*n+x] = new Color(1,1,1,Mathf.Clamp01(1.5f*alpha*alpha+.65f*Mathf.Exp(-rim*rim)));
        }
        texture.SetPixels32(pixels);
        texture.Apply(false,true);
        sprite = Sprite.Create(texture,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
        halo = new GameObject("Memory halo").transform;
        halo.SetParent(transform,false);
        glow = halo.gameObject.AddComponent<SpriteRenderer>();
        glow.sprite = sprite;
        lamp = halo.gameObject.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = tint;
        lamp.range = 2.1f;
        lamp.shadows = LightShadows.None;
    }

    void LateUpdate()
    {
        if(pickup && (pickup.IsHeld || pickup.IsSocketed))
        {
            if(halo) halo.gameObject.SetActive(false);
            Destroy(this);
            return;
        }
        var cam = Camera.main;
        if(!cam) return;
        if(!halo) { Build(); MuseumFlow116.SoundAt("Shimmer",transform.position,.85f); }
        halo.rotation = cam.transform.rotation;
        Vector3 p = cam.WorldToViewportPoint(transform.position);
        bool visible = p.z>cam.nearClipPlane && p.x>.03f && p.x<.97f && p.y>.04f && p.y<.96f;
        bool free = Time.timeScale>0 && (!journal || (!journal.IsOpen &&
            (!journal.interaction || journal.interaction.isActiveAndEnabled) &&
            (!journal.desk || !journal.desk.manager || !journal.desk.manager.IsTransitioning)));
        if(free) elapsed+=Time.deltaTime;
        float wave = Mathf.Sin(elapsed*Mathf.PI);
        float pulse = wave*wave;
        float diameter = .78f+.48f*pulse;
        Vector3 s = transform.lossyScale;
        halo.localScale = new Vector3(diameter/Mathf.Max(.001f,Mathf.Abs(s.x)),
            diameter/Mathf.Max(.001f,Mathf.Abs(s.y)),1);
        Color c = Color.Lerp(tint,Color.white,.23f*pulse);
        c.a = .52f+.46f*pulse;
        glow.color = c;
        lamp.intensity = 1.1f+5.2f*pulse;
    }

    void OnDestroy()
    {
        if(halo) Destroy(halo.gameObject);
        if(sprite) Destroy(sprite);
        if(texture) Destroy(texture);
    }
}
