#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class LuciaWalls108
{
    const string Root = "MuseumWalls108";
    const string Title = "Lucia Gallery Walls";
    const string Folder = "Assets/_Game/Gallery108";
    const float Height = 2.65f, Depth = .24f;
    struct Plan
    {
        public string name;
        public Vector3 pos;
        public Quaternion rot;
        public float width;
        public Plan(string name,Vector3 pos,Quaternion rot,float width)
        { this.name=name;this.pos=pos;this.rot=rot;this.width=width; }
    }

    static void Message(string text) => EditorUtility.DisplayDialog(Title,text,"OK");

    static Material Paint(Shader shader)
    {
        if(!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_Game","Gallery108");
        string path=Folder+"/MatteJuniper.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat) return mat;
        mat=new Material(shader){name="MatteJuniper",enableInstancing=true};
        mat.SetColor("_BaseColor",new Color32(49,82,76,255));
        mat.SetFloat("_Metallic",0);
        mat.SetFloat("_Smoothness",.12f);
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }

    static void Build(Transform parent,Plan plan,Material paint)
    {
        var wall=new GameObject(plan.name).transform;
        wall.SetParent(parent,false);
        wall.SetPositionAndRotation(plan.pos,plan.rot);
        var slab=GameObject.CreatePrimitive(PrimitiveType.Cube);
        slab.name="Plain wall";
        slab.transform.SetParent(wall,false);
        slab.transform.localPosition=Vector3.up*(Height*.5f);
        slab.transform.localScale=new Vector3(plan.width,Height,Depth);
        slab.GetComponent<Renderer>().sharedMaterial=paint;
        var nav=wall.gameObject.AddComponent<NavMeshObstacle>();
        nav.shape=NavMeshObstacleShape.Box;
        nav.center=slab.transform.localPosition;
        nav.size=slab.transform.localScale+new Vector3(.84f,0,.84f);
        nav.carving=true;
        nav.carveOnlyStationary=false;
        foreach(int side in new[]{-1,1})
        {
            var hook=new GameObject(side>0?"Artwork Front":"Artwork Back").transform;
            hook.SetParent(wall,false);
            hook.localPosition=new Vector3(0,1.52f,side*(Depth*.5f+.012f));
            hook.localRotation=Quaternion.Euler(0,side>0?0:180,0);
        }
    }

    static bool Fits(Plan p,HashSet<Transform> old,List<Vector3> patrol,out string reason)
    {
        reason="";
        var hits=Physics.OverlapBox(p.pos+Vector3.up*1.4f,
            new Vector3(p.width*.5f+.12f,1.19f,Depth*.5f+.16f),
            p.rot,~0,QueryTriggerInteraction.Ignore);
        foreach(var c in hits)
        {
            if(old.Any(o=>c.transform.IsChildOf(o))) continue;
            reason=c.name;return false;
        }
        foreach(var point in patrol)
        {
            var delta=Quaternion.Inverse(p.rot)*(point-p.pos);
            if(Mathf.Abs(delta.x)<p.width*.5f+.72f && Mathf.Abs(delta.z)<.82f)
            {reason="patrol route";return false;}
        }
        return true;
    }

    [MenuItem("The Unlived/Museum/Install Plain Walls 108")]
    static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.name!="Museum" || SceneManager.sceneCount!=1)
        {Message("Stop Play Mode and open Museum on its own.");return;}
        var roots=scene.GetRootGameObjects();
        var existing=roots.FirstOrDefault(r=>r.name==Root);
        if(existing){Selection.activeGameObject=existing;Message("Walls already installed. Select a wall under MuseumWalls108 to move it.");return;}
        var desk=roots.FirstOrDefault(r=>r.name=="LuciaDeskSpot")?.transform;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        var ai=roots.Select(r=>r.GetComponentInChildren<CuratorAI>(true)).FirstOrDefault(a=>a!=null);
        if(!desk || !shader || !ai || !ai.GetComponent<NPCPerception>())
        {Message("Check LuciaDeskSpot, Curator AI, NPC Perception and URP Lit.");return;}
        var mask=new SerializedObject(ai.GetComponent<NPCPerception>()).FindProperty("detectionMask");
        if(mask==null || (mask.intValue&1)==0)
        {Message("Include Default in NPC Perception > Detection Mask.");return;}
        if(desk.position.x<6f || Vector3.Dot(desk.forward,Vector3.right)<.92f)
        {Message("Expected the 107.1 desk on the right, facing the centre. No changes made.");return;}
        var prior=roots.FirstOrDefault(o=>o.name=="MuseumCover107");
        var old=new HashSet<Transform>();
        if(prior)
            foreach(Transform screen in prior.transform)
                if(screen.name.StartsWith("Gallery Screen ") && screen.GetComponent<NavMeshObstacle>() &&
                   screen.Find("Dial") && screen.gameObject.activeSelf) old.Add(screen);
        var patrol=new List<Vector3>();
        var waypoints=new SerializedObject(ai).FindProperty("patrolWaypoints");
        if(waypoints!=null)
            for(int i=0;i<waypoints.arraySize;i++)
                if(waypoints.GetArrayElementAtIndex(i).objectReferenceValue is Transform marker)
                    patrol.Add(marker.position);
        Physics.SyncTransforms();
        var plans=new List<Plan>();
        // Desk local -Z faces the aisle. Keep two diagonal exits between the three slabs.
        for(int i=0;i<3;i++)
        {
            int side=i==0?0:(i==1?-1:1);
            string label=i==0?"01 - Aisle":i==1?"02 - Bookcase":"03 - Suitcase";
            string reason="";
            bool placed=false;
            foreach(float shift in new[]{0f,.22f,-.16f,.4f})
            {
                float x=side==0?0:side*(3.65f+shift);
                float z=side==0?-3.05f-shift:-1.45f;
                var pos=desk.position+desk.right*x+desk.forward*z;
                var plan=new Plan(label,pos,desk.rotation*Quaternion.Euler(0,side==0?0:90,0),side==0?3.4f:2.4f);
                if(!Fits(plan,old,patrol,out reason)) continue;
                plans.Add(plan);placed=true;break;
            }
            if(!placed){Message(label+" blocked by "+reason+". No changes made.");return;}
        }
        int left=0;
        foreach(var screen in old.OrderBy(t=>t.name))
        {
            // Keep the terminal-side sight breaks. Retire the old east screens.
            if(screen.position.x>=0) continue;
            plans.Add(new Plan("Terminal - "+(++left),screen.position,screen.rotation,2.65f));
        }
        var material=Paint(shader);
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Title);
        var root=new GameObject(Root);
        bool registered=false;
        try
        {
            foreach(var plan in plans) Build(root.transform,plan,material);
            Undo.RegisterCreatedObjectUndo(root,Title);
            registered=true;
            foreach(var t in old)
            {
                Undo.RecordObject(t.gameObject,Title);
                t.gameObject.SetActive(false);
            }
            Undo.FlushUndoRecordObjects();
            Physics.SyncTransforms();
            // Confirm actual solid colliders on each desk wall before committing the group.
            for(int i=0;i<3;i++)
            {
                var c=root.transform.GetChild(i).GetComponentInChildren<BoxCollider>();
                var normal=plans[i].rot*Vector3.forward;
                if(!c || !c.Raycast(new Ray(plans[i].pos+Vector3.up*1.6f-normal,normal),out _,2f))
                    throw new System.InvalidOperationException("Missing wall collision: "+plans[i].name);
            }
            Undo.CollapseUndoOperations(group);
        }
        catch
        {
            if(!registered) Object.DestroyImmediate(root);
            Undo.RevertAllDownToGroup(group);
            throw;
        }
        Selection.activeGameObject=root;
        EditorSceneManager.MarkSceneDirty(scene);
        Message("3 walls by Lucia's desk, "+left+" by the terminal. Check both exits in Play Mode. Ctrl+Z undoes installation.");
    }
}
#endif
