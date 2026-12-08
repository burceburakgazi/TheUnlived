
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class PickupObject : Interactable
{
    private Rigidbody objectRigidbody;
    private Collider objectCollider;

    public bool IsHeld { get; private set; }

    private void Awake()
    {
        objectRigidbody = GetComponent<Rigidbody>();
        objectCollider = GetComponent<Collider>();
    }

    public override void Interact()
    {
        Debug.Log("Pickup object selected: " + gameObject.name);
    }

    public void PickUp(Transform holdPoint)
    {
        if (IsHeld)
            return;

        IsHeld = true;

        objectRigidbody.useGravity = false;

        if (!objectRigidbody.isKinematic)
        {
            objectRigidbody.linearVelocity = Vector3.zero;
            objectRigidbody.angularVelocity = Vector3.zero;
        }

        objectRigidbody.isKinematic = true;
        objectCollider.enabled = false;

        transform.SetParent(holdPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        Debug.Log("Object picked up: " + gameObject.name);
    }

    public void Drop()
    {
        if (!IsHeld)
            return;

        IsHeld = false;

        transform.SetParent(null);

        objectCollider.enabled = true;
        objectRigidbody.isKinematic = false;
        objectRigidbody.useGravity = true;

        objectRigidbody.linearVelocity = Vector3.zero;
        objectRigidbody.angularVelocity = Vector3.zero;

        Debug.Log("Object dropped: " + gameObject.name);
    }
}
