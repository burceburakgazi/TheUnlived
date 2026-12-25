using UnityEngine;

[CreateAssetMenu(menuName = "The Unlived/Throwable Settings")]
public sealed class ThrowableSettings : ScriptableObject
{
    [Min(1f)] public float throwSpeed = 9f;
    [Min(0f)] public float lift = 1.5f;
    [Min(0f)] public float minImpactSpeed = 2f;
    [Tooltip("How far the Curator and Echo can hear a landing token.")]
    [Min(1f)] public float noiseRadius = 12f;
    public Vector3[] spawnPoints;
}
