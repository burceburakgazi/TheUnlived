using UnityEngine;
using UnityEngine.InputSystem;

// Placing decision orbs into sockets and taking them out again.
public sealed class SocketActions
{
    readonly PlayerInteraction player;

    public SocketActions(PlayerInteraction owner) => player = owner;

    public void Tick()
    {
        if (player.Socket.IsLocked)
        {
            player.ShowPrompt(player.Socket.AcceptedOrbType == OrbType.Causality
                ? "Causality Restored" : "Orb Locked - Terminal Activated");
            return;
        }

        Keyboard keyboard = Keyboard.current;

        bool pressedE = keyboard != null &&
            keyboard.eKey.wasPressedThisFrame;

        if (player.Held != null)
        {
            DecisionOrb orb = player.HeldOrb;

            if (orb == null)
            {
                player.ShowPrompt(
                    "Only Decision Orbs Can Be Placed Here"
                );

                return;
            }

            if (player.Socket.IsOccupied)
            {
                player.ShowPrompt("Socket is Occupied");
                return;
            }

            if (!player.Socket.IsCompatibleOrb(orb))
            {
                player.ShowPrompt("Incompatible Orb Type");
                return;
            }

            if (player.Held.IsAnchored)
            {
                player.ShowPrompt(
                    "Press Q to Remove Anchor Before Placing"
                );

                return;
            }

            player.ShowPrompt(player.Socket.AcceptedOrbType==OrbType.Causality ? "Press E to Place Orb" : "[E] Place orb  /  "+player.Socket.ExpectedOrbId.ToUpperInvariant());

            if (pressedE)
            {
                Place();
            }

            return;
        }

        if (!player.Socket.IsOccupied)
        {
            player.ShowPrompt("Socket is Empty");
            return;
        }

        PickupObject socketedObject =
            player.Socket.CurrentOrb.GetComponent<PickupObject>();

        if (socketedObject == null)
        {
            player.ShowPrompt("Orb Cannot Be Removed");
            return;
        }

        if (!socketedObject.CanRetrieveFromSocket)
        {
            player.ShowPrompt(
                "Return to the Orb's Original Reality"
            );

            return;
        }

        player.ShowPrompt("Press E to Remove Orb");

        if (pressedE)
        {
            Remove();
        }
        }

    void Place()
    {
        DecisionOrb orb = player.HeldOrb;

        if (orb == null ||
            player.Socket == null ||
            !player.Socket.CanAcceptOrb(orb))
        {
            return;
        }

        if (!player.Held.PlaceInSocket(
            player.Socket.SnapPoint))
        {
            return;
        }

        if (!player.Socket.TryRegisterOrb(orb))
        {
            player.Held.PickUp(player.HoldPoint);
            return;
        }

        player.Held = null;

        player.ShowPrompt(
            player.Socket.GetInteractionPrompt(null)
        );
        }

    void Remove()
    {
        if (player.Socket == null ||
            !player.Socket.IsOccupied ||
            player.Socket.IsLocked ||
            player.Held != null)
        {
            return;
        }

        PickupObject pickupObject =
            player.Socket.CurrentOrb.GetComponent<PickupObject>();

        if (pickupObject == null ||
            !pickupObject.CanRetrieveFromSocket)
        {
            return;
        }

        DecisionOrb releasedOrb =
            player.Socket.ReleaseOrb();

        if (releasedOrb == null)
        {
            return;
        }

        player.Held = pickupObject;

        player.Held.PickUp(player.HoldPoint);

        player.ShowPrompt("E: Drop | Q: Anchor");
        }
}
