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

    static bool StatueSite(Transform root,List<Space> geo)
    {
        foreach(float x in new[]{-4.25f,4.25f,-4.5f,4.5f})
        foreach(float z in new[]{5f,4.8f,8f,2f})
        {
            var p=V(x,.02f,z);var q=Quaternion.LookRotation(Vector3.right*(-Mathf.Sign(x)),Vector3.up);
            var box=OBB(p+Vector3.up*1.22f,V(1.40f,2.39f,1.22f),q);
            if(!Clear(geo,box))continue;
            if(Physics.CheckBox(p+Vector3.up*1.22f,V(.69f,1.19f,.60f),q,~0,QueryTriggerInteraction.Ignore))continue;
            // Keep the entrance aisle clear, and don't touch any existing patrol markers.
            Sculpture(root,p,q);return true;
        }
        return false;
    }

    static void SideTable(Transform p)
    {
        Box(p,"Top",wood,0,.80f,0,.83f,.075f,.48f);
        Box(p,"Brass edge",brass,0,.77f,0,.84f,.02f,.49f);
        foreach(int a in new[]{-1,1})
        foreach(int b in new[]{-1,1})
            Box(p,"Leg",black,a*.34f,.38f,b*.18f,.065f,.75f,.065f);
        Box(p,"Lower shelf",wood,0,.21f,0,.71f,.045f,.39f);
        Solid(p,V(0,.42f,0),V(.84f,.84f,.49f));
    }
    static void Laptop(Transform p)
    {
        var t=Node(p,"Writer's laptop",V(0,.85f,0));
        Box(t,"Base",steel,0,.023f,0,.49f,.043f,.35f);
        Box(t,"Keyboard inset",black,0,.048f,.035f,.43f,.008f,.21f);
        for(int y=0;y<4;y++)
        for(int x=0;x<10;x++)
            Box(t,"Key",shade,(x-4.5f)*.035f,.056f,.105f-y*.045f,.029f,.008f,.034f);
        Box(t,"Touch pad",steel,0,.05f,-.112f,.15f,.009f,.075f);
        var lid=Node(t,"Display hinge",V(0,.04f,.163f),Quaternion.Euler(-12,0,0));
        Box(lid,"Display",black,0,.16f,0,.49f,.32f,.025f);
        Box(lid,"Screen",screen,0,.16f,-.015f,.44f,.27f,.009f);
        Box(lid,"Title bar",green,0,.267f,-.022f,.42f,.04f,.006f);
        // Screen is on -Z; local title rotated once to face the player.
        var text=Node(lid,"Novel draft",V(0,.185f,-.028f),Quaternion.Euler(0,180,0));
        Plaque(text,"PLATFORM 17",0,0,0,.42f,.07f,.68f);
        for(int i=0;i<4;i++)
            Box(lid,"Draft line",linen,-.025f,.126f-i*.027f,-.023f,.32f-i*.027f,.005f,.004f);
    }
    static void Typewriter(Transform p)
    {
        var t=Node(p,"Bookshop typewriter",V(0,.85f,0));
        Box(t,"Chassis",green,0,.048f,0,.52f,.094f,.36f);
        Box(t,"Upper case",black,0,.115f,.07f,.48f,.11f,.20f);
        for(int row=0;row<4;row++)
        for(int k=0;k<10-row%2;k++)
        {
            Part(t,"Round key",linen,V((k-(9-row%2)*.5f)*.043f,.06f+row*.013f,-.133f+row*.052f),
                V(.034f,.007f,.034f),PrimitiveType.Cylinder);
        }
        Box(t,"Space bar",black,0,.069f,-.176f,.225f,.014f,.029f);
        Part(t,"Paper roller",black,V(0,.19f,.111f),V(.062f,.26f,.062f),PrimitiveType.Cylinder,Quaternion.Euler(0,0,90));
        Box(t,"Paper",linen,0,.28f,.147f,.32f,.28f,.009f,0).localRotation=Quaternion.Euler(-10,0,0);
        for(int i=0;i<4;i++)
            Box(t,"Typed line",shade,-.02f,.32f-i*.026f,.139f,.22f-i*.012f,.004f,.004f);
        Box(t,"Carriage lever",brass,.29f,.205f,.1f,.105f,.014f,.014f,26);
    }
    static void Coat(Transform p,string name,Material m,float x,float z)
    {
        var t=Node(p,name,V(x,0,z));
        // A low-poly hanging overcoat, lapels and seams.
        Profile(t,name.Replace(" ","_")+"_Cloth",m,new[]{V(0,.62f,0),V(0,.82f,0),V(0,1.16f,0),V(0,1.42f,0),V(0,1.52f,0)},
            new[]{R(.22f,.105f),R(.21f,.10f),R(.18f,.09f),R(.21f,.073f),R(.10f,.05f)},8);
        foreach(int side in new[]{-1,1})
        {
            Box(t,"Sleeve",m,side*.23f,1.11f,0,.125f,.58f,.135f,side*7);
            Box(t,"Lapel",side<0?black:m,side*.065f,1.35f,-.084f,.07f,.29f,.012f,side*21);
        }
        for(int i=0;i<3;i++)
            Part(t,"Button",brass,V(.018f,1.16f-i*.13f,-.104f),V(.024f,.024f,.014f),PrimitiveType.Sphere);
        Box(t,"Hem seam",black,0,.63f,-.089f,.31f,.012f,.009f);
    }
    static void Rack(Transform p,bool writer)
    {
        Box(p,"Stand base",wood,0,.07f,0,.68f,.14f,.43f);
        foreach(int sign in new[]{-1,1})
            Box(p,"Upright",wood,sign*.27f,.87f,0,.06f,1.65f,.065f);
        Box(p,"Rail",brass,0,1.65f,0,.65f,.045f,.05f);
        Coat(p,"Lucia coat",wine,writer?0:-.145f,-.015f);
        if(!writer)Coat(p,"Jason coat",tan,.15f,.075f);
        Solid(p,V(0,.88f,0),V(.92f,1.76f,.46f));
    }

    static bool Site(Transform desk,List<Space> geo,Vector3 size,
        Vector3[] local,out Vector3 location)
    {
        location=Vector3.zero;
        foreach(var l in local)
        {
            var p=desk.TransformPoint(l);
            var b=OBB(p+Vector3.up*(size.y*.5f+.035f),size,desk.rotation);
            // Never push furniture into the original walkable approach in front of the desk.
            if(p.x>11.30f || p.x<6.2f || p.z<29f || p.z>42.4f)continue;
            if(!Clear(geo,b))continue;
            if(Physics.CheckBox(b.center,b.extents*.96f,Quaternion.identity,~0,QueryTriggerInteraction.Ignore))continue;
            location=p;
            geo.Add(new Space(desk,b));return true;
        }
        return false;
    }

    static Transform InReality(Transform group, string name,Vector3 pos,Quaternion q)
    {
        var t=Node(group,name,Vector3.zero);
        t.SetPositionAndRotation(pos,q);
        return t;
    }
    static bool Decorate(LuciaDeskView desk,List<Space> geo,out int count)
    {
        count=0;
        var t=desk.transform;
        if(desk.writer.transform.Find(Props)||desk.bookseller.transform.Find(Props))return false;
        if(t.position.x<6 || t.forward.x<.85f)return false;
        var a=Node(desk.writer.transform,Props,Vector3.zero);
        var b=Node(desk.bookseller.transform,Props,Vector3.zero);
        Undo.RegisterCreatedObjectUndo(a.gameObject,Title);Undo.RegisterCreatedObjectUndo(b.gameObject,Title);
        const float floor=0f;
        // Both realities use the same chosen site; geometry checks include both sets of existing props.
        if(Site(t,geo,V(1.02f,1.26f,.67f),
            new[]{V(-3.13f,floor,.62f),V(2.84f,floor,.78f),V(-2.9f,floor,1.16f),V(2.65f,floor,1.25f),V(-1.22f,floor,1.42f),V(1.3f,floor,1.42f)},out var site))
        {
            foreach(var g in new[]{a,b})
            {
                var table=InReality(g,"Writing station",site,t.rotation);
                SideTable(table);
                if(g==a)Laptop(table);else Typewriter(table);
            }
            count++;
        }
        if(Site(t,geo,V(.99f,1.87f,.62f),
            new[]{V(1.18f,floor,1.52f),V(-1.20f,floor,1.52f),V(3.05f,floor,1.15f),V(-3.25f,floor,1.22f),V(2.10f,floor,1.55f),V(-2.1f,floor,1.55f)},out var coat))
        {
            Rack(InReality(a,"Coat rack",coat,t.rotation),true);
            Rack(InReality(b,"Coat rack",coat,t.rotation),false);
            count++;
        }
        if(Site(t,geo,V(1.09f,.89f,.49f),
            new[]{V(2.95f,floor,2.05f),V(-2.90f,floor,2.05f),V(2.1f,floor,2.05f),V(-2.12f,floor,2.05f),V(2.95f,floor,1.58f),V(-2.90f,floor,1.62f)},out var sign))
        {
            var p=InReality(b,"Leaning bookshop sign",sign,t.rotation);
            var board=Node(p,"Signboard",V(0,.36f,0),Quaternion.Euler(0,180,-9)*Quaternion.Euler(-12,0,0));
            Box(board,"Brass rim",brass,0,0,0,.96f,.54f,.062f);
            Box(board,"Painted board",green,0,0,.036f,.90f,.48f,.018f);
            Plaque(board,"J & L\nBOOKSHOP",0,0,.048f,.82f,.41f,1.75f);
            Solid(p,V(0,.36f,0),V(1.01f,.72f,.37f));
            count++;
        }
        if(count==0){Undo.DestroyObjectImmediate(a.gameObject);Undo.DestroyObjectImmediate(b.gameObject);}
        return count>0;
    }

    [MenuItem("The Unlived/Museum/Install Museum Collection 118")]
    public static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.name!="Museum" || SceneManager.sceneCount!=1)
        {Note("Stop Play Mode and open Museum on its own.");return;}
        var roots=scene.GetRootGameObjects();
        if(roots.Any(g=>g.name==Root))
        {Note("Collection already installed. Select MuseumCollection118 in Hierarchy to adjust the exhibits.");return;}
        var env=roots.FirstOrDefault(g=>g.name=="MuseumEnvironment");
        var desk=roots.SelectMany(g=>g.GetComponentsInChildren<LuciaDeskView>(true)).FirstOrDefault();
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Masters.png");
        lit=Shader.Find("Universal Render Pipeline/Lit");unlit=Shader.Find("Universal Render Pipeline/Unlit");
        if(!env||!desk||!desk.writer||!desk.bookseller||!desk.manager||!tex||!lit||!unlit)
        {Note("MuseumEnvironment, Lucia desk, Masters.png or URP shaders missing. Nothing changed.");return;}
        var j=desk.GetComponent<LuciaJournal>();
        font=j&&j.world?j.world.font:TMP_Settings.defaultFontAsset;
        if(!font){Note("TMP font missing. Nothing changed.");return;}
        var importer=AssetImporter.GetAtPath(Folder+"Masters.png") as TextureImporter;
        if(importer)
        {
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.wrapMode=TextureWrapMode.Clamp;
            importer.mipmapEnabled=false;
            importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Masters.png");
        }
        brass=Mat("Brass","D9B174",.55f);wood=Mat("Walnut","55332C");black=Mat("Ebony","171C24");
        linen=Mat("Linen","EADDC4");stone=Mat("Marble","D9D5C8");shade=Mat("StoneShadow","9F9B8D");
        green=Mat("GalleryGreen","173F3D");wine=Mat("LuciaWine","653A4D");
        steel=Mat("Steel","6C777A",.35f);screen=Mat("LaptopScreen","283F42");tan=Mat("JasonCoat","866744");
        Physics.SyncTransforms();
        var geo=Geometry(scene,desk);
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Title);
        var root=new GameObject(Root);
        Undo.RegisterCreatedObjectUndo(root,Title);
        int pictures=0,props=0;bool statue=false;
        try
        {
            var entry=env.transform.Find("GrandEntrance");
            var hall=env.transform.Find("HallOfUnlivedChoices");
            var chapter=env.transform.Find("Chapter01_Lucia");
            var rooms=new[]{entry,entry,hall,hall,chapter,chapter};
            var preferences=new[]{
                new[]{"Panel_Left_1","Panel_Left_2"},new[]{"Panel_Right_2","Panel_Right_1"},
                new[]{"Panel_Left_2","Panel_Left_3","Panel_Left_1"},new[]{"Panel_Right_3","Panel_Right_2"},
                new[]{"Panel_Left_2","Panel_Left_1","Panel_Left_4"},new[]{"Panel_Right_1","Panel_Right_4"}
            };
            for(int i=0;i<Artwork.Length;i++)
                if(PutPainting(root.transform,rooms[i],i,preferences[i],tex,geo))pictures++;
                else Debug.LogWarning("COLLECTION 118: No clear wall site for "+Artwork[i]);
            statue=StatueSite(root.transform,geo);
            if(!statue)Debug.LogWarning("COLLECTION 118: No clear entrance statue site.");
            Decorate(desk,geo,out props);
            if(props<3)Debug.LogWarning("COLLECTION 118: "+props+"/3 personal decor groups fit safely.");
            AssetDatabase.SaveAssets();
        }
        catch {Undo.RevertAllDownToGroup(group);throw;}
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject=root;
        Note("Installed "+pictures+"/6 paintings, "+(statue?"1":"0")+"/1 sculpture, "+props+"/3 personal decor groups. Unclear sites were skipped. Check both realities, then save Museum. Ctrl+Z undoes scene placement.");
    }
    // 118.1: plan the complete arrangement against the actual loaded Museum
    // before removing a single exhibit. Only 118's six frames are replaced.
    const string RefinedRoot="Gallery1181Layout";
    struct GalleryMount
    {
        public Vector3 position;
        public Quaternion rotation;
        public float width;
        public Transform lamp;
        public Bounds clearance;
    }
    static Transform Descendant(Transform root,string name)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);
    }
    static bool MountClear(List<Space> geo,Bounds box,Transform wall,Transform lamp)
    {
        foreach(var item in geo)
        {
            if(item.owner==wall||item.owner.IsChildOf(wall))continue;
            if(lamp&&(item.owner==lamp||item.owner.IsChildOf(lamp)))continue;
            if(item.bounds.Intersects(box))return false;
        }
        return true;
    }
    static bool BlackMount(Transform chamber,List<Space> geo,string name,float x,float size,out GalleryMount mount)
    {
        mount=default;
        var wall=Descendant(chamber,name);
        if(!wall)return false;
        var mf=wall.GetComponent<MeshFilter>();
        if(!mf||!mf.sharedMesh)return false;
        var b=WorldBounds(mf);
        Vector3 n=name.Contains("Entrance")?Vector3.forward:Vector3.back;
        if(b.size.z>.65f||b.size.x<3f||b.size.y<3.5f)return false;
        var q=Quaternion.LookRotation(n,Vector3.up);
        // A shared centreline, comfortable eye-level and generously spaced pairs.
        float y=2.38f, half=(size+.16f)*.5f;
        if(x-half<b.min.x+.5f||x+half>b.max.x-.5f||y+half>b.max.y-.35f)return false;
        var p=V(x,y,b.center.z)+n*(b.extents.z+.15f);
        var box=OBB(p+n*.055f,V(size+.42f,size+.42f,.14f),q);
        if(!MountClear(geo,box,wall,null))return false;
        mount=new GalleryMount{position=p,rotation=q,width=size,clearance=box};
        return true;
    }
}
#endif
