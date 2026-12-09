
using UnityEngine;

public enum OrbType
{
    Causality,
    Reality
}

public class DecisionOrb : MonoBehaviour
{
    [Header("Orb Identity")]

    [SerializeField] private string orbId = "amethyst";

    [SerializeField] private OrbType orbType = OrbType.Causality;

    [SerializeField] private string displayName = "Decision Orb";

    [TextArea(2, 5)]
    [SerializeField] private string description;

    [Header("Visual Settings")]

    [SerializeField] private Color orbColor = new Color(
        0.65f, 0.20f, 1.00f
    );

    [SerializeField] private Renderer crystalRenderer;

    [SerializeField, Min(0f)]
    private float emissionIntensity = 1.5f;

    public string OrbId => orbId;
    public OrbType Type => orbType;
    public string DisplayName => displayName;
    public string Description => description;
    public Color OrbColor => orbColor;

    private MaterialPropertyBlock propertyBlock;

    private static readonly int BaseColorId =
        Shader.PropertyToID("_BaseColor");

    private static readonly int EmissionColorId =
        Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        ApplyVisualSettings();
    }

    public bool MatchesId(string expectedId)
    {
        return string.Equals(
            orbId,
            expectedId,
            System.StringComparison.Ordinal
        );
    }

    public void ApplyVisualSettings()
    {
        if (crystalRenderer == null)
        {
            Debug.LogWarning(
                "Crystal renderer is missing on " + name
            );

            return;
        }

        if (propertyBlock == null)
        {
            propertyBlock = new MaterialPropertyBlock();
        }

        crystalRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetColor(
            BaseColorId,
            orbColor
        );

        propertyBlock.SetColor(
            EmissionColorId,
            orbColor * emissionIntensity
        );

        crystalRenderer.SetPropertyBlock(propertyBlock);
    }
}
