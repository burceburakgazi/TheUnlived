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

public static class MuseumCollection118
{
    const string Title="Museum Collection 118";
    const string Folder="Assets/_Game/Gallery118/";
    const string Root="MuseumCollection118";
    const string Props="LuciaDecor118";
    static Material brass,wood,black,linen,stone,shade,green,wine,steel,screen,tan;
    static TMP_FontAsset font;
    static Shader lit,unlit;
    static readonly string[] Artwork={
        "Mona Lisa","The Starry Night","The Great Wave","The Kiss","The Scream","Girl with a Pearl Earring"};
    static readonly string[] Artist={
        "Leonardo da Vinci","Vincent van Gogh","Katsushika Hokusai","Gustav Klimt","Edvard Munch","Johannes Vermeer"};

    static void Note(string text)=>EditorUtility.DisplayDialog(Title,text,"OK");
    static Material Mat(string name,string hex,float metallic=0)
    {
        string path=Folder+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        m=new Material(lit){name=name};
        m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metallic);
        m.SetFloat("_Smoothness",.30f);
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    static Material Painting(Texture2D tex,int i)
    {
        string path=Folder+"Master_"+i+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m)
        {
            m=new Material(unlit){name=Artwork[i]};
            AssetDatabase.CreateAsset(m,path);
        }
        m.SetColor("_BaseColor",Color.white);
        m.SetTexture("_BaseMap",tex);
        // Six square cells. A tiny inset prevents mip bleeding at their boundaries.
        m.SetTextureScale("_BaseMap",new Vector2(1f/3f-.004f,.5f-.006f));
        m.SetTextureOffset("_BaseMap",new Vector2(i%3/3f+.002f,(1-i/3)*.5f+.003f));
        EditorUtility.SetDirty(m);return m;
    }

    static Transform Node(Transform parent,string name,Vector3 pos,Quaternion? rot=null)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);t.localPosition=pos;
        t.localRotation=rot??Quaternion.identity;
        return t;
    }
    static Transform Part(Transform p,string name,Material m,Vector3 pos,Vector3 size,
        PrimitiveType kind=PrimitiveType.Cube,Quaternion? q=null)
    {
        var go=GameObject.CreatePrimitive(kind);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name=name;
        var t=go.transform;t.SetParent(p,false);t.localPosition=pos;
        t.localRotation=q??Quaternion.identity;t.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=m;
        return t;
    }
    static Transform Box(Transform p,string name,Material m,float x,float y,float z,float w,float h,float d,
        float roll=0)=>Part(p,name,m,new Vector3(x,y,z),new Vector3(w,h,d),PrimitiveType.Cube,Quaternion.Euler(0,0,roll));
    static void Plaque(Transform p,string text,float x,float y,float z,float w,float h,float size)
    {
        var t=new GameObject("Inscription",typeof(RectTransform),typeof(TextMeshPro)).GetComponent<TextMeshPro>();
        t.transform.SetParent(p,false);t.transform.localPosition=new Vector3(x,y,z);
        t.transform.localRotation=Quaternion.Euler(0,180,0);
        t.rectTransform.sizeDelta=new Vector2(w,h);
        t.font=font;t.fontSize=size;t.enableAutoSizing=true;t.fontSizeMin=size*.65f;t.fontSizeMax=size;
        t.alignment=TextAlignmentOptions.Center;t.color=new Color32(249,222,164,255);
        t.text=text;t.raycastTarget=false;
        t.textWrappingMode=TextWrappingModes.Normal;
    }

    // Compute bounds directly from mesh geometry, including the inactive reality.
    static Bounds WorldBounds(MeshFilter mf)
    {
        var b=mf.sharedMesh.bounds;var a=mf.transform.TransformPoint(b.center);
        var result=new Bounds(a,Vector3.zero);
        for(int i=0;i<8;i++)
        {
            var sign=new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
            result.Encapsulate(mf.transform.TransformPoint(b.center+Vector3.Scale(b.extents,sign)));
        }
        return result;
    }
    static Bounds OBB(Vector3 centre,Vector3 size,Quaternion q)
    {
        var b=new Bounds(centre,Vector3.zero);
        for(int i=0;i<8;i++)
        {
            var sign=new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
            b.Encapsulate(centre+q*Vector3.Scale(size*.5f,sign));
        }
        return b;
    }
    struct Space
    {
        public Transform owner;
        public Bounds bounds;
        public Space(Transform t,Bounds b){owner=t;bounds=b;}
    }
    static List<Space> Geometry(Scene scene,LuciaDeskView desk)
    {
        var list=new List<Space>();
        foreach(var root in scene.GetRootGameObjects())
        foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if(!mf.sharedMesh || !mf.GetComponent<MeshRenderer>())continue;
            var t=mf.transform;
            bool reality=t.IsChildOf(desk.writer.transform)||t.IsChildOf(desk.bookseller.transform);
            if(!t.gameObject.activeInHierarchy && !reality)continue;
            // Include both reality props, but not hidden puzzle rewards above furniture.
            if(t.GetComponentInParent<DecisionOrb>(true) && !t.gameObject.activeInHierarchy)continue;
            list.Add(new Space(t,WorldBounds(mf)));
        }
        return list;
    }
    static bool Clear(List<Space> all,Bounds box,Transform ignore=null)
    {
        foreach(var space in all)
        {
            if(ignore && space.owner.IsChildOf(ignore))continue;
            if(space.bounds.Intersects(box))return false;
        }
        return true;
    }

    static Transform Frame(Transform root,Texture2D tex,int i,Vector3 pos,Quaternion rot,float w)
    {
        var t=Node(root,Artwork[i],Vector3.zero);
        t.SetPositionAndRotation(pos,rot);
        float full=w+.16f;
        Box(t,"Gilded outer frame",brass,0,0,0,full,full,.052f);
        Box(t,"Walnut recess",wood,0,0,.029f,full-.045f,full-.045f,.025f);
        Box(t,"Brass bead",brass,0,0,.044f,w+.036f,w+.036f,.015f);
        var canvas=Part(t,"Low poly painting",Painting(tex,i),new Vector3(0,0,.057f),new Vector3(w,w,1),
            PrimitiveType.Quad,Quaternion.Euler(0,180,0));
        canvas.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        float y=-full*.5f-.115f;
        Box(t,"Museum label",black,0,y,.01f,full*.9f,.165f,.045f);
        Plaque(t,Artwork[i]+"\n"+Artist[i],0,y,.037f,full*.87f,.15f,.77f);
        return t;
    }

    static bool PutPainting(Transform root,Transform room,int i,string[] preferred,Texture2D tex,List<Space> geo)
    {
        if(!room)return false;
        var panels=room.GetComponentsInChildren<Transform>(false)
            .Where(t=>t.name.StartsWith("Panel_") && t.parent && t.parent.name=="WallPanels" && t.Find("EmeraldBacking"))
            .OrderBy(t=>{
                int n=Array.IndexOf(preferred,t.name);
                return n<0?100:n;
            }).ThenBy(t=>t.name).ToArray();
        foreach(var panel in panels)
        {
            var backing=panel.Find("EmeraldBacking").GetComponent<MeshFilter>();
            if(!backing || !backing.sharedMesh)continue;
            if(root.Cast<Transform>().Any(t=>Mathf.Abs(t.position.z-panel.position.z)<.65f &&
                 Mathf.Sign(t.position.x)==Mathf.Sign(panel.position.x)))continue;
            var b=WorldBounds(backing);
            // The room panels in Museum have world X thickness and face the aisle.
            if(b.size.x>.5f || b.size.z<1.8f || b.size.y<2.5f)continue;
            var n=Vector3.right*(panel.position.x<0?1:-1);
            var rot=Quaternion.LookRotation(n,Vector3.up);
            float side=room.name=="Chapter01_Lucia"?1.32f:room.name=="GrandEntrance"?1.12f:.98f;
            float y=room.name=="Chapter01_Lucia"?1.83f:room.name=="GrandEntrance"?1.62f:1.42f;
            foreach(float shift in new[]{0f,.42f,-.42f})
            foreach(float height in new[]{0f,-.10f,.10f})
            {
                var p=new Vector3(b.center.x,y+height,b.center.z+shift)+n*(b.extents.x+.045f);
                var extent=OBB(p+Vector3.down*.105f+n*.037f,new Vector3(side+.18f,side+.39f,.05f),rot);
                if(extent.min.y<b.min.y-.13f || extent.max.y>b.max.y-.1f)continue;
                // Ignore only its own backing/panel trim; lamps and existing exhibit meshes are checked.
                if(!Clear(geo,extent,panel))continue;
                var frame=Frame(root,tex,i,p,rot,side);
                geo.Add(new Space(frame,extent));
                return true;
            }
        }
        return false;
    }

    static void Solid(Transform t,Vector3 center,Vector3 size)
    {
        var box=t.gameObject.AddComponent<BoxCollider>();box.center=center;box.size=size;
        var nav=t.gameObject.AddComponent<NavMeshObstacle>();
        nav.shape=NavMeshObstacleShape.Box;nav.center=center;nav.size=size+new Vector3(.15f,0,.15f);
        nav.carving=true;nav.carveOnlyStationary=false;
    }

    // Tapered elliptical rings, flat normals and hand-shaped profiles produce a
    // lightweight faceted sculpture rather than a set of smooth primitive balls.
    static Mesh Faceted(string name,Vector3[] centers,Vector2[] radii,int sides)
    {
        var points=new Vector3[centers.Length*sides];
        for(int r=0;r<centers.Length;r++)
        for(int i=0;i<sides;i++)
        {
            float a=(i+.5f)*Mathf.PI*2/sides;
            points[r*sides+i]=centers[r]+new Vector3(Mathf.Cos(a)*radii[r].x,0,Mathf.Sin(a)*radii[r].y);
        }
        var vs=new List<Vector3>();var tris=new List<int>();
        void Tri(Vector3 a,Vector3 b,Vector3 c)
        {
            int k=vs.Count;vs.Add(a);vs.Add(b);vs.Add(c);tris.Add(k);tris.Add(k+1);tris.Add(k+2);
        }
        for(int r=0;r<centers.Length-1;r++)
        for(int k=0;k<sides;k++)
        {
            int j=(k+1)%sides;
            var a=points[r*sides+k];var b=points[r*sides+j];
            var c=points[(r+1)*sides+k];var d=points[(r+1)*sides+j];
            Tri(a,c,b);Tri(b,c,d);
        }
        for(int i=0;i<sides;i++)
        {
            int j=(i+1)%sides,at=(centers.Length-1)*sides;
            Tri(centers[0],points[i],points[j]);
            Tri(centers[centers.Length-1],points[at+j],points[at+i]);
        }
        var m=new Mesh{name=name};m.SetVertices(vs);m.SetTriangles(tris,0);
        m.RecalculateNormals();m.RecalculateBounds();return m;
    }
    static void Profile(Transform p,string name,Material mat,Vector3[] positions,Vector2[] radii,int sides=10)
    {
        string path=Folder+"Sculpt_"+name+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh)
        {
            mesh=Faceted(name,positions,radii,sides);
            AssetDatabase.CreateAsset(mesh,path);
        }
        var node=Node(p,name,Vector3.zero);
        node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
    }
    static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    static Vector2 R(float x,float z)=>new Vector2(x,z);

    static void Sculpture(Transform root,Vector3 pos,Quaternion rotation)
    {
        var t=Node(root,"David - Renaissance Study",Vector3.zero);
        t.SetPositionAndRotation(pos,rotation);
        Box(t,"Plinth foot",wood,0,.07f,0,1.05f,.14f,.91f);
        Box(t,"Plinth",green,0,.36f,0,.91f,.50f,.78f);
        Box(t,"Plinth brass",brass,0,.59f,0,.97f,.045f,.83f);
        Box(t,"Plinth top",black,0,.66f,0,1.04f,.10f,.89f);
        Plaque(t,"DAVID\nAfter Michelangelo",0,.37f,.402f,.84f,.34f,1.1f);
        var s=Node(t,"Faceted marble figure",new Vector3(0,.71f,0));
        Box(s,"Carved base",stone,0,.025f,0,.61f,.05f,.46f);
        // Weight on left leg, the other knee bends forward. Front is local +Z.
        Profile(s,"Left leg",stone,new[]{V(-.115f,.10f,.01f),V(-.145f,.22f,.0f),V(-.14f,.43f,.015f),V(-.12f,.57f,.01f),V(-.095f,.79f,0)},
            new[]{R(.065f,.065f),R(.075f,.069f),R(.08f,.08f),R(.098f,.093f),R(.12f,.096f)});
        Profile(s,"Right leg",stone,new[]{V(.15f,.10f,.11f),V(.18f,.23f,.085f),V(.19f,.43f,.16f),V(.145f,.57f,.11f),V(.09f,.79f,0)},
            new[]{R(.058f,.055f),R(.072f,.068f),R(.085f,.084f),R(.10f,.095f),R(.12f,.10f)});
        Box(s,"Foot L",stone,-.115f,.095f,.067f,.14f,.09f,.25f,0);
        Box(s,"Foot R",stone,.15f,.095f,.16f,.14f,.09f,.23f,0);
        Profile(s,"Torso",stone,new[]{V(0,.72f,0),V(-.025f,.85f,0),V(-.025f,.99f,-.015f),V(-.005f,1.15f,0),V(.015f,1.28f,.0f),V(.018f,1.34f,0)},
            new[]{R(.19f,.12f),R(.18f,.12f),R(.15f,.115f),R(.21f,.135f),R(.235f,.115f),R(.10f,.082f)},12);
        // Classical drapery gives the statue a distinct silhouette.
        Profile(s,"Drapery",linen,new[]{V(-.035f,.55f,.035f),V(.01f,.68f,.015f),V(-.015f,.76f,0),V(-.03f,.87f,0)},
            new[]{R(.12f,.115f),R(.205f,.15f),R(.216f,.16f),R(.18f,.13f)},9);
        Profile(s,"Lowered arm",stone,new[]{V(.27f,.79f,.04f),V(.31f,.91f,.025f),V(.30f,1.05f,.005f),V(.25f,1.18f,0),V(.205f,1.28f,0)},
            new[]{R(.048f,.055f),R(.052f,.048f),R(.065f,.07f),R(.075f,.073f),R(.084f,.08f)});
        Profile(s,"Raised upper arm",stone,new[]{V(-.30f,1.02f,.06f),V(-.285f,1.14f,.015f),V(-.215f,1.28f,0)},
            new[]{R(.063f,.063f),R(.07f,.07f),R(.085f,.08f)});
        Profile(s,"Raised forearm",stone,new[]{V(-.30f,1.02f,.08f),V(-.285f,1.14f,.16f),V(-.245f,1.27f,.16f),V(-.18f,1.34f,.115f)},
            new[]{R(.064f,.063f),R(.053f,.059f),R(.048f,.05f),R(.06f,.05f)});
        Profile(s,"Neck and head",stone,new[]{V(.018f,1.31f,0),V(.018f,1.4f,0),V(.042f,1.43f,.014f),V(.044f,1.5f,.01f),V(.042f,1.59f,0),V(.036f,1.65f,-.005f)},
            new[]{R(.073f,.067f),R(.064f,.06f),R(.083f,.076f),R(.106f,.087f),R(.107f,.085f),R(.082f,.07f)},12);
        Part(s,"Nose",stone,V(.044f,1.51f,.089f),V(.042f,.054f,.052f),PrimitiveType.Sphere);
        foreach(int sign in new[]{-1,1})
        {
            Box(s,"Brow",stone,.044f+sign*.043f,1.545f,.083f,.043f,.014f,.022f,sign*8);
            Box(s,"Eye recess",shade,.044f+sign*.046f,1.532f,.088f,.028f,.007f,.008f);
        }
        Box(s,"Lips",shade,.044f,1.47f,.083f,.047f,.009f,.012f);
        for(int k=0;k<12;k++)
        {
            float a=k*Mathf.PI*2/12;
            Part(s,"Carved curl",stone,V(.04f+.088f*Mathf.Cos(a),1.61f+.025f*Mathf.Sin(k*2),-.01f+.075f*Mathf.Sin(a)),
                V(.075f,.072f,.072f),PrimitiveType.Sphere);
        }
        Solid(t,V(0,1.19f,0),V(1.05f,2.38f,.91f));
    }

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
