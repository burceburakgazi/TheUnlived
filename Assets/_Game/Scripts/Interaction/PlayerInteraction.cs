
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 3f;
    [SerializeField] private float dropCheckRadius = 0.2f;

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private TMP_Text interactionPromptText;
    [SerializeField] private Transform holdPoint;

    private Interactable currentInteractable;
    private PickupObject heldObject;

    private void Start()
    {
        interactionPromptText.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            ClearInteraction();
            return;
        }

        if (heldObject != null)
        {
            HandleHeldObject();
            return;
        }

        DetectInteractable();
        HandleInteraction();
    }

    private void DetectInteractable()
    {
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            currentInteractable =
                hit.collider.GetComponentInParent<Interactable>();

            if (currentInteractable != null)
            {
                ShowPrompt(
                    currentInteractable.InteractionPrompt
                );

                return;
            }
        }

        ClearInteraction();
    }

    private void HandleInteraction()
    {
        Keyboard keyboard = Keyboard.current;

        if (currentInteractable == null ||
            keyboard == null ||
            !keyboard.eKey.wasPressedThisFrame)
        {
            return;
        }

        if (currentInteractable is PickupObject pickupObject)
        {
            heldObject = pickupObject;
            heldObject.PickUp(holdPoint);
            currentInteractable = null;

            ShowPrompt("Press E to Drop");
        }
        else
        {
            currentInteractable.Interact();
        }
    }

    private void HandleHeldObject()
    {
        bool blocked = Physics.CheckSphere(
            holdPoint.position,
            dropCheckRadius,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        ) || Physics.Linecast(
            playerCamera.transform.position,
            holdPoint.position,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        ShowPrompt(
            blocked
                ? "Not Enough Space"
                : "Press E to Drop"
        );

        if (!blocked &&
            Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            heldObject.Drop();
            heldObject = null;

            ClearInteraction();
        }
    }

    private void ShowPrompt(string message)
    {
        interactionPromptText.text = message;
        interactionPromptText.gameObject.SetActive(true);
    }

    private void ClearInteraction()
    {
        currentInteractable = null;
        interactionPromptText.gameObject.SetActive(false);
    }
}
