
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 3f;

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private TMP_Text interactionPromptText;

    private Interactable currentInteractable;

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
                interactionPromptText.text =
                    currentInteractable.InteractionPrompt;

                interactionPromptText.gameObject.SetActive(true);
                return;
            }
        }

        ClearInteraction();
    }

    private void HandleInteraction()
    {
        if (currentInteractable != null &&
            Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            currentInteractable.Interact();
        }
    }

    private void ClearInteraction()
    {
        currentInteractable = null;
        interactionPromptText.gameObject.SetActive(false);
    }
}
