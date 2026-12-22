using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[DefaultExecutionOrder(-500)]
[DisallowMultipleComponent]
public sealed class LuciaJournal : MonoBehaviour
{
    public LuciaDeskView desk;
    public RealityTerminal terminal;
    public PlayerInteraction interaction;
    public MemoryInspectionUI inspection;
    public Behaviour[] controls;
    public GameObject hud, page;
    public TMP_Text world, goal, progress, pageGoal, countLabel;
    public TMP_Text[] entries;
    public bool IsOpen { get; private set; }
    public bool BothTickets => Found(0) && Found(1);
    public bool KeyAndLock => Found(8) && Found(7);
    public bool OfferRead { get; private set; }
    private readonly string[] notes = new string[14];
    private bool[] previous;
    private LuciaLockedMemory puzzle;
    private float revealUntil;
    private int total;
    public void RecordKey()
    {
        Add(8, "A brass key in Lucia's suitcase. An open book is engraved on it.");
    }

    public void RecordLock()
    {
        if (!Found(7)) Add(7, "The centre drawer is locked. Its lock bears an open book.");
    }

    private float oldScale;
    private string lastGoal;
    private int side = -1;
    private bool resumeNextFrame;

    public void Record(LuciaExhibitClue clue)
    {
        int row;
        switch (clue.name)
        {
            case "Ticket_L17": row = 0; break;
            case "Clock": row = 1; break;
            case "Portrait": row = 2; break;
            case "OpenDrawer": case "LockedDrawer": row = 3; break;
            case "BookstoreKey": case "LuggageTag": row = 4; break;
            case "ShelfLabel": row = 5; break;
            default: return;
        }
        Add(row * 2 + (clue.writer ? 0 : 1), clue.detail);
    }

    public void RecordCup(bool a)
    {
        Add(a ? 12 : 13, a ? "One chipped cup. I promised to buy the next coffee."
            : "Two cups. Lucia answered, \"You said that yesterday.\"");
    }

    private const string OfferText = "I. THE OPPORTUNITY - A London publisher offered Lucia a contract for The Unlived.";

    public void RecordOffer()
    {
        OfferRead = true;
        revealUntil = Time.time + 8f;
        Add(7, OfferText);
    }

    private bool Found(int i) => notes[i] != null;

    private void Add(int i, string note)
    {
        if (notes[i] == note || (i == 7 && OfferRead && note != OfferText)) return;
        if (!Found(i)) total++;
        notes[i] = note;
        entries[i].text = note;
        entries[i].color = new Color32(245,235,211,255);
        string n = total + " / 14";
        progress.text = "[J]  JOURNAL     " + n;
        countLabel.text = "DISCOVERED     " + n;
        Debug.Log("LUCIA: Journal " + n, this);
    }

    private string Objective(bool a)
    {
        if (puzzle && OfferRead && Time.time < revealUntil)
            return "I  /  THE OPPORTUNITY     The letter gave Lucia a choice. The violet orb is above her desk.";
        if (puzzle && !OfferRead && puzzle.key.IsHeld && terminal && !terminal.IsActivated)
            return "Look away from the terminal and press R to return the key. Power the terminal first.";
        if (terminal && !terminal.IsActivated)
            return "Power the Reality Terminal. Match the two Reality Orbs to its sockets.";
        if (puzzle && !OfferRead)
        {
            if (puzzle.Opening) return "The key fits. Something is hidden inside.";
            if (puzzle.IsOpen) return a ? "Return to the bookstore. The drawer is open."
                : "Read the sealed envelope inside the open drawer.";
            if (puzzle.key.IsHeld)
            {
                if (!puzzle.key.IsAnchored) return "Press Q to anchor the key so it can travel between lives.";
                return a ? "Use the Reality Terminal to carry the key to the bookstore."
                         : "Look for the open book on the centre drawer. Press E to turn the key.";
            }
            if (Found(8)) return a ? "Take the brass key from the open suitcase again."
                : "The key is back in the writer's suitcase. Bring it across with an anchor.";
        }
        if (total == 0)
            return "Find Lucia's desk beside the tall bookcase. Inspect an object with E.";
        if (!Found(7))
            return a ? "Switch to the bookstore at the terminal. What did Lucia leave in her desk?"
                     : "Inspect the centre drawer of Lucia's desk.";
        if (!Found(8))
            return !a ? "The drawer is locked. Where did Lucia pack the key in her other life?"
                      : "Look inside the open suitcase beside the desk.";
        if (!BothTickets)
            return !Found(0) && !Found(1) ? "Check the train ticket beside the cup in both lives."
                : !Found(0) ? "Find the matching ticket on the writer's desk."
                : "Find the matching ticket on the bookstore desk.";
        if (puzzle && OfferRead && !Found(3))
            return a ? "Return to the bookstore and find the station clock." : "Compare the station clock with both train tickets.";
        if (!Found(3)) return a ? "Return to the bookstore to examine the clock." : "Inspect the clock beside the photograph.";
        if (!Found(2)) return a ? "Examine the writer's clock." : "Compare the clock in the writer's life.";
        return total == 14 ? "All 14 traces recorded. Compare Lucia's two lives in the journal."
            : "Key, lock and departure traced. Open J to find the remaining details.";
    }

    private void Awake()
    {
        puzzle = GetComponent<LuciaLockedMemory>();
        previous = new bool[controls.Length];
        page.SetActive(false);
        hud.SetActive(false);
    }

    private void Update()
    {
        if (resumeNextFrame) Restore();
        var kb = Keyboard.current;
        bool toggle = kb != null && (kb.jKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame);
        bool blocked = desk.manager.IsTransitioning || Cursor.lockState != CursorLockMode.Locked ||
            (inspection && (inspection.IsOpen || inspection.IsAnimating || inspection.ClosedFrame == Time.frameCount));
        if (IsOpen)
        {
            if (toggle || blocked || (kb != null && kb.escapeKey.wasPressedThisFrame))
            {
                page.SetActive(false);
                IsOpen = false;
                resumeNextFrame = true;
            }
            return;
        }
        bool visible = !blocked && interaction.isActiveAndEnabled && Time.timeScale > 0;
        if (hud.activeSelf != visible) hud.SetActive(visible);
        if (!visible) return;
        bool a = desk.manager.CurrentReality == RealityType.A;
        int now = a ? 0 : 1;
        if (side != now)
        {
            side = now;
            world.text = a ? "A    /    THE LIFE SHE CHOSE" : "B    /    THE LIFE SHE NEVER LIVED";
            world.color = a ? new Color32(213,182,255,255) : new Color32(250,203,125,255);
        }
        string next = Objective(a);
        if (lastGoal != next) { lastGoal = next; goal.text = next; pageGoal.text = next; }
        if (!toggle || (kb != null && (kb.eKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame))) return;
        oldScale = Time.timeScale;
        IsOpen = true;
        for (int i=0;i<controls.Length;i++)
        {
            previous[i] = controls[i] && controls[i].enabled;
            if (previous[i]) controls[i].enabled = false;
        }
        Time.timeScale = 0;
        hud.SetActive(false);
        page.SetActive(true);
    }

    private void Restore()
    {
        if (!IsOpen && !resumeNextFrame) return;
        IsOpen = resumeNextFrame = false;
        if (page) page.SetActive(false);
        Time.timeScale = oldScale;
        for (int i=0;i<controls.Length;i++)
            if (previous[i] && controls[i]) controls[i].enabled = true;
    }

    private void OnDisable()
    {
        Restore();
        if (hud) hud.SetActive(false);
    }
}
