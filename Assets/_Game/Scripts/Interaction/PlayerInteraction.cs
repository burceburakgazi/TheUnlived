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

    private DecisionOrb HeldOrb =>
        heldObject != null
            ? heldObject.GetComponent<DecisionOrb>()
            : null;

    private void Start()
    {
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
            HandleAnchorInput();
        }

        if (currentSocket != null)
        {
            HandleSocketInteraction();
            return;
        }

        if (heldObject != null)
        {
            HandleHeldObject();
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

    private void HandleSocketInteraction()
    {
        if (currentSocket.IsLocked)
        {
            ShowPrompt(currentSocket.AcceptedOrbType == OrbType.Causality
                ? "Causality Restored" : "Orb Locked - Terminal Activated");
            return;
        }

        Keyboard keyboard = Keyboard.current;

        bool pressedE = keyboard != null &&
            keyboard.eKey.wasPressedThisFrame;

        if (heldObject != null)
        {
            DecisionOrb orb = HeldOrb;

            if (orb == null)
            {
                ShowPrompt(
                    "Only Decision Orbs Can Be Placed Here"
                );

                return;
            }

            if (currentSocket.IsOccupied)
            {
                ShowPrompt("Socket is Occupied");
                return;
            }

            if (!currentSocket.IsCompatibleOrb(orb))
            {
                ShowPrompt("Incompatible Orb Type");
                return;
            }

            if (heldObject.IsAnchored)
            {
                ShowPrompt(
                    "Press Q to Remove Anchor Before Placing"
                );

                return;
            }

            ShowPrompt(currentSocket.AcceptedOrbType==OrbType.Causality ? "Press E to Place Orb" : "[E] Place orb  /  "+currentSocket.ExpectedOrbId.ToUpperInvariant());

            if (pressedE)
            {
                PlaceHeldOrb();
            }

            return;
        }

        if (!currentSocket.IsOccupied)
        {
            ShowPrompt("Socket is Empty");
            return;
        }

        PickupObject socketedObject =
            currentSocket.CurrentOrb.GetComponent<PickupObject>();

        if (socketedObject == null)
        {
            ShowPrompt("Orb Cannot Be Removed");
            return;
        }

        if (!socketedObject.CanRetrieveFromSocket)
        {
            ShowPrompt(
                "Return to the Orb's Original Reality"
            );

            return;
        }

        ShowPrompt("Press E to Remove Orb");

        if (pressedE)
        {
            RemoveSocketedOrb();
        }
    }

    private void PlaceHeldOrb()
    {
        DecisionOrb orb = HeldOrb;

        if (orb == null ||
            currentSocket == null ||
            !currentSocket.CanAcceptOrb(orb))
        {
            return;
        }

        if (!heldObject.PlaceInSocket(
            currentSocket.SnapPoint))
        {
            return;
        }

        if (!currentSocket.TryRegisterOrb(orb))
        {
            heldObject.PickUp(holdPoint);
            return;
        }

        heldObject = null;

        ShowPrompt(
            currentSocket.GetInteractionPrompt(null)
        );
    }

    private void RemoveSocketedOrb()
    {
        if (currentSocket == null ||
            !currentSocket.IsOccupied ||
            currentSocket.IsLocked ||
            heldObject != null)
        {
            return;
        }

        PickupObject pickupObject =
            currentSocket.CurrentOrb.GetComponent<PickupObject>();

        if (pickupObject == null ||
            !pickupObject.CanRetrieveFromSocket)
        {
            return;
        }

        DecisionOrb releasedOrb =
            currentSocket.ReleaseOrb();

        if (releasedOrb == null)
        {
            return;
        }

        heldObject = pickupObject;

        heldObject.PickUp(holdPoint);

        ShowPrompt("E: Drop | Q: Anchor");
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

    private void HandleAnchorInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null ||
            !keyboard.qKey.wasPressedThisFrame)
        {
            return;
        }

        if (realityAnchor == null ||
            realityManager == null)
        {
            return;
        }

        if ((heldObject.GetComponent<LuciaBrassKey>() || heldObject.GetComponent<LuciaBookmark>()) &&
            realityManager.CurrentReality != RealityType.A)
            return;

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
            if (!terminal.IsActivated)
            {
                ShowPrompt(
                    terminal.GetTerminalPrompt()
                );

                return;
            }

            if (heldObject.IsAnchored)
            {
                ShowPrompt(
                    "E: Switch Reality | Object Anchored"
                );

                if (pressedE)
                {
                    terminal.Interact();
                }
            }
            else
            {
                ShowPrompt(
                    "Press Q to Anchor Before Switching"
                );
            }

            return;
        }

        var strip = heldObject.GetComponent<LuciaBookmark>();
        if (strip && strip.puzzle)
        {
            var target = currentInteractable as LuciaManuscript;
            bool insert = target && target.puzzle == strip.puzzle && heldObject.IsAnchored;
            bool occupied = realityAnchor && realityAnchor.AnchoredObject && realityAnchor.AnchoredObject != heldObject;
            ShowPrompt(insert ? "[E] Place bookmark on manuscript" :
                occupied ? "Anchor occupied | [R] Return bookmark" :
                !heldObject.IsAnchored ? "[Q] Anchor bookmark | [R] Return to novel" :
                realityManager && realityManager.CurrentReality == RealityType.B
                    ? "Find the manuscript | [R] Return to novel"
                    : "Use terminal | [Q] Unanchor | [R] Return to novel");
            bool place = insert && pressedE;
            if ((place || (keyboard != null && keyboard.rKey.wasPressedThisFrame)) &&
                strip.puzzle.Transfer(heldObject, realityAnchor, place))
            {
                heldObject = null;
                ClearInteraction();
            }
            return;
        }

        var key = heldObject.GetComponent<LuciaBrassKey>();
        if (key != null)
        {
            var drawer = currentInteractable as LuciaLockedDrawer;
            bool atLock = drawer && drawer.puzzle == key.puzzle;
            bool otherAnchor = realityAnchor && realityAnchor.AnchoredObject &&
                realityAnchor.AnchoredObject != heldObject;
            ShowPrompt(atLock ? "[E] Unlock drawer with brass key" :
                otherAnchor ? "Anchor occupied | [R] Return key to case" :
                !heldObject.IsAnchored ? "[Q] Anchor key | [R] Return to case" :
                realityManager && realityManager.CurrentReality == RealityType.B
                    ? "Key anchored - find the desk drawer | [R] Return to case"
                    : "Key anchored - use terminal | [Q] Unanchor | [R] Return to case");
            bool unlock = atLock && pressedE;
            bool putBack = !atLock && keyboard != null && keyboard.rKey.wasPressedThisFrame;
            if ((unlock || putBack) && key.puzzle && key.puzzle.UseKey(heldObject, realityAnchor, unlock))
            {
                heldObject = null;
                ClearInteraction();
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
        currentSocket = null;
        aimedCollider = null;

        interactionPromptText.gameObject.SetActive(false);
    }
}
