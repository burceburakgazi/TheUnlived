
using UnityEngine;

public class RealityAnchor : MonoBehaviour
{
    [Header("Anchor References")]
    [SerializeField] private Transform anchoredObjectsRoot;

    public PickupObject AnchoredObject { get; private set; }

    public bool ToggleAnchor(PickupObject target)
    {
        if (target == null || !target.IsHeld)
            return false;

        if (anchoredObjectsRoot == null)
        {
            Debug.LogError("Anchored Objects Root is missing.");
            return false;
        }

        if (AnchoredObject == target)
        {
            target.SetAnchor(false, null);
            AnchoredObject = null;

            Debug.Log("Reality Anchor removed.");

            return true;
        }

        if (AnchoredObject != null)
        {
            Debug.Log("Another object is already anchored.");
            return false;
        }

        AnchoredObject = target;

        target.SetAnchor(true, anchoredObjectsRoot);

        Debug.Log("Reality Anchor activated: " + target.name);

        return true;
    }
}
