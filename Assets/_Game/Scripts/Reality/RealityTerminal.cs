
using UnityEngine;

public class RealityTerminal : Interactable
{
    [Header("References")]
    [SerializeField] private RealityManager realityManager;

    public override void Interact()
    {
        if (realityManager == null)
        {
            Debug.LogError("Reality Manager is missing.");
            return;
        }

        realityManager.SwitchReality();
    }
}
