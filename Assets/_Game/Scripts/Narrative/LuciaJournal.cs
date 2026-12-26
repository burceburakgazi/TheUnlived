using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[DefaultExecutionOrder(-500)]
[DisallowMultipleComponent]
public sealed class LuciaJournal : MonoBehaviour
{
    [Header("End credits")]
    public string creditName = "Burçe";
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
    private LuciaStationClock station;
    private LuciaLastWord lastWord;
    private float wordUntil;
    public bool WordRestored { get; private set; }
    public void RecordLastWord()
    {
        if (WordRestored) return;
        WordRestored=true;
        if (lastWord) LuciaOrbReveal.Arm(lastWord.sapphire,this,new Color(.18f,.67f,1f));
        wordUntil=Time.time+9;
        RefreshCount();
    }
    private float amberUntil;
    private float revealUntil;
    public bool DepartureRestored { get; private set; }
    public void RecordDeparture()
    {
        if (DepartureRestored) return;
        DepartureRestored=true;
        if (station) LuciaOrbReveal.Arm(station.amber,this,new Color(1f,.65f,.09f));
        amberUntil=Time.time+8;
        Add(3,"II. THE DECISION - At 18:45 Lucia boarded L-17 in the writer's life. Here, she stayed.");
        RefreshCount();
    }

    // The HUD listens to this instead of reading the journal every frame.
    public event System.Action ProgressChanged;
    // Raised only when the player's objective moves on.
    public event System.Action<string> GoalChanged;
    void ShowGoal(string words) { goal.text = words; pageGoal.text = words; }
    public int Traces => total;
    public int Memories => (OfferRead?1:0)+(DepartureRestored?1:0)+(WordRestored?1:0);
    private void RefreshCount()
    {
        int memories=(OfferRead?1:0)+(DepartureRestored?1:0)+(WordRestored?1:0);
        progress.text="[J]   TRACES "+total+"/14     MEMORIES "+memories+"/3";
        countLabel.text="TRACES "+total+"/14    MEMORIES "+memories+"/3";
        ProgressChanged?.Invoke();
    }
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
        if (station && clue == station.source)
        {
            if (!DepartureRestored) Add(3,clue.detail);
            station.Inspect();
            return;
        }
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

    private const string OfferText = "I. THE OPPORTUNITY - A London publisher offered Lucia a contract for Platform 17.";

    public void RecordOffer()
    {
        if (OfferRead) return;
        OfferRead = true;
        if (puzzle) LuciaOrbReveal.Arm(puzzle.opportunity,this,new Color(.8f,.22f,1f));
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
        RefreshCount();
        Debug.Log("LUCIA: Journal " + n, this);
    }

    // Observe existing sockets. The engine owns validation and locking.
    private OrbSocket[] memorySockets;
    private readonly PickupObject[] carriers = new PickupObject[3];
    private readonly DecisionOrb[] memories = new DecisionOrb[3];
    private static readonly string[] carryHints = {
        "Violet / The London offer. Take this memory to the Causality Engine.",
        "Amber / The train Lucia boarded. Take this memory to the Causality Engine.",
        "Sapphire / The novel she published. Take this memory to the Causality Engine."
    };
    private static readonly string[] engineHints = {
        "Causality Engine  0/3   Bring a memory orb. What changed Lucia's plans?",
        "Causality Engine  1/3   What set her journey in motion? What followed?",
        "Causality Engine  2/3   Place the last orb. Think about cause and effect.",
        "Order incorrect. Remove a misplaced orb and try again."
    };
    private int occupied;
    private LuciaEngineFinale finale;
    private LuciaFinalLetter letter;
    private bool exhibitChecked;
    private string EngineGoal(bool a)
    {
        if (!station || !puzzle || !lastWord) return null;
        if (memorySockets == null)
        {
            var sceneSockets = new System.Collections.Generic.List<OrbSocket>();
            foreach (var sceneRoot in gameObject.scene.GetRootGameObjects())
                sceneSockets.AddRange(sceneRoot.GetComponentsInChildren<OrbSocket>(true));
            memorySockets = sceneSockets.ToArray();
            memories[0] = puzzle.opportunity;
            memories[1] = station.amber;
            memories[2] = lastWord.sapphire;
            for (int i=0;i<3;i++)
                if (memories[i]) carriers[i]=memories[i].GetComponent<PickupObject>();
        }
        occupied=0;
        int held=-1;
        for (int i=0;i<3;i++)
        {
            if (!memories[i]) continue;
            if (carriers[i] && carriers[i].IsHeld) held=i;
            foreach (var socket in memorySockets)
            {
                if (!socket || !socket.IsOccupied || socket.CurrentOrb!=memories[i]) continue;
                occupied++;
                break;
            }
        }

        if (held>=0) return carryHints[held];
        if (occupied==3) return engineHints[3];
        if (!OfferRead || !DepartureRestored || !WordRestored) return null;
        if (Time.time<wordUntil && carriers[2] && !carriers[2].IsSocketed) return lastWord.Lead(a);
        if (Time.time<amberUntil && carriers[1] && !carriers[1].IsSocketed)
            return "The amber orb is above Lucia's books.";
        if (Time.time<revealUntil && carriers[0] && !carriers[0].IsSocketed)
            return "The violet orb is above Lucia's desk.";
        return engineHints[occupied];
    }

    private string Objective(bool a)
    {
        if (letter) return letter.Goal;
        if (finale && finale.Restored)
            return "Causality restored. Enter the Final Exhibition through the open doors.";
        string engine = EngineGoal(a);
        if (engine!=null) return engine;
        if (lastWord && WordRestored && Time.time<wordUntil && carriers[2] && !carriers[2].IsSocketed)
            return lastWord.Lead(a);
        if (lastWord && !WordRestored && !(puzzle && puzzle.key.IsHeld))
        {
            string lead=lastWord.Lead(a);
            if (lead!=null && (Time.time>=amberUntil && Time.time>=revealUntil || lastWord.bookmark.IsHeld || lastWord.Placed)) return lead;
        }
        if (DepartureRestored && Time.time < amberUntil && (!carriers[1] || !carriers[1].IsSocketed))
            return "II / THE DECISION   The amber orb is floating above the books on Lucia's desk.";
        if (puzzle && OfferRead && Time.time < revealUntil && (!carriers[0] || !carriers[0].IsSocketed))
            return "I  /  THE OPPORTUNITY     The letter gave Lucia a choice. The violet orb is above her desk.";
        if (puzzle && !OfferRead && puzzle.key.IsHeld && terminal && !terminal.IsActivated)
            return "Look away from the terminal and press R to return the key. Power the terminal first.";
        if (terminal && !terminal.IsActivated)
            return "Power the Reality Terminal. Match each orb to its socket color.";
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
        if (station && !DepartureRestored)
            return a ? "Both tickets are in the journal. Find the working clock in the bookstore."
                     : "Use the station clock on Lucia's desk to reconstruct the departure of L-17.";
        if (DepartureRestored && OfferRead)
            return "Bookmark missing. Stop Play and run Lucia / Install or Repair Platform 17.";
        if (puzzle && OfferRead && !Found(3))
            return a ? "Return to the bookstore and find the station clock." : "Compare the station clock with both train tickets.";
        if (!Found(3)) return a ? "Return to the bookstore to examine the clock." : "Inspect the clock beside the photograph.";
        if (!Found(2)) return a ? "Examine the writer's clock." : "Compare the clock in the writer's life.";
        return total == 14 ? "All 14 traces recorded. Compare Lucia's two lives in the journal."
            : "Key, lock and departure traced. Open J to find the remaining details.";
    }

    private void Awake()
    {
        finale = GetComponent<LuciaEngineFinale>();
        if (!finale) finale = gameObject.AddComponent<LuciaEngineFinale>();
        puzzle = GetComponent<LuciaLockedMemory>();
        station = GetComponent<LuciaStationClock>();
        lastWord = GetComponent<LuciaLastWord>();
        GoalChanged += ShowGoal;
        RefreshCount();
        previous = new bool[controls.Length];
        page.SetActive(false);
        hud.SetActive(false);
    }

    private void Update()
    {
        if (!exhibitChecked && finale && finale.Restored)
        {
            exhibitChecked=true;
            letter=LuciaFinalLetter.Build(this);
        }
        if (letter && letter.Open) return;
        if ((lastWord && lastWord.Active) || (station && station.Active)) return;
        if (resumeNextFrame) Restore();
        var kb = Keyboard.current;
        bool toggle = kb != null && (kb.jKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame);
        bool blocked = desk.manager.IsTransitioning || Cursor.lockState != CursorLockMode.Locked ||
            (inspection && (inspection.IsOpen || inspection.IsAnimating || inspection.ClosedFrame == Time.frameCount));
        if (IsOpen)
        {
            if (toggle || blocked || (kb != null && kb.escapeKey.wasPressedThisFrame))
            {
                MuseumFlow116.Sound("Press",.45f);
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
        if (lastGoal != next) { lastGoal = next; GoalChanged?.Invoke(next); }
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
        pageGoal.text=WordRestored ? "III / STAY   -   "+LuciaLastWord.Diary+"\n"+next : next;
        if (WordRestored && OfferRead && DepartureRestored)
            pageGoal.text = "Sapphire / Published novel     Violet / London offer     Amber / Train journey\n" + next;
        page.SetActive(true);
        MuseumFlow116.Sound("Press",.45f);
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
