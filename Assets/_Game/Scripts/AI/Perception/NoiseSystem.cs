
using System;
using UnityEngine;

public enum NoiseType
{
    Footstep,
    Sprint,
    ObjectImpact,
    DeviceActivation,
    RealityTransition
}

public struct NoiseEvent
{
    public Vector3 Position { get; }
    public float Radius { get; }
    public GameObject Source { get; }
    public NoiseType Type { get; }

    public NoiseEvent(
        Vector3 position,
        float radius,
        GameObject source,
        NoiseType type)
    {
        Position = position;
        Radius = radius;
        Source = source;
        Type = type;
    }
}

public static class NoiseSystem
{
    public static event Action<NoiseEvent> OnNoiseEmitted;

    public static void EmitNoise(
        Vector3 position,
        float radius,
        GameObject source,
        NoiseType type)
    {
        if (radius <= 0f)
        {
            return;
        }

        NoiseEvent noise = new NoiseEvent(
            position,
            radius,
            source,
            type
        );

        OnNoiseEmitted?.Invoke(noise);
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration
    )]
    private static void ResetEvents()
    {
        OnNoiseEmitted = null;
    }
}
