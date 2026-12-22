#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class MemoryLostUIBuilder
{
    const string Label = "Build Memory Lost UI";
    static readonly Color Gold = new Color32(218,187,124,255);
    static readonly Color Bronze = new Color32(120,95,64,255);

    [MenuItem("The Unlived/Curator/Build Memory Lost UI")]
    static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Warn("Stop Play Mode first."); return; }
        var selected = Selection.activeGameObject;
        var manager = selected ? selected.GetComponent<CuratorContainment>() : null;
        if (!manager || !selected.scene.IsValid() || EditorUtility.IsPersistent(selected))
        {
            Warn("Select CuratorContainmentManager in the Museum Hierarchy.");
            return;
        }
        var so = new SerializedObject(manager);
        string[] fields = {"containmentCanvas","titleText","subtitleText"};
        foreach (string key in fields)
        {
            var prop=so.FindProperty(key);
            if (prop==null) { Warn("Missing field in CuratorContainment: "+key); return; }
            if (prop.objectReferenceValue)
            {
                Warn("UI already connected: "+key+". Nothing changed.");
                return;
            }
        }
        foreach (var obj in selected.scene.GetRootGameObjects())
            if (obj.name=="ContainmentCanvas")
            {
                Warn("ContainmentCanvas already exists. Rename it if you want to keep it separately.");
                return;
            }
        var heading=FontFor("cinzel",false);
        var body=FontFor("cormorantgaramond",true);
        if (!heading || !body) { Warn("No usable TextMeshPro font. Check TMP Essential Resources."); return; }

        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Label);
        var root=new GameObject("ContainmentCanvas",typeof(RectTransform),typeof(Canvas),
            typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(CanvasGroup));
        try
        {
            if (root.scene!=selected.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,selected.scene);
            var canvas=root.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=300;
            var scaler=root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.matchWidthOrHeight=.5f;
            var fade=root.GetComponent<CanvasGroup>();
            fade.alpha=0;
            fade.interactable=false;
            fade.blocksRaycasts=false;
            var bg=Piece(root.transform,"Midnight",0,0,0,0,new Color32(9,12,19,255));
            bg.GetComponent<Image>().raycastTarget=true;
            Stretch(bg,0);
            Frame(bg,44,Gold,2);
            Frame(bg,55,Bronze,1);
            foreach (int x in new[]{-1,1})
            foreach (int y in new[]{-1,1})
            {
                var corner=Node(bg,"Corner");
                corner.anchorMin=corner.anchorMax=new Vector2(x>0?1:0,y>0?1:0);
                corner.anchoredPosition=new Vector2(-x*70,-y*70);
                corner.sizeDelta=Vector2.zero;
                Piece(corner,"Jewel",0,0,14,14,Gold,45);
                Piece(corner,"Step",-x*46,0,66,2,Gold);
                Piece(corner,"Step",0,-y*46,2,66,Gold);
            }
            foreach (int y in new[]{-1,1})
            {
                float level=y*172;
                foreach(int x in new[]{-1,1})
                {
                    Piece(bg,"Ray",x*171,level,252,2,Gold);
                    Piece(bg,"Ray",x*137,level+9*y,176,1,Bronze);
                    Piece(bg,"Point",x*312,level,7,7,Gold,45);
                }
                Piece(bg,"Diamond",0,level,37,37,Gold,45);
                Piece(bg,"Inset",0,level,32,32,new Color32(9,12,19,255),45);
                Piece(bg,"Memory",0,level,15,15,new Color32(194,150,234,255),45);
            }
            var title=Type(bg,"TitleText","MEMORY LOST",heading,35,95,Gold);
            title.characterSpacing=8;
            var sub=Type(bg,"SubtitleText","Some choices refuse to be remembered.",body,-68,40,
                new Color32(231,220,202,255));
            if (!body.name.ToLowerInvariant().Contains("italic")) sub.fontStyle=FontStyles.Italic;
            Undo.RegisterCreatedObjectUndo(root,Label);
            so.FindProperty(fields[0]).objectReferenceValue=fade;
            so.FindProperty(fields[1]).objectReferenceValue=title;
            so.FindProperty(fields[2]).objectReferenceValue=sub;
            so.ApplyModifiedProperties();
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(selected.scene);
            Selection.activeGameObject=root;
            Debug.Log("Memory Lost UI ready. Fonts: "+heading.name+" / "+body.name,root);
            if (so.FindProperty("respawnPoint")?.objectReferenceValue==null)
                Debug.LogWarning("Assign LuciaCheckpoint to Respawn Point before testing.",manager);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            if(root) Object.DestroyImmediate(root);
            throw;
        }
    }

    static void Warn(string msg) => EditorUtility.DisplayDialog(Label,msg,"OK");

    static TMP_FontAsset FontFor(string family,bool italic)
    {
        TMP_FontAsset best=null;
        int score=-1;
        foreach (var id in AssetDatabase.FindAssets("t:TMP_FontAsset",new[]{"Assets"}))
        {
            var f=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(id));
            if (!f) continue;
            var n=f.name.ToLowerInvariant().Replace(" ","").Replace("-","").Replace("_","");
            if (!n.Contains(family)) continue;
            int rank=(n.Contains("italic")==italic?4:0)+(n.Contains("regular")?1:0);
            if(rank>score) { best=f;score=rank; }
        }
        return best?best:TMP_Settings.defaultFontAsset;
    }

    static RectTransform Node(Transform parent,string name)
    {
        var obj=new GameObject(name,typeof(RectTransform));
        obj.layer=parent.gameObject.layer;
        var rect=(RectTransform)obj.transform;
        rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
        return rect;
    }

    static RectTransform Piece(Transform parent,string name,float x,float y,float w,float h,Color col,float angle=0)
    {
        var r=Node(parent,name);
        r.anchoredPosition=new Vector2(x,y);
        r.sizeDelta=new Vector2(w,h);
        r.localRotation=Quaternion.Euler(0,0,angle);
        var image=r.gameObject.AddComponent<Image>();
        image.color=col;
        image.raycastTarget=false;
        return r;
    }

    static void Stretch(RectTransform r,float margin)
    {
        r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
        r.offsetMin=Vector2.one*margin;r.offsetMax=-Vector2.one*margin;
    }

    static void Frame(Transform parent,float margin,Color col,float width)
    {
        var frame=Node(parent,"Frame");
        Stretch(frame,margin);
        for (int i=0;i<2;i++)
        {
            var horizontal=Piece(frame,"Border",0,0,0,width,col);
            horizontal.anchorMin=new Vector2(0,i);
            horizontal.anchorMax=new Vector2(1,i);
            var vertical=Piece(frame,"Border",0,0,width,0,col);
            vertical.anchorMin=new Vector2(i,0);
            vertical.anchorMax=new Vector2(i,1);
        }
    }

    static TextMeshProUGUI Type(Transform parent,string name,string message,TMP_FontAsset font,
        float y,float size,Color color)
    {
        var r=Node(parent,name);
        r.anchorMin=new Vector2(.09f,.5f);r.anchorMax=new Vector2(.91f,.5f);
        r.sizeDelta=new Vector2(0,size*1.5f);
        r.anchoredPosition=new Vector2(0,y);
        var t=r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font=font;t.text=message;t.color=color;
        t.alignment=TextAlignmentOptions.Center;
        t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=16;t.fontSizeMax=size;
        t.raycastTarget=false;
        return t;
    }
}
#endif
