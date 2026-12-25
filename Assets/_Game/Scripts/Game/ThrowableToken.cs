using System;
using UnityEngine;

// A brass token: pick it up with E, throw it, and the noise where it lands draws attention.
[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public sealed class ThrowableToken : Interactable
{
    public static event Action<Vector3> Landed;

    Rigidbody body;
    SphereCollider shape;
    ThrowableSettings settings;
    Vector3 home;
    bool armed;

    public override string InteractionPrompt => "[E] Take the brass token";

    public void Setup(ThrowableSettings data)
    {
        settings = data;
        body = GetComponent<Rigidbody>();
        shape = GetComponent<SphereCollider>();
        body.collisionDetectionMode = CollisionDetectionMode.Continuous;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.mass = .3f;
        home = transform.position;
    }

    public override void Interact()
    {
        var player = Camera.main ? Camera.main.GetComponentInParent<TokenThrower>() : null;
        if (player) player.Take(this);
    }

    public void Hold(Transform hand)
    {
        armed = false;
        body.isKinematic = true;
        shape.enabled = false;
        transform.SetParent(hand, false);
        transform.localPosition = new Vector3(.24f, -.18f, .5f);
    }

    public void Throw(Vector3 from, Vector3 velocity)
    {
        transform.SetParent(null, true);
        transform.position = from;
        shape.enabled = true;
        body.isKinematic = false;
        body.linearVelocity = velocity;
        body.angularVelocity = UnityEngine.Random.insideUnitSphere * 9f;
        armed = true;
    }

    void OnCollisionEnter(Collision hit)
    {
        if (!armed || hit.relativeVelocity.magnitude < settings.minImpactSpeed) return;
        armed = false;
        NoiseSystem.EmitNoise(transform.position, settings.noiseRadius, gameObject, NoiseType.ObjectImpact);
        MuseumFlow116.SoundAt("Press", transform.position, 1f);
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
