using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only the long outside walls of Museum. No changes to portals, puzzle items or the camera.
public static class MuseumWallGuard1154
{
    const string Tag="WallGuard 115.4";
    static readonly string[] Names={"GE","HC","CH01","FE"};

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded-=Build;
        SceneManager.sceneLoaded+=Build;
    }

    static void Build(Scene scene,LoadSceneMode mode)
    {
        if(scene.name!="Museum")return;
        CharacterController player=null;
        var walls=new Dictionary<string,BoxCollider>();
        var columns=new List<Transform>();
        foreach(var root in scene.GetRootGameObjects())
        {
            if(root.name==Tag)return;
            var fps=root.GetComponentInChildren<FirstPersonController>(true);
            if(fps)player=fps.GetComponent<CharacterController>();
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n=t.name;
                if(n.EndsWith("_Wall_Left") || n.EndsWith("_Wall_Right"))
                {
                    var wall=t.GetComponent<BoxCollider>();
                    if(wall && wall.enabled && t.gameObject.activeInHierarchy)walls[n]=wall;
                }
                if(n=="EmeraldShaft" && t.gameObject.activeInHierarchy)columns.Add(t);
            }
        }
        if(!player){Debug.LogWarning(Tag+" | Player not found");return;}
        Physics.SyncTransforms();
        var group=new GameObject(Tag);
        SceneManager.MoveGameObjectToScene(group,scene);
        var boxes=new List<BoxCollider>();
        int sides=0,posts=0,previous=0;
        foreach(string area in Names)
        foreach(int side in new[]{-1,1})
        {
            string key=area+(side<0?"_Wall_Left":"_Wall_Right");
            if(!walls.TryGetValue(key,out var wall))continue;
            var b=wall.bounds;
            if(b.size.z<3 || b.size.x>1.2f || b.size.y<2)continue;
            int layer=wall.gameObject.layer;
            float edge=b.center.x-side*b.extents.x;
            int count=0;
            foreach(var shaft in columns)
            {
                Vector3 p=shaft.position;
                if(Mathf.Abs(p.x-edge)>1.1f || p.z<b.min.z || p.z>b.max.z)continue;
                if(shaft.parent && shaft.parent.Find("Solid1153_Column"))previous++;
                // Fill the whole gap back to the wall, including the brass and base.
                float depth=Mathf.Clamp(side*(edge-p.x)+.48f,.70f,1.1f);
                Add(group.transform,boxes,layer,key+" post "+count,b,edge,side,depth,p.z,1.12f);
                count++;posts++;
            }
            // If meshes were merged or renamed, use the outermost plinth line.
            Add(group.transform,boxes,layer,key,b,edge,side,count>0 ? .34f : .76f,b.center.z,b.size.z);
            sides++;
        }
        Physics.SyncTransforms();
        int passed=0;
        foreach(var box in boxes)
        {
            int sign=box.name.Contains("_Left")?-1:1;
            Vector3 dir=Vector3.right*sign;
            var pos=box.bounds.center-dir*(box.bounds.extents.x+.5f);
            if(!Physics.GetIgnoreLayerCollision(player.gameObject.layer,box.gameObject.layer) &&
               !Physics.GetIgnoreCollision(player,box) &&
               box.Raycast(new Ray(pos,dir),out var hit,.6f) && Mathf.Abs(hit.distance-.5f)<.02f)
                passed++;
        }
        string result=$"{Tag} | walls {sides}/8 | posts {posts} | probes {passed}/{boxes.Count} | old posts {previous}";
        if(sides!=8 || passed!=boxes.Count)Debug.LogWarning(result,group);
        else Debug.Log(result,group);
    }

    static void Add(Transform parent,List<BoxCollider> boxes,int layer,string name,Bounds wall,
        float edge,int side,float depth,float z,float length)
    {
        var go=new GameObject(name);
        go.layer=layer;
        go.transform.SetParent(parent,false);
        go.transform.position=new Vector3(edge-side*depth*.5f,wall.center.y,z);
        var box=go.AddComponent<BoxCollider>();
        box.size=new Vector3(depth,wall.size.y,length);
        boxes.Add(box);
    }
}
