#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LuciaOpenGallery109
{
    const string Title="Open Lucia Gallery";
    static void Note(string text) => EditorUtility.DisplayDialog(Title,text,"OK");

    static Quaternion Angle(Transform sample)
    {
        // Mirror the west gallery across the museum aisle.
        if(sample)
        {
            var axis=sample.right;
            axis.x=-axis.x;
            axis.y=0;
            if(axis.x<0) axis=-axis;
            float yaw=Vector3.SignedAngle(Vector3.right,axis,Vector3.up);
            if(Mathf.Abs(yaw)>=15f && Mathf.Abs(yaw)<=70f)
                return Quaternion.Euler(0,yaw,0);
        }
        return Quaternion.Euler(0,30,0);
    }

    static bool Position(Transform root,Transform desk,bool rear,Quaternion rot,
        Transform[] patrol,out Vector3 result)
    {
        result=Vector3.zero;
        foreach(float shift in new[]{0f,.35f,-.3f,.7f})
        foreach(float dx in new[]{0f,.45f,-.4f})
        {
            float z=rear?Mathf.Min(41.95f,desk.position.z+4.65f+shift):
                         Mathf.Min(32.5f,desk.position.z-4.7f-shift);
            float x=desk.position.x-(rear?1.45f:.55f)+dx;
            Vector3 p=new Vector3(x,desk.position.y,z);
            if(Mathf.Abs(z-desk.position.z)<3.64f) continue;
            var inv=Quaternion.Inverse(rot);
            if(patrol.Any(w=>{
                var q=inv*(w.position-p);
                return Mathf.Abs(q.x)<2.15f && Mathf.Abs(q.z)<1.05f;
            })) continue;
            var hits=Physics.OverlapBox(p+Vector3.up*1.42f,new Vector3(1.55f,1.23f,.43f),
                rot,~0,QueryTriggerInteraction.Ignore);
            if(hits.Any(h=>!h.transform.IsChildOf(root))) continue;
            result=p;
            return true;
        }
        return false;
    }

    [MenuItem("The Unlived/Museum/Open Lucia Gallery 109")]
    static void Apply()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.name!="Museum" || SceneManager.sceneCount!=1)
        {Note("Stop Play Mode and open Museum alone.");return;}
        var roots=scene.GetRootGameObjects();
        var root=roots.FirstOrDefault(r=>r.name=="MuseumWalls108")?.transform;
        var desk=roots.FirstOrDefault(r=>r.name=="LuciaDeskSpot")?.transform;
        if(!root || !desk || desk.position.x<6 || desk.forward.x<.92f)
        {Note("Expected MuseumWalls108 and the right-side LuciaDeskSpot. No changes made.");return;}
        var front=root.Find("03 - Suitcase");
        var rear=root.Find("02 - Bookcase");
        var middle=root.Find("01 - Aisle");
        if(!front || !rear || !middle || !front.Find("Plain wall") || !rear.Find("Plain wall"))
        {Note("Missing original 108 walls. No changes made.");return;}
        var samples=root.Cast<Transform>().Where(t=>t.name.StartsWith("Terminal - ") && t.gameObject.activeSelf)
            .OrderBy(t=>t.position.z).ToArray();
        var patrol=roots.SelectMany(r=>r.GetComponentsInChildren<Transform>(true))
            .Where(t=>t.name.StartsWith("Waypoint_")).ToArray();
        var a=Angle(samples.FirstOrDefault());
        var b=Angle(samples.LastOrDefault());
        Physics.SyncTransforms();
        if(!Position(root,desk,false,a,patrol,out var p) ||
           !Position(root,desk,true,b,patrol,out var q))
        {Note("One side of the desk is occupied. No changes made.");return;}
        Undo.IncrementCurrentGroup();
        var group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Title);
        Undo.RecordObjects(new Object[]{middle.gameObject,front,rear},Title);
        middle.gameObject.SetActive(false);
        front.SetPositionAndRotation(p,a);
        rear.SetPositionAndRotation(q,b);
        Undo.FlushUndoRecordObjects();
        Undo.CollapseUndoOperations(group);
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.objects=new Object[]{front.gameObject,rear.gameObject};
        Note("Two angled side walls. Centre cleared. Terminal unchanged. Ctrl+Z to undo.");
    }
}
#endif
