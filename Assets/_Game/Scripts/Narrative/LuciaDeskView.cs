using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public sealed class LuciaDeskView : MonoBehaviour
{
    public RealityManager manager;
    public GameObject writer;
    public GameObject bookseller;
    public CanvasGroup note;
    public TMP_Text author;
    public TMP_Text message;
    private int seen;
    private float until;
    private bool initialized, inA;

    private void OnEnable()
    {
        initialized=false;
        if(note) note.alpha=0;
        until=0;
    }

    private void LateUpdate()
    {
        if(!manager || !writer || !bookseller || !note) return;
        bool a=manager.CurrentReality==RealityType.A;
        if(!initialized || a!=inA)
        {
            if(initialized) until=0;
            writer.SetActive(a);
            bookseller.SetActive(!a);
            inA=a;
            initialized=true;
        }
        note.alpha=Mathf.Clamp01((until-Time.time)*2.5f);
    }

    public void ReadCup(bool fromWriter)
    {
        if(!manager || !message || !author || !note ||
            (manager.CurrentReality==RealityType.A)!=fromWriter) return;
        int previous=seen;
        seen |= fromWriter ? 1 : 2;
        bool unlocked=seen==3 && previous!=3;
        author.text=unlocked ? "SECRET MEMORY   /   COFFEE FOR TWO" :
            (fromWriter ? "JASON" : "LUCIA");
        message.text=unlocked
            ? "Jason: Next coffee's on me.     Lucia: You said that yesterday."
            : (fromWriter ? "Next coffee's on me." : "You said that yesterday.");
        until=Time.time+(unlocked?5f:3.5f);
        note.alpha=1;
        if(unlocked) { author.text="EASTER EGG FOUND!  /  COFFEE FOR TWO"; MuseumFlow116.Sound("Shimmer",.7f); }
    }
}
