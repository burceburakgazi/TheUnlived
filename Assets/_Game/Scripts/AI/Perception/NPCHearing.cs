
using System;
using UnityEngine;

public class NPCHearing : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField]
    private NPCConfig config;

    [Header("References")]
    [SerializeField]
    private Transform earPoint;

    [Header("Acoustic Settings")]
    [SerializeField]
    private LayerMask obstructionMask = ~0;

    [SerializeField, Range(0f, 1f)]
    private float obstructedNoiseMultiplier = 0.65f;

    [SerializeField, Min(0.1f)]
    private float hearingMemoryDuration = 5f;

    [Header("Debug")]
    [SerializeField]
    private bool logHeardNoise = true;

    [Header("Runtime Debug")]
    [SerializeField]
    private bool hasRecentNoise;

    [SerializeField]
    private Vector3 lastHeardPosition;

    [SerializeField]
    private float lastHeardDistance;

    [SerializeField]
    private float lastHeardStrength;

    [SerializeField]
    private NoiseType lastHeardType;

    [SerializeField]
    private bool lastNoiseObstructed;

    private float lastHeardTime = -100f;

    public bool HasRecentNoise =>
        hasRecentNoise;

    public Vector3 LastHeardPosition =>
        lastHeardPosition;

    public float LastHeardStrength =>
        lastHeardStrength;

    public NoiseType LastHeardType =>
        lastHeardType;

    public event Action<NoiseEvent> OnNoiseHeard;

    private void OnEnable()
    {
        NoiseSystem.OnNoiseEmitted += HandleNoise;
    }

    private void OnDisable()
    {
        NoiseSystem.OnNoiseEmitted -= HandleNoise;

        hasRecentNoise = false;
    }

    private void Start()
    {
        if (config == null || earPoint == null)
        {
            Debug.LogError(
                "NPC HEARING: Missing references.",
                this
            );

            enabled = false;
            return;
        }

        Debug.Log(
            config.npcName +
            ": Hearing initialized."
        );
    }

    private void Update()
    {
        if (!hasRecentNoise)
        {
            return;
        }

        if (Time.time - lastHeardTime >
            hearingMemoryDuration)
        {
            hasRecentNoise = false;
        }
    }

    private void HandleNoise(NoiseEvent noise)
    {
        if (config == null || earPoint == null)
        {
            return;
        }

        if (noise.Source != null &&
            (noise.Source.transform == transform ||
             noise.Source.transform.IsChildOf(transform)))
        {
            return;
        }

        Vector3 direction =
            noise.Position - earPoint.position;

        float distance = direction.magnitude;

        // Metal ringing on marble carries further than footsteps do.
        float effectiveRange = noise.Type == NoiseType.ObjectImpact
            ? noise.Radius
            : Mathf.Min(noise.Radius, config.hearingRange);

        if (effectiveRange <= 0f ||
            distance > effectiveRange)
        {
            return;
        }

        bool obstructed =
            IsNoiseObstructed(noise, direction);

        if (obstructed)
        {
            effectiveRange *=
                obstructedNoiseMultiplier;
        }

        if (effectiveRange <= 0f ||
            distance > effectiveRange)
        {
            return;
        }

        float strength = Mathf.Clamp01(
            1f - distance / effectiveRange
        );

        bool shouldReplaceNoise =
            !hasRecentNoise ||
            Time.time - lastHeardTime > 0.5f ||
            strength >= lastHeardStrength;

        if (!shouldReplaceNoise)
        {
            return;
        }

        hasRecentNoise = true;

        lastHeardPosition = noise.Position;
        lastHeardDistance = distance;
        lastHeardStrength = strength;
        lastHeardType = noise.Type;
        lastNoiseObstructed = obstructed;
        lastHeardTime = Time.time;

        if (logHeardNoise)
        {
            Debug.Log(
                config.npcName +
                ": NOISE DETECTED | " +
                noise.Type +
                " | Distance: " +
                distance.ToString("F2") +
                " | Strength: " +
                strength.ToString("F2")
            );
        }

        OnNoiseHeard?.Invoke(noise);
    }

    private bool IsNoiseObstructed(
        NoiseEvent noise,
        Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
        {
            return false;
        }

        RaycastHit[] hits = Physics.RaycastAll(
            earPoint.position,
            direction.normalized,
            direction.magnitude,
            obstructionMask,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform =
                hit.collider.transform;

            if (hitTransform == transform ||
                hitTransform.IsChildOf(transform))
            {
                continue;
            }

            if (noise.Source != null &&
                (hitTransform == noise.Source.transform ||
                 hitTransform.IsChildOf(
                     noise.Source.transform)))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    public void ClearRecentNoise()
    {
        hasRecentNoise = false;
        lastHeardStrength = 0f;
    }

    private void OnDrawGizmosSelected()
    {
        if (config == null ||
            earPoint == null ||
            !config.showDebugGizmos)
        {
            return;
        }

        Gizmos.color =
            new Color(0.3f, 0.7f, 1f, 0.55f);

        Gizmos.DrawWireSphere(
            earPoint.position,
            config.hearingRange
        );

        if (!Application.isPlaying ||
            !hasRecentNoise)
        {
            return;
        }

        Gizmos.color = Color.yellow;

        Gizmos.DrawLine(
            earPoint.position,
            lastHeardPosition
        );

        Gizmos.DrawWireSphere(
            lastHeardPosition,
            0.4f
        );
    }
}
