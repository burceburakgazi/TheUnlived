using System;
using UnityEngine;

// A brass memory coin: pick it up with E, throw it, and the noise where it lands draws attention.
[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public sealed class ThrowableToken : Interactable
{
    public static event Action<Vector3> Landed;

    Rigidbody body;
    BoxCollider shape;
    float heldSince;
    bool held;
    ThrowableSettings settings;
    Vector3 home;
    Collider player;
    bool armed;

    TokenThrower thrower;
    AudioSource ring;

    public override string InteractionPrompt =>
        thrower && thrower.Holding ? "You already carry a coin" : "[E] Take the brass coin";

    public void Setup(ThrowableSettings data, CharacterController walker)
    {
        player = walker;
        thrower = walker ? walker.GetComponent<TokenThrower>() : null;
        settings = data;
        body = GetComponent<Rigidbody>();
        shape = GetComponent<BoxCollider>();
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.mass = .3f;
        home = transform.position;
        ring = gameObject.AddComponent<AudioSource>();
        ring.playOnAwake = false;
        ring.spatialBlend = 1f;
        ring.rolloffMode = AudioRolloffMode.Linear;
        ring.minDistance = 2f;
        ring.maxDistance = 20f;
        ring.dopplerLevel = 0f;
    }

    public override void Interact()
    {
        var player = Camera.main ? Camera.main.GetComponentInParent<TokenThrower>() : null;
        if (!player || player.Holding) return;
        player.Take(this);
        SoundBank.Coin();
    }

    public void Hold(Transform hand)
    {
        armed = false;
        held = true;
        heldSince = Time.time;
        // Interpolation would keep writing the old physics pose over the hand position.
        body.interpolation = RigidbodyInterpolation.None;
        body.isKinematic = true;
        shape.enabled = false;
        transform.SetParent(hand, false);
        transform.localScale = Vector3.one * .7f;
        Carry();
    }

    // Face turned to the player, low on the right, with a slow idle sway.
    void Carry()
    {
        float age = Time.time - heldSince;
        transform.localPosition = new Vector3(.27f, -.19f + Mathf.Sin(age * 2.2f) * .006f, .55f);
        transform.localRotation = Quaternion.Euler(-68f, Mathf.Sin(age * 1.3f) * 14f, 0f);
    }

    void LateUpdate()
    {
        if (held) Carry();
    }

    public void Throw(Vector3 from, Vector3 velocity)
    {
        held = false;
        transform.SetParent(null, true);
        transform.localScale = Vector3.one;
        transform.position = from;
        body.position = from;
        shape.enabled = true;
        // Unity forgets an ignored pair when a collider is switched off, so set it again.
        if (player) Physics.IgnoreCollision(shape, player, true);
        body.isKinematic = false;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.linearVelocity = velocity;
        body.angularVelocity = UnityEngine.Random.insideUnitSphere * 9f;
        armed = true;
    }

    void OnCollisionEnter(Collision hit)
    {
        if (!armed || hit.relativeVelocity.magnitude < settings.minImpactSpeed) return;
        armed = false;
        NoiseSystem.EmitNoise(transform.position, settings.noiseRadius, gameObject, NoiseType.ObjectImpact);
        ring.PlayOneShot(SoundBank.CoinLand, MuseumFlow116.Effects);
        Landed?.Invoke(transform.position);
    }

    void FixedUpdate()
    {
        if (body && !body.isKinematic && transform.position.y < -5f)
        {
            body.linearVelocity = Vector3.zero;
            body.position = home;
        }
    }
}
