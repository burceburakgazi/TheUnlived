#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using TMPro;

public static class LuciaBelongingsBuilder
{
    const string Action="Add Lucia's belongings";
    const string GroupName="PersonalBelongings";
    static Material walnut,brass,dark,pages,plum,jade,ivory,ink;
    static TMP_FontAsset font;
    static Material Load(string key) => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/LuciaDesk/"+key+".mat");
    static void Fail(string message) => EditorUtility.DisplayDialog(Action,message,"OK");

    [MenuItem("The Unlived/Lucia/Add Personal Belongings")]
    static void Install()
    {
        GameObject spot=Selection.activeGameObject;
        LuciaDeskView desk=spot ? spot.GetComponent<LuciaDeskView>() : null;
        if(EditorApplication.isPlayingOrWillChangePlaymode || !desk || !spot.scene.IsValid() ||
           !desk.writer || !desk.bookseller || !desk.manager)
        { Fail("Stop Play Mode and select the existing LuciaDeskSpot in the scene.");return; }
        if(spot.GetComponentInChildren<LuciaEvidencePanel>(true) ||
           desk.writer.transform.Find(GroupName) || desk.bookseller.transform.Find(GroupName))
        { Fail("Personal belongings already present. Nothing was changed.");return; }
        walnut=Load("Walnut");brass=Load("Brass");dark=Load("Ebony");pages=Load("Pages");
        plum=Load("Plum");jade=Load("Jade");ivory=Load("Ivory");ink=Load("Ink");
        font=TMP_Settings.defaultFontAsset;
        if(!font && desk.message) font=desk.message.font;
        if(!walnut || !brass || !dark || !pages || !plum || !jade || !ivory || !ink || !font)
        { Fail("Check the original Assets/_Game/LuciaDesk materials and TMP fonts.");return; }
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        var hud=New(spot.transform,"LuciaEvidence",0,0,0);
        var a=New(desk.writer.transform,GroupName,0,0,0);
        var b=New(desk.bookseller.transform,GroupName,0,0,0);
        try
        {
            var panel=Panel(hud,desk);
            Build(a,true,panel);
            Build(b,false,panel);
        }
        catch
        {
            Object.DestroyImmediate(hud.gameObject);
            Object.DestroyImmediate(a.gameObject);
            Object.DestroyImmediate(b.gameObject);
            throw;
        }
        foreach(Transform item in new[]{hud,a,b}) Undo.RegisterCreatedObjectUndo(item.gameObject,Action);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(spot.scene);
        Selection.activeGameObject=spot;
        Debug.Log("LUCIA: Belongings ready. Check shelf, trunk and chairs for clearance.",spot);
    }

    static Transform New(Transform parent,string name,float x,float y,float z)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition=new Vector3(x,y,z);
        return t;
    }
    static Transform Shape(Transform parent,string name,Material mat,float x,float y,float z,
        float w,float h,float d,float angle=0,PrimitiveType type=PrimitiveType.Cube)
    {
        var obj=GameObject.CreatePrimitive(type);
        obj.name=name;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        var t=obj.transform;
        t.SetParent(parent,false);
        t.localPosition=new Vector3(x,y,z);
        t.localRotation=Quaternion.Euler(0,0,angle);
        t.localScale=new Vector3(w,h,d);
        obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
        return t;
    }
    static void Solid(Transform t,float w,float h,float d)
    {
        var col=t.gameObject.AddComponent<BoxCollider>();
        col.center=Vector3.up*h*.5f;
        col.size=new Vector3(w,h,d);
        var nav=t.gameObject.AddComponent<NavMeshObstacle>();
        nav.shape=NavMeshObstacleShape.Box;
        nav.size=col.size;nav.center=col.center;nav.carving=true;
    }
    static void Read(Transform t,LuciaEvidencePanel panel,bool a,Vector3 size,string prompt,string caption,string detail,bool ticket=false)
    {
        var hit=t.gameObject.AddComponent<BoxCollider>();hit.size=size;
        var clue=t.gameObject.AddComponent<LuciaExhibitClue>();
        clue.panel=panel;clue.writer=a;clue.ticket=ticket;clue.caption=caption;clue.detail=detail;
        var data=new SerializedObject(clue);
        var field=data.FindProperty("interactionPrompt");
        if(field!=null){field.stringValue="[E] "+prompt;data.ApplyModifiedPropertiesWithoutUndo();}
    }

    static void Build(Transform parent,bool a,LuciaEvidencePanel panel)
    {
        Material accent=a?plum:jade;
        var ticket=New(parent,"Ticket_L17",-.363f,.025f,-.22f);
        ticket.localRotation=Quaternion.Euler(0,a?12:-9,0);
        Shape(ticket,"Paper",ivory,0,0,0,.236f,.007f,.132f);
        Shape(ticket,"Band",accent,-.088f,.005f,0,.033f,.003f,.132f);
        for(int n=0;n<3;n++)
            Shape(ticket,"Print",ink,.022f,.005f,.03f-n*.028f,.129f,.002f,.006f);
        if(a) Shape(ticket,"Punch",plum,.09f,.006f,-.032f,.022f,.003f,.022f,33);
        else Shape(ticket,"Blot",ink,-.046f,.008f,-.022f,.043f,.005f,.044f,0,PrimitiveType.Sphere);
        Read(ticket,panel,a,new Vector3(.252f,.043f,.155f),"Inspect train ticket",
            a?"USED TICKET   /   L-17":"UNUSED TICKET   /   L-17",
            a?"Lucia   /   London   /   Departure  18 : __":"Lucia   /   London   /   Departure  __ : 45",true);

        Frame(parent,a,panel);
        Clock(parent,a,panel);
        Drawer(parent,a,panel);
        Shelf(parent,a,panel);
        Trunk(parent,a,panel);
        Chair(parent,-.39f,accent);
        if(!a) Chair(parent,.39f,accent);
    }
    static void Frame(Transform parent,bool a,LuciaEvidencePanel panel)
    {
        var f=New(parent,"Portrait",-.33f,.151f,.292f);
        Shape(f,"Frame",brass,0,0,0,.26f,.302f,.035f);
        Shape(f,"Mat",ivory,0,0,-.02f,.232f,.27f,.009f);
        Shape(f,"Print",a?ink:jade,0,0,-.027f,.199f,.232f,.007f);
        if(!a)
        {
            Shape(f,"Sun",pages,.033f,.049f,-.032f,.127f,.127f,.006f,0,PrimitiveType.Sphere);
            foreach(int side in new[]{-1,1})
            {
                float y=side<0?.017f:0;
                Shape(f,"Face",dark,side*.036f,y,-.039f,.052f,.061f,.007f,0,PrimitiveType.Sphere);
                Shape(f,"Coat",dark,side*.042f,-.065f,-.038f,.081f,.102f,.008f,0,PrimitiveType.Sphere);
            }
        }
        else foreach(int i in new[]{-1,1}) foreach(int j in new[]{-1,1})
            Shape(f,"Photo corner",pages,i*.077f,j*.095f,-.034f,.031f,.008f,.005f,45*i*j);
        Read(f,panel,a,new Vector3(.268f,.304f,.086f),"Inspect frame",a?"EMPTY FRAME":"JASON & LUCIA",
            a?"Four faded corners. Someone took the photograph.":"The two of us outside the bookstore. We had just opened.");
    }
    static void Clock(Transform parent,bool a,LuciaEvidencePanel panel)
    {
        var t=New(parent,"Clock",.256f,.16f,.32f);
        Shape(t,"Foot",walnut,0,-.127f,0,.36f,.067f,.18f);
        Shape(t,"Case",brass,0,0,0,.25f,.25f,.135f,0,PrimitiveType.Sphere);
        Shape(t,"Dial",ivory,0,0,-.063f,.223f,.223f,.018f,0,PrimitiveType.Sphere);
        for(int i=0;i<12;i++)
        {
            float theta=i*Mathf.PI/6f;
            Shape(t,"Mark",ink,.092f*Mathf.Sin(theta),.092f*Mathf.Cos(theta),-.074f,.005f,.014f,.005f,-i*30);
        }
        if(a)
        {
            Shape(t,"Crack",ink,-.016f,.045f,-.077f,.003f,.098f,.004f,22);
            Shape(t,"Crack",ink,-.031f,-.031f,-.077f,.003f,.085f,.004f,-49);
        }
        else
        {
            Shape(t,"Minute",dark,0,.041f,-.076f,.006f,.082f,.005f);
            Shape(t,"Hour",dark,0,.027f,-.082f,.011f,.054f,.005f);
        }
        Read(t,panel,a,new Vector3(.27f,.269f,.17f),"Inspect clock",a?"BROKEN CLOCK":"STATION CLOCK",
            a?"Both hands are missing. The ticket survived.":"Two tickets. One departure. Compare the same train in both lives.");
    }
    static void Drawer(Transform parent,bool a,LuciaEvidencePanel panel)
    {
        var t=New(parent,a?"OpenDrawer":"LockedDrawer",0,-.175f,a?-.741f:-.523f);
        if(a)
        {
            Shape(t,"Base",dark,0,-.05f,.123f,.614f,.017f,.25f);
            foreach(int sign in new[]{-1,1})Shape(t,"Rail",walnut,sign*.3f,0,.12f,.015f,.11f,.24f);
            Shape(t,"Front",walnut,0,0,0,.63f,.13f,.024f);
            Shape(t,"Pull",brass,0,0,-.023f,.126f,.02f,.036f);
        }
        else
        {
            Shape(t,"Lock",brass,.20f,0,.052f,.071f,.071f,.036f,45);
            Shape(t,"Keyhole",dark,.20f,0,.031f,.016f,.036f,.008f);
        }
        Read(t,panel,a,new Vector3(.629f,.14f,.08f),"Inspect drawer",a?"EMPTY DRAWER":"LOCKED DRAWER",
            a?"There is nothing left inside.":"I took the key with me, even after the bookstore closed.");
    }
    static void Chair(Transform parent,float x,Material m)
    {
        var t=New(parent,x<0?"LuciaChair":"JasonChair",x,-.82f,.696f);
        Shape(t,"Seat",walnut,0,.433f,0,.426f,.062f,.405f);
        Shape(t,"Cushion",m,0,.488f,0,.402f,.052f,.397f);
        foreach(int i in new[]{-1,1})
        {
            Shape(t,"Post",walnut,i*.18f,.51f,.174f,.038f,1.02f,.038f);
            Shape(t,"FrontLeg",walnut,i*.18f,.212f,-.172f,.038f,.424f,.038f);
        }
        Shape(t,"Back",m,0,.829f,.174f,.336f,.281f,.05f);
        Shape(t,"Crown",brass,0,.995f,.174f,.433f,.034f,.061f);
        Shape(t,"Seal",brass,0,.837f,.142f,.094f,.094f,.01f,45);
        Solid(t,.426f,1.025f,.402f);
    }
    static void Shelf(Transform parent,bool a,LuciaEvidencePanel panel)
    {
        var t=New(parent,"Bookcase",-1.95f,-.82f,.14f);
        Shape(t,"Back",dark,0,.91f,.164f,1.14f,1.82f,.04f);
        foreach(int side in new[]{-1,1})
        {
            Shape(t,"Pillar",walnut,side*.552f,.92f,0,.075f,1.84f,.4f);
            Shape(t,"Channel",brass,side*.552f,.93f,-.207f,.012f,1.75f,.012f);
        }
        var colors=new[]{jade,ink,plum,pages,dark};
        for(int i=0;i<=4;i++)
        {
            float y=.104f+.421f*i;
            Shape(t,"Shelf",walnut,0,y,0,1.19f,.064f,.424f);
            Shape(t,"Rule",brass,0,y,-.215f,1.19f,.011f,.009f);
            if(i==4)continue;
            for(int j=0;j<10;j++)
            {
                if((i==1 && (j==4 || j==5)) || (i==3 && j>6))continue;
                float h=a ? 0.299f:.224f+.022f*((j*3+i)%6);
                float x=(j-4.5f)*.1f;
                var cover=a?(i%2==0?plum:dark):colors[(j*3+i)%5];
                Shape(t,"Spine",cover,x,y+.032f+h*.5f,-.013f,.091f,h,.273f);
                Shape(t,"Band",brass,x,y+.032f+h*.75f,-.151f,.08f,.018f,.008f);
            }
        }
        Shape(t,"Crown",brass,0,1.841f,0,1.234f,.039f,.452f);
        Solid(t,1.19f,1.86f,.43f);
        var label=New(t,"ShelfLabel",0,.946f,-.238f);
        Shape(label,"Plaque",brass,0,0,0,.24f,.061f,.018f);
        Read(label,panel,a,new Vector3(.43f,.185f,.038f),"Read shelf label",
            a?"FIRST EDITIONS":"SECOND-HAND BOOKS",
            a?"The Unlived. One novel, printed in twelve languages.":"No two copies have the same notes in the margins.");
    }
    static void Trunk(Transform parent,bool a,LuciaEvidencePanel panel)
    {
        var t=New(parent,"TravelStand",1.78f,-.82f,0);
        Shape(t,"Pedestal",dark,0,.304f,0,.73f,.608f,.431f);
        Shape(t,"Lip",brass,0,.606f,0,.875f,.025f,.572f);
        Shape(t,"Platform",walnut,0,.644f,0,.894f,.051f,.59f);
        Solid(t,.894f,.81f,.59f);
        Shape(t,"Case",walnut,0,.736f,0,.786f,.132f,.49f);
        Shape(t,"Lining",plum,0,.806f,0,.742f,.01f,.45f);
        var lid=New(t,"SuitcaseLid",0,.81f,.245f);
        if(a) lid.localRotation=Quaternion.Euler(94,0,0);
        Shape(lid,"Leather",ink,0,.046f,-.245f,.785f,.091f,.49f);
        Shape(lid,"Inset",jade,0,-.005f,-.245f,.704f,.014f,.41f);
        foreach(int side in new[]{-1,1})
        {
            Shape(lid,"Strap",brass,side*.237f,.094f,-.245f,.041f,.008f,.493f);
            Shape(t,"Buckle",brass,side*.237f,.749f,-.252f,.053f,.071f,.022f);
        }
        Shape(t,"Grip",dark,0,.737f,-.27f,.196f,.035f,.052f);
        if(a)
        {
            var key=New(t,"BookstoreKey",0,.837f,-.044f);
            key.localRotation=Quaternion.Euler(0,-26,0);
            Shape(key,"Bow",brass,-.088f,0,0,.092f,.02f,.092f,0,PrimitiveType.Sphere);
            foreach(int leaf in new[]{-1,1})
                Shape(key,"BookPage",ink,-.088f+leaf*.012f,.011f,0,.019f,.004f,.031f);
            Shape(key,"Shaft",brass,.029f,0,0,.19f,.014f,.017f);
            foreach(float x in new[]{.08f,.116f})Shape(key,"Tooth",brass,x,0,-.023f,.015f,.014f,.05f);
            Read(key,panel,true,new Vector3(.32f,.048f,.17f),"Inspect brass key","BOOKSTORE KEY",
                "A tiny open book is engraved on the key. I remember that drawer.");
        }
        else
        {
            var tag=New(t,"LuggageTag",0,.921f,-.1f);
            Shape(tag,"Tag",pages,0,0,0,.222f,.018f,.113f);
            Read(tag,panel,false,new Vector3(.31f,.065f,.17f),"Inspect luggage tag","J & L",
                "We never packed. In another life, she took the key with her.");
        }
    }
    static LuciaEvidencePanel Panel(Transform owner,LuciaDeskView desk)
    {
        var p=owner.gameObject.AddComponent<LuciaEvidencePanel>();p.desk=desk;
        var hud=new GameObject("EvidenceHUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));
        hud.transform.SetParent(owner,false);
        var canvas=hud.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=41;
        var scale=hud.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1920,1080);scale.matchWidthOrHeight=.5f;
        p.group=hud.GetComponent<CanvasGroup>();p.group.alpha=0;p.group.blocksRaycasts=false;p.group.interactable=false;
        var area=Rect(hud.transform,"Card",.165f,.835f,.182f,0,146);
        Fill(area,new Color32(12,22,28,244));
        Color32 color=new Color32(226,190,123,255);
        foreach(int edge in new[]{-1,1}) Fill(Rect(area,"Rule",.018f,.982f,.5f,edge*66,2),color);
        p.heading=Label(area,27,26,color);p.body=Label(area,-22,32,Color.white);
        return p;
    }
    static RectTransform Rect(Transform host,string name,float left,float right,float anchor,float y,float height)
    {
        var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        t.SetParent(host,false);t.anchorMin=new Vector2(left,anchor);t.anchorMax=new Vector2(right,anchor);
        t.anchoredPosition=new Vector2(0,y);t.sizeDelta=new Vector2(0,height);return t;
    }
    static void Fill(RectTransform t,Color color)
    {
        var img=t.gameObject.AddComponent<Image>();img.color=color;img.raycastTarget=false;
    }
    static TMP_Text Label(Transform host,float y,int size,Color color)
    {
        var txt=Rect(host,y>0?"Title":"Detail",.04f,.96f,.5f,y,62).gameObject.AddComponent<TextMeshProUGUI>();
        txt.font=font;txt.color=color;txt.alignment=TextAlignmentOptions.Center;txt.raycastTarget=false;
        txt.enableAutoSizing=true;txt.fontSizeMin=13;txt.fontSizeMax=size;txt.fontSize=size;txt.text="";
        return txt;
    }
}
#endif
