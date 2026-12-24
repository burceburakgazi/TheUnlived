#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;

public static class MuseumAnimator114
{
    const string Title="NPC Actions 114";
    const string Folder="Assets/_Game/Actions114";
    static void Note(string msg)=>EditorUtility.DisplayDialog(Title,msg,"OK");
    static void Pose(AnimationClip clip,string path,float duration,params Vector3[] angles)
    {
        for(int i=0;i<4;i++)
        {
            var curve=new AnimationCurve();
            for(int k=0;k<angles.Length;k++)
                curve.AddKey(new Keyframe(duration*k/(angles.Length-1),Quaternion.Euler(angles[k])[i],0,0));
            clip.SetCurve(path,typeof(Transform),"localRotation."+"xyzw"[i],curve);
        }
    }
    static Vector3 V(float x,float y=0,float z=0)=>new Vector3(x,y,z);
    static void Add(AnimatorController ac,string action)
    {
        var machine=ac.layers[0].stateMachine;
        var clip=new AnimationClip{name=action,frameRate=30};
        const string chest="Hips/Chest";
        if(action=="Search")
        {
            Pose(clip,chest,2.6f,V(4),V(7,-12),V(5,2),V(6,14),V(4));
            Pose(clip,chest+"/Head",2.6f,V(0),V(2,-28,-5),V(-6),V(1,27,4),V(0));
            Pose(clip,chest+"/RightArm",2.6f,V(-10),V(-22,0,15),V(-20,0,10),V(-14,0,8),V(-10));
            Pose(clip,chest+"/RightArm/Elbow",2.6f,V(-35),V(-85),V(-79),V(-55),V(-35));
            Pose(clip,chest+"/LeftArm",2.6f,V(0),V(9,0,-7),V(0),V(-10),V(0));
        }
        else if(action=="Warn")
        {
            Pose(clip,"Body",.58f,V(0),V(-10),V(-6),V(-4));
            Pose(clip,"Body/Left",.58f,V(-12),V(-82,0,-28),V(-72,0,-20),V(-57,0,-12));
            Pose(clip,"Body/Right",.58f,V(-12),V(-82,0,28),V(-72,0,20),V(-57,0,12));
        }
        else
        {
            // EchoGesture113 aims the right arm precisely after the base pose.
            Pose(clip,"Body",1.9f,V(4,-9),V(6,-11),V(4,-9));
            Pose(clip,"Body/Left",1.9f,V(9,0,-12),V(14,0,-15),V(9,0,-12));
            Pose(clip,"Body/Right",1.9f,V(-65),V(-68),V(-65));
        }
        clip.EnsureQuaternionContinuity();
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=action!="Warn";
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        AssetDatabase.CreateAsset(clip,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+action+".anim"));
        var state=machine.AddState(action,new Vector3(580,action=="Point"?280:165,0));
        state.motion=clip;
        EditorUtility.SetDirty(state);EditorUtility.SetDirty(machine);EditorUtility.SetDirty(ac);
    }
    static bool Has(AnimatorController ac,string name)=>ac && ac.layers.Length>0 &&
        ac.layers[0].stateMachine.states.Any(s=>s.state.name==name);
    static AnimatorController Copy(AnimatorController original,string name,params string[] actions)
    {
        var to=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".controller");
        if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original),to))
            throw new System.InvalidOperationException("Cannot copy "+original.name);
        var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(to);
        foreach(var action in actions)if(!Has(ac,action))Add(ac,action);
        return ac;
    }
    static void Connect(Animator rig,AnimatorController controller,CuratorAI guard,LuciaEcho111 echo)
    {
        Undo.RecordObject(rig,Title);
        rig.runtimeAnimatorController=controller;
        var driver=rig.GetComponent<MuseumActions114>();
        if(!driver)driver=Undo.AddComponent<MuseumActions114>(rig.gameObject);
        Undo.RecordObject(driver,Title);
        driver.guard=guard;driver.echo=echo;
        if(PrefabUtility.IsPartOfPrefabInstance(rig))PrefabUtility.RecordPrefabInstancePropertyModifications(rig);
        if(PrefabUtility.IsPartOfPrefabInstance(driver))PrefabUtility.RecordPrefabInstancePropertyModifications(driver);
    }
    [MenuItem("The Unlived/Museum/Install NPC Actions 114")]
    static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.name!="Museum" || SceneManager.sceneCount!=1)
        {Note("Stop Play Mode and open Museum alone.");return;}
        var roots=scene.GetRootGameObjects();
        var guards=roots.SelectMany(r=>r.GetComponentsInChildren<CuratorCaptureFX>(true)).ToArray();
        var echoes=roots.SelectMany(r=>r.GetComponentsInChildren<LuciaEcho111>(true)).ToArray();
        if(guards.Length!=1 || echoes.Length!=1)
        {Note("Check Curator Capture FX and Echo 111. Expected one of each.");return;}
        var fx=guards[0];var echo=echoes[0];
        var g=fx.GetComponent<Animator>();var e=echo.rig;
        if(!fx.hand || !fx.brain || !fx.player || !fx.energy || !g || !e ||
            !g.transform.Find("Hips/Chest/Head") || !e.transform.Find("Body/Right"))
        {Note("Check CuratorDecoRig and Echo visual references.");return;}
        var ga=g.runtimeAnimatorController as AnimatorController;
        var ea=e.runtimeAnimatorController as AnimatorController;
        if(!Has(ga,"Contain") || !Has(ga,"Locomotion") || !Has(ea,"Echo locomotion"))
        {Note("Expected Contain, Locomotion and Echo locomotion. No changes made.");return;}
        if(g.GetComponent<MuseumActions114>() && e.GetComponent<MuseumActions114>() &&
            Has(ga,"Search") && Has(ea,"Point") && Has(ea,"Warn"))
        {Note("NPC Actions 114 already installed.");return;}
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/_Game","Actions114");
        var a=Copy(ga,"Curator114","Search");var b=Copy(ea,"Echo114","Warn","Point");
        AssetDatabase.SaveAssets();
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
        try{Connect(g,a,fx.brain,null);Connect(e,b,null,echo);}
        catch{Undo.RevertAllDownToGroup(group);throw;}
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Note("Search, Warn and Point installed. Save Museum. Test capture near a wall and in the open.");
    }
}
#endif
