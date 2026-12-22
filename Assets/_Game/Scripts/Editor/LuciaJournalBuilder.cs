#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public static class LuciaJournalBuilder
{
    const string Action = "Install Memory Archive";
    static readonly Color Gold = new Color32(232,196,127,255);
    static readonly Color Ivory = new Color32(245,235,211,255);
    static readonly Color Quiet = new Color32(156,169,174,255);
    static readonly Color GoldLine = new Color32(185,144,83,165);
    static TMP_FontAsset title, body;

    static T[] All<T>() where T:Component =>
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
        .SelectMany(x => x.GetComponentsInChildren<T>(true)).ToArray();

    static void Warn(string message) => EditorUtility.DisplayDialog(Action,message,"OK");

    [MenuItem("The Unlived/Lucia/Install Memory Archive")]
    static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Warn("Stop Play Mode first."); return; }
        var desks = All<LuciaDeskView>();
        var players = All<PlayerInteraction>();
        var terminals = All<RealityTerminal>();
        if (desks.Length!=1 || !desks[0].manager || players.Length!=1 || terminals.Length!=1)
        { Warn("Open Museum. Expected one LuciaDeskView, PlayerInteraction and RealityTerminal."); return; }
        var d=desks[0];
        if (All<LuciaJournal>().Length>0) { Warn("Archive already installed. Nothing changed."); return; }
        if (d.GetComponentsInChildren<LuciaExhibitClue>(true).Length<12 ||
            d.GetComponentsInChildren<LuciaCupNote>(true).Length<2)
        { Warn("Check the original Step 97 desk and belongings in both realities."); return; }
        var panel=d.GetComponentInChildren<LuciaEvidencePanel>(true);
        if (!panel || !panel.body || !panel.body.font) { Warn("Check LuciaEvidence body font."); return; }
        body=panel.body.font;
        title=d.author && d.author.font ? d.author.font : body;
        var controls=players[0].GetComponentsInChildren<MonoBehaviour>(true)
            .Where(x => x && (x is PlayerInteraction || x.GetType().Name=="FirstPersonController" ||
                 x.GetType().Name=="MouseLook" || x.GetType().Name=="PlayerNoiseEmitter")).Cast<Behaviour>().ToArray();
        Undo.IncrementCurrentGroup();
        int g=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        var root=new GameObject("LuciaJournalCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        try
        {
            var canvas=root.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=65;
            var scale=root.GetComponent<CanvasScaler>();
            scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1920,1080);
            scale.matchWidthOrHeight=.5f;
            var j=Undo.AddComponent<LuciaJournal>(d.gameObject);
            Undo.RecordObject(j,Action);
            j.desk=d;
            j.interaction=players[0];
            j.terminal=terminals[0];
            j.inspection=All<MemoryInspectionUI>().FirstOrDefault();
            j.controls=controls;
            var hud=Panel(root.transform,"Current objective",.019f,.813f,.303f,.967f,new Color32(8,16,24,228));
            j.hud=hud.gameObject;
            Panel(hud,"Spine",0,0,.006f,1,Gold);
            j.world=Text(hud,"Reality",.05f,.726f,.965f,.949f,22,Gold,true);
            j.goal=Text(hud,"Objective",.05f,.274f,.956f,.711f,27,Ivory);
            j.progress=Text(hud,"Journal",.05f,.045f,.95f,.23f,19,Gold);
            j.progress.text="[J]  JOURNAL     0 / 14";
            var page=Panel(root.transform,"Archive",0,0,1,1,new Color32(8,15,22,255));
            j.page=page.gameObject;
            Panel(page,"Writer column",.203f,.15f,.577f,.787f,new Color32(66,42,85,75));
            Panel(page,"Bookseller column",.585f,.15f,.959f,.787f,new Color32(103,67,33,62));
            Text(page,"Heading",.045f,.88f,.718f,.96f,54,Gold,true).text="LUCIA   /   MEMORY ARCHIVE";
            j.countLabel=Text(page,"Count",.74f,.89f,.957f,.95f,23,Gold,true);
            j.countLabel.alignment=TextAlignmentOptions.Right;
            j.countLabel.text="DISCOVERED     0 / 14";
            Rule(page,.872f);
            Text(page,"Index",.046f,.792f,.20f,.861f,21,Quiet,true).text="EVIDENCE";
            Text(page,"A",.217f,.792f,.573f,.861f,24,new Color32(212,178,253,255),true).text="A    /    THE LIFE SHE CHOSE";
            Text(page,"B",.60f,.792f,.958f,.861f,24,Gold,true).text="B    /    THE LIFE SHE NEVER LIVED";
            string[] labels={"Train ticket","Clock","Photograph","Drawer","Suitcase","Bookshelf","Coffee cup"};
            j.entries=new TMP_Text[14];
            for(int i=0;i<7;i++)
            {
                float y=.787f-i*.091f;
                Rule(page,y);
                Text(page,"Item "+i,.046f,y-.085f,.192f,y-.006f,26,Gold,true).text=labels[i];
                for(int s=0;s<2;s++)
                {
                    float x=.217f+.382f*s;
                    var cell=Text(page,"Entry "+(i*2+s),x,y-.085f,x+.346f,y-.006f,26,Quiet);
                    cell.text="Not yet examined";
                    j.entries[2*i+s]=cell;
                }
            }
            Rule(page,.15f);
            Text(page,"Next",.045f,.036f,.19f,.124f,22,Gold,true).text="CURRENT LEAD";
            j.pageGoal=Text(page,"Active objective",.217f,.027f,.79f,.135f,27,Ivory);
            Text(page,"Exit",.82f,.036f,.956f,.124f,21,Gold).text="[J]  /  [TAB]   CLOSE";
            j.page.SetActive(false);
            j.hud.SetActive(false);
            Undo.RegisterCreatedObjectUndo(root,Action);
            EditorUtility.SetDirty(j);
            Undo.CollapseUndoOperations(g);
            EditorSceneManager.MarkSceneDirty(d.gameObject.scene);
            Selection.activeGameObject=d.gameObject;
            Debug.Log("LUCIA: Archive ready | 14 entries | J or Tab",d);
        }
        catch
        {
            Undo.RevertAllDownToGroup(g);
            if(root) Object.DestroyImmediate(root);
            throw;
        }
    }

    static RectTransform Rect(Transform parent,string name,float x,float y,float right,float top)
    {
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.SetParent(parent,false);
        r.anchorMin=new Vector2(x,y);
        r.anchorMax=new Vector2(right,top);
        r.offsetMin=r.offsetMax=Vector2.zero;
        return r;
    }

    static RectTransform Panel(Transform parent,string name,float x,float y,float right,float top,Color color)
    {
        var r=Rect(parent,name,x,y,right,top);
        var image=r.gameObject.AddComponent<Image>();
        image.color=color;
        image.raycastTarget=false;
        return r;
    }

    static void Rule(Transform page,float y) => Panel(page,"Rule",.043f,y,.959f,y+.0015f,GoldLine);

    static TMP_Text Text(Transform parent,string name,float x,float y,float right,float top,int size,Color color,bool heading=false)
    {
        var t=Rect(parent,name,x,y,right,top).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=heading ? title : body;
        t.raycastTarget=false;
        t.alignment=TextAlignmentOptions.Left;
        t.enableAutoSizing=true;
        t.fontSizeMin=12;
        t.fontSizeMax=size;
        t.fontSize=size;
        t.color=color;
        t.text="";
        return t;
    }
}
#endif
