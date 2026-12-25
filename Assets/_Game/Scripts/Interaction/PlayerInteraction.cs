using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// Finds what the player is looking at. Sockets and carried items have their own classes.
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

    [Header("Memory References")]
    [SerializeField]
    private MemoryInspectionUI memoryInspectionUI;

    [Header("Interaction UI 119")]
    [SerializeField] private bool useWorldPrompts = true;

    // The UI reads the existing interaction ray and authoritative prompt.
    // It must never run an independent interaction or inspect a second target.
    private Collider aimedCollider;
    private Vector3 aimedPoint;
    internal bool TryGetPromptTarget(out Vector3 point)
    {
        point = aimedPoint;
        if (!aimedCollider || !aimedCollider.gameObject.activeInHierarchy ||
            (currentSocket == null && currentInteractable == null))
            return false;
        if (finalMemory && finalMemory.Carrying)
            return currentInteractable is LuciaFinalTarget;
        if (!heldObject) return true;
        if (currentSocket != null || currentInteractable is RealityTerminal) return true;
        // Only a contextual action at the matching lock/manuscript is world-space.
        // General carry/anchor/return instructions remain in the screen HUD.
        if (interactionPromptText && interactionPromptText.text.StartsWith("[E]"))
            return currentInteractable is LuciaLockedDrawer ||
                   currentInteractable is LuciaManuscript;
        return false;
    }

    private LuciaFinalLetter finalMemory;
    private Interactable currentInteractable;
    private PickupObject heldObject;
    private OrbSocket currentSocket;

    internal DecisionOrb HeldOrb =>
        heldObject != null
            ? heldObject.GetComponent<DecisionOrb>()
            : null;

    private SocketActions sockets;
    private HeldItemActions carried;

    // True while an orb, key, bookmark or the final memory is being carried.
    public bool HandsFull => heldObject || (finalMemory && finalMemory.Carrying);

    internal OrbSocket Socket => currentSocket;
    internal Interactable Target => currentInteractable;
    internal PickupObject Held { get => heldObject; set => heldObject = value; }
    internal Transform HoldPoint => holdPoint;
    internal Camera View => playerCamera;
    internal RealityAnchor Anchor => realityAnchor;
    internal RealityManager Reality => realityManager;
    internal float DropRadius => dropCheckRadius;

    private void Start()
    {
        sockets = new SocketActions(this);
        carried = new HeldItemActions(this);
        interactionPromptText.gameObject.SetActive(false);
        if (useWorldPrompts && playerCamera && interactionPromptText)
        {
            var ui = GetComponent<MuseumInteractionPrompt119>();
            if (!ui) ui = gameObject.AddComponent<MuseumInteractionPrompt119>();
            ui.Initialize(this, playerCamera, interactionPromptText);
        }
    }

    private void Update()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            ClearInteraction();
            return;
        }

        if (realityManager != null &&
            realityManager.IsTransitioning)
        {
            ClearInteraction();
            return;
        }

        if (memoryInspectionUI != null &&
            (memoryInspectionUI.IsOpen ||
             memoryInspectionUI.IsAnimating ||
             memoryInspectionUI.ClosedFrame == Time.frameCount))
        {
            ClearInteraction();
            return;
        }

        DetectInteractable();
        if(finalMemory && finalMemory.Carrying)
        {
            if(!(currentInteractable is LuciaFinalTarget)) ShowPrompt("[R] Return final memory");
            return;
        }

        if (heldObject != null)
        {
            carried.HandleAnchorInput();
        }

        if (currentSocket != null)
        {
            sockets.Tick();
            return;
        }

        if (heldObject != null)
        {
            carried.Tick();
            return;
        }

        HandleInteraction();
    }

    private void DetectInteractable()
    {
        currentSocket = null;
        currentInteractable = null;
        aimedCollider = null;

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
            aimedCollider = hit.collider;
            aimedPoint = hit.point;

            currentSocket =
                hit.collider.GetComponentInParent<OrbSocket>();

            if (currentSocket != null)
            {
                ShowPrompt(
                    currentSocket.GetInteractionPrompt(HeldOrb)
                );

                return;
            }

            currentInteractable =
                hit.collider.GetComponentInParent<Interactable>();

            if (currentInteractable != null)
            {
                if (currentInteractable is LuciaFinalTarget target)
                {
                    finalMemory=target.letter;
                    if(heldObject) return;
                    string text=finalMemory.Aim(target.side);
                    if(finalMemory.Open) ClearInteraction();
                    else ShowPrompt(text);
                }
                else if (currentInteractable is LuciaFinalLetter)
                    ShowPrompt("[E] Read Lucia's letter");
                else if (currentInteractable is RealityTerminal terminal)
                {
                    ShowPrompt(terminal.GetTerminalPrompt());
                }
                else
                {
                    ShowPrompt(
                        currentInteractable.InteractionPrompt
                    );
                }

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

            var brass = heldObject.GetComponent<LuciaBrassKey>();
            if (brass && brass.puzzle)
            {
                brass.puzzle.KeyTaken();
                ShowPrompt("[Q] Anchor brass key | [R] Return to case");
            }
            else if (heldObject.GetComponent<LuciaBookmark>())
                ShowPrompt("[Q] Anchor bookmark | [R] Return to novel");
            else ShowPrompt("Press E to Drop | Q to Anchor");
        }
        else
        {
            currentInteractable.Interact();
            if (currentInteractable is LuciaFinalLetter) ClearInteraction();

            if (memoryInspectionUI != null &&
                memoryInspectionUI.IsOpen)
            {
                ClearInteraction();
            }
        }
    }

    internal void ShowPrompt(string message)
    {
        interactionPromptText.text = message;

        interactionPromptText.gameObject.SetActive(true);
    }

    internal void ClearInteraction()
    {
        currentInteractable = null;
        currentSocket = null;
        aimedCollider = null;

        interactionPromptText.gameObject.SetActive(false);
    }
}
