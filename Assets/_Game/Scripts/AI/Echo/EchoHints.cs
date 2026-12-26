using UnityEngine;

// What Echo says: a faint hint toward the next step, or where the Curator is.
// Hints never contain a puzzle answer.
public sealed class EchoHints
{
    readonly LuciaJournal journal;
    readonly CausalityEngine engine;
    readonly CuratorAI guard;
    readonly Transform player, used, unused;
    readonly LuciaLockedMemory drawer;
    readonly LuciaLastWord book;
    readonly LuciaStationClock clock;
    readonly LuciaEvidencePanel evidence;

    public EchoHints(LuciaJournal journal, CausalityEngine engine, CuratorAI guard, Transform player,
        LuciaLockedMemory drawer, LuciaLastWord book, LuciaStationClock clock, LuciaEvidencePanel evidence,
        Transform used, Transform unused)
    {
        this.journal = journal;
        this.engine = engine;
        this.guard = guard;
        this.player = player;
        this.drawer = drawer;
        this.book = book;
        this.clock = clock;
        this.evidence = evidence;
        this.used = used;
        this.unused = unused;
    }

    // The object the hint is about; a is true in the first reality.
    public Transform SelectGoal(bool a, out string text)
    {
        var terminal = journal.terminal.transform;
        if (!journal.terminal.IsActivated)
        {
            text = "Colours remember where they belong.";
            return terminal;
        }
        if (journal.OfferRead && journal.DepartureRestored && journal.WordRestored)
        {
            text = "What you gathered wants to be whole.";
            return engine.transform;
        }
        if (drawer && !journal.OfferRead && drawer.IsOpen)
        {
            text = a ? "What you opened waits in the other life." : "Something there still wants to be read.";
            return a ? terminal : drawer.letter.transform;
        }
        if (drawer && !journal.OfferRead && drawer.key && drawer.key.IsHeld)
        {
            text = !drawer.key.IsAnchored ? "Hold on to it before you cross."
                : a ? "It opens nothing here." : "Somewhere, something fits it.";
            return a ? terminal : drawer.keySlot;
        }
        if (book && !journal.WordRestored && (book.Placed || (book.bookmark && book.bookmark.IsHeld)))
        {
            text = a ? "The story goes on elsewhere." : "A margin can remember more than a page.";
            return a ? terminal : book.slot;
        }
        if (!journal.DepartureRestored && journal.BothTickets && clock && clock.source)
        {
            text = a ? "Time behaves differently over there." : "Her two journeys disagree about something.";
            return a ? terminal : clock.source.transform;
        }
        if (!journal.DepartureRestored && !journal.BothTickets && evidence &&
            (journal.OfferRead || evidence.HasTicketIn(true) || evidence.HasTicketIn(false)))
        {
            if (evidence.HasTicketIn(a))
            {
                text = "Its partner is not in this life.";
                return terminal;
            }
            text = "Small things often travel in pairs.";
            return a ? used : unused;
        }
        if (!journal.OfferRead && drawer && drawer.key)
        {
            text = a ? "Not everything she packed was for the journey." : "She left something with her other self.";
            return a ? drawer.key.transform : terminal;
        }
        text = a ? "Something thin and golden keeps a place." : "Somewhere, her words were finished.";
        return a && book && book.bookmark ? book.bookmark.transform : terminal;
    }

    public string Warning() => guard.IsChasing
        ? "He has seen you - " + Bearing() + ". Get out of his sight."
        : "The Curator is " + Bearing() + ". Stay quiet.";

    // Where the Curator is, seen from the way the player is looking.
    string Bearing()
    {
        var view = Camera.main ? Camera.main.transform : player;
        Vector3 to = Vector3.ProjectOnPlane(guard.transform.position - view.position, Vector3.up);
        float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(view.forward, Vector3.up), to, Vector3.up);
        return Mathf.Abs(angle) < 45 ? "ahead of you" : Mathf.Abs(angle) > 135 ? "behind you" :
            angle > 0 ? "to your right" : "to your left";
    }
}
