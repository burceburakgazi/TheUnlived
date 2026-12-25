using UnityEngine;
using UnityEngine.InputSystem;

// The two story objects with their own rules: the manuscript bookmark and the brass key.
public sealed class HeldPuzzleItems
{
    readonly PlayerInteraction player;

    public HeldPuzzleItems(PlayerInteraction owner) => player = owner;

    // False when the held object is neither of the two.
    public bool Tick(Keyboard keyboard, bool pressedE)
    {
        var strip = player.Held.GetComponent<LuciaBookmark>();
        if (strip && strip.puzzle)
        {
            Bookmark(strip, keyboard, pressedE);
            return true;
        }

        var key = player.Held.GetComponent<LuciaBrassKey>();
        if (key == null) return false;
        BrassKey(key, keyboard, pressedE);
        return true;
    }

    void Bookmark(LuciaBookmark strip, Keyboard keyboard, bool pressedE)
    {
        var target = player.Target as LuciaManuscript;
        bool insert = target && target.puzzle == strip.puzzle && player.Held.IsAnchored;
        bool occupied = player.Anchor && player.Anchor.AnchoredObject && player.Anchor.AnchoredObject != player.Held;
        player.ShowPrompt(insert ? "[E] Place bookmark on manuscript" :
            occupied ? "Anchor occupied | [R] Return bookmark" :
            !player.Held.IsAnchored ? "[Q] Anchor bookmark | [R] Return to novel" :
            player.Reality && player.Reality.CurrentReality == RealityType.B
                ? "Find the manuscript | [R] Return to novel"
                : "Use terminal | [Q] Unanchor | [R] Return to novel");
        bool place = insert && pressedE;
        if ((place || (keyboard != null && keyboard.rKey.wasPressedThisFrame)) &&
            strip.puzzle.Transfer(player.Held, player.Anchor, place))
        {
            player.Held = null;
            player.ClearInteraction();
        }
    }

    void BrassKey(LuciaBrassKey key, Keyboard keyboard, bool pressedE)
    {
        var drawer = player.Target as LuciaLockedDrawer;
        bool atLock = drawer && drawer.puzzle == key.puzzle;
        bool otherAnchor = player.Anchor && player.Anchor.AnchoredObject &&
            player.Anchor.AnchoredObject != player.Held;
        player.ShowPrompt(atLock ? "[E] Unlock drawer with brass key" :
            otherAnchor ? "Anchor occupied | [R] Return key to case" :
            !player.Held.IsAnchored ? "[Q] Anchor key | [R] Return to case" :
            player.Reality && player.Reality.CurrentReality == RealityType.B
                ? "Key anchored - find the desk drawer | [R] Return to case"
                : "Key anchored - use terminal | [Q] Unanchor | [R] Return to case");
        bool unlock = atLock && pressedE;
        bool putBack = !atLock && keyboard != null && keyboard.rKey.wasPressedThisFrame;
        if ((unlock || putBack) && key.puzzle && key.puzzle.UseKey(player.Held, player.Anchor, unlock))
        {
            player.Held = null;
            player.ClearInteraction();
        }
    }
}
