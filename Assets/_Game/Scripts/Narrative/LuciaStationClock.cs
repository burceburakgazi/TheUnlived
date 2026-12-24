using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[DefaultExecutionOrder(-400)]
[DisallowMultipleComponent]
public sealed class LuciaStationClock : MonoBehaviour
{
    public AudioSource bell;
    public LuciaJournal journal;
    public LuciaExhibitClue source;
    public DecisionOrb amber;
    public GameObject overlay;
    public RectTransform hourHand, minuteHand;
    public Transform deskHour, deskMinute;
    public TMP_Text digits, response, legend;
    public bool Solved { get; private set; }
    public bool Active { get; private set; }
    private int hour = 12, minute, frame;
    public RectTransform[] keyCaps;
    private readonly float[] pressed={-10f,-10f,-10f,-10f,-10f,-10f};
    void KeyFeedback(int id)
    {
        pressed[id]=Time.unscaledTime;
        MuseumFlow116.Sound("Press",.45f);
    }
    private float oldScale, finish, shownHour, shownMinute;
    private bool[] restore;
    private bool closing;
    private Vector3 initialHour, initialMinute;

    private void Awake()
    {
        initialHour = deskHour.localPosition;
        initialMinute = deskMinute.localPosition;
        restore = new bool[journal.controls.Length];
        amber.gameObject.SetActive(false);
        overlay.SetActive(false);
        MuseumUI117.BuildClock(this);
        foreach(var t in overlay.GetComponentsInChildren<TMP_Text>(true))
        {
            if(t.text.Trim()=="18 : __" || t.text.Trim()=="__ : 45")t.text="-- : --";
            else if(t.text.Contains("USED    /    A"))t.text="TICKET A";
            else if(t.text.Contains("UNUSED    /    B"))t.text="TICKET B";
        }
    }

    public void Inspect()
    {
        if (Active || closing || Solved || !journal.BothTickets || journal.IsOpen ||
            !journal.interaction.isActiveAndEnabled || Time.timeScale <= 0 ||
            journal.desk.manager.IsTransitioning || journal.desk.manager.CurrentReality != RealityType.B) return;
        oldScale = Time.timeScale;
        Active = true;
        frame = Time.frameCount;
        for (int i=0;i<restore.Length;i++)
        {
            var c=journal.controls[i];
            restore[i]=c && c.enabled;
            if (restore[i]) c.enabled=false;
        }
        Time.timeScale=0;
        journal.hud.SetActive(false);
        overlay.SetActive(true);
        response.text="Reconstruct the departure time.";
        Refresh();
        Draw(true);
    }

    private void Update()
    {
        if (closing) { Release(); return; }
        if (!Active || frame==Time.frameCount) return;
        if (!source.isActiveAndEnabled || journal.desk.manager.IsTransitioning ||
            Cursor.lockState!=CursorLockMode.Locked) { Close(); return; }
        var k=Keyboard.current;
        if(keyCaps!=null)
            for(int i=0;i<keyCaps.Length && i<pressed.Length;i++) MuseumUI117.Pulse(keyCaps[i],pressed[i]);
        if (Solved)
        {
            Draw(false);
            float pulse=Mathf.Clamp01((finish-Time.unscaledTime)/3.5f);
            digits.transform.localScale=Vector3.one*(1+.09f*Mathf.Sin((1-pulse)*Mathf.PI*3)*pulse);
            digits.color=Color.Lerp(new Color32(235,192,103,255),Color.white,pulse*pulse);
            if (Time.unscaledTime>=finish || (k!=null && k.escapeKey.wasPressedThisFrame)) Close();
            return;
        }
        if (k==null) return;
        if (k.escapeKey.wasPressedThisFrame) { KeyFeedback(5); Close(); return; }
        if(k.aKey.wasPressedThisFrame)KeyFeedback(0);
        if(k.dKey.wasPressedThisFrame)KeyFeedback(1);
        if(k.sKey.wasPressedThisFrame)KeyFeedback(2);
        if(k.wKey.wasPressedThisFrame)KeyFeedback(3);
        int dh=(k.dKey.wasPressedThisFrame?1:0)-(k.aKey.wasPressedThisFrame?1:0);
        int dm=(k.wKey.wasPressedThisFrame?5:0)-(k.sKey.wasPressedThisFrame?5:0);
        if (dh!=0 || dm!=0)
        {
            hour=(hour+dh+24)%24;
            minute=(minute+dm+60)%60;
            Refresh();
            response.text="Confirm the reconstructed departure.";
        }
        Draw(false);
        if (!k.eKey.wasPressedThisFrame && !k.enterKey.wasPressedThisFrame) return;
        KeyFeedback(4);
        if (hour!=18 || minute!=45)
        {
            response.text="That departure does not match the evidence.";
            return;
        }
        Solved=true;
        finish=Time.unscaledTime+3.5f;
        response.text="II   /   THE DECISION\nLucia boarded the London train. The amber orb is above the books.";
        legend.text="LONDON     /     L-17     /     DEPARTED";
        source.caption="II   /   THE DECISION";
        source.detail="18:45. Lucia boarded the London train. In this life, the ticket stayed on her desk.";
        journal.RecordDeparture();
        amber.gameObject.SetActive(true);
        Debug.Log("LUCIA: L-17 solved | Amber unlocked",this);
    }

    private void Refresh() => digits.text=hour.ToString("00")+" : "+minute.ToString("00");

    private void Draw(bool snap)
    {
        float h=30*(hour%12)+.5f*minute;
        float m=6*minute;
        float step=1-Mathf.Exp(-16*Time.unscaledDeltaTime);
        shownHour=snap?h:Mathf.LerpAngle(shownHour,h,step);
        shownMinute=snap?m:Mathf.LerpAngle(shownMinute,m,step);
        hourHand.localRotation=Quaternion.Euler(0,0,-shownHour);
        minuteHand.localRotation=Quaternion.Euler(0,0,-shownMinute);
        Rotate(deskHour,initialHour,shownHour);
        Rotate(deskMinute,initialMinute,shownMinute);
    }

    private static void Rotate(Transform hand, Vector3 initial, float degrees)
    {
        Quaternion q=Quaternion.Euler(0,0,-degrees);
        hand.SetLocalPositionAndRotation(q*initial,q);
    }

    private void Close()
    {
        Draw(true);
        overlay.SetActive(false);
        if (source.panel && source.panel.group) source.panel.group.alpha=0;
        closing=true;
    }

    private void Release()
    {
        if (!Active) return;
        Active=closing=false;
        if (overlay) overlay.SetActive(false);
        Time.timeScale=oldScale;
        for (int i=0;i<restore.Length;i++)
            if (restore[i] && journal.controls[i]) journal.controls[i].enabled=true;
    }

    private void OnDisable() => Release();
}
