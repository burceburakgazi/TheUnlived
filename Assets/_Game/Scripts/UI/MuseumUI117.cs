using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MuseumUI117 : MonoBehaviour
{
    public static readonly Color Night = new Color32(9,19,24,255);
    public static readonly Color Panel = new Color32(19,35,39,255);
    public static readonly Color Gold = new Color32(225,186,115,255);
    public static readonly Color Ivory = new Color32(250,240,219,255);
    public static readonly Color Muted = new Color32(175,192,190,255);
    public static readonly Color Mint = new Color32(132,226,205,255);

    static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
    {
        var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        t.SetParent(parent,false);
        t.anchorMin=t.anchorMax=t.pivot=new Vector2(.5f,.5f);
        t.anchoredPosition=new Vector2(x,y); t.sizeDelta=new Vector2(w,h);
        return t;
    }

    static Image Block(Transform parent,string name,float x,float y,float w,float h,Color color)
    {
        var img=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
        img.color=color; img.raycastTarget=false;
        return img;
    }

    static TMP_Text Label(Transform parent,string name,string text,float x,float y,float w,float h,
        int size,TMP_FontAsset font,Color color,TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var t=Rect(parent,name,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font; t.color=color; t.text=text; t.fontSize=size;
        t.alignment=align; t.raycastTarget=false;
        t.enableAutoSizing=true; t.fontSizeMin=Mathf.Max(18,size-8); t.fontSizeMax=size;
        t.textWrappingMode=TextWrappingModes.Normal;
        t.overflowMode=TextOverflowModes.Ellipsis;
        return t;
    }

    public static void BuildClock(LuciaStationClock c)
    {
        if(!c.overlay || !c.journal || !c.journal.goal || !c.journal.world) return;
        var root=c.overlay.transform;
        if(root.Find("Station interface 117")) return;
        foreach(Transform old in root) old.gameObject.SetActive(false);
        var set=Rect(root,"Station interface 117",0,0,1920,1080);
        // Cover wider aspect ratios with the same non-interactive backdrop.
        Block(set,"Extended backdrop",0,0,8000,8000,Night);
        var serif=c.journal.world.font; var sans=c.journal.goal.font;
        Block(set,"Brass frame",0,0,1770,960,Gold);
        Block(set,"Interior",0,0,1766,956,Night);
        Label(set,"Title","THE LAST TRAIN",0,410,1550,90,61,serif,Gold);
        Label(set,"Subtitle","LONDON   /   L-17",0,339,1200,45,27,sans,Muted);
        Block(set,"Header line",0,302,1560,2,Gold);
        Block(set,"Dial panel",-421,-20,750,590,Panel);
        Block(set,"Readout panel",386,-20,800,590,Panel);
        var dial=Rect(set,"Clock dial",-421,-19,540,540);
        for(int i=0;i<60;i++)
        {
            float a=i*Mathf.PI/30;
            bool major=i%5==0;
            var tick=Block(dial,"Tick",Mathf.Sin(a)*242,Mathf.Cos(a)*242,
                major?7:3,major?28:11,major?Gold:Muted);
            tick.rectTransform.localRotation=Quaternion.Euler(0,0,-6*i);
            if(major) Label(dial,"Hour number",(i==0?12:i/5).ToString(),
                Mathf.Sin(a)*191,Mathf.Cos(a)*191,68,54,34,serif,Ivory);
        }
        c.hourHand=Rect(dial,"Hour",0,0,0,0);
        c.minuteHand=Rect(dial,"Minute",0,0,0,0);
        Block(c.hourHand,"Hour needle",0,55,14,140,Gold);
        Block(c.minuteHand,"Minute needle",0,77,7,192,Mint);
        var pivot=Block(dial,"Pivot",0,0,23,23,Gold);
        pivot.rectTransform.localRotation=Quaternion.Euler(0,0,45);
        Label(set,"Readout label","DEPARTURE TIME",386,218,730,44,28,sans,Gold);
        c.digits=Label(set,"Time","12 : 00",386,110,752,130,96,sans,Mint);
        Block(set,"Time rule",386,38,716,2,new Color32(91,108,104,255));
        Label(set,"Hour label","HOURS",186,0,350,42,26,sans,Muted);
        Label(set,"Minute label","MINUTES",586,0,350,42,26,sans,Muted);
        c.keyCaps=new RectTransform[6];
        c.keyCaps[0]=Cap(set,serif,"A",118,-62,112,76);
        c.keyCaps[1]=Cap(set,serif,"D",254,-62,112,76);
        c.keyCaps[2]=Cap(set,serif,"S",518,-62,112,76);
        c.keyCaps[3]=Cap(set,serif,"W",654,-62,112,76);
        Label(set,"Hour instruction","− 1 h                     + 1 h",186,-117,350,38,24,sans,Muted);
        Label(set,"Minute instruction","− 5 min                 + 5 min",586,-117,350,38,24,sans,Muted);
        c.response=Label(set,"Feedback","Reconstruct the departure time.",386,-212,730,120,33,sans,Ivory);
        Block(set,"Footer line",0,-337,1560,2,Gold);
        c.keyCaps[4]=Cap(set,sans,"E    CONFIRM",272,-404,418,78);
        c.keyCaps[5]=Cap(set,sans,"ESC    BACK",635,-404,260,78);
        c.legend=Label(set,"Status","SET THE CLOCK", -398,-404,700,75,27,serif,Gold);
    }

    static RectTransform Cap(Transform parent,TMP_FontAsset font,string text,float x,float y,float w,float h)
    {
        var key=Block(parent,"Key "+text,x,y,w,h,Gold).rectTransform;
        Block(key,"Key inset",0,0,w-4,h-4,new Color32(25,52,54,255));
        Label(key,"Key label",text,0,0,w-10,h-10,31,font,Ivory);
        return key;
    }

    public static void Pulse(RectTransform cap,float at)
    {
        if(!cap)return;
        float t=Mathf.Clamp01((Time.unscaledTime-at)/.19f);
        cap.localScale=Vector3.one*(1-.11f*(1-t)*(1-t));
        var fill=cap.GetComponent<Image>();
        if(fill) fill.color=Color.Lerp(Mint,Gold,t);
    }

    LuciaJournal journal;
    readonly List<Image> marks=new List<Image>();
    readonly List<Image> memoryMarks=new List<Image>();
    string previousProgress;
    float changed=-10;

    public void Install(LuciaJournal j)
    {
        if(journal || !j || !j.hud || !j.page)return;
        journal=j;
        // Preserve scene object references, visibility ownership and the other HUDs.
        var h=j.hud.GetComponent<RectTransform>();
        if(h)
        {
            h.anchorMin=new Vector2(.022f,.785f); h.anchorMax=new Vector2(.345f,.965f);
            h.offsetMin=h.offsetMax=Vector2.zero;
            if(j.hud.TryGetComponent<Image>(out var card)) MuseumTheme.Card(card,MuseumTheme.Glass,MuseumTheme.Line);
            var spine=h.Find("Spine");
            if(spine) spine.gameObject.SetActive(false);
            Place(j.world,.055f,.74f,.96f,.96f,26,23);
            Place(j.goal,.055f,.30f,.96f,.72f,29,24);
            Place(j.progress,.055f,.105f,.96f,.29f,23,19);
            AddAnchored(h,"Divider",.055f,.30f,.95f,.305f,new Color32(184,151,95,150));
            for(int i=0;i<14;i++)
                marks.Add(AddAnchored(h,"Trace "+(i+1),.055f+i*.040f,.054f,.088f+i*.040f,.083f,new Color32(61,78,80,255)));
            foreach(var mark in marks) MuseumTheme.Rounded(mark);
            for(int i=0;i<3;i++)
                memoryMarks.Add(AddAnchored(h,"Memory "+(i+1),.765f+i*.065f,.05f,.815f+i*.065f,.088f,new Color32(61,78,80,255)));
        }
        Tint(j.page,Night);
        foreach(var t in j.page.GetComponentsInChildren<TMP_Text>(true))
        {
            t.textWrappingMode=TextWrappingModes.Normal;
            t.overflowMode=TextOverflowModes.Ellipsis;
            if(t.name.StartsWith("Entry "))
            {
                t.fontSizeMin=19;t.fontSizeMax=28;t.fontSize=28;
            }
        }
        foreach(Transform child in j.page.transform)
        {
            if(child.name=="Writer column")Tint(child.gameObject,new Color32(52,36,67,220));
            if(child.name=="Bookseller column")Tint(child.gameObject,new Color32(52,45,28,220));
            if(child.name=="Rule")Tint(child.gameObject,new Color32(184,151,95,140));
        }
        if(j.countLabel) {j.countLabel.fontSizeMax=27;j.countLabel.fontSizeMin=19;}
    }

    static void Place(TMP_Text t,float x,float y,float right,float top,int max,int min)
    {
        if(!t)return;
        var r=t.rectTransform;
        r.anchorMin=new Vector2(x,y); r.anchorMax=new Vector2(right,top);
        r.offsetMin=r.offsetMax=Vector2.zero;
        t.enableAutoSizing=true;t.fontSizeMax=max;t.fontSizeMin=min;t.fontSize=max;
        t.textWrappingMode=TextWrappingModes.Normal;
        t.overflowMode=TextOverflowModes.Ellipsis;
    }

    static void Tint(GameObject o,Color c)
    {
        if(o.TryGetComponent<Image>(out var image)) image.color=c;
    }

    static Image AddAnchored(Transform parent,string name,float x,float y,float r,float top,Color c)
    {
        var img=Block(parent,name,0,0,0,0,c);
        var rect=img.rectTransform;
        rect.anchorMin=new Vector2(x,y); rect.anchorMax=new Vector2(r,top);
        rect.offsetMin=rect.offsetMax=Vector2.zero;
        return img;
    }

    void LateUpdate()
    {
        if(!journal || !journal.hud.activeInHierarchy)return;
        if(journal.progress.text!=previousProgress)
        {
            previousProgress=journal.progress.text; changed=Time.unscaledTime;
        }
        int traces=0;
        foreach(var entry in journal.entries)
            if(entry && entry.text!="Not yet examined" && !string.IsNullOrEmpty(entry.text)) traces++;
        int memories=(journal.OfferRead?1:0)+(journal.DepartureRestored?1:0)+(journal.WordRestored?1:0);
        Color inactive=new Color32(61,78,80,255);
        for(int i=0;i<marks.Count;i++) marks[i].color=i<traces?Gold:inactive;
        for(int i=0;i<memoryMarks.Count;i++) memoryMarks[i].color=i<memories?Mint:inactive;
        float f=Mathf.Clamp01((Time.unscaledTime-changed)/.28f);
        journal.progress.rectTransform.localScale=Vector3.one*(1+.04f*Mathf.Sin(f*Mathf.PI));
    }
}
