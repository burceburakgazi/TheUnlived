#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;

public static class LuciaLastWordBuilder
{
    const string Action="Install or Repair Platform 17";
    static readonly Color Gold=new Color32(229,191,116,255);
    static readonly Color Line=new Color32(157,121,65,255);
    static readonly Color Ivory=new Color32(251,239,212,255);
    static readonly Color Mint=new Color32(120,217,193,255);
    static TMP_FontAsset title,body;
    static void Fail(string msg) => EditorUtility.DisplayDialog(Action,msg,"OK");

    [MenuItem("The Unlived/Lucia/Install or Repair Platform 17")]
    static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Fail("Stop Play Mode first."); return; }
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var roots=scene.GetRootGameObjects();
        var journals=roots.SelectMany(r=>r.GetComponentsInChildren<LuciaJournal>(true)).ToArray();
        if (journals.Length!=1 || !journals[0].GetComponent<LuciaLockedMemory>())
        { Fail("Open Museum and check Steps 98 and 99.1."); return; }
        var j=journals[0];

        var writer=j.desk.writer.transform;
        var bookseller=j.desk.bookseller.transform;
        var brass=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/LuciaDesk/Brass.mat");
        if(!j.GetComponent<LuciaStationClock>() || !writer.Find("Volume") || !bookseller.Find("Manuscript") || !brass)
        { Fail("Check Step 100, the novel, manuscript and Brass.mat."); return; }
        var book=writer.Cast<Transform>().FirstOrDefault(t=>t.name=="Volume" && t.Find("Title"));
        if (!book || !book.Find("Title").GetComponent<TextMeshPro>() || !j.GetComponent<LuciaLockedMemory>().offer)
        { Fail("Check the original novel Title and publishing offer."); return; }
        var existing=j.GetComponent<LuciaLastWord>();
        if(existing)
        {
            if(!existing.slot || !existing.overlay || !existing.sapphire)
            { Fail("Incomplete Step 101. Check BookmarkSlot, LastWordCanvas and Sapphire on LuciaDeskSpot."); return; }
            Undo.IncrementCurrentGroup();
            int repair=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Action);
            try
            {
                Undo.RecordObject(existing,Action);
                Upgrade(existing,book,writer,brass);
                Undo.CollapseUndoOperations(repair);
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject=existing.bookmark.gameObject;
                Debug.Log("LUCIA: Platform 17 ready | BrassBookmark",existing.bookmark);
            }
            catch { Undo.RevertAllDownToGroup(repair); throw; }
            return;
        }
        var candidates=roots.SelectMany(r=>r.GetComponentsInChildren<DecisionOrb>(true))
            .Where(x=>x.name=="DecisionOrb_Sapphire" && x.Type==OrbType.Causality &&
              x.GetComponent<PickupObject>() && x.GetComponent<Rigidbody>() && !x.GetComponentInParent<OrbSocket>(true)).ToArray();
        if(candidates.Length!=1) { Fail("Expected one DecisionOrb_Sapphire with PickupObject and Rigidbody."); return; }
        var orb=candidates[0];
        if (orb==j.GetComponent<LuciaLockedMemory>().opportunity ||
            (PrefabUtility.IsPartOfPrefabInstance(orb) && !PrefabUtility.IsAnyPrefabInstanceRoot(orb.gameObject)))
        { Fail("Check the sapphire orb prefab root and Step 99 reward."); return; }
        if (!EditorUtility.DisplayDialog(Action,"Move DecisionOrb_Sapphire above the suitcase and hide it until the bookmark puzzle is solved?","Install","Cancel")) return;
        body=j.goal.font;
        title=j.world.font;
        Undo.IncrementCurrentGroup();
        int g=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        var root=new GameObject("LastWordCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        try
        {
            root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder=155;
            var scaler=root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var c=Undo.AddComponent<LuciaLastWord>(j.gameObject);
            Undo.RecordObject(c,Action);
            var sheet=new GameObject("LightTable");
            Undo.RegisterCreatedObjectUndo(sheet,Action);
            sheet.transform.SetParent(bookseller,false);
            sheet.transform.localPosition=new Vector3(.04f,.029f,-.10f);
            sheet.AddComponent<BoxCollider>().size=new Vector3(.358f,.04f,.436f);
            var target=sheet.AddComponent<LuciaManuscript>();
            target.puzzle=c;
            Prompt(target,"[E] Examine manuscript");
            c.slot=new GameObject("BookmarkSlot").transform;
            c.slot.SetParent(sheet.transform,false);
            for(int i=0;i<4;i++) Rail(sheet.transform,brass,.14f,.125f-i*.055f,.014f,.012f);
            c.journal=j;
            c.sapphire=orb;
            c.overlay=root;
            Upgrade(c,book,writer,brass);
            BuildUI(c,root.transform);
            root.SetActive(false);
            Undo.RegisterCreatedObjectUndo(root,Action);
            Undo.SetTransformParent(orb.transform,j.transform,Action);
            Undo.RecordObject(orb.transform,Action);
            orb.transform.position=j.desk.bookseller.transform.parent.TransformPoint(1.78f,1.34f,-.09f);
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
            Selection.activeGameObject=c.bookmark.gameObject;
            Debug.Log("LUCIA: Platform 17 ready | BrassBookmark",j);
        }
        catch
        {
            Undo.RevertAllDownToGroup(g);
            if(root) Object.DestroyImmediate(root);
            throw;
        }
    }

    static void Upgrade(LuciaLastWord c,Transform book,Transform writer,Material brass)
    {
        var label=book.Find("Title").GetComponent<TextMeshPro>();
        Undo.RecordObject(label.gameObject,Action);
        label.gameObject.SetActive(false);
        var old=book.Find("Platform17_Jacket");
        if(old) Undo.DestroyObjectImmediate(old.gameObject);
        var jacket=new GameObject("Platform17_Jacket");
        jacket.transform.SetParent(book,false);
        jacket.transform.localPosition=new Vector3(-.028f,.073f,0);
        var j=c.GetComponent<LuciaJournal>();
        c.journal=j;
        Print(jacket.transform,label.font,"PLATFORM",.095f,.052f,34);
        Print(jacket.transform,label.font,"17",.036f,.079f,66);
        Print(jacket.transform,j.goal.font,"A  N O V E L",-.021f,.034f,22);
        Print(jacket.transform,label.font,"LUCIA",-.078f,.039f,29);
        Print(jacket.transform,label.font,"CAMINOS",-.11f,.036f,26);
        foreach(int side in new[]{-1,1})
        {
            Rail(jacket.transform,brass,.052f*side,-.048f,.065f,.002f);
            Rail(jacket.transform,brass,.091f*side,.002f,.002f,.263f);
        }
        Undo.RegisterCreatedObjectUndo(jacket,Action);
        var lamp=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/LuciaDesk/Lamp.mat");
        var oldStrip=c.bookmark ? c.bookmark.transform : writer.Find("BrassBookmark");
        if(oldStrip && (!oldStrip.GetComponent<LuciaBookmark>() || oldStrip.parent!=writer))
            throw new System.InvalidOperationException("Check the existing BrassBookmark under A_Writer.");
        if(oldStrip) Undo.DestroyObjectImmediate(oldStrip.gameObject);
        var strip=new GameObject("BrassBookmark");
        strip.transform.SetParent(writer,false);
        strip.transform.localPosition=writer.InverseTransformPoint(book.TransformPoint(.106f,.091f,-.038f));
        strip.transform.rotation=book.rotation;
        foreach(int side in new[]{-1,1})
            Rail(strip.transform,brass,side*.027f,0,.011f,.252f);
        for(int i=-2;i<=2;i++) Rail(strip.transform,brass,0,i*.061f,.061f,.011f);
        Rail(strip.transform,brass,0,-.148f,.042f,.042f);
        var charm=strip.transform.GetChild(strip.transform.childCount-1);
        charm.localRotation=Quaternion.Euler(0,45,0);
        Rail(strip.transform,lamp?lamp:brass,0,-.148f,.022f,.022f);
        var gem=strip.transform.GetChild(strip.transform.childCount-1);
        gem.localPosition+=Vector3.up*.006f;
        gem.localRotation=Quaternion.Euler(0,45,0);
        var hit=strip.AddComponent<BoxCollider>();
        hit.center=new Vector3(-.083f,0,.015f);
        hit.size=new Vector3(.315f,.045f,.397f);
        var rigid=strip.AddComponent<Rigidbody>();
        rigid.isKinematic=true;
        rigid.useGravity=false;
        c.bookmark=strip.AddComponent<PickupObject>();
        Prompt(c.bookmark,"[E] Take gold bookmark  /  Platform 17 - Lucia Caminos");
        strip.AddComponent<LuciaBookmark>().puzzle=c;
        Undo.RegisterCreatedObjectUndo(strip,Action);
        var offer=j.GetComponent<LuciaLockedMemory>().offer;
        Undo.RecordObject(offer,Action);
        offer.detail="Dear Lucia, we offer you a contract for Platform 17. Please come to London by October 31.";
        foreach(var clue in writer.GetComponentsInChildren<LuciaExhibitClue>(true))
        {
            if(clue.name!="ShelfLabel") continue;
            Undo.RecordObject(clue,Action);
            clue.detail="Platform 17 by Lucia Caminos. One novel, printed in twelve languages.";
        }
        EditorUtility.SetDirty(c);
    }

    static void Print(Transform parent,TMP_FontAsset font,string value,float z,float height,int size)
    {
        var obj=new GameObject(value,typeof(RectTransform),typeof(TextMeshPro));
        var t=obj.GetComponent<TextMeshPro>();
        t.transform.SetParent(parent,false);
        t.transform.localRotation=Quaternion.Euler(90,0,0);
        t.transform.localPosition=new Vector3(0,.002f,z);
        t.transform.localScale=Vector3.one*.01f;
        t.rectTransform.sizeDelta=new Vector2(17.3f,height*100f);
        t.font=font;
        t.text=value;
        t.color=new Color32(255,226,158,255);
        t.alignment=TextAlignmentOptions.Center;
        t.textWrappingMode=TextWrappingModes.NoWrap;
        t.enableAutoSizing=true;
        t.fontSizeMin=6;
        t.fontSizeMax=size;
        t.fontSize=size;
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
    static void Prompt(Interactable target,string value)
    {
        var data=new SerializedObject(target);
        data.FindProperty("interactionPrompt").stringValue=value;
        data.ApplyModifiedProperties();
    }
    static void Rail(Transform parent,Material material,float x,float z,float width,float length)
    {
        var rail=GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(rail.GetComponent<Collider>());
        rail.name="Brass";
        rail.transform.SetParent(parent,false);
        rail.transform.localPosition=new Vector3(x,0,z);
        rail.transform.localScale=new Vector3(width,.008f,length);
        rail.GetComponent<Renderer>().sharedMaterial=material;
    }
    static void BuildUI(LuciaLastWord c,Transform root)
    {
        var bg=Bar(root,0,0,0,0,new Color32(8,17,23,255));
        bg.anchorMin=Vector2.zero;
        bg.anchorMax=Vector2.one;
        foreach(int sign in new[]{-1,1})
        {
            Bar(root,0,sign*467,1760,2,Line);
            Bar(root,sign*880,0,2,934,Line);
            foreach(int v in new[]{-1,1}) Bar(root,sign*880,v*467,16,16,Gold,45);
        }
        var grid=Rect(root,"Paper",-420,0,670,670);
        Bar(grid,0,0,662,662,Line);
        Bar(grid,0,0,658,658,new Color32(15,35,40,255));
        c.windows=new Image[4];
        for(int i=0;i<4;i++) c.windows[i]=Bar(grid,0,0,65,65,i==0?Gold:Mint).GetComponent<Image>();
        c.letters=new TMP_Text[64];
        for(int i=0;i<64;i++)
        {
            Vector2 pt=LuciaLastWord.Cell(i%8,i/8);
            c.letters[i]=Label(grid,LuciaLastWord.Grid[i].ToString(),pt.x,pt.y,60,62,38,Ivory,true);
        }
        var start=LuciaLastWord.Cell(5,1);
        var end=LuciaLastWord.Cell(5,4);
        Bar(grid,start.x-28,start.y+28,22,22,Gold,45);
        foreach(int off in new[]{33,39}) Bar(grid,end.x,end.y-off,52,3,Gold);
        c.pointer=Bar(grid,0,0,12,12,new Color32(124,60,128,255),45);
        Label(root,"LUCIA   /   UNFINISHED MANUSCRIPT",-420,388,820,54,23,Gold,true);
        Label(root,"[W A S D]   Move        [Q]   Turn",-420,-390,770,62,28,Ivory);
        Bar(root,0,0,2,726,Line);
        c.heading=Label(root,"THE LAST WORD",425,308,790,114,46,Gold,true);
        Label(root,"For the person who could have changed the ending with a single word.",425,176,690,131,31,Ivory);
        Bar(root,425,84,543,2,Line);
        c.word=Label(root,"",425,0,730,138,78,Mint,true);
        c.message=Label(root,"Move the purple pin onto the gold diamond. Read down to the double line.",425,-178,724,195,32,Ivory);
        c.actions=Label(root,"[E]   Read        [Esc]   Back",425,-386,820,75,26,Gold);
    }
}
#endif
