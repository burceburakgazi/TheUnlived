#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CuratorCaptureInstaller
{
    const string Action="Install Capture FX";
    const string Arm="Hips/Chest/RightArm";
    static void Fail(string reason) => EditorUtility.DisplayDialog(Action,reason,"OK");

    [MenuItem("The Unlived/Curator/Install Capture FX")]
    static void Install()
    {
        var actor=Selection.activeGameObject;
        if(EditorApplication.isPlayingOrWillChangePlaymode || !actor || !actor.scene.IsValid() ||
            !actor.GetComponent<CuratorAI>())
        {
            Fail("Stop Play Mode and select NPCs > TheCurator in the Hierarchy.");
            return;
        }
        var rig=actor.transform.Find("CuratorDecoRig");
        var anim=rig?rig.GetComponent<Animator>():null;
        var hand=rig?rig.Find(Arm+"/Elbow/Hand"):null;
        var vision=actor.GetComponent<NPCPerception>();
        var target=vision?vision.TargetRoot:null;
        if(!anim || !target || !hand || !rig.Find("Hips/Chest/LeftArm/Elbow"))
        {
            Fail("Check CuratorDecoRig, hand joints and NPC Perception > Target Root.");
            return;
        }
        var source=anim.runtimeAnimatorController as AnimatorController;
        if(!source || source.layers.Length==0 || !State(source,"Locomotion"))
        {
            Fail("The rig needs its original Locomotion controller.");
            return;
        }
        var existing=rig.GetComponent<CuratorCaptureFX>();
        if(existing && existing.energy && existing.hand && existing.player && existing.brain && State(source,"Contain"))
        {
            Fail("Capture FX already installed. Nothing changed.");
            return;
        }
        if(State(source,"Contain"))
        {
            Fail("A Contain state already exists. To reinstall, assign CuratorLocomotion to the Animator first.");
            return;
        }
        var shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(!shader) { Fail("URP Unlit shader was not found.");return; }
        var folder=AssetDatabase.GenerateUniqueAssetPath("Assets/_Game/CuratorCapture");
        string id=AssetDatabase.CreateFolder("Assets/_Game",System.IO.Path.GetFileName(folder));
        folder=AssetDatabase.GUIDToAssetPath(id);
        if(string.IsNullOrEmpty(folder)) { Fail("Cannot create output folder.");return; }
        string path=folder+"/CuratorWithCapture.controller";
        if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source),path))
        { Fail("Controller copy failed. Original controller preserved.");return; }
        var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(!ac || !State(ac,"Locomotion")) { Fail("Cannot open controller copy.");return; }
        var clip=new AnimationClip {name="Contain",frameRate=30};
        Keys(clip,Arm,0,-21,-68,-81,-78);
        Keys(clip,Arm+"/Elbow",-8,-45,-34,-14,-17);
        Keys(clip,"Hips/Chest",0,-3,4,5,4);
        Keys(clip,"Hips/Chest/Head",0,4,-4,-2,-2);
        Keys(clip,"Hips/Chest/LeftArm",0,8,12,9,9);
        Keys(clip,"Hips/Chest/LeftArm/Elbow",-8,-18,-25,-22,-22);
        clip.EnsureQuaternionContinuity();
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=false;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        AssetDatabase.CreateAsset(clip,folder+"/Contain.anim");
        var machine=ac.layers[0].stateMachine;
        var state=machine.AddState("Contain",new Vector3(325,180,0));
        state.motion=clip;
        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(state);
        EditorUtility.SetDirty(ac);
        var material=new Material(shader){name="VioletSigil"};
        material.SetColor("_BaseColor",new Color(2.6f,.54f,5f,1f));
        AssetDatabase.CreateAsset(material,folder+"/VioletSigil.mat");
        AssetDatabase.SaveAssets();
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        var fx=existing?existing:Undo.AddComponent<CuratorCaptureFX>(rig.gameObject);
        Undo.RecordObject(fx,Action);
        Undo.RecordObject(anim,Action);
        fx.brain=actor.GetComponent<CuratorAI>();
        fx.hand=hand;
        fx.player=target;
        fx.energy=material;
        anim.runtimeAnimatorController=ac;
        PrefabUtility.RecordPrefabInstancePropertyModifications(anim);
        PrefabUtility.RecordPrefabInstancePropertyModifications(fx);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(actor.scene);
        Selection.activeGameObject=rig.gameObject;
        Debug.Log("CAPTURE FX: Installed in "+folder+". Original controller preserved.",rig);
    }

    static AnimatorState State(AnimatorController ac,string name)
    {
        foreach(var entry in ac.layers[0].stateMachine.states)
            if(entry.state.name==name) return entry.state;
        return null;
    }

    static void Keys(AnimationClip clip,string path,params float[] angles)
    {
        float[] times={0f,.12f,.32f,.48f,1.34f};
        for(int i=0;i<4;i++)
        {
            var curve=new AnimationCurve();
            for(int k=0;k<times.Length;k++)
            {
                var q=Quaternion.Euler(angles[k],0,0);
                curve.AddKey(new Keyframe(times[k],q[i],0f,0f));
            }
            clip.SetCurve(path,typeof(Transform),"localRotation."+"xyzw"[i],curve);
        }
    }
}
#endif
