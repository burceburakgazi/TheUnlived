#if UNITY_EDITOR
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class LuciaArtBuilder110
{
    const string Title="Parallel Lives";
    const string Folder="Assets/_Game/Gallery110/";
    static readonly string[] Subjects={"Platform","Tea","City","Study"};
    static void Info(string s)=>EditorUtility.DisplayDialog(Title,s,"OK");
    static Material Make(Shader shader,string name,Color tint,Texture2D tex=null,int row=0,int col=0)
    {
        string path=Folder+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m) return m;
        m=new Material(shader){name=name};
        m.SetColor("_BaseColor",tint);
        if(tex)
        {
            m.SetTexture("_BaseMap",tex);
            m.SetTextureScale("_BaseMap",new Vector2(.48f,.24f));
            m.SetTextureOffset("_BaseMap",new Vector2(.01f+col*.5f,.005f+(3-row)*.25f));
        }
        else
        {
            m.SetFloat("_Smoothness",.38f);
            m.SetFloat("_Metallic",.28f);
        }
        AssetDatabase.CreateAsset(m,path);
        return m;
    }
    static Renderer Layer(Transform t,string name,float width,float height,float z,Material mat,bool image=false)
    {
        var obj=GameObject.CreatePrimitive(image?PrimitiveType.Quad:PrimitiveType.Cube);
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.name=name;
        obj.transform.SetParent(t,false);
        obj.transform.localPosition=Vector3.forward*z;
        obj.transform.localScale=new Vector3(width,height,image?1f:.019f);
        if(image) obj.transform.localRotation=Quaternion.Euler(0,180,0);
        var r=obj.GetComponent<Renderer>();
        r.sharedMaterial=mat;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }
    [MenuItem("The Unlived/Museum/Install Parallel Lives 110")]
    static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.name!="Museum" || SceneManager.sceneCount!=1)
        {Info("Stop Play Mode and open Museum alone.");return;}
        var roots=scene.GetRootGameObjects();
        var gallery=roots.FirstOrDefault(o=>o.name=="MuseumWalls108");
        var desk=roots.FirstOrDefault(o=>o.name=="LuciaDeskSpot")?.GetComponent<LuciaDeskView>();
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        var flat=Shader.Find("Universal Render Pipeline/Unlit");
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"ParallelLives.png");
        if(!gallery || !desk || !desk.manager || !lit || !flat || !tex)
        {Info("Check MuseumWalls108, LuciaDeskSpot, URP and ParallelLives.png.");return;}
        var walls=gallery.transform.Cast<Transform>().Where(w=>w.gameObject.activeInHierarchy &&
            (w.name.StartsWith("Terminal - ") || w.name=="02 - Bookcase" || w.name=="03 - Suitcase"))
            .OrderBy(w=>w.position.z).ToArray();
        var importer=AssetImporter.GetAtPath(Folder+"ParallelLives.png") as TextureImporter;
        if(importer && importer.npotScale!=TextureImporterNPOTScale.None)
        {
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"ParallelLives.png");
        }
        var gold=Make(lit,"Brass110",new Color32(225,176,97,255));
        var wood=Make(lit,"Ebony110",new Color32(42,27,26,255));
        var mat=Make(lit,"Linen110",new Color32(246,224,184,255));
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup(),count=0;
        Undo.SetCurrentGroupName(Title);
        try
        {
            foreach(var w in walls)
            {
                if(w.GetComponentInChildren<LuciaGallery110>(true)) continue;
                var centre=new Vector3(0,w.position.y,35);
                var hook=w.Find(Vector3.Dot(w.forward,centre-w.position)>=0?"Artwork Front":"Artwork Back");
                if(!hook) continue;
                int row=w.name=="02 - Bookcase"?3:w.name=="03 - Suitcase"?1:
                    w==walls.First(t=>t.name.StartsWith("Terminal - "))?0:2;
                var a=Make(flat,Subjects[row]+"_A",Color.white,tex,row,0);
                var b=Make(flat,Subjects[row]+"_B",Color.white,tex,row,1);
                var frame=new GameObject(Title+" - "+Subjects[row]);
                frame.transform.SetParent(hook,false);
                try
                {
                    var t=frame.transform;
                    Layer(t,"Outer rim",1.88f,1.34f,0,gold);
                    Layer(t,"Recess",1.845f,1.305f,.016f,wood);
                    Layer(t,"Bead",1.75f,1.21f,.028f,gold);
                    Layer(t,"Mat",1.72f,1.18f,.04f,mat);
                    var view=frame.AddComponent<LuciaGallery110>();
                    view.manager=desk.manager;
                    view.writer=a;
                    view.bookseller=b;
                    view.painting=Layer(t,"Canvas",1.62f,1.08f,.052f,a,true);
                }
                catch {Object.DestroyImmediate(frame);throw;}
                Undo.RegisterCreatedObjectUndo(frame,Title);
                count++;
            }
        }
        catch {Undo.RevertAllDownToGroup(group);throw;}
        Undo.CollapseUndoOperations(group);
        if(count>0) EditorSceneManager.MarkSceneDirty(scene);
        Info(count+" new paintings. "+gallery.GetComponentsInChildren<LuciaGallery110>().Length+
             " installed. Switch realities in Play Mode to compare.");
    }
}
#endif
