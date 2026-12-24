using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;

public static class MuseumCollision1153
{
    const string Menu="The Unlived/Museum/Fix Columns and Carry 115.3";
    [MenuItem(Menu)]
    static void Install()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.name!="Museum")
        {Message("Open Museum outside Play Mode.");return;}
        var roots=scene.GetRootGameObjects();
        var env=roots.FirstOrDefault(g=>g.name=="MuseumEnvironment");
        var interaction=roots.SelectMany(g=>g.GetComponentsInChildren<PlayerInteraction>(true)).FirstOrDefault();
        if(!env || !interaction){Message("MuseumEnvironment or PlayerInteraction missing.");return;}
        var so=new SerializedObject(interaction);
        var hand=so.FindProperty("holdPoint")?.objectReferenceValue as Transform;
        var cam=so.FindProperty("playerCamera")?.objectReferenceValue as Camera;
        var player=interaction.GetComponentInParent<CharacterController>();
        if(!hand || !cam || !player || hand.parent!=cam.transform)
        {Message("Check PlayerInteraction > Hold Point and Player Camera.");return;}
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        int columns=0,panels=0,sides=0,lights=0;
        foreach(var t in env.GetComponentsInChildren<Transform>(true))
        {
            if(!t.parent || t.GetComponentInParent<Rigidbody>())continue;
            string p=t.parent.name;
            if(p=="Columns" && t.name.StartsWith("Column_") && t.Find("EmeraldShaft"))
                columns+=Protect(t,"Column",0);
            else if(p=="WallPanels" && t.name.StartsWith("Panel_") && t.Find("EmeraldBacking"))
                panels+=Protect(t,"Panel",0);
            else if(t.name.EndsWith("Portal") && p.EndsWith("_Architecture"))
            {
                sides+=Protect(t,"Left_",1);
                sides+=Protect(t,"Right_",1);
            }
            else if(t.name.StartsWith("WallSconce_") && p.EndsWith("_Lighting"))
                lights+=Protect(t,"Sconce",0);
        }
        var guard=hand.GetComponent<MuseumCarry1153>();
        if(!guard)guard=Undo.AddComponent<MuseumCarry1153>(hand.gameObject);
        Undo.RecordObject(guard,"Configure held items");
        guard.lens=cam;guard.player=player;
        PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
        Undo.SetCurrentGroupName("Museum collision 115.3");
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Message($"Protected {columns} columns, {panels} panels, {sides} portal sides and {lights} lamps. Carry guard ready. Save Museum.");
    }
    static int Protect(Transform owner,string key,int side)
    {
        string id="Solid1153_"+key;
        Bounds bounds=default;
        bool any=false;
        foreach(Transform child in owner)
        {
            if(side!=0 && !child.name.StartsWith(key))continue;
            if(key=="Column" && (child.name.Contains("Capital") || child.name.StartsWith("Upper")))continue;
            var mesh=child.GetComponent<MeshFilter>();
            if(!mesh || !mesh.sharedMesh || !child.GetComponent<MeshRenderer>())continue;
            var b=mesh.sharedMesh.bounds;
            var matrix=owner.worldToLocalMatrix*child.localToWorldMatrix;
            for(int k=0;k<8;k++)
            {
                var sign=new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1);
                var v=matrix.MultiplyPoint3x4(b.center+Vector3.Scale(sign,b.extents));
                if(!any){bounds=new Bounds(v,Vector3.zero);any=true;}
                else bounds.Encapsulate(v);
            }
        }
        if(!any || (side!=0 && bounds.size.x>1.4f))return 0;
        var node=owner.Find(id);
        if(!node)
        {
            var go=new GameObject(id);
            Undo.RegisterCreatedObjectUndo(go,"Add museum solid");
            node=go.transform;
            Undo.SetTransformParent(node,owner,"Parent museum solid");
            node.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            node.localScale=Vector3.one;
        }
        var box=node.GetComponent<BoxCollider>();
        if(!box)box=Undo.AddComponent<BoxCollider>(node.gameObject);
        Undo.RecordObject(box,"Fit collision");
        box.center=bounds.center;
        box.size=bounds.size+new Vector3(.02f,0,.02f);
        return 1;
    }
    static void Message(string text)=>EditorUtility.DisplayDialog("Museum 115.3",text,"OK");
}
