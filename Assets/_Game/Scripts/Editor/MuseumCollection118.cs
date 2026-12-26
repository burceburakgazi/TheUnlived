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
}
#endif
