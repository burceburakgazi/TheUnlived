#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public static class LuciaDeskBuilder
{
    const string Menu="The Unlived/Lucia/";
    const string Folder="Assets/_Game/LuciaDesk";
    static Material wood, gold, ebony, paper, purple, teal, coffee, ivory, glow, ink;
    static TMP_FontAsset serif;
    static Shader shader;
    static void Warn(string s)=>EditorUtility.DisplayDialog("Lucia's desk",s,"OK");

    [MenuItem(Menu+"Build Two Realities")]
    static void Build()
    {
        GameObject go=Selection.activeGameObject;
        if(EditorApplication.isPlayingOrWillChangePlaymode || !go || !go.scene.IsValid() ||
            go.name!="LuciaDeskSpot" || go.transform.parent || go.transform.childCount>0 ||
            go.GetComponent<LuciaDeskView>())
        {
            Warn("Stop Play Mode. Select a new empty scene root named LuciaDeskSpot. Do not select an existing desk.");
            return;
        }
        if(go.transform.localScale!=Vector3.one || Vector3.Dot(go.transform.up,Vector3.up)<.999f)
        { Warn("Use scale 1,1,1 and rotate only on Y.");return; }
        RealityManager manager=null;
        foreach (var sceneRoot in go.scene.GetRootGameObjects())
        {
            if(sceneRoot.GetComponentInChildren<LuciaDeskView>(true))
            { Warn("A Lucia desk already exists. Move the existing LuciaDeskSpot instead.");return; }
            foreach(var found in sceneRoot.GetComponentsInChildren<RealityManager>(true))
            {
                if(manager) { Warn("Multiple RealityManagers in this scene.");return; }
                manager=found;
            }
        }
        if(!manager) { Warn("Open Museum and check RealityManager.");return; }
        shader=Shader.Find("Universal Render Pipeline/Lit");
        serif=TMP_Settings.defaultFontAsset;
        foreach(string id in AssetDatabase.FindAssets("t:TMP_FontAsset",new[]{"Assets"}))
        {
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(id));
            if(font && font.name.ToLowerInvariant().Contains("cinzel")) {serif=font;break;}
        }
        if(!shader || !serif) {Warn("Check URP Lit and TMP Essential Resources.");return;}
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game","LuciaDesk");
        if(!AssetDatabase.IsValidFolder(Folder)) return;
        wood=Mat("Walnut","573029");gold=Mat("Brass","E5B765",.6f);
        ebony=Mat("Ebony","1B212A");paper=Mat("Pages","EAD7AD");
        purple=Mat("Plum","67386E");teal=Mat("Jade","136457");
        coffee=Mat("Coffee","321911");ivory=Mat("Ivory","F7EADA");
        glow=Mat("Lamp","FFC06A",0,true);ink=Mat("Ink","56412E");
        AssetDatabase.SaveAssets();
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Lucia desk");
        var view=Undo.AddComponent<LuciaDeskView>(go);
        var root=Node(go.transform,"Exhibit",0,0,0);
        try
        {
            view.manager=manager;
            Table(root);
            foreach(bool a in new[]{true,false})
            {
                Transform t=Node(root,a?"A_Writer":"B_Bookseller",0,.82f,0);
                if(a) view.writer=t.gameObject; else view.bookseller=t.gameObject;
                Props(t,a,view);
                t.gameObject.SetActive(a);
            }
            CreateNote(root,view);
        }
        catch
        {
            Object.DestroyImmediate(root.gameObject);
            Undo.RevertAllDownToGroup(group);
            throw;
        }
        Undo.RegisterCreatedObjectUndo(root.gameObject,"Lucia desk");
        EditorUtility.SetDirty(view);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject=go;
        SceneView.lastActiveSceneView?.FrameSelected();
        Debug.Log("LUCIA: Desk built. Front faces local -Z. Move the entire LuciaDeskSpot.",go);
    }

    static Material Mat(string name,string hex,float metal=0,bool lit=false)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m) return m;
        ColorUtility.TryParseHtmlString("#"+hex,out Color tint);
        m=new Material(shader);
        m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.4f);
        if(lit) {m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tint*2f);}
        AssetDatabase.CreateAsset(m,path);
        return m;
    }
    static Transform Node(Transform p,string n,float x,float y,float z)
    {
        Transform t=new GameObject(n).transform;t.SetParent(p,false);
        t.localPosition=new Vector3(x,y,z);return t;
    }
    static Transform Part(Transform p,string n,Material m,float x,float y,float z,
        float w,float h,float d,PrimitiveType shape=PrimitiveType.Cube)
    {
        var obj=GameObject.CreatePrimitive(shape);obj.name=n;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        var t=obj.transform;t.SetParent(p,false);t.localPosition=new Vector3(x,y,z);
        t.localScale=new Vector3(w,shape==PrimitiveType.Cylinder?h*.5f:h,d);
        obj.GetComponent<MeshRenderer>().sharedMaterial=m;return t;
    }
    static void Disc(Transform p,string n,Material m,float x,float y,float z,float w,float h)
        =>Part(p,n,m,x,y,z,w,h,w,PrimitiveType.Cylinder);
    static void Table(Transform t)
    {
        Part(t,"Top",wood,0,.77f,0,2.25f,.1f,.98f);
        Part(t,"Inlay",gold,0,.75f,0,2.265f,.018f,.995f);
        Part(t,"Apron",ebony,0,.645f,0,2.12f,.16f,.87f);
        for(int j=-1;j<=1;j++)
        {
            Part(t,"DrawerFront",wood,j*.68f,.645f,-.443f,.65f,.133f,.024f);
            Part(t,"Handle",gold,j*.68f,.645f,-.475f,.13f,.024f,.04f);
        }
        foreach(int i in new[]{-1,1}) foreach(int k in new[]{-1,1})
        {
            Part(t,"Leg",ebony,i*.97f,.29f,k*.35f,.13f,.58f,.13f);
            Part(t,"Foot",gold,i*.97f,.05f,k*.35f,.14f,.1f,.14f);
        }
        var hit=t.gameObject.AddComponent<BoxCollider>();
        hit.center=new Vector3(0,.41f,0);hit.size=new Vector3(2.26f,.82f,1f);
        var obstacle=t.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape=NavMeshObstacleShape.Box;obstacle.center=hit.center;obstacle.size=hit.size;
        obstacle.carving=true;
    }
    static void Book(Transform t,float x,float y,float z,float angle,Material m,bool title)
    {
        var b=Node(t,"Volume",x,y,z);b.localRotation=Quaternion.Euler(0,angle,0);
        Part(b,"Leaves",paper,0,.034f,0,.243f,.05f,.33f);
        Part(b,"Spine",m,-.126f,.034f,0,.017f,.068f,.35f);
        foreach(float h in new[]{.005f,.063f})Part(b,"Cover",m,0,h,0,.26f,.01f,.35f);
        foreach(int side in new[]{-1,1})Part(b,"Rule",gold,0,.069f,side*.143f,.22f,.002f,.004f);
        if(title)
        {
            var label=new GameObject("Title",typeof(RectTransform),typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(b,false);label.transform.localPosition=new Vector3(0,.071f,0);
            label.transform.localRotation=Quaternion.Euler(90,0,0);label.transform.localScale=Vector3.one*.01f;
            label.rectTransform.sizeDelta=new Vector2(22,29);
            label.font=serif;label.fontSize=28;label.alignment=TextAlignmentOptions.Center;
            label.color=new Color32(252,216,143,255);label.text="THE\nUNLIVED\n\nLUCIA";
        }
    }
    static void Cup(Transform p,float x,float z,bool marked,bool a,LuciaDeskView view)
    {
        var t=Node(p,marked?"LuciaCup":"JasonCup",x,0,z);
        Disc(t,"Saucer",gold,0,.007f,0,.214f,.014f);
        Disc(t,"Porcelain",ivory,0,.018f,0,.204f,.011f);
        Disc(t,"Cup",ivory,0,.082f,0,.132f,.119f);
        Disc(t,"Lip",gold,0,.142f,0,.135f,.006f);
        Disc(t,"Coffee",coffee,0,.146f,0,.117f,.003f);
        Part(t,"Handle",ivory,.074f,.083f,0,.067f,.07f,.026f);
        if(!marked)return;
        Part(t,"Notch",ink,0,.136f,-.067f,.013f,.022f,.007f);
        var hit=t.gameObject.AddComponent<BoxCollider>();
        hit.size=new Vector3(.205f,.165f,.20f);hit.center=Vector3.up*.0825f;
        var note=t.gameObject.AddComponent<LuciaCupNote>();note.desk=view;note.fromWriter=a;
        var so=new SerializedObject(note);
        var prop=so.FindProperty("interactionPrompt");
        if(prop!=null){prop.stringValue="[E] Inspect chipped cup";so.ApplyModifiedPropertiesWithoutUndo();}
    }
    static void Props(Transform t,bool a,LuciaDeskView view)
    {
        Material accent=a?purple:teal;
        Part(t,"WritingMat",gold,0,.003f,-.05f,1.02f,.006f,.68f);
        Part(t,"Leather",accent,0,.007f,-.05f,.998f,.005f,.658f);
        Cup(t,-.72f,-.233f,true,a,view);
        Book(t,-.74f,0,.215f,83,accent,false);
        Book(t,-.73f,.068f,.224f,94,ebony,false);
        Book(t,-.73f,.136f,.213f,87,accent,false);
        var focus=Node(t,a?"Award":"ReadingLamp",.79f,0,.192f);
        Disc(focus,"Base",ebony,0,.038f,0,.29f,.076f);
        Disc(focus,"Trim",gold,0,.078f,0,.267f,.013f);
        if(a)
        {
            Book(t,0,.01f,-.105f,-12,ebony,true);
            Part(focus,"Plinth",gold,0,.173f,0,.056f,.18f,.056f);
            for(int i=-2;i<=2;i++)
            {
                var wing=Part(focus,"Quill",gold,i*.052f,.362f,0,.035f,.31f-.04f*Mathf.Abs(i),.042f);
                wing.localRotation=Quaternion.Euler(0,0,-i*13);
            }
            Part(focus,"Jewel",purple,0,.254f,-.039f,.077f,.077f,.035f).localRotation=Quaternion.Euler(0,0,45);
        }
        else
        {
            Cup(t,.78f,-.23f,false,a,view);
            Disc(focus,"Stem",gold,0,.267f,0,.032f,.369f);
            Disc(focus,"Light",glow,0,.421f,0,.291f,.036f);
            Disc(focus,"Shade",teal,0,.493f,0,.326f,.117f);
            Disc(focus,"Top",gold,0,.563f,0,.24f,.028f);
            Disc(focus,"Finial",gold,0,.592f,0,.045f,.04f);
            for(int i=0;i<3;i++)
                Part(t,"Manuscript",paper,i*.02f,.013f+i*.004f,-.10f,.332f,.004f,.425f)
                    .localRotation=Quaternion.Euler(0,(2-i)*7,0);
            for(int i=0;i<7;i++)
                Part(t,"Ink",ink,.021f,.025f,.06f-i*.032f,i==6?.13f:.251f,.001f,.004f);
            Part(t,"Pen",gold,.3f,.023f,-.16f,.016f,.018f,.254f).localRotation=Quaternion.Euler(0,-20,0);
        }
        var lamp=Node(t,"AccentLight",a ? 0.72f : .79f,a ? 0.72f : .345f,a?-.15f:.17f).gameObject.AddComponent<Light>();
        lamp.type=LightType.Point;lamp.range=1.6f;lamp.intensity=a ? 0.65f : 1.1f;
        lamp.color=a?new Color(.64f,.41f,1f):new Color(1f,.63f,.32f);
        lamp.shadows=LightShadows.None;
    }

    static RectTransform Rect(Transform p,string name,float width,float height,float y)
    {
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.SetParent(p,false);r.anchorMin=new Vector2(.12f,.5f);r.anchorMax=new Vector2(.88f,.5f);
        r.sizeDelta=new Vector2(width,height);r.anchoredPosition=new Vector2(0,y);
        return r;
    }
    static TMP_Text TextLine(Transform p,string name,float y,int size,Color col)
    {
        var txt=Rect(p,name,0,58,y).gameObject.AddComponent<TextMeshProUGUI>();
        txt.font=name=="Credit" || !TMP_Settings.defaultFontAsset?serif:TMP_Settings.defaultFontAsset;
        txt.color=col;txt.alignment=TextAlignmentOptions.Center;txt.raycastTarget=false;
        txt.enableAutoSizing=true;txt.fontSizeMin=14;txt.fontSizeMax=size;txt.fontSize=size;
        txt.text="";return txt;
    }
    static void CreateNote(Transform parent,LuciaDeskView view)
    {
        var obj=new GameObject("CupNoteHUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));
        obj.transform.SetParent(parent,false);
        var canvas=obj.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=40;
        var scaler=obj.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
        view.note=obj.GetComponent<CanvasGroup>();view.note.alpha=0;
        view.note.interactable=false;view.note.blocksRaycasts=false;
        var panel=Rect(obj.transform,"Note",0,135,0);
        panel.anchorMin=new Vector2(.12f,.79f);panel.anchorMax=new Vector2(.88f,.79f);
        var bg=panel.gameObject.AddComponent<Image>();bg.color=new Color32(14,24,31,238);bg.raycastTarget=false;
        view.author=TextLine(panel,"Credit",27,28,new Color32(238,199,127,255));
        view.message=TextLine(panel,"Quote",-22,33,new Color32(251,246,228,255));
    }
}
#endif
