
using UnityEngine;
using UnityEngine.Events;

public class CausalityEngine : MonoBehaviour
{
    [Header("Socket References")]
    [SerializeField] private OrbSocket socketA;
    [SerializeField] private OrbSocket socketB;
    [SerializeField] private OrbSocket socketC;

    [Header("Visual Feedback")]
    [SerializeField] private Renderer[] energyRenderers;

    [SerializeField, ColorUsage(false, true)]
    private Color idleColor = new Color(0.85f, 0.15f, 1f);

    [SerializeField, ColorUsage(false, true)]
    private Color incorrectColor = new Color(1f, 0.02f, 0.02f);

    [SerializeField, ColorUsage(false, true)]
    private Color successColor = new Color(0.02f, 1f, 0.4f);

    [SerializeField, Min(0f)]
    private float emissionIntensity = 3f;

    [Header("Puzzle Events")]
    [SerializeField] private UnityEvent onPuzzleSolved;

    private MaterialPropertyBlock propertyBlock;

    private static readonly int EmissionColorId =
        Shader.PropertyToID("_EmissionColor");

    private static readonly int BaseColorId =
        Shader.PropertyToID("_BaseColor");

    public bool IsSolved { get; private set; }

    private bool completionTriggered;


private void Awake()
{
    FindEnergyRenderers();
}

private void FindEnergyRenderers()
{
    Renderer[] allRenderers =
        GetComponentsInChildren<Renderer>(true);

    var detectedRenderers =
        new System.Collections.Generic.List<Renderer>();

    foreach (Renderer targetRenderer in allRenderers)
    {
        foreach (Material material in targetRenderer.sharedMaterials)
        {
            if (material == null)
                continue;

            string materialName = material.name;

            if (materialName.StartsWith("MAT_CE_MagentaEnergy") ||
                materialName.StartsWith("MAT_CE_IntenseMagenta") ||
                materialName.StartsWith("MAT_CE_CrystalGlow"))
            {
                detectedRenderers.Add(targetRenderer);
                break;
            }
        }
    }

    if (detectedRenderers.Count > 0)
    {
        energyRenderers = detectedRenderers.ToArray();
    }

    Debug.Log(
        "Energy renderers configured: " +
        energyRenderers.Length
    );
}

    private void OnEnable()
    {
        if (socketA != null)
            socketA.OnSocketChanged += HandleSocketChanged;

        if (socketB != null)
            socketB.OnSocketChanged += HandleSocketChanged;

        if (socketC != null)
            socketC.OnSocketChanged += HandleSocketChanged;

        ValidateSequence();
    }

    private void OnDisable()
    {
        if (socketA != null)
            socketA.OnSocketChanged -= HandleSocketChanged;

        if (socketB != null)
            socketB.OnSocketChanged -= HandleSocketChanged;

        if (socketC != null)
            socketC.OnSocketChanged -= HandleSocketChanged;
    }

    private void HandleSocketChanged(OrbSocket changedSocket)
    {
        ValidateSequence();
    }

    public void ValidateSequence()
    {
        if (socketA == null ||
            socketB == null ||
            socketC == null)
        {
            Debug.LogWarning(
                "Causality Engine socket references are missing."
            );

            return;
        }

        bool allOccupied =
            socketA.IsOccupied &&
            socketB.IsOccupied &&
            socketC.IsOccupied;

        if (!allOccupied)
        {
            IsSolved = false;

            SetEnergyColor(idleColor);

            return;
        }

        bool correctSequence =
            socketA.HasCorrectOrb() &&
            socketB.HasCorrectOrb() &&
            socketC.HasCorrectOrb();

        IsSolved = correctSequence;

        if (correctSequence)
        {
            SetEnergyColor(successColor);

            Debug.Log("CAUSALITY RESTORED");

            if (!completionTriggered)
            {
                completionTriggered = true;

                onPuzzleSolved?.Invoke();
            }
        }
        else
        {
            SetEnergyColor(incorrectColor);

            Debug.Log("INVALID CAUSAL SEQUENCE");
        }
    }

    private void SetEnergyColor(Color color)
    {
        if (energyRenderers == null)
            return;

        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();

        foreach (Renderer energyRenderer in energyRenderers)
        {
            if (energyRenderer == null)
                continue;

            energyRenderer.GetPropertyBlock(propertyBlock);

            propertyBlock.SetColor(
                BaseColorId,
                color
            );

            propertyBlock.SetColor(
                EmissionColorId,
                color * emissionIntensity
            );

            energyRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
