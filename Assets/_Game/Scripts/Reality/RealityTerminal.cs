
using UnityEngine;

public class RealityTerminal : Interactable
{
    [Header("References")]
    [SerializeField] private RealityManager realityManager;

    [Header("Socket References")]
    [SerializeField] private OrbSocket socketA;
    [SerializeField] private OrbSocket socketB;

    [Header("Visual Feedback")]

    [SerializeField, ColorUsage(false, true)]
    private Color lockedColor =
        new Color(0.25f, 0.35f, 0.40f);

    [SerializeField, ColorUsage(false, true)]
    private Color incompleteColor =
        new Color(1f, 0.55f, 0.05f);

    [SerializeField, ColorUsage(false, true)]
    private Color incorrectColor =
        new Color(1f, 0.02f, 0.02f);

    [SerializeField, ColorUsage(false, true)]
    private Color activatedColor =
        new Color(0.02f, 0.90f, 1f);

    [SerializeField, Min(0f)]
    private float emissionIntensity = 2.5f;

    private Renderer[] deviceRenderers;
    private MaterialPropertyBlock propertyBlock;

    private static readonly int BaseColorId =
        Shader.PropertyToID("_BaseColor");

    private static readonly int EmissionColorId =
        Shader.PropertyToID("_EmissionColor");

    public bool IsActivated { get; private set; }

    private void Awake()
    {
        deviceRenderers =
            GetComponentsInChildren<Renderer>(true);

        propertyBlock = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (socketA != null)
            socketA.OnSocketChanged += HandleSocketChanged;

        if (socketB != null)
            socketB.OnSocketChanged += HandleSocketChanged;

        ValidateActivation();
    }

    private void OnDisable()
    {
        if (socketA != null)
            socketA.OnSocketChanged -= HandleSocketChanged;

        if (socketB != null)
            socketB.OnSocketChanged -= HandleSocketChanged;
    }

    private void HandleSocketChanged(OrbSocket changedSocket)
    {
        ValidateActivation();
    }

    private void ValidateActivation()
    {
        if (IsActivated)
        {
            SetEnergyColor(activatedColor, emissionIntensity);
            return;
        }

        if (socketA == null || socketB == null)
        {
            Debug.LogWarning(
                "Reality Terminal socket references are missing."
            );

            return;
        }

        if (!socketA.IsOccupied && !socketB.IsOccupied)
        {
            SetEnergyColor(lockedColor, 0.2f);
            return;
        }

        if (!socketA.IsOccupied || !socketB.IsOccupied)
        {
            SetEnergyColor(incompleteColor, emissionIntensity);
            return;
        }

        if (!socketA.HasCorrectOrb() ||
            !socketB.HasCorrectOrb())
        {
            SetEnergyColor(incorrectColor, emissionIntensity);

            Debug.Log("INVALID REALITY ORB COMBINATION");

            return;
        }

        ActivateTerminal();
    }

    private void ActivateTerminal()
    {
        if (IsActivated)
            return;

        IsActivated = true;

        socketA.LockSocket();
        socketB.LockSocket();

        SetEnergyColor(activatedColor, emissionIntensity);

        Debug.Log("REALITY TERMINAL ACTIVATED");
    }

    public string GetTerminalPrompt()
    {
        if (IsActivated)
            return "Press E to Switch Reality";

        if (socketA == null || socketB == null)
            return "Terminal Configuration Missing";

        if (!socketA.IsOccupied && !socketB.IsOccupied)
            return "Terminal Locked - Find Reality Orbs";

        if (!socketA.IsOccupied || !socketB.IsOccupied)
            return "Insert Remaining Reality Orb";

        return "Invalid Reality Orb Combination";
    }

    public override void Interact()
    {
        if (!IsActivated)
        {
            Debug.Log("Reality Terminal is locked.");
            return;
        }

        if (realityManager == null)
        {
            Debug.LogError("Reality Manager is missing.");
            return;
        }

        realityManager.SwitchReality();
    }

    private void SetEnergyColor(Color color, float intensity)
    {
        if (deviceRenderers == null)
            return;

        foreach (Renderer targetRenderer in deviceRenderers)
        {
            if (targetRenderer == null)
                continue;

            Material[] materials = targetRenderer.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];

                if (material == null)
                    continue;

                if (!material.name.StartsWith("MAT_RT_CyanEnergy"))
                    continue;

                propertyBlock.Clear();

                targetRenderer.GetPropertyBlock(
                    propertyBlock, i
                );

                propertyBlock.SetColor(
                    BaseColorId, color
                );

                propertyBlock.SetColor(
                    EmissionColorId,
                    color * intensity
                );

                targetRenderer.SetPropertyBlock(
                    propertyBlock, i
                );
            }
        }
    }
}
