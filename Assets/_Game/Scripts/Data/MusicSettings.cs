using UnityEngine;

[CreateAssetMenu(menuName = "The Unlived/Music Settings")]
public sealed class MusicSettings : ScriptableObject
{
    [Range(0f, 1f)] public float calmVolume = .35f;
    [Range(0f, 1f)] public float tensionVolume = .6f;
    [Min(.1f)] public float fadeSeconds = 1.5f;
}
