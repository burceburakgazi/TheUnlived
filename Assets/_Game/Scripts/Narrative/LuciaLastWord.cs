using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-350)]
public sealed class LuciaLastWord : MonoBehaviour
{
    public LuciaJournal journal;
    public PickupObject bookmark;
    public Transform slot;
    public DecisionOrb sapphire;
    public GameObject overlay;
    public TMP_Text[] letters;
    public Image[] windows;
    public TMP_Text word, message, actions, heading;
    public RectTransform pointer;
    public bool Active { get; private set; }
    public RectTransform ActionButton => book?.Button;
    public bool Solved { get; private set; }
    public bool Placed { get; private set; }
    private Transform home;
    private Vector3 start;
    private Quaternion rotation;
    private bool[] restore;
    private float scale, hintUntil;
    private bool closing;
    private int frame;
    private LuciaWordBook book;
    private CursorLockMode priorLock;
    private bool priorVisible;
    // Compatibility with the original Platform 17 editor builder.
    public const string Grid="THEWORDS"+"MYFIRSTS"+"WESTOTHE"+"LETMEASK"+"IFYOUYES"+"WAITFORM"+"LONDONME"+"ONLYTIME";
    public const string Diary="I waited for you to say it, Jason. You carried my suitcase all the way to the train. I would have stayed.";
    public static Vector2 Cell(int col,int row) => new Vector2((col-3.5f)*78,(3.5f-row)*78);

    private void Awake()
    {
        home=bookmark.transform.parent;
        start=bookmark.transform.localPosition;
        rotation=bookmark.transform.localRotation;
        restore=new bool[journal.controls.Length];
        overlay.SetActive(false);
        sapphire.gameObject.SetActive(false);
    }

    public string Lead(bool a)
    {
        if(Solved) return "III / THE CONSEQUENCE   Find the sapphire orb above the suitcase.";
        if(Placed) return a ? "Return to the bookstore manuscript." : "Open the manuscript to continue the four riddles.";
        if(bookmark.IsHeld)
        {
            if(!journal.terminal.IsActivated) return "Press R away from the terminal to return the bookmark. Power the terminal first.";
            if(!bookmark.IsAnchored) return "Press Q to carry the brass bookmark between lives.";
            return a ? "Take the anchored bookmark through the terminal to the bookstore."
                     : "Place the bookmark over the manuscript beside the lamp.";
        }
        if(!a && Time.time<hintUntil) return "Four marks in the margin. Look for a matching strip on Platform 17.";
        if(journal.OfferRead && journal.DepartureRestored)
            return a ? "Take the gold bookmark on the right edge of Platform 17, the black novel on Lucia's desk." : "Look for the bookmark in Lucia's novel Platform 17.";
        return null;
    }

    public bool Transfer(PickupObject item,RealityAnchor anchor,bool place)
    {
        if(item!=bookmark || !bookmark.IsHeld || Placed) return false;
        if(place && (!bookmark.IsAnchored || journal.desk.manager.CurrentReality!=RealityType.B ||
            !slot.gameObject.activeInHierarchy || journal.desk.manager.IsTransitioning)) return false;
        if(bookmark.IsAnchored && (!anchor || anchor.AnchoredObject!=item || !anchor.ToggleAnchor(item))) return false;
        if(!place)
        {
            item.Drop();
            var rb=item.GetComponent<Rigidbody>();
            rb.isKinematic=true;
            rb.useGravity=false;
            item.transform.SetParent(home,false);
            item.transform.SetLocalPositionAndRotation(start,rotation);
            return true;
        }
        if(!item.PlaceInSocket(slot))
        {
            if(anchor) anchor.ToggleAnchor(item);
            return false;
        }
        Placed=true;
        Inspect();
        return true;
    }

    public void Inspect()
    {
        if(!Placed) { hintUntil=Time.time+8; return; }
        if(Active || journal.IsOpen || !journal.interaction.isActiveAndEnabled || Time.timeScale<=0 ||
           journal.desk.manager.CurrentReality!=RealityType.B || journal.desk.manager.IsTransitioning) return;
        if(book==null)
        {
            book=new LuciaWordBook(overlay, journal.world.font, journal.goal.font, Complete);
        }
        priorLock=Cursor.lockState;
        priorVisible=Cursor.visible;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        Active=true;
        frame=Time.frameCount;
        scale=Time.timeScale;
        for(int i=0;i<restore.Length;i++)
        {
            var c=journal.controls[i];
            restore[i]=c && c.enabled;
            if(restore[i]) c.enabled=false;
        }
        Time.timeScale=0;
        journal.hud.SetActive(false);
        overlay.SetActive(true);
        book.Open();
    }

    private void Complete()
    {
        if (Solved) return;
        Solved=true;
        journal.RecordLastWord();
        sapphire.gameObject.SetActive(true);
        Debug.Log("LUCIA: STAY | Sapphire unlocked",this);
    }

    private void Update()
    {
        if(closing) { Release(); return; }
        if(!Active || Time.frameCount==frame) return;
        var k=Keyboard.current;
        if(!slot.gameObject.activeInHierarchy || journal.desk.manager.IsTransitioning ||
           (k!=null && k.escapeKey.wasPressedThisFrame) || book.Tick())
        {
            overlay.SetActive(false);
            closing=true;
        }
    }

    private void Release()
    {
        if(!Active) return;
        Active=closing=false;
        if(overlay) overlay.SetActive(false);
        Time.timeScale=scale;
        for(int i=0;i<restore.Length;i++)
            if(restore[i] && journal.controls[i]) journal.controls[i].enabled=true;
        Cursor.lockState=priorLock;
        Cursor.visible=priorVisible;
    }
    private void OnDisable() => Release();
    private void OnDestroy() { if(book!=null) book.Dispose(); }
}
