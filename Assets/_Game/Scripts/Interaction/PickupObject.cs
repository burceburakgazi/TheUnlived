
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class PickupObject : Interactable
{
    public static event System.Action<PickupObject> PickedUp;

    private Rigidbody objectRigidbody;
    private Collider objectCollider;

    private Transform originalParent;
    private Transform anchorParent;

    public bool IsHeld { get; private set; }
    public bool IsAnchored { get; private set; }
    public bool IsSocketed { get; private set; }

    public bool CanRetrieveFromSocket =>
        originalParent == null ||
        originalParent.gameObject.activeInHierarchy;

    private void Awake()
    {
        objectRigidbody = GetComponent<Rigidbody>();
        objectCollider = GetComponent<Collider>();

        originalParent = transform.parent;
    }

    public override void Interact()
    {
        Debug.Log("Pickup object selected: " + gameObject.name);
    }

    public void SetAnchor(bool anchored, Transform anchorRoot)
    {
        IsAnchored = anchored;
        anchorParent = anchorRoot;
    }

    public bool CanRemoveAnchor(
        RealityType currentReality,
        RealityManager realityManager)
    {
        return originalParent == null ||
            realityManager.IsParentInReality(
                originalParent, currentReality);
    }

    public void PickUp(Transform holdPoint)
    {
        if (IsHeld)
            return;

        IsHeld = true;
        IsSocketed = false;

        objectRigidbody.useGravity = false;

        if (!objectRigidbody.isKinematic)
        {
            objectRigidbody.linearVelocity = Vector3.zero;
            objectRigidbody.angularVelocity = Vector3.zero;
        }

        objectRigidbody.isKinematic = true;
        objectCollider.enabled = false;

        transform.SetParent(holdPoint, true);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        Debug.Log("Object picked up: " + gameObject.name);
        PickedUp?.Invoke(this);
    }

    public void Drop()
    {
        if (!IsHeld)
            return;

        IsHeld = false;
        IsSocketed = false;

        Transform targetParent = IsAnchored
            ? anchorParent
            : originalParent;

        transform.SetParent(targetParent, true);

        objectCollider.enabled = true;
        objectRigidbody.isKinematic = false;
        objectRigidbody.useGravity = true;

        objectRigidbody.linearVelocity = Vector3.zero;
        objectRigidbody.angularVelocity = Vector3.zero;

        Debug.Log("Object dropped: " + gameObject.name);
    }

    public bool PlaceInSocket(Transform snapPoint)
    {
        if (!IsHeld || IsAnchored || snapPoint == null)
            return false;

        IsHeld = false;
        IsSocketed = true;

        objectRigidbody.useGravity = false;

        if (!objectRigidbody.isKinematic)
        {
            objectRigidbody.linearVelocity = Vector3.zero;
            objectRigidbody.angularVelocity = Vector3.zero;
        }

        objectRigidbody.isKinematic = true;
        objectCollider.enabled = false;

        transform.SetParent(snapPoint, true);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        Debug.Log("Object snapped into socket: " + gameObject.name);

        return true;
    }
}
