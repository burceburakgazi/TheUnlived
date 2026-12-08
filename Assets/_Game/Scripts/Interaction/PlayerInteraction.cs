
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
    [SerializeField] private RealityAnchor realityAnchor;
    [SerializeField] private RealityManager realityManager;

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

        DetectInteractable();

        if (heldObject != null)
        {
            HandleAnchorInput();
            HandleHeldObject();
            return;
        }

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
                ShowPrompt(currentInteractable.InteractionPrompt);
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

            ShowPrompt("Press E to Drop | Q to Anchor");
        }
        else
        {
            currentInteractable.Interact();
        }
    }

    private void HandleAnchorInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null ||
            !keyboard.qKey.wasPressedThisFrame)
        {
            return;
        }

        if (heldObject.IsAnchored &&
            !heldObject.CanRemoveAnchor(
                realityManager.CurrentReality,
                realityManager))
        {
            Debug.Log(
                "Return to the original reality before removing the anchor."
            );

            return;
        }

        realityAnchor.ToggleAnchor(heldObject);
    }

    private void HandleHeldObject()
    {
        Keyboard keyboard = Keyboard.current;

        bool pressedE = keyboard != null &&
            keyboard.eKey.wasPressedThisFrame;

        if (currentInteractable is RealityTerminal terminal)
        {
            if (heldObject.IsAnchored)
            {
                ShowPrompt("E: Switch Reality | Object Anchored");

                if (pressedE)
                    terminal.Interact();
            }
            else
            {
                ShowPrompt("Press Q to Anchor Before Switching");
            }

            return;
        }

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

        if (blocked)
        {
            ShowPrompt("Not Enough Space");
            return;
        }

        ShowPrompt(
            heldObject.IsAnchored
                ? "E: Drop | Q: Remove Anchor"
                : "E: Drop | Q: Anchor"
        );

        if (pressedE)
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
