using UnityEngine;

// Short sparkle on pick-ups and on landing tokens.
public sealed class ParticleBursts : MonoBehaviour
{
    ParticleSystem system;

    public void Setup(Material material)
    {
        system = new GameObject("Burst particles").AddComponent<ParticleSystem>();
        system.transform.SetParent(transform, false);
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.playOnAwake = false;
        main.loop = false;
        main.startLifetime = .7f;
        main.startSpeed = 1.6f;
        main.startSize = .05f;
        main.gravityModifier = .35f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = .08f;
        if (material) system.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        ThrowableToken.Landed += Landed;
        PickupObject.PickedUp += Picked;
    }

    void OnDestroy()
    {
        ThrowableToken.Landed -= Landed;
        PickupObject.PickedUp -= Picked;
    }

    void Landed(Vector3 at) => Burst(at, new Color(1f, .8f, .45f), 18);
    void Picked(PickupObject item) => Burst(item.transform.position, new Color(.55f, 1f, .88f), 24);

    public void Burst(Vector3 at, Color colour, int count)
    {
        var parameters = new ParticleSystem.EmitParams { position = at, startColor = colour, applyShapeToPosition = true };
        system.Emit(parameters, count);
    }
}
