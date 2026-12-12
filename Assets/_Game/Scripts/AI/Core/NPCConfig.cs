
using UnityEngine;

[CreateAssetMenu(
    fileName = "NPCConfig",
    menuName = "The Unlived/AI/NPC Configuration"
)]
public class NPCConfig : ScriptableObject
{
    [Header("Identity")]
    public string npcName = "NPC";

    [Header("Movement")]
    [Min(0.1f)]
    public float patrolSpeed = 2f;

    [Min(0.1f)]
    public float investigateSpeed = 2.5f;

    [Min(0.1f)]
    public float chaseSpeed = 4f;

    [Min(0.1f)]
    public float angularSpeed = 360f;

    [Min(0.1f)]
    public float acceleration = 8f;

    [Min(0.05f)]
    public float stoppingDistance = 0.25f;

    [Header("Vision")]
    [Min(0.1f)]
    public float visionRange = 10f;

    [Range(1f, 360f)]
    public float visionAngle = 100f;

    [Min(0.05f)]
    public float perceptionInterval = 0.15f;

    [Header("Hearing")]
    [Min(0f)]
    public float hearingRange = 8f;

    [Header("Behaviour")]
    [Min(0f)]
    public float waypointWaitTime = 2f;

    [Min(0f)]
    public float investigationDuration = 4f;

    [Min(0f)]
    public float lostTargetDuration = 3f;

    [Min(0.1f)]
    public float interactionDistance = 1.5f;

    [Header("Navigation")]
    [Min(0.1f)]
    public float repathInterval = 0.3f;

    [Min(0.1f)]
    public float stuckTimeout = 2f;

    [Header("Animation")]
    [Min(0f)]
    public float animationDampTime = 0.15f;

    [Header("Debug")]
    public bool showDebugGizmos = true;
}
