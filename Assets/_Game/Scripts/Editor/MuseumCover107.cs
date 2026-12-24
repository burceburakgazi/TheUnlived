#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class MuseumCover107
{
    const string Root = "MuseumCover107";
    const string Folder = "Assets/_Game/Gallery107";
    const string Menu = "The Unlived/Museum/";
    static Material brass, wood, black, green, wine, ivory;
    static void Info(string text) => EditorUtility.DisplayDialog("Museum cover", text, "OK");
    static Material Finish(Shader shader,string name,string hex,float metal=0f)
    {
        string path=Folder+"/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat) return mat;
        ColorUtility.TryParseHtmlString("#"+hex,out var tint);
        mat=new Material(shader){name=name,enableInstancing=true};
        mat.SetColor("_BaseColor",tint);
        mat.SetFloat("_Metallic",metal);
        mat.SetFloat("_Smoothness",.42f);
        AssetDatabase.CreateAsset(mat,path);
        return mat;
    }
    static void Part(Transform t,string label,Material m,float x,float y,float z,
        float w,float h,float d,float angle=0,bool disk=false)
    {
        var obj=GameObject.CreatePrimitive(disk?PrimitiveType.Cylinder:PrimitiveType.Cube);
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.name=label;
        obj.transform.SetParent(t,false);
        obj.transform.localPosition=new Vector3(x,y,z);
        obj.transform.localRotation=disk?Quaternion.Euler(90,0,0):Quaternion.Euler(0,0,angle);
        obj.transform.localScale=disk?new Vector3(w,d*.5f,h):new Vector3(w,h,d);
        obj.GetComponent<Renderer>().sharedMaterial=m;
    }
    static void Exhibit(Transform t,int index)
    {
        var velvet=index==1?wine:green;
        Part(t,"Walnut",wood,0,1.22f,0,2.54f,2.24f,.36f);
        Part(t,"Foot",black,0,.085f,0,2.72f,.17f,.66f);
        Part(t,"Foot trim",brass,0,.18f,0,2.66f,.035f,.61f);
        Part(t,"Crown",black,0,2.34f,0,2.7f,.12f,.55f);
        Part(t,"Cornice",brass,0,2.27f,0,2.64f,.035f,.51f);
        Part(t,"Cap",wood,0,2.425f,0,2.44f,.05f,.48f);
        foreach(int s in new[]{-1,1})
        {
            Part(t,"Pillar",black,1.18f*s,1.22f,0,.21f,2.09f,.48f);
            Part(t,"Fluting",brass,1.18f*s,1.22f,0,.035f,2.09f,.496f);
            var f=new GameObject("Dial").transform;
            f.SetParent(t,false);
            f.localRotation=Quaternion.Euler(0,s>0?0:180,0);
            Part(f,"Velvet",velvet,0,1.22f,.187f,2.12f,2.02f,.02f);
            foreach(int k in new[]{-1,1})
            {
                Part(f,"Inlay",brass,k*.985f,1.22f,.2f,.018f,1.85f,.014f);
                Part(f,"Inlay",brass,0,1.22f+k*.92f,.2f,1.98f,.018f,.014f);
                foreach(int j in new[]{-1,1})
                    Part(f,"Corner",brass,k*.86f,1.22f+j*.795f,.21f,.35f,.03f,.015f,-45*k*j);
            }
            Part(f,"Bezel",brass,0,1.22f,.21f,1.24f,1.24f,.02f,0,true);
            Part(f,"Enamel",black,0,1.22f,.23f,1.17f,1.17f,.025f,0,true);
            for(int n=0;n<12;n++)
            {
                float a=n*Mathf.PI/6;
                Part(f,"Ray",brass,.46f*Mathf.Sin(a),1.22f+.46f*Mathf.Cos(a),.25f,
                    n%3==0?.046f:.023f,n%3==0?.18f:.10f,.012f,-30*n);
            }
            Part(f,"Star",brass,0,1.22f,.26f,.44f,.44f,.018f,45);
            Part(f,"Star",velvet,0,1.22f,.275f,.33f,.33f,.014f,45);
            Part(f,"Pearl",ivory,0,1.22f,.29f,.12f,.12f,.026f,0,true);
        }
        var box=t.gameObject.AddComponent<BoxCollider>();
        box.size=new Vector3(2.72f,2.45f,.66f);
        box.center=Vector3.up*1.225f;
        var obstacle=t.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape=NavMeshObstacleShape.Box;
        obstacle.center=box.center;
        obstacle.size=box.size+new Vector3(.9f,0,.9f);
        obstacle.carving=true;
        obstacle.carveOnlyStationary=false;
    }
    static bool Clear(Vector3 p,Quaternion q,List<Vector3> avoid)
    {
        if(avoid.Any(a=>Vector3.ProjectOnPlane(p-a,Vector3.up).sqrMagnitude<3.2f*3.2f)) return false;
        if(Physics.CheckBox(p+Vector3.up*1.35f,new Vector3(2.26f,1.12f,1.35f),q,~0,QueryTriggerInteraction.Ignore)) return false;
        // Leave walkable space on both faces and around both ends.
        foreach(int x in new[]{-1,0,1})
        foreach(int z in new[]{-1,0,1})
        {
            var test=p+q*new Vector3(x*2.28f,0,z*1.34f);
            if(!NavMesh.SamplePosition(test,out var hit,.32f,NavMesh.AllAreas) ||
                Mathf.Abs(hit.position.y-p.y)>.18f) return false;
        }
        return true;
    }
    static bool Arrange(Transform[] all,Transform desk)
    {
        var stands=all.Where(t=>t.parent && t.parent.name=="CH01_Decorations" &&
            (t.name=="Pedestal_Amber" || t.name=="Pedestal_Amethyst" || t.name=="Pedestal_Sapphire")).ToArray();
        if(stands.Any(t=>t.GetComponentInChildren<DecisionOrb>(true) || t.GetComponentInChildren<OrbSocket>(true)
            || t.GetComponentInChildren<PickupObject>(true)) ||
            desk.GetComponentsInChildren<DecisionOrb>(true).Count(o=>o.Type==OrbType.Causality)!=3)
        { Info("Check the three memory orbs under LuciaDeskSpot. A pedestal may still be in use. Nothing changed.");return false; }
        if(stands.Length!=3){Info("Expected all three empty CH01 pedestals. Nothing changed.");return false;}
        var rot=Quaternion.Euler(0,90,0);
        var dest=new Vector3(9f,desk.position.y,36.75f);
        Physics.SyncTransforms();
        bool ok=false;
        foreach(float z in new[]{36.75f,37.5f,36f,38.25f})
        {
            dest.z=z;
            var hits=Physics.OverlapBox(dest+new Vector3(-.35f,1.28f,0),new Vector3(1.68f,1.12f,2.73f),
                Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
            if(hits.Any(c=>!c.transform.IsChildOf(desk) && !stands.Any(t=>c.transform.IsChildOf(t)))) continue;
            if(all.Any(t=>!t.IsChildOf(desk) && t.GetComponent<DecisionOrb>() &&
                Vector3.ProjectOnPlane(t.position-dest,Vector3.up).sqrMagnitude<16)) continue;
            ok=true;
            break;
        }
        if(!ok){Info("The right gallery is occupied. Check the area near X 9, Z 37. Nothing changed.");return false;}
        foreach(var t in stands)
        {
            Undo.RecordObject(t.gameObject,"Retire empty plinth");
            t.gameObject.SetActive(false);
        }
        Undo.RecordObject(desk,"Move Lucia exhibit");
        desk.SetPositionAndRotation(dest,rot);
        if(PrefabUtility.IsPartOfPrefabInstance(desk)) PrefabUtility.RecordPrefabInstancePropertyModifications(desk);
        foreach(var t in all.Where(t=>t.parent && t.parent.name=="CH01_Lighting" &&
            (t.name=="AmberSpotlight" || t.name=="SapphireSpotlight" || t.name=="AmethystSpotlight")))
        {
            if(!t.GetComponentInChildren<Light>(true)) continue;
            if(t.name=="AmethystSpotlight")
            {
                Undo.RecordObject(t,"Aim desk spotlight");
                t.position=dest+new Vector3(-1.25f,5.5f,0);
                t.rotation=Quaternion.LookRotation(dest+Vector3.up*.87f-t.position);
            }
            else
            {
                Undo.RecordObject(t.gameObject,"Retire empty plinth spotlight");
                t.gameObject.SetActive(false);
            }
        }
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(desk.gameObject.scene);
        return true;
    }
    [MenuItem(Menu+"Arrange Lucia and Install Cover")]
    static void ArrangeMuseum()
    {
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Lucia gallery layout");
        try{ Install(); }
        catch { Undo.RevertAllDownToGroup(group); throw; }
        finally { Undo.CollapseUndoOperations(group); }
    }
    static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.name!="Museum" || SceneManager.sceneCount!=1)
        { Info("Stop Play Mode and open Museum on its own.");return; }
        var roots=scene.GetRootGameObjects();
        var existing=roots.FirstOrDefault(r=>r.name==Root);

        var all=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
        var desk=all.FirstOrDefault(t=>t.name=="LuciaDeskSpot");
        var ai=all.FirstOrDefault(t=>t.GetComponent<CuratorAI>());
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!desk || !ai || !shader){Info("Check LuciaDeskSpot, CuratorAI and URP Lit.");return;}
        var eyes=ai.GetComponent<NPCPerception>();
        if(!eyes){Info("Missing NPCPerception.");return;}
        var mask=new SerializedObject(eyes).FindProperty("detectionMask");
        if(mask==null || (mask.intValue & 1)==0)
        { Info("Include Default in the Curator's NPC Perception > Detection Mask first.");return; }
        // Inactive reality props do not participate in Physics.CheckBox.
        if(!Arrange(all,desk)) return;
        if(existing){Selection.activeGameObject=existing;Info("Lucia moved. Existing screens retained. Check their clearance.");return;}
        var avoid=all.Where(t=>t==desk || t==ai || t.name=="Player" || t.name=="LuciaCheckpoint" ||
            t.name=="RealityTerminal" || t.GetComponent<CausalityEngine>() || t.GetComponent<DecisionOrb>() ||
            t.GetComponent<OrbSocket>() ||
            (!t.gameObject.activeInHierarchy && t.GetComponent<Collider>() && Mathf.Abs(t.position.y-desk.position.y)<2.5f)).Select(t=>t.position).ToList();
        var points=new SerializedObject(ai.GetComponent<CuratorAI>()).FindProperty("patrolWaypoints");
        if(points!=null) for(int i=0;i<points.arraySize;i++)
            if(points.GetArrayElementAtIndex(i).objectReferenceValue is Transform wp) avoid.Add(wp.position);
        Physics.SyncTransforms();
        var poses=new List<Pose>();
        // The Museum's central aisle runs along world Z. Keep it open.

        foreach(var zone in new[]{new Vector2(-1,40),new Vector2(1,36.5f),new Vector2(-1,29.5f)})
        {
            bool found=false;
            foreach(float dz in new[]{0f,1.5f,-1.5f,3f,-3f,4.5f,-4.5f})
            {
                foreach(float x in new[]{4f,6.5f,8.5f,5f})
                {
                    Vector3 target=new Vector3(zone.x*x,desk.position.y,zone.y+dz);
                    if(target.z<28.8f || target.z>41.2f) continue;
                    if(!NavMesh.SamplePosition(target,out var h,.45f,NavMesh.AllAreas)) continue;
                    var p=h.position;
                    if(Mathf.Abs(p.y-desk.position.y)>.28f) continue;
                    p.y=Mathf.Min(desk.position.y,p.y);
                    if(poses.Any(v=>Vector3.Distance(v.position,p)<5.5f)) continue;
                    foreach(float angle in new[]{30f,65f,0f,90f})
                    {
                        var q=Quaternion.Euler(0,angle*zone.x,0);
                        if(!Clear(p,q,avoid)) continue;
                        poses.Add(new Pose(p,q));found=true;break;
                    }
                    if(found) break;
                }
                if(found) break;
            }
        }
        if(poses.Count==0){Info("Lucia moved. No clear sites for screens. Check the baked NavMesh and gallery clearance.");return;}
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game","Gallery107");
        brass=Finish(shader,"Champagne","E5B76D",.58f);
        black=Finish(shader,"Obsidian","181924");
        wood=Finish(shader,"Mahogany","512C28");
        green=Finish(shader,"Malachite","104C46");
        wine=Finish(shader,"Mulberry","522541");
        ivory=Finish(shader,"Pearl","FFF0BE");
        var root=new GameObject(Root);
        try
        {
            for(int i=0;i<poses.Count;i++)
            {
                var t=new GameObject("Gallery Screen 0"+(i+1)).transform;
                t.SetParent(root.transform,false);
                t.SetPositionAndRotation(poses[i].position,poses[i].rotation);
                Exhibit(t,i);
            }
        }
        catch { Object.DestroyImmediate(root);throw; }
        Undo.IncrementCurrentGroup();
        Undo.RegisterCreatedObjectUndo(root,"Install gallery cover");
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject=root;
        Info(poses.Count+" / 3 gallery screens installed. Lucia moved. Check both realities before saving. Ctrl+Z undoes the layout.");
    }
}
#endif
