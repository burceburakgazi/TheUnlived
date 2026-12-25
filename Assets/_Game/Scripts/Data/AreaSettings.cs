using System;
using UnityEngine;

[CreateAssetMenu(menuName = "The Unlived/Area Settings")]
public sealed class AreaSettings : ScriptableObject
{
    [Serializable]
    public struct Area
    {
        public string title;
        public string subtitle;
        public Vector3 centre;
        public Vector3 size;
        public Color light;
    }

    public Area[] areas;
    [Min(0f)] public float lightIntensity = 2.2f;
}
