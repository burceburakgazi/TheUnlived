#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public static class LuciaStationBuilder
{
    const string Action="Install The Last Train";
    static readonly Color Gold=new Color32(229,191,116,255);
    static readonly Color Line=new Color32(157,121,65,255);
    static readonly Color Ivory=new Color32(251,239,212,255);
    static readonly Color Mint=new Color32(120,217,193,255);
    static TMP_FontAsset title,body;
    static void Fail(string msg) => EditorUtility.DisplayDialog(Action,msg,"OK");

    [MenuItem("The Unlived/Lucia/Install The Last Train")]
    static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Fail("Stop Play Mode first."); return; }
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var roots=scene.GetRootGameObjects();
        var journals=roots.SelectMany(r=>r.GetComponentsInChildren<LuciaJournal>(true)).ToArray();
        if (journals.Length!=1 || !journals[0].GetComponent<LuciaLockedMemory>())
        { Fail("Open Museum and check Steps 98 and 99.1."); return; }
        var j=journals[0];
        if(j.GetComponent<LuciaStationClock>()) { Fail("Already installed."); return; }
        var clock=j.desk.bookseller.transform.Find("PersonalBelongings/Clock");
        if (!clock || !clock.Find("Hour") || !clock.Find("Minute") || !clock.GetComponent<LuciaExhibitClue>())
        { Fail("Check B_Bookseller / PersonalBelongings / Clock."); return; }
        var candidates=roots.SelectMany(r=>r.GetComponentsInChildren<DecisionOrb>(true))
            .Where(x=>x.name=="DecisionOrb_Amber" && x.Type==OrbType.Causality &&
              x.GetComponent<PickupObject>() && x.GetComponent<Rigidbody>() && !x.GetComponentInParent<OrbSocket>(true)).ToArray();
        if(candidates.Length!=1) { Fail("Expected one DecisionOrb_Amber with PickupObject and Rigidbody."); return; }
        var orb=candidates[0];
        if (orb==j.GetComponent<LuciaLockedMemory>().opportunity ||
            (PrefabUtility.IsPartOfPrefabInstance(orb) && !PrefabUtility.IsAnyPrefabInstanceRoot(orb.gameObject)))
        { Fail("Check the amber orb prefab root and Step 99 reward."); return; }
        if (!EditorUtility.DisplayDialog(Action,"Move DecisionOrb_Amber above Lucia's books and hide it until the station clock is solved?","Install","Cancel")) return;
        body=j.goal.font;
        title=j.world.font;
        Undo.IncrementCurrentGroup();
        int g=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        var root=new GameObject("LastTrainCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        try
        {
            root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder=155;
            var scaler=root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var c=Undo.AddComponent<LuciaStationClock>(j.gameObject);
            Undo.RecordObject(c,Action);
            c.bell=Undo.AddComponent<AudioSource>(j.gameObject);
            c.bell.playOnAwake=false;
            c.bell.spatialBlend=0;
            c.source=clock.GetComponent<LuciaExhibitClue>();
            c.deskHour=clock.Find("Hour");
            c.deskMinute=clock.Find("Minute");
            c.journal=j;
            c.amber=orb;
            c.overlay=root;
            BuildUI(c,root.transform);
            root.SetActive(false);
            Undo.RegisterCreatedObjectUndo(root,Action);
            Undo.SetTransformParent(orb.transform,j.transform,Action);
            Undo.RecordObject(orb.transform,Action);
            orb.transform.position=j.desk.bookseller.transform.parent.TransformPoint(-.70f,1.36f,.115f);
            var rb=orb.GetComponent<Rigidbody>();
            Undo.RecordObject(rb,Action);
            rb.isKinematic=true;
            rb.useGravity=false;
            Undo.RecordObject(orb.gameObject,Action);
            orb.gameObject.SetActive(false);
            foreach(var obj in new Object[]{orb.gameObject,orb.transform,rb})
                if(PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            EditorUtility.SetDirty(c);
            Undo.CollapseUndoOperations(g);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject=j.gameObject;
            Debug.Log("LUCIA: The Last Train installed",j);
        }
        catch
        {
            Undo.RevertAllDownToGroup(g);
            if(root) Object.DestroyImmediate(root);
            throw;
        }
    }

    static RectTransform Rect(Transform p,string name,float x,float y,float w,float h)
    {
        var r=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        r.SetParent(p,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
        r.anchoredPosition=new Vector2(x,y);
        r.sizeDelta=new Vector2(w,h);
        return r;
    }
    static RectTransform Bar(Transform p,float x,float y,float w,float h,Color color,float angle=0)
    {
        var r=Rect(p,"Detail",x,y,w,h);
        r.localRotation=Quaternion.Euler(0,0,angle);
        var img=r.gameObject.AddComponent<Image>();
        img.color=color;
        img.raycastTarget=false;
        return r;
    }
    static TMP_Text Label(Transform p,string s,float x,float y,float w,float h,int size,Color col,bool serif=false)
    {
        var t=Rect(p,"Label",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font=serif?title:body;
        t.alignment=TextAlignmentOptions.Center;
        t.raycastTarget=false;
        t.enableAutoSizing=true;
        t.fontSizeMin=17;
        t.fontSizeMax=size;
        t.fontSize=size;
        t.color=col;
        t.text=s;
        return t;
    }
    static void BuildUI(LuciaStationClock c,Transform root)
    {
        var bg=Bar(root,0,0,0,0,new Color32(7,18,24,255));
        bg.anchorMin=Vector2.zero;
        bg.anchorMax=Vector2.one;
        foreach(int sign in new[]{-1,1})
        {
            Bar(root,0,sign*469,1760,2,Line);
            Bar(root,sign*880,0,2,938,Line);
            foreach(int v in new[]{-1,1}) Bar(root,sign*880,v*469,16,16,Gold,45);
        }
        Label(root,"THE LAST TRAIN",0,389,1550,86,62,Gold,true);
        Label(root,"L O N D O N      /      L - 1 7      /      L U C I A",0,311,1380,54,26,Ivory);
        var dial=Rect(root,"Station dial",-422,-12,540,540);
        for(int i=0;i<60;i++)
        {
            float a=i*Mathf.PI/30;
            float x=Mathf.Sin(a),y=Mathf.Cos(a);
            bool major=i%5==0;
            Bar(dial,x*245,y*245,major?7:3,major?29:11,major?Gold:Line,-6*i);
            if(major) Label(dial,(i==0?12:i/5).ToString(),x*197,y*197,76,56,36,Ivory,true);
        }
        c.hourHand=Rect(dial,"Hour",0,0,0,0);
        c.minuteHand=Rect(dial,"Minute",0,0,0,0);
        Bar(c.hourHand,0,55,15,142,Gold);
        Bar(c.minuteHand,0,76,7,196,Mint);
        Bar(dial,0,0,24,24,Gold,45);
        Bar(root,-70,-5,2,480,Line);
        foreach(int side in new[]{-1,1})
        {
            int x=390+side*195;
            Bar(root,x,157,363,142,new Color32(21,42,46,255));
            Bar(root,x,228,363,2,Gold);
            Label(root,side<0?"USED    /    A":"UNUSED    /    B",x,190,337,50,25,Gold,true);
            Label(root,"-- : --",x,130,337,72,45,Ivory);
        }
        c.digits=Label(root,"12 : 00",390,-15,770,141,108,Mint);
        c.response=Label(root,"",390,-165,800,140,32,Ivory);
        Bar(root,0,-317,1584,2,Line);
        c.legend=Label(root,"[A / D]   Hour       [W / S]   Minutes       [E]   Confirm       [Esc]   Back",0,-389,1650,85,32,Gold);
    }
}
#endif
