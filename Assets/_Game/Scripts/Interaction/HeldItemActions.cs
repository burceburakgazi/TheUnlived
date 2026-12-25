using UnityEngine;
using UnityEngine.InputSystem;

// What can be done while carrying something: anchor it, use it at the terminal or drop it.
public sealed class HeldItemActions
{
    readonly PlayerInteraction player;
    readonly HeldPuzzleItems puzzleItems;

    public HeldItemActions(PlayerInteraction owner)
    {
        player = owner;
        puzzleItems = new HeldPuzzleItems(owner);
    }

    public void HandleAnchorInput()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null ||
            !keyboard.qKey.wasPressedThisFrame)
        {
            return;
        }

        if (player.Anchor == null ||
            player.Reality == null)
        {
            return;
        }

        if ((player.Held.GetComponent<LuciaBrassKey>() || player.Held.GetComponent<LuciaBookmark>()) &&
            player.Reality.CurrentReality != RealityType.A)
            return;

        if (player.Held.IsAnchored &&
            !player.Held.CanRemoveAnchor(
                player.Reality.CurrentReality,
                player.Reality))
        {
            Debug.Log(
                "Return to the original reality before removing the anchor."
            );

            return;
        }

        player.Anchor.ToggleAnchor(player.Held);
        }

    public void Tick()
    {
        Keyboard keyboard = Keyboard.current;

        bool pressedE = keyboard != null &&
            keyboard.eKey.wasPressedThisFrame;

        if (player.Target is RealityTerminal terminal)
            AtTerminal(terminal, pressedE);
        else if (!puzzleItems.Tick(keyboard, pressedE))
            Drop(pressedE);
    }

    void AtTerminal(RealityTerminal terminal, bool pressedE)
    {
        if (!terminal.IsActivated)
        {
            player.ShowPrompt(
                terminal.GetTerminalPrompt()
            );

            return;
        }

        if (player.Held.IsAnchored)
        {
            player.ShowPrompt(
                "E: Switch Reality | Object Anchored"
            );

            if (pressedE)
            {
                terminal.Interact();
            }
        }
        else
        {
            player.ShowPrompt(
                "Press Q to Anchor Before Switching"
            );
        }
    }

    void Drop(bool pressedE)
    {
        bool blocked = Physics.CheckSphere(
            player.HoldPoint.position,
            player.DropRadius,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        ) || Physics.Linecast(
            player.View.transform.position,
            player.HoldPoint.position,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );

        if (blocked)
        {
            player.ShowPrompt("Not Enough Space");
            return;
        }

        player.ShowPrompt(
            player.Held.IsAnchored
                ? "E: Drop | Q: Remove Anchor"
                : "E: Drop | Q: Anchor"
        );

        if (pressedE)
        {
            player.Held.Drop();

            player.Held = null;

            player.ClearInteraction();
        }
        }
}
