using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

internal sealed class LuciaWordBook
{
    const string Grid="DTOMPK"+"ASEALE"+"TIRDOY"+"EOINTS"+"MCASEQ"+"RUPLOW";
    static readonly string[] Words={"SEAL","DATE","CASE","KEYS"};
    static readonly string[] Riddles={
        "I held the letter shut until\nLucia broke me.","Lucia circled me on the calendar\nwhen London wrote back.",
        "I carried her clothes. Two clasps\nkept me shut.","We turned in the lock of\nthe bookshop door."};
    static readonly int[] Begin={7,0,25,5}, Step={1,6,1,6}, Pick={0,2,1,2};
    int assist=-1;
    readonly int[] order={2,0,3,1}, questions={3,1,0,2};
    readonly bool[] found=new bool[4], inked=new bool[36];
    readonly TMP_Text[] clues=new TMP_Text[4], glyphs=new TMP_Text[36], cards=new TMP_Text[4];
    readonly Image[] tiles=new Image[36], bands=new Image[4];
    readonly RectTransform[] straps=new RectTransform[3];
    readonly RectTransform[] frames=new RectTransform[4];
    readonly TMP_Text[] extracts=new TMP_Text[4];
    float actionPressed=-10;
    readonly System.Action complete;
    readonly TMP_FontAsset serif,plain;
    readonly RectTransform root,search,sort,reveal,diary,button;
    readonly TMP_Text info,action,progress,selection;
    // Night-glass palette shared with the menus. "Paper" is the card surface, "Ink" the writing on it.
    static readonly Color Ink=new Color32(246,238,220,255), Wine=new Color32(236,128,116,255),
        Gold=new Color32(222,186,116,255), Teal=new Color32(132,226,205,255),
        Paper=new Color32(17,29,44,255), Shade=new Color32(82,98,118,255);
    enum Stage { Search, Sort, Reveal, Diary }
    Stage stage;
    int count,drag=-1,hover=-1,hints;
    float since,turn=-1,flashAt;
    int flash=-1;
    RectTransform leaf;
    static Vector2 Cell(int i)=>new Vector2(-670+(i%6)*94,230-(i/6)*94);
    static Vector2 Card(int i)=>new Vector2(435,183-i*129);
    static Vector2 Aperture(int i)=>new Vector2(-437+(Pick[i]-1.5f)*100,174-i*122);

    public LuciaWordBook(GameObject host,TMP_FontAsset heading,TMP_FontAsset body,System.Action done)
    {
        complete=done;
        serif=heading;
        plain=body;
        foreach(Transform child in host.transform) child.gameObject.SetActive(false);
        root=Node(host.transform,0,0,1920,1080);
        Box(root,0,0,8000,8000,new Color32(7,13,23,255));
        foreach(int sign in new[]{-1,1})
        {
            Box(root,sign*440,15,852,872,new Color32(58,68,82,255));
            Box(root,sign*440,15,848,868,Paper);
            Box(root,sign*440,412,120,4,Gold);
        }
        Text(root,"P L A T F O R M    1 7      /      L U C I A   C A M I N O S",0,504,1370,48,23,Gold);
        search=Node(root,0,0,1920,1080);
        sort=Node(root,0,0,1920,1080);
        reveal=Node(root,0,0,1920,1080);
        diary=Node(root,0,0,1920,1080);
        Text(search,"The hidden words",-435,353,738,65,43,Ink,true);
        Text(search,"Four letters each. Read across or down.",-435,-346,730,50,26,Wine);
        for(int i=0;i<36;i++)
        {
            Vector2 p=Cell(i);
            tiles[i]=Box(search,p.x,p.y,89,89,new Color(1,1,1,.06f));
            glyphs[i]=Text(search,Grid[i].ToString(),p.x,p.y,88,86,48,Ink,false);
        }
        progress=Text(search,"",435,350,720,72,39,Ink,true);
        for(int i=0;i<4;i++)
        {
            int n=questions[i];
            int y=257-i*146;
            Box(search,435,y+33,675,2,Shade);
            Text(search,"0"+(i+1),130,y-28,78,60,30,Wine,true);
            clues[n]=Text(search,Riddles[n],474,y-34,595,126,35,Ink);
            clues[n].alignment=TextAlignmentOptions.Left;
        }
        selection=Text(search,"",435,-319,723,78,34,Teal,true);
        Text(sort,"The night I left",-435,342,708,70,45,Ink,true);
        Text(sort,"I broke the red wax and opened\nthe letter from London.\nOn my calendar, I circled the\nday they wanted me there.\n\nI packed my last shirt and\nsnapped both clasps shut.\n\nOn my way out, I left the spare\nset by the till so Jason could\nopen the shop in the morning.",-434,-8,694,620,36,Ink).alignment=TextAlignmentOptions.Left;
        Text(sort,"First to last",435,342,660,70,43,Ink,true);
        for(int i=0;i<4;i++)
        {
            Vector2 p=Card(i);
            Text(sort,"0"+(i+1),113,p.y,68,67,27,Wine,true);
            bands[i]=Box(sort,p.x,p.y,544,105,Teal);
            cards[i]=Text(bands[i].transform,"",0,0,510,88,40,Paper,true);
        }
        Text(sort,"Drag cards to swap their places.",435,-331,728,63,26,Wine);
        Text(reveal,"The brass bookmark",-435,348,743,65,42,Ink,true);
        Text(reveal,"His unsaid word",435,348,735,66,43,Ink,true);
        Text(reveal,"You asked if I had my ticket.\nYou asked if I was cold.\nYou asked if I would write.",435,150,680,214,34,Ink);
        for(int i=0;i<4;i++)
        {
            for(int n=0;n<4;n++)
                Text(reveal,Words[i][n].ToString(),-437+(n-1.5f)*100,174-i*122,90,86,50,Ink,true);
            var p=Aperture(i);
            if(i>0)
            {
                Vector2 last=Aperture(i-1);
                Vector2 mid=(last+p)*.5f;
                Vector2 d=p-last;
                straps[i-1]=Box(reveal,mid.x,mid.y,d.magnitude-93,10,Shade).rectTransform;
                straps[i-1].localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            }
            frames[i]=Node(reveal,p.x,p.y,88,88);
            foreach(int sign in new[]{-1,1})
            {
                Box(frames[i],sign*43,0,8,92,Shade);
                Box(frames[i],0,sign*43,92,8,Shade);
            }
            extracts[i]=Text(reveal,Words[i][Pick[i]].ToString(),p.x,p.y,117,113,74,Wine,true);
        }
        Text(diary,"31 October 2016",-435,333,730,83,45,Wine,true);
        Text(diary,"Dear Jason,\n\nYou carried my suitcase\nall the way to the platform.\n\nYou asked if I had my ticket.\nYou asked if I was cold.\nYou asked if I would write.",-435,-10,680,605,38,Ink).alignment=TextAlignmentOptions.Left;
        Text(diary,"But you never asked me the one\nthing I was waiting to hear.",435,237,688,182,38,Ink);
        Text(diary,"Stay.",435,50,675,148,92,Wine,true);
        Text(diary,"And I would have.",435,-89,689,86,39,Ink);
        Text(diary,"Lucia Caminos",435,-268,690,90,43,Teal,true);
        info=Text(root,"",-249,-490,1340,82,28,Ink);
        button=Box(root,674,-490,402,67,Gold).rectTransform;
        action=Text(button,"",0,0,387,62,25,Paper);
        leaf=Box(root,0,20,850,854,Paper).rectTransform;
        leaf.pivot=new Vector2(0,.5f);
        leaf.anchoredPosition=new Vector2(0,20);
        leaf.gameObject.SetActive(false);
    }
    static RectTransform Node(Transform p,float x,float y,float w,float h)
    {
        var r=(RectTransform)new GameObject("Page",typeof(RectTransform)).transform;
        r.SetParent(p,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        r.anchoredPosition=new Vector2(x,y);
        r.sizeDelta=new Vector2(w,h);
        return r;
    }
    static Image Box(Transform p,float x,float y,float w,float h,Color color)
    {
        var img=Node(p,x,y,w,h).gameObject.AddComponent<Image>();
        img.raycastTarget=false;
        img.color=color;
        return img;
    }
    static void Diamond(Transform p,float x,float y,float size,Color color)
    {
        Box(p,x,y,size,size,color).transform.localRotation=Quaternion.Euler(0,0,45);
    }
    TMP_Text Text(Transform p,string s,float x,float y,float w,float h,int size,Color color,bool heading=false)
    {
        var t=Node(p,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=heading?serif:plain;
        t.alignment=TextAlignmentOptions.Center;
        t.raycastTarget=false;
        t.enableAutoSizing=false;
        t.textWrappingMode=TextWrappingModes.Normal;
        t.overflowMode=TextOverflowModes.Ellipsis;
        t.lineSpacing=3;
        t.fontSize=heading?size:Mathf.Max(30,size);
        t.text=s;
        t.color=color;
        return t;
    }
    void Chime(int id)
    {
        MuseumFlow116.Sound("Shimmer",.42f);
    }
    public RectTransform Button => button;
    public void Dispose() { }
    public void Open()
    {
        flash=-1;
        drag=hover=-1;
        since=Time.unscaledTime;
        turn=-1;
        leaf.gameObject.SetActive(false);
        search.gameObject.SetActive(stage==Stage.Search);
        sort.gameObject.SetActive(stage==Stage.Sort);
        reveal.gameObject.SetActive(stage==Stage.Reveal);
        diary.gameObject.SetActive(stage==Stage.Diary);
        if(stage==Stage.Search)
        {
            Paint();
            info.text="Solve a clue and drag across four letters.     [H] Show a clue     [Esc] Back";
        }
        if(stage==Stage.Sort)
        {
            Layout();
            info.text="Rebuild the night from first to last.     [H] Hint     [Esc] Back";
            action.text="[E]   Check order";
        }
        if(stage==Stage.Reveal)
        {
            info.text="Read one window from each word, from top to bottom.";
            action.text="Reading...";
            Animate(0);
        }
        if(stage==Stage.Diary)
        {
            info.text="III   /   THE CONSEQUENCE      Find the sapphire orb above the suitcase.";
            action.text="[E]   Close diary";
        }
    }
    void Next(Stage next)
    {
        stage=next;
        hints=0;
        Open();
        turn=Time.unscaledTime;
        leaf.gameObject.SetActive(true);
        leaf.localScale=Vector3.one;
    }
    static int Index(Vector2 p)
    {
        int x=Mathf.FloorToInt((p.x+717)/94),y=Mathf.FloorToInt((277-p.y)/94);
        return x>=0 && x<6 && y>=0 && y<6 ? 6*y+x : -1;
    }
    static int Row(Vector2 p)
    {
        for(int i=0;i<4;i++)
            if(Mathf.Abs(p.x-435)<285 && Mathf.Abs(p.y-Card(i).y)<=63) return i;
        return -1;
    }
    int Stride()
    {
        if(drag<0 || hover<0) return 0;
        int dx=hover%6-drag%6,dy=hover/6-drag/6;
        if(dx!=0 && dy!=0) return 0;
        if(Mathf.Abs(dx)+Mathf.Abs(dy)!=3) return 0;
        return (dx+6*dy)/3;
    }
    void Paint()
    {
        progress.text="Lucia's clues    "+count+" / 4";
        action.text=count==4?"[E]   Turn page":"[H]   Hint";
        for(int i=0;i<36;i++)
        {
            tiles[i].color=inked[i]?Gold:new Color(1,1,1,.06f);
            glyphs[i].color=inked[i]?Paper:Ink;
        }
        if(assist>=0 && !found[assist])
        {
            for(int n=0;n<1;n++)
            {
                int cell=Begin[assist]+n*Step[assist];
                tiles[cell].color=Wine;
                glyphs[cell].color=Paper;
            }
        }
        selection.text=count==4?"Four words recovered":"";
        if(drag<0) return;
        int step=Stride();
        string s="";
        for(int i=0;i<(step==0?1:4);i++)
        {
            int at=drag+i*step;
            tiles[at].color=Teal;
            glyphs[at].color=Paper;
            s+=Grid[at]+" ";
        }
        selection.text=s;
    }
    void Accept()
    {
        int step=Stride();
        info.text="Select a straight line of four letters. Try either direction.     [H] Hint";
        if(step!=0)
        {
            info.text="That word doesn't match a clue.     [H] Hint     [Esc] Back";
            for(int i=0;i<4;i++)
            {
                if(!((drag==Begin[i] && step==Step[i]) || (hover==Begin[i] && step==-Step[i]))) continue;
                if(found[i]) { info.text="Already recorded. Look for a different memory."; break; }
                found[i]=true;
                flash=i; flashAt=Time.unscaledTime;
                Chime(count++);
                for(int n=0;n<4;n++) inked[Begin[i]+Step[i]*n]=true;
                clues[i].text=Words[i]+"   /   FOUND";
                assist=-1;
                clues[i].color=Teal;
                hints=0;
                info.text=count==4?"All four words found. Turn the page to put them in order.":Words[i]+" recorded.     [H] Hint     [Esc] Back";
                break;
            }
        }
        drag=hover=-1;
        Paint();
    }
    void Layout()
    {
        for(int i=0;i<4;i++)
        {
            bands[i].rectTransform.anchoredPosition=Card(i);
            bands[i].color=Teal;
            cards[i].text=Words[order[i]];
        }
    }
    void Check()
    {
        string[] why={"What had to break before Lucia could read the letter?",
            "She needed a day on the calendar before packing.",
            "She closed both clasps before she reached the counter.","What stayed on the counter?"};
        for(int i=0;i<4;i++) if(order[i]!=i)
        {
            info.text=why[i];
            bands[i].color=Wine;
            return;
        }
        Next(Stage.Reveal);
    }
    void Hint()
    {
        if(stage==Stage.Sort)
        {
            info.text=hints++%2==0?"What did Lucia have to break to open the letter?"
                : "What did Lucia leave beside the till on her way out?";
            return;
        }
        foreach(int i in questions) if(!found[i])
        {
            assist=i;
            hints++;
            info.text="Clue "+(System.Array.IndexOf(questions,i)+1)+" starts in red. "+
                (hints==1?"Look for four letters.":(Step[i]==1?"Read across.":"Read down."));
            Paint();
            return;
        }
    }
    int played;
    void Animate(float t)
    {
        if(t==0) played=0;
        for(int i=0;i<4;i++)
        {
            float u=t-.46f*i-.38f;
            if(i>0) straps[i-1].gameObject.SetActive(u>=0);
            frames[i].gameObject.SetActive(u>=0);
            extracts[i].gameObject.SetActive(u>=0);
            if(u<0) continue;
            // S, T, A, Y: one rising piano note as each letter appears.
            if(played==i) { SoundBank.Piano(3+2*i); played++; }
            var at=Aperture(i);
            frames[i].anchoredPosition=at+Vector2.up*40*(1-Mathf.SmoothStep(0,1,u*4));
            extracts[i].rectTransform.anchoredPosition=Vector2.Lerp(at,new Vector2(242+128*i,-117),Mathf.SmoothStep(0,1,(u-.32f)/.78f));
        }
        // Once the whole word has formed, the discovery sound plays.
        if(played==4 && t>2.85f) { Chime(0); played++; }
        if(t>3) action.text="[E]   Read diary";
    }
    public bool Tick()
    {
        float now=Time.unscaledTime;
        if(turn>=0)
        {
            float t=(now-turn)/.32f;
            leaf.localScale=new Vector3(Mathf.Cos(Mathf.PI*Mathf.Clamp01(t)),1,1);
            if(t<1) return false;
            leaf.gameObject.SetActive(false);
            turn=-1;
        }
        var k=Keyboard.current;
        var m=Mouse.current;
        Vector2 p=Vector2.zero;
        bool down=m!=null && m.leftButton.wasPressedThisFrame;
        if(m!=null) RectTransformUtility.ScreenPointToLocalPointInRectangle(root,m.position.ReadValue(),null,out p);
        bool click=down && Mathf.Abs(p.x-674)<201 && Mathf.Abs(p.y+490)<34;
        bool confirm=click || (k!=null && (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame));
        bool hintKey=k!=null && k.hKey.wasPressedThisFrame;
        if(confirm || hintKey)
        {
            actionPressed=now;
            SoundBank.Piano(4);
        }
        MuseumUI117.Pulse(button,actionPressed);
        if(stage==Stage.Diary) return confirm;
        if(stage==Stage.Reveal)
        {
            float t=now-since;
            Animate(t);
            if(t>3 && confirm) { Next(Stage.Diary); complete(); }
            return false;
        }
        if((k!=null && k.hKey.wasPressedThisFrame) || (click && stage==Stage.Search && count<4)) Hint();
        if(stage==Stage.Search && count==4 && confirm) { Next(Stage.Sort); return false; }
        if(stage==Stage.Sort && confirm && drag<0) { Check(); return false; }
        if(stage==Stage.Search && flash>=0)
        {
            float u=now-flashAt;
            if(down || u>1) { flash=-1; Paint(); }
            else for(int n=0;n<4;n++)
            {
                float t=Mathf.Clamp01((u-n*.09f)*1.7f);
                tiles[Begin[flash]+n*Step[flash]].color=Color.Lerp(Gold,Color.white,.9f*Mathf.Sin(t*Mathf.PI));
            }
        }
        if(m==null) return false;
        if(down)
        {
            drag=stage==Stage.Search?Index(p):Row(p);
            if(drag>=0 && stage!=Stage.Search) SoundBank.Piano(drag*2);
        }
        if(drag<0) return false;
        bool up=m.leftButton.wasReleasedThisFrame || !m.leftButton.isPressed;
        if(stage==Stage.Search)
        {
            int cell=Index(p);
            // Snap a nearly straight drag to the closest row or column.
            if(cell>=0 && cell!=drag)
            {
                int dx=cell%6-drag%6, dy=cell/6-drag/6;
                if(Mathf.Abs(dx)>=2 && Mathf.Abs(dy)<=1)
                    cell=drag+Mathf.Clamp(dx,-3,3);
                else if(Mathf.Abs(dy)>=2 && Mathf.Abs(dx)<=1)
                    cell=drag+6*Mathf.Clamp(dy,-3,3);
            }
            if(cell<0 && Stride()!=0) cell=hover;
            if(cell!=hover || down)
            {
                hover=cell; Paint();
                // One key per letter the finger passes; higher towards the bottom right.
                if(cell>=0) SoundBank.Piano(cell%6+cell/6);
            }
            if(up) Accept();
        }
        else
        {
            int row=Row(p);
            if(up)
            {
                if(row>=0 && row!=drag)
                {
                    int temp=order[row];order[row]=order[drag];order[drag]=temp;
                    SoundBank.Piano(row*2+1);
                }
                drag=-1;
                Layout();
            }
            else
            {
                for(int i=0;i<4;i++) bands[i].color=i==row?Wine:Teal;
                bands[drag].rectTransform.SetAsLastSibling();
                bands[drag].rectTransform.anchoredPosition=p;
            }
        }
        return false;
    }
}
