#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class MuseumCollection118
{
    static bool GreenMount(Transform room,List<Space> geo,string panelName,float size,out GalleryMount mount)
    {
        mount=default;
        var panel=Descendant(room,panelName);
        if(!panel)return false;
        var backing=panel.Find("EmeraldBacking");
        var mf=backing?backing.GetComponent<MeshFilter>():null;
        if(!mf||!mf.sharedMesh)return false;
        var b=WorldBounds(mf);
        if(b.size.x>.5f||b.size.z<size+.45f||b.size.y<3f)return false;
        var n=Vector3.right*(panel.position.x<0?1:-1);
        var q=Quaternion.LookRotation(n,Vector3.up);
        // Only the lamp on this exact panel is replaced. All others stay.
        var lamp=room.GetComponentsInChildren<Transform>(true)
            .Where(t=>t.name.StartsWith("WallSconce_")&&
                Mathf.Sign(t.position.x)==Mathf.Sign(panel.position.x)&&
                Mathf.Abs(t.position.z-panel.position.z)<.3f)
            .OrderBy(t=>Mathf.Abs(t.position.z-panel.position.z)).FirstOrDefault();
        float y=room.name=="HallOfUnlivedChoices"?2.24f:2.38f;
        float half=(size+.16f)*.5f;
        if(y-half<b.min.y+.15f||y+half>b.max.y-.45f)return false;
        var p=V(b.center.x,y,b.center.z)+n*(b.extents.x+.15f);
        var box=OBB(p+n*.055f,V(size+.35f,size+.35f,.14f),q);
        if(!MountClear(geo,box,panel,lamp))return false;
        mount=new GalleryMount{position=p,rotation=q,width=size,lamp=lamp,clearance=box};
        return true;
    }
    static bool FindBlack(Transform chamber,List<Space> geo,string preferred,float x,float size,out GalleryMount mount)
    {
        if(BlackMount(chamber,geo,preferred,x,size,out mount))return true;
        // Keep alternatives on the chapter's four large black wall wings, never across a portal.
        foreach(string wall in new[]{"CH01_Entrance_Right","CH01_Entrance_Left","CH01_FinalDoorway_Left","CH01_FinalDoorway_Right"})
        foreach(float offset in new[]{4.5f,8.75f})
            if(BlackMount(chamber,geo,wall,wall.EndsWith("Left")?-offset:offset,size,out mount))
                return true;
        return false;
    }
    static bool FindGreen(Transform room,List<Space> geo,string preferred,float size,out GalleryMount mount)
    {
        if(GreenMount(room,geo,preferred,size,out mount))return true;
        foreach(var t in room.GetComponentsInChildren<Transform>(true))
            if(t.parent&&t.parent.name=="WallPanels"&&t.name.StartsWith("Panel_")&&
                GreenMount(room,geo,t.name,size,out mount))return true;
        return false;
    }
    static void WallGlow(Transform frame,float w)
    {
        // Frame is mounted with a 12cm void. Two small hidden sources wash the
        // wall instead of shining into the player's eyes, no bright sconce mesh.
        foreach(int sign in new[]{-1,1})
        {
            var h=Node(frame,sign<0?"Concealed lower wall wash":"Concealed upper wall wash",
                V(0,sign*(w*.5f-.14f),-.085f));
            var l=h.gameObject.AddComponent<Light>();l.type=LightType.Point;
            l.color=new Color(1f,.78f,.46f);l.intensity=1.15f;l.range=1.35f;
            l.shadows=LightShadows.None;
        }
    }
    static Transform RefinedFrame(Transform parent,Texture2D tex,int i,GalleryMount mount)
    {
        var t=Node(parent,Artwork[i],Vector3.zero);
        t.SetPositionAndRotation(mount.position,mount.rotation);
        float w=mount.width, full=w+.16f;
        Box(t,"Recessed backing",black,0,0,-.066f,w+.045f,w+.045f,.048f);
        Box(t,"Gilded outer frame",brass,0,0,0,full,full,.052f);
        Box(t,"Walnut recess",wood,0,0,.029f,full-.045f,full-.045f,.025f);
        Box(t,"Brass bead",brass,0,0,.044f,w+.036f,w+.036f,.015f);
        var canvas=Part(t,"Low poly painting",Painting(tex,i),V(0,0,.057f),V(w,w,1),
            PrimitiveType.Quad,Quaternion.Euler(0,180,0));
        canvas.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        WallGlow(t,w);
        return t;
    }
    static Transform NewPlinth(Transform root,string name,Vector3 pos,Quaternion q,float w,float d,float h)
    {
        var t=Node(root,name,Vector3.zero);t.SetPositionAndRotation(pos,q);
        Box(t,"Plinth foot",wood,0,.065f,0,w,.13f,d);
        Box(t,"Gallery plinth",green,0,(h-.13f)*.5f+.13f,0,w-.12f,h-.21f,d-.12f);
        Box(t,"Banded capital",brass,0,h-.09f,0,w-.04f,.045f,d-.04f);
        Box(t,"Plinth top",black,0,h-.0375f,0,w,.075f,d);
        return t;
    }
    static void ArtHead(Transform p,string prefix,Material m,float x,float y,float z,float scale)
    {
        Vector3 H(float a,float b,float c)=>V(x+a*scale,y+b*scale,z+c*scale);
        Vector2 S(float a,float b)=>R(a*scale,b*scale);
        Profile(p,prefix+"_head",m,new[]{H(0,0,0),H(0,.07f,.012f),H(0,.15f,.01f),H(0,.23f,0),H(0,.30f,-.012f),H(0,.34f,-.017f)},
            new[]{S(.059f,.05f),S(.098f,.085f),S(.117f,.098f),S(.12f,.102f),S(.10f,.085f),S(.056f,.05f)},12);
        // Small cut planes for brows, nose and lips bring the faceted face to life.
        Box(p,prefix+" nose",m,x,y+.157f*scale,z+.105f*scale,.043f*scale,.071f*scale,.051f*scale);
        foreach(int k in new[]{-1,1})
            Box(p,prefix+" brow",m,x+k*.052f*scale,y+.204f*scale,z+.092f*scale,.064f*scale,.021f*scale,.027f*scale,k*8);
        Box(p,prefix+" lips",m,x,y+.075f*scale,z+.082f*scale,.071f*scale,.018f*scale,.025f*scale);
        Profile(p,prefix+"_hair",m,new[]{H(0,.23f,-.035f),H(0,.29f,-.025f),H(0,.35f,-.02f),H(0,.38f,-.03f)},
            new[]{S(.124f,.081f),S(.128f,.101f),S(.102f,.085f),S(.048f,.043f)},10);
    }
    static void Venus(Transform root,Vector3 pos,Quaternion q)
    {
        var t=NewPlinth(root,"Venus - Marble Study",pos,q,.91f,.8f,.60f);
        var s=Node(t,"Faceted draped marble",V(0,.60f,0));
        Box(s,"Marble foot",stone,0,.035f,0,.65f,.07f,.51f);
        Profile(s,"1181_Venus_Drapery",stone,new[]{V(-.045f,.07f,0),V(-.055f,.23f,.02f),V(.015f,.49f,.04f),V(.075f,.69f,.01f),V(.035f,.85f,0),V(-.025f,1.0f,0)},
            new[]{R(.24f,.18f),R(.27f,.19f),R(.25f,.175f),R(.235f,.165f),R(.29f,.17f),R(.215f,.145f)},10);
        for(int k=0;k<5;k++)
        {
            float x=(k-2)*.086f;
            Profile(s,"1181_Venus_Fold_"+k,linen,new[]{V(x-.065f,.11f,.145f),V(x-.018f,.35f,.19f),V(x+.055f,.64f,.16f),V(x*.75f,.89f,.145f)},
                new[]{R(.042f,.043f),R(.036f,.042f),R(.045f,.052f),R(.021f,.026f)},6);
        }
        Profile(s,"1181_Venus_Torso",stone,new[]{V(-.025f,.94f,0),V(-.025f,1.06f,0),V(.01f,1.20f,0),V(.015f,1.34f,-.01f),V(.025f,1.45f,-.01f),V(.025f,1.54f,-.01f)},
            new[]{R(.21f,.14f),R(.17f,.115f),R(.22f,.15f),R(.26f,.12f),R(.19f,.10f),R(.072f,.065f)},12);
        foreach(int k in new[]{-1,1})
            Profile(s,"1181_Venus_Shoulder_"+(k+1),stone,new[]{V(k*.27f,1.20f,0),V(k*.25f,1.32f,0),V(k*.18f,1.42f,-.01f)},
                new[]{R(.054f,.064f),R(.085f,.083f),R(.09f,.075f)},8);
        ArtHead(s,"1181_Venus",stone,.035f,1.52f,-.01f,1f);
        Part(s,"Sculpted bun",stone,V(.035f,1.79f,-.12f),V(.15f,.14f,.13f),PrimitiveType.Sphere);
        Solid(t,V(0,1.25f,0),V(.91f,2.50f,.8f));
    }

    static void Victory(Transform root,Vector3 pos,Quaternion q)
    {
        var t=NewPlinth(root,"Winged Victory - Marble Study",pos,q,1.09f,.88f,.59f);
        var s=Node(t,"Winged draped figure",V(0,.59f,0));
        Box(s,"Carved base",stone,0,.035f,0,.71f,.07f,.54f);
        Profile(s,"1181_Victory_Drapery",stone,new[]{V(-.07f,.07f,0),V(-.065f,.29f,.05f),V(.02f,.56f,.085f),V(.01f,.82f,.055f),V(0,1.04f,0)},
            new[]{R(.32f,.19f),R(.31f,.23f),R(.235f,.21f),R(.215f,.155f),R(.22f,.13f)},11);
        for(int k=0;k<5;k++)
        {
            float x=(k-2)*.09f;
            Profile(s,"1181_Victory_Fold_"+k,linen,new[]{V(x-.08f,.09f,.19f),V(x-.06f,.29f,.235f),V(x+.025f,.55f,.245f),V(x*.65f,.9f,.145f)},
                new[]{R(.05f,.044f),R(.045f,.055f),R(.037f,.038f),R(.018f,.025f)},6);
        }
        Profile(s,"1181_Victory_Torso",stone,new[]{V(0,.96f,0),V(0,1.13f,.035f),V(0,1.32f,.02f),V(0,1.49f,-.01f),V(0,1.60f,-.01f)},
            new[]{R(.20f,.12f),R(.19f,.13f),R(.26f,.16f),R(.23f,.124f),R(.08f,.07f)},12);
        // Headless, with feathered wings swept back. Separate low-sided tapered
        // feathers create silhouettes and carved directional detail.
        foreach(int sign in new[]{-1,1})
        {
            string suffix=sign<0?"L":"R";
            Profile(s,"1181_WingCore_"+suffix,stone,new[]{V(sign*.16f,1.24f,-.09f),V(sign*.36f,1.52f,-.13f),V(sign*.61f,1.78f,-.15f),V(sign*.75f,2.06f,-.18f)},
                new[]{R(.11f,.09f),R(.21f,.10f),R(.19f,.082f),R(.048f,.033f)},8);
            for(int k=0;k<7;k++)
            {
                float f=k/6f;
                Profile(s,"1181_Feather_"+suffix+"_"+k,k%3==0?linen:stone,
                    new[]{V(sign*(.26f+.37f*f),1.48f+.46f*f,-.13f),
                          V(sign*(.38f+.37f*f),1.24f+.45f*f,-.15f),
                          V(sign*(.45f+.41f*f),1.00f+.52f*f,-.19f)},
                    new[]{R(.073f,.048f),R(.077f,.045f),R(.009f,.01f)},7);
            }
        }
        // The invisible volume matches the wide wings, keeping players and NPCs out.
        Solid(t,V(0,1.36f,0),V(1.83f,2.72f,.88f));
    }
    static void BronzeBust(Transform root,Vector3 pos,Quaternion q)
    {
        var t=NewPlinth(root,"The Philosopher - Bronze Bust",pos,q,.78f,.72f,1.02f);
        var bronze=Mat("MuseumBronze1181","85735A",.62f);
        var s=Node(t,"Antique bronze bust",V(0,1.02f,0));
        Box(s,"Bronze socle",bronze,0,.055f,0,.49f,.11f,.42f);
        Profile(s,"1181_Bust_Socle",bronze,new[]{V(0,.11f,0),V(0,.19f,0),V(0,.27f,0)},
            new[]{R(.18f,.14f),R(.13f,.115f),R(.21f,.14f)},10);
        Profile(s,"1181_Bust_Robe",bronze,new[]{V(0,.26f,0),V(0,.37f,0),V(0,.53f,0),V(0,.61f,0),V(0,.69f,0)},
            new[]{R(.19f,.14f),R(.30f,.18f),R(.29f,.17f),R(.14f,.10f),R(.081f,.08f)},12);
        ArtHead(s,"1181_Bronze",bronze,.018f,.65f,0,1.19f);
        // Angular beard and robe lapels mark a different material and period.
        Profile(s,"1181_Bust_Beard",bronze,new[]{V(.017f,.61f,.105f),V(.017f,.70f,.125f),V(.017f,.79f,.115f)},
            new[]{R(.043f,.044f),R(.087f,.058f),R(.098f,.04f)},9);
        foreach(int sign in new[]{-1,1})
            Box(s,"Robe fold",bronze,sign*.13f,.45f,.15f,.075f,.26f,.047f,sign*25);
        Solid(t,V(0,1.09f,0),V(.78f,2.18f,.72f));
    }

    static bool PlaceNewSculpture(Transform root,List<Space> geo,int kind)
    {
        // Prefer the entry and corridor edges; do not occupy Lucia's approach,
        // either machine or the Curator's chapter patrol corridor.
        Vector3[] candidates=kind==0?
            new[]{V(4.22f,.02f,5f),V(4.25f,.02f,2.2f),V(4.2f,.02f,7.9f),V(-4.2f,.02f,2.2f),V(-4.2f,.02f,7.9f),V(2.6f,.02f,15f),V(-2.6f,.02f,21.5f)}:
            kind==1?
            new[]{V(-4.1f,.02f,8f),V(4.1f,.02f,8f),V(-4.1f,.02f,2.3f),V(4.1f,.02f,2.3f),V(-2.6f,.02f,14.5f),V(2.6f,.02f,21f)}:
            new[]{V(2.55f,.02f,12.75f),V(-2.55f,.02f,19.75f),V(2.55f,.02f,16.25f),V(-2.55f,.02f,23.25f),V(-2.55f,.02f,16.25f),V(4.35f,.02f,2.3f),V(-4.35f,.02f,7.9f)};
        float w=kind==1?1.83f:kind==0?.91f:.78f;
        float h=kind==1?2.72f:kind==0?2.50f:2.18f;
        float d=kind==1?.88f:kind==0?.8f:.72f;
        foreach(var p in candidates)
        {
            var q=Quaternion.LookRotation(Vector3.right*(-Mathf.Sign(p.x)),Vector3.up);
            var bounds=OBB(p+Vector3.up*(h*.5f+.025f),V(w+.40f,h,d+.45f),q);
            if(!Clear(geo,bounds))continue;
            if(Physics.CheckBox(p+Vector3.up*(h*.5f+.025f),V(w*.5f,h*.5f,d*.5f),q,~0,QueryTriggerInteraction.Ignore))continue;
            if(kind==0)Venus(root,p,q);else if(kind==1)Victory(root,p,q);else BronzeBust(root,p,q);
            geo.Add(new Space(root,bounds));
            return true;
        }
        return false;
    }

    [MenuItem("The Unlived/Museum/Refine Museum Collection 118.1")]
    public static void Refine1181()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode||scene.name!="Museum"||SceneManager.sceneCount!=1)
        {Note("Stop Play Mode and open Museum on its own.");return;}
        var roots=scene.GetRootGameObjects();
        var collection=roots.FirstOrDefault(g=>g.name==Root);
        var env=roots.FirstOrDefault(g=>g.name=="MuseumEnvironment");
        var desk=roots.SelectMany(g=>g.GetComponentsInChildren<LuciaDeskView>(true)).FirstOrDefault();
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Masters.png");
        lit=Shader.Find("Universal Render Pipeline/Lit");unlit=Shader.Find("Universal Render Pipeline/Unlit");
        if(!collection||!env||!desk||!desk.writer||!desk.bookseller||!tex||!lit||!unlit)
        {Note("The installed 118 collection and Masters.png are required. Nothing changed.");return;}
        if(collection.transform.Find(RefinedRoot))
        {Note("118.1 is already installed. Nothing changed.");return;}
        var entry=env.transform.Find("GrandEntrance");
        var hall=env.transform.Find("HallOfUnlivedChoices");
        var chamber=env.transform.Find("Chapter01_Lucia");
        if(!entry||!hall||!chamber){Note("Museum room hierarchy missing. Nothing changed.");return;}
        var old=collection.transform.Cast<Transform>().Where(t=>Array.IndexOf(Artwork,t.name)>=0).ToArray();
        var geo=Geometry(scene,desk).Where(g=>!old.Any(t=>g.owner==t||g.owner.IsChildOf(t))).ToList();
        var mounts=new GalleryMount[6];
        // Mona Lisa in the entrance, Kiss in the corridor, two matched pairs
        // on the formerly empty black walls (the exact faces are read from scene).
        bool Reserve(int index,bool ok,GalleryMount mount)
        {
            if(!ok)return false;
            mounts[index]=mount;
            geo.Add(new Space(collection.transform,mount.clearance));return true;
        }
        if(!Reserve(0,FindGreen(entry,geo,"Panel_Left_1",1.80f,out var m0),m0)||
           !Reserve(3,FindGreen(hall,geo,"Panel_Right_3",1.70f,out var m3),m3)||
           !Reserve(5,FindBlack(chamber,geo,"CH01_Entrance_Right",8.75f,2.04f,out var m5),m5)||
           !Reserve(4,FindBlack(chamber,geo,"CH01_Entrance_Right",4.5f,2.04f,out var m4),m4)||
           !Reserve(1,FindBlack(chamber,geo,"CH01_FinalDoorway_Left",-8.75f,2.18f,out var m1),m1)||
           !Reserve(2,FindBlack(chamber,geo,"CH01_FinalDoorway_Left",-4.5f,2.18f,out var m2),m2))
        {Note("Could not find six clear wall sites in this Museum version. Nothing changed. Send a Scene view screenshot.");return;}

        brass=Mat("Brass","D9B174",.55f);wood=Mat("Walnut","55332C");black=Mat("Ebony","171C24");
        linen=Mat("Linen","EADDC4");stone=Mat("Marble","D9D5C8");green=Mat("GalleryGreen","173F3D");
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Refine Gallery 118.1");
        Transform refined=null;
        int statues=0;
        try
        {
            refined=Node(collection.transform,RefinedRoot,Vector3.zero);
            // Register immediately for exception rollback, and record children explicitly.
            Undo.RegisterCreatedObjectUndo(refined.gameObject,"Refine Gallery 118.1");
            foreach(var t in old)Undo.DestroyObjectImmediate(t.gameObject);
            for(int i=0;i<mounts.Length;i++)
            {
                var m=mounts[i];
                if(m.lamp&&m.lamp.gameObject.activeSelf)
                {
                    Undo.RecordObject(m.lamp.gameObject,"Conceal old panel lamp");
                    m.lamp.gameObject.SetActive(false);
                }
                var frame=RefinedFrame(refined,tex,i,m);
                Undo.RegisterCreatedObjectUndo(frame.gameObject,"Create backlit painting");
            }
            Physics.SyncTransforms();
            for(int i=0;i<3;i++)
            {
                int before=refined.childCount;
                if(PlaceNewSculpture(refined,geo,i))
                {
                    Undo.RegisterCreatedObjectUndo(refined.GetChild(before).gameObject,"Create sculpture");
                    statues++;
                    Physics.SyncTransforms();
                }
                else Debug.LogWarning("COLLECTION 118.1: No unobstructed station for sculpture "+i);
            }
            AssetDatabase.SaveAssets();
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            if(refined)Object.DestroyImmediate(refined.gameObject);
            throw;
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject=refined.gameObject;
        Note("118.1: 6/6 paintings, "+statues+"/3 new sculptures. Four paintings use the black walls; two use selected green panels. No painting plaques. Existing David and Lucia props preserved. Check the result, then save Museum. Ctrl+Z undoes the layout.");
    }
}
#endif
