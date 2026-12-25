using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections.Generic;

[DefaultExecutionOrder(-490)]
public sealed class LuciaFinalLetter : Interactable
{
    LuciaJournal journal;
    Transform room, orb;
    GameObject page;
    TMP_Text body, footer;
    bool[] resume;
    bool last, closing, read;
    float scale, rise;
    int frame;
    readonly List<Material> palette=new List<Material>();
    public bool Open => page && (page.activeSelf || closing);
    public string Goal => carrying ? "Left: accept the past. Right: preserve the dream. [R] Return orb." :
        read ? "Look at the white orb above the letter. Press E to take it."
        : (room.InverseTransformPoint(journal.interaction.transform.position).z > -4.9f ?
        "Read the sealed letter beneath the lit window." :
        "Causality restored. Enter the Final Exhibition.");
    const string First="Dear Jason,\n\nI rewrote this letter so many times that I no longer remember how it began.\n\nI wanted to stay.\n\nI wanted the little bookstore, the coffee we always forgot to finish, and all the ordinary days we thought we had ahead of us.\n\nBut I also wanted to know who I could become.";
    const string Second="I was afraid that if I stayed, one day I would look at you and blame you for a choice I had made myself. And I loved you too much to let that happen.\n\nSo I took the train. Not because I loved you any less. Because, for once, I needed to choose myself.\n\nI hope that someday, when you remember me, you remember the life we shared and forgive the one we never did.\n\nAlways,   Lucia";

    public static LuciaFinalLetter Build(LuciaJournal j)
    {
        var floor=GameObject.Find("FE_Floor");
        if(!floor || !floor.TryGetComponent<Renderer>(out var surface) || !surface.sharedMaterial)
        {
            Debug.LogWarning("Final letter needs FE_Floor with a material.");
            return null;
        }
        var root=new GameObject("The Window That Stayed Lit").transform;
        root.SetParent(floor.transform.parent,false);
        root.SetPositionAndRotation(floor.transform.TransformPoint(0,.5f,0),floor.transform.rotation);
        var plinth=new GameObject("Lucia - Final Letter");
        plinth.transform.SetParent(root,false);
        var exhibit=plinth.AddComponent<LuciaFinalLetter>();
        exhibit.journal=j;
        exhibit.room=root;
        exhibit.Decorate(surface.sharedMaterial);
        return exhibit;
    }

    Material Finish(Material source,string hex,float glow=0)
    {
        var m=new Material(source);
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        if(m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap",null);
        m.color=color;
        if(m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",color*glow);
        }
        palette.Add(m);
        return m;
    }
    Transform Part(Transform parent,Material mat,float x,float y,float z,float w,float h,float d,PrimitiveType type=PrimitiveType.Cube)
    {
        var go=GameObject.CreatePrimitive(type);
        go.GetComponent<Collider>().enabled=false;
        go.transform.SetParent(parent,false);
        go.transform.localPosition=new Vector3(x,y,z);
        go.transform.localScale=new Vector3(w,h,d);
        go.GetComponent<Renderer>().sharedMaterial=mat;
        return go.transform;
    }
    void Decorate(Material basis)
    {
        var wood=Finish(basis,"341F24");
        var green=Finish(basis,"133C38");
        var gold=Finish(basis,"DBAB57",.25f);
        var glass=Finish(basis,"FFB55A",1.4f);
        var paper=Finish(basis,"FFEACA",.4f);
        var wax=Finish(basis,"A62336",.15f);
        var white=Finish(basis,"FFFCF5",2.2f);
        Part(room,wood,0,2.38f,4.65f,3.5f,3.68f,.17f);
        Part(room,gold,0,2.38f,4.54f,3.31f,3.5f,.08f);
        Part(room,green,0,2.38f,4.47f,3.23f,3.42f,.07f);
        for(int x=-1;x<=1;x++)
        for(int y=-1;y<=1;y++)
            Part(room,glass,x*.96f,2.38f+y*1.04f,4.42f,.89f,.96f,.05f);
        Part(room,wood,0,.68f,4.29f,3.8f,.13f,.55f);
        for(int side=-1;side<=1;side+=2)
        {
            Part(room,gold,side*1.87f,2.38f,4.59f,.035f,2.9f,.08f);
            Part(room,gold,side*2.02f,2.38f,4.59f,.025f,2.2f,.08f);
        }
        var lamp=new GameObject("Window light").AddComponent<Light>();
        lamp.transform.SetParent(room,false);
        lamp.transform.localPosition=new Vector3(0,2.5f,3.75f);
        lamp.type=LightType.Point;
        lamp.range=5;
        lamp.color=new Color(1,.62f,.3f);
        lamp.intensity=3;
        Part(transform,wood,0,.12f,0,1.26f,.22f,.94f);
        Part(transform,green,0,.64f,0,1,.88f,.7f);
        foreach(float y in new[]{.23f,1.04f}) Part(transform,gold,0,y,0,1.09f,.045f,.8f);
        Part(transform,wood,0,1.13f,0,1.32f,.14f,.96f);
        Part(transform,gold,0,1.21f,0,.72f,.02f,.47f);
        Part(transform,paper,0,1.24f,0,.68f,.04f,.43f);
        foreach(int sign in new[]{-1,1})
            Part(transform,wood,sign*.16f,1.263f,.1f,.37f,.004f,.007f).localRotation=Quaternion.Euler(0,-sign*32,0);
        Part(transform,wax,0,1.27f,0,.112f,.014f,.112f,PrimitiveType.Cylinder);
        var hit=gameObject.AddComponent<BoxCollider>();
        hit.center=Vector3.up*.645f;
        hit.size=new Vector3(1.32f,1.29f,.96f);
        var spot=new GameObject("Letter light").AddComponent<Light>();
        spot.transform.SetParent(transform,false);
        spot.transform.localPosition=Vector3.up*2.55f;
        spot.transform.localRotation=Quaternion.Euler(90,0,0);
        spot.type=LightType.Spot;
        spot.range=3; spot.spotAngle=60; spot.intensity=6;
        spot.color=new Color(1,.83f,.55f);
        orb=Part(transform,white,0,1.34f,0,.3f,.3f,.3f,PrimitiveType.Sphere);
        orb.gameObject.SetActive(false);
        InstallChoices(wood,green,gold,paper);
    }

    TMP_Text heading;
    bool carrying, ending;
    int focus, seen=-10, takenFrame;
    float held;
    Transform[] stands=new Transform[2];
    public bool Carrying => carrying;
    public GameObject Page => page;
    public static LuciaFinalLetter Current { get; private set; }
    void Awake() => Current = this;
    // True from the moment a final choice is made.
    public bool Ending => ending;
    Sprite paperSprite;
    // For mouse buttons: 0 closed, 1-2 letter pages, 3 ending text, 4 credits, 5 finished.
    public int PopupPage => !Open ? 0 : ending ? (done ? 5 : curtain ? 4 : 3) : last ? 2 : 1;
    void InstallChoices(Material wood,Material green,Material gold,Material paper)
    {
        var pick=orb.gameObject.AddComponent<LuciaFinalTarget>();
        pick.letter=this;
        orb.GetComponent<Collider>().enabled=true;
        for(int i=0;i<2;i++)
        {
            bool past=i==0;
            var stand=new GameObject(past?"Accept the Past":"Preserve the Dream").transform;
            stands[i]=stand;
            stand.SetParent(room,false);
            stand.localPosition=new Vector3(past?-2.65f:2.65f,0,.65f);
            var target=stand.gameObject.AddComponent<LuciaFinalTarget>();
            target.letter=this; target.side=past?-1:1;
            var box=stand.gameObject.AddComponent<BoxCollider>();
            box.center=Vector3.up*.78f; box.size=new Vector3(1.48f,1.56f,1);
            Part(stand,wood,0,.08f,0,1.45f,.16f,.98f);
            Part(stand,green,0,.62f,0,1.22f,1,.78f);
            Part(stand,gold,0,1.1f,0,1.35f,.04f,.89f);
            Part(stand,wood,0,1.18f,0,1.48f,.12f,1);
            Part(stand,gold,0,1.25f,0,.41f,.012f,.41f,PrimitiveType.Cylinder);
            if(past)
            {
                Part(stand,green,0,1.29f,0,.45f,.05f,.55f);
                Part(stand,paper,0,1.34f,0,.43f,.06f,.54f);
                Part(stand,green,0,1.39f,0,.45f,.04f,.55f);
                Part(stand,gold,0,1.413f,.15f,.29f,.006f,.02f);
            }
            else foreach(int s in new[]{-1,1})
            {
                Part(stand,paper,s*.35f,1.26f,0,.27f,.016f,.27f,PrimitiveType.Cylinder);
                Part(stand,paper,s*.35f,1.36f,0,.17f,.085f,.17f,PrimitiveType.Cylinder);
                Part(stand,wood,s*.35f,1.447f,0,.15f,.003f,.15f,PrimitiveType.Cylinder);
                Part(stand,paper,s*.45f,1.37f,0,.065f,.07f,.03f);
            }
            var plate=new GameObject("Inscription",typeof(RectTransform),typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            plate.transform.SetParent(stand,false);
            plate.transform.localPosition=new Vector3(0,.75f,-.403f);
            plate.rectTransform.sizeDelta=new Vector2(1.18f,.55f);
            plate.font=journal.world.font;
            plate.fontSize=.85f;
            plate.alignment=TextAlignmentOptions.Center;
            plate.color=new Color32(255,218,133,255);
            plate.text=past?"ACCEPT THE PAST":"PRESERVE THE DREAM";
            stand.gameObject.SetActive(false);
        }
    }
    public void Take()
    {
        if(!read || rise<1 || carrying || ending || Open) return;
        carrying=true; takenFrame=Time.frameCount;
        orb.GetComponent<Collider>().enabled=false;
        orb.localScale=Vector3.one*.12f;
        Follow();
    }
    void Follow()
    {
        var cam=Camera.main;
        if(cam) orb.position=cam.transform.position+cam.transform.rotation*new Vector3(.26f,-.17f,.62f);
    }
    void ReturnOrb()
    {
        carrying=false; held=0; focus=0;
        orb.localPosition=Vector3.up*1.92f;
        orb.localScale=Vector3.one*.3f;
        orb.GetComponent<Collider>().enabled=true;
    }
    public string Aim(int side)
    {
        if(side==0) return rise>=1?"[E] Take the final memory":"Lucia's final memory";
        if(!carrying) return "Take the white orb above the letter first.";
        string title=side<0?"Accept the past and leave":"Stay in the life you never shared";
        var k=Keyboard.current;
        if(seen!=Time.frameCount-1 || focus!=side) held=0;
        seen=Time.frameCount; focus=side;
        if(k!=null && k.eKey.isPressed && takenFrame!=Time.frameCount && Time.timeScale>0 && Application.isFocused)
            held+=Time.deltaTime;
        else held=0;
        if(held>=2f) { Choose(side); return ""; }
        return title+"\nHold [E]  "+Mathf.FloorToInt(held*50)+"%";
    }
    void Choose(int side)
    {
        if(Open || !carrying || journal.IsOpen || journal.desk.manager.IsTransitioning) return;
        carrying=false; ending=true;
        orb.position=stands[side<0?0:1].position+Vector3.up*(side<0?1.56f:1.42f);
        orb.localScale=Vector3.one*.28f;
        Interact();
        heading.text=side<0?"I   /   Acceptance":"II   /   Preservation";
        body.alignment=TextAlignmentOptions.Center;
        body.text=side<0
          ?"Jason closed the book. This time he left the last page as Lucia had written it.\n\nOutside, a train pulled away. He kept walking.\n\nSome lives are meant to be remembered, not lived again."
          :"The bell above the bookshop door rang. Lucia set down two cups.\n\nBehind Jason, the exit gave way to a brass plaque.\n\nEXHIBITION 02   /   JASON\nTHE MAN WHO NEVER LEFT";
        result=side;
        // The life with Lucia gets its warm theme as soon as it is chosen.
        if(side>0) MuseumFlow116.Music(SoundBank.WarmTheme());
        MuseumEasterEggs.Ending(side);
        creditsStarted=Time.unscaledTime;
        footer.text="THE UNLIVED";
    }
    void LateUpdate()
    {
        if(carrying) Follow();
        if(seen!=Time.frameCount) held=0;
    }

    RectTransform Panel(Transform parent,Vector2 lo,Vector2 hi,Color color)
    {
        var go=new GameObject("Letter",typeof(RectTransform),typeof(Image));
        var rect=(RectTransform)go.transform;
        rect.SetParent(parent,false);
        rect.anchorMin=lo; rect.anchorMax=hi;
        rect.offsetMin=rect.offsetMax=Vector2.zero;
        var img=go.GetComponent<Image>(); img.color=color; img.raycastTarget=false;
        return rect;
    }
    TMP_Text Label(Transform parent,float low,float high,int size,bool title=false)
    {
        var t=new GameObject("Ink",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        var r=t.rectTransform;
        r.SetParent(parent,false);
        r.anchorMin=new Vector2(.07f,low); r.anchorMax=new Vector2(.93f,high);
        r.offsetMin=r.offsetMax=Vector2.zero;
        t.font=title?journal.world.font:journal.goal.font;
        t.alignment=TextAlignmentOptions.Center;
        t.color=new Color32(50,35,28,255);
        t.textWrappingMode=TextWrappingModes.Normal;
        t.enableAutoSizing=true; t.fontSizeMin=12; t.fontSizeMax=size;
        t.raycastTarget=false;
        return t;
    }
    void CreatePage()
    {
        var shade=Panel(journal.hud.transform.parent,Vector2.zero,Vector2.one,new Color(0,.04f,.05f,.96f));
        page=shade.gameObject;
        var sheet=Panel(shade,new Vector2(.22f,.035f),new Vector2(.78f,.965f),new Color32(250,234,202,255));
        var paper=Resources.Load<Texture2D>("Menu/Paper");
        if(paper)
        {
            paperSprite=Sprite.Create(paper,new Rect(0,0,paper.width,paper.height),Vector2.one*.5f);
            var image=sheet.GetComponent<Image>();
            image.sprite=paperSprite; image.color=Color.white;
        }
        heading=Label(sheet,.86f,.98f,44,true);
        body=Label(sheet,.125f,.85f,36);
        body.alignment=TextAlignmentOptions.MidlineLeft;
        footer=Label(sheet,.018f,.109f,28);
    }
    public override void Interact()
    {
        if(Open || journal.IsOpen || Time.timeScale<=0 || journal.desk.manager.IsTransitioning) return;
        if(!page) CreatePage();
        frame=Time.frameCount;
        scale=Time.timeScale;
        resume=new bool[journal.controls.Length];
        for(int i=0;i<resume.Length;i++)
        {
            var c=journal.controls[i];
            if(c && c.enabled) { resume[i]=true; c.enabled=false; }
        }
        Time.timeScale=0;
        journal.hud.SetActive(false);
        page.SetActive(true);
        MuseumFlow116.Sound("Press",.45f);
        Display(false);
    }
    void Display(bool end)
    {
        heading.text="The Unsent Letter";
        body.alignment=TextAlignmentOptions.MidlineLeft;
        last=end;
        body.text=end?Second:First;
        footer.text=end?"2 / 2":"1 / 2";
    }
    void Update()
    {
        if(closing) { Restore(); return; }
        if(read && rise<1)
        {
            rise=Mathf.Min(1,rise+Time.deltaTime*.8f);
            orb.localPosition=Vector3.up*Mathf.SmoothStep(1.34f,1.92f,rise);
            orb.localScale=Vector3.one*Mathf.SmoothStep(.01f,.3f,rise);
        }
        var k=Keyboard.current;
        if(carrying && !journal.IsOpen && Time.timeScale>0 &&
            ((k!=null && k.rKey.wasPressedThisFrame) || room.InverseTransformPoint(journal.interaction.transform.position).z < -4.9f))
            ReturnOrb();
        if(!Open || frame==Time.frameCount) return;
        if(ending) { Roll(k); return; }
        if(k==null) return;
        bool back=k.escapeKey.wasPressedThisFrame;
        if(last && k.aKey.wasPressedThisFrame) { MuseumFlow116.Sound("Press",.45f); Display(false); return; }
        if(!back && !k.eKey.wasPressedThisFrame) return;
        MuseumFlow116.Sound("Press",.45f);
        if(!last && !back) { Display(true); return; }
        if(last && !read)
        {
            read=true;
            foreach(var stand in stands) stand.gameObject.SetActive(true);
            orb.localScale=Vector3.one*.01f;
            orb.gameObject.SetActive(true);
        }
        closing=true;
    }
    float creditsStarted;
    int result;
    CanvasGroup curtain, card;
    TMP_Text section, feature, note, skip;
    int creditIndex=-1;
    bool done;

    TMP_Text CreditLine(Transform parent,string value,float low,float high,int size,Color ink,bool serif)
    {
        var t=Label(parent,low,high,size,serif);
        t.text=value; t.color=ink;
        return t;
    }
    void StartCredits()
    {
        if(result<0) MuseumFlow116.Music("Accept");
        var root=new GameObject("The Unlived - Credits",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));
        var screen=root.GetComponent<Canvas>();
        screen.renderMode=RenderMode.ScreenSpaceOverlay;
        screen.sortingOrder=32000;
        var scaler=root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);
        scaler.matchWidthOrHeight=.5f;
        curtain=root.GetComponent<CanvasGroup>();
        curtain.alpha=0;
        var night=new Color32(8,13,23,255);
        var gold=new Color32(229,193,127,255);
        var accent=result<0?new Color32(113,212,194,255):new Color32(204,162,234,255);
        var ivory=new Color32(248,238,211,255);
        var sheet=Panel(root.transform,Vector2.zero,Vector2.one,night);
        Panel(sheet,new Vector2(.045f,.073f),new Vector2(.955f,.075f),gold);
        Panel(sheet,new Vector2(.045f,.925f),new Vector2(.955f,.927f),gold);
        foreach(float x in new[]{.045f,.955f})
        foreach(float y in new[]{.074f,.926f})
        {
            var mark=Panel(sheet,new Vector2(x,y),new Vector2(x,y),gold);
            mark.sizeDelta=Vector2.one*12;
            mark.localRotation=Quaternion.Euler(0,0,45);
        }
        CreditLine(sheet,result<0?"I    /    ACCEPTANCE":"II    /    PRESERVATION",.79f,.9f,30,accent,true);
        var content=Panel(sheet,Vector2.zero,Vector2.one,Color.clear);
        card=content.gameObject.AddComponent<CanvasGroup>();
        section=CreditLine(content,"",.625f,.72f,34,gold,true);
        feature=CreditLine(content,"",.405f,.62f,92,ivory,true);
        note=CreditLine(content,"",.24f,.39f,36,ivory,false);
        skip=CreditLine(sheet,"",.095f,.18f,26,gold,false);
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
    }
    void Roll(Keyboard k)
    {
        float age=Time.unscaledTime-creditsStarted;
        if(!curtain)
        {
            if(age<12f && !(age>.4f && k!=null && k.eKey.wasPressedThisFrame)) return;
            StartCredits();
            creditsStarted=Time.unscaledTime;
            age=0;
        }
        curtain.alpha=Mathf.Clamp01(age/.8f);
        if(!done && age>.8f && k!=null && k.spaceKey.wasPressedThisFrame)
        {
            creditsStarted=Time.unscaledTime-15;
            age=15;
        }
        int index=Mathf.Min(3,(int)(age/5f));
        float phase=age-index*5f;
        card.alpha=Mathf.SmoothStep(0,1,Mathf.Min(phase,index==3?1:5-phase)/.75f);
        if(index!=creditIndex)
        {
            creditIndex=index;
            if(index==0)
            {
                section.text="THE WINDOW THAT STAYED LIT";
                feature.text="The Unlived";
                note.text=result<0?"Jason left the museum at dawn.":"The light in the bookshop never went out.";
            }
            else if(index==1)
            {
                section.text="GAME DESIGN & DEVELOPMENT";
                feature.font=journal.goal.font;
                feature.text=string.IsNullOrWhiteSpace(journal.creditName)?"Burçe":journal.creditName;
                note.text="Created with Unity";
            }
            else if(index==2)
            {
                section.text="THE MEMORY ARCHIVE";
                feature.font=journal.world.font;
                feature.text="Lucia & Jason";
                note.text=journal.countLabel.text;
            }
            else
            {
                feature.font=journal.world.font;
                section.text="THE UNLIVED";
                feature.text="The End";
                note.text="Thank you for playing.";
                skip.text="";
                done=true;
            }
        }
        // After the last credit card, hand over to the win screen.
        if(done && age>=18f) MuseumFlow116.Win();
    }

    void Restore()
    {
        if(resume==null) return;
        closing=false;
        if(page) page.SetActive(false);
        Time.timeScale=scale;
        for(int i=0;i<resume.Length;i++)
            if(resume[i] && journal && journal.controls[i]) journal.controls[i].enabled=true;
        resume=null;
    }
    void OnDisable() => Restore();
    void OnDestroy()
    {
        if(curtain) Destroy(curtain.gameObject);
        if(page) Destroy(page);
        if(paperSprite) Destroy(paperSprite);
        foreach(var m in palette) if(m) Destroy(m);
    }
}
