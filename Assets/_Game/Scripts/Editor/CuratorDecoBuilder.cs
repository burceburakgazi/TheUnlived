#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class CuratorDecoBuilder
{
    const string Root = "CuratorDecoRig";
    const string Action = "Build Curator visual";
    const string Folder = "Assets/_Game/CuratorDeco";
    static Material black, gold, steel, light;
    static readonly List<Renderer> lights = new List<Renderer>();

    [MenuItem("The Unlived/Curator/Build Art Deco Curator")]
    static void Build()
    {
        GameObject actor = Selection.activeGameObject;
        if (EditorApplication.isPlayingOrWillChangePlaymode || !actor ||
            !actor.scene.IsValid() || !actor.GetComponent<CuratorAI>() ||
            !actor.GetComponent<NavMeshAgent>())
        {
            EditorUtility.DisplayDialog("Curator", "Stop Play Mode and select TheCurator in the Hierarchy.", "OK");
            return;
        }
        if (actor.transform.Find(Root))
        {
            EditorUtility.DisplayDialog("Curator", "CuratorDecoRig already exists. No changes made.", "OK");
            return;
        }
        var config = new SerializedObject(actor.GetComponent<CuratorAI>())
            .FindProperty("config")?.objectReferenceValue as NPCConfig;
        if (!config || config.chaseSpeed <= config.patrolSpeed)
        {
            Debug.LogError("Assign CuratorConfig and set chase speed above patrol speed.",actor);
            return;
        }
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) { Debug.LogError("URP Lit shader missing."); return; }
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_Game","CuratorDeco");
        if (!AssetDatabase.IsValidFolder(Folder)) return;
        black = Mat(shader,"Obsidian",new Color(.10f,.115f,.15f),.52f);
        gold = Mat(shader,"AntiqueGold",new Color(.87f,.56f,.20f),.72f);
        steel = Mat(shader,"Gunmetal",new Color(.24f,.26f,.32f),.65f);
        light = Mat(shader,"Amber",new Color(1,.58f,.09f),0,true);
        AnimatorController controller = Controller(config);
        AssetDatabase.SaveAssets();
        lights.Clear();
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Action);
        var root = new GameObject(Root);
        root.transform.SetParent(actor.transform,false);
        try
        {
            Model(root.transform);
            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            var motion = root.AddComponent<CuratorDecoMotion>();
            motion.animator = anim;
            motion.config = config;
            motion.luminousParts = lights.ToArray();
        }
        catch
        {
            Object.DestroyImmediate(root);
            throw;
        }
        Undo.RegisterCreatedObjectUndo(root,Action);
        Transform old = actor.transform.Find("CuratorVisual");
        if (old)
        {
            var renderer = old.GetComponent<MeshRenderer>();
            if (renderer)
            {
                Undo.RecordObject(renderer,Action);
                renderer.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(actor.scene);
        Selection.activeGameObject = root;
        SceneView.lastActiveSceneView?.FrameSelected();
        Debug.Log("Curator built. Check the boots and EyePoint before saving.",root);
    }

    static Material Mat(Shader s,string name,Color color,float metal,bool glow=false)
    {
        string path = Folder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        m = new Material(s) { name = name };
        m.SetColor("_BaseColor",color);
        m.SetFloat("_Metallic",metal);
        m.SetFloat("_Smoothness",.52f);
        if (glow)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",color*2.4f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    static Transform Joint(Transform parent,string name,float x,float y,float z=0)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition = new Vector3(x,y,z);
        return t;
    }

    static void Part(Transform parent,string name,Material m,float x,float y,float z,
        float w,float h,float d,float roll=0,PrimitiveType shape=PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.layer = parent.gameObject.layer;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        var t = go.transform;
        t.SetParent(parent,false);
        t.localPosition = new Vector3(x,y,z);
        t.localScale = new Vector3(w,h,d);
        t.localRotation = Quaternion.Euler(0,0,roll);
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        if (m == light) lights.Add(r);
    }

    static void Model(Transform root)
    {
        var hips = Joint(root,"Hips",0,.98f);
        Part(hips,"Belt",black,0,0,0,.42f,.16f,.28f);
        Part(hips,"BeltTrim",gold,0,.05f,0,.44f,.028f,.30f);
        var chest = Joint(hips,"Chest",0,.10f);
        Part(chest,"Spine",steel,0,.13f,0,.32f,.30f,.24f);
        Part(chest,"Cuirass",black,0,.39f,0,.49f,.42f,.31f);
        Part(chest,"Collar",gold,0,.61f,0,.34f,.055f,.27f);
        Part(chest,"CoreFrame",gold,0,.365f,.169f,.173f,.173f,.04f,45);
        Part(chest,"CoreWell",black,0,.365f,.195f,.14f,.14f,.02f,45);
        Part(chest,"Heart",light,0,.365f,.213f,.089f,.089f,.022f,45);
        Part(chest,"BackSeal",gold,0,.39f,-.164f,.17f,.17f,.025f,45);
        Part(chest,"BackBeacon",light,0,.39f,-.185f,.11f,.11f,.025f,45);
        var head = Joint(chest,"Head",0,.66f);
        Part(head,"Helmet",black,0,.155f,0,.292f,.335f,.28f);
        Part(head,"Brow",gold,0,.268f,.146f,.31f,.036f,.035f);
        Part(head,"Crest",gold,0,.321f,0,.05f,.088f,.275f);
        Part(head,"Face",steel,0,.106f,.145f,.185f,.168f,.042f);
        Part(head,"Keel",gold,0,.125f,.177f,.024f,.245f,.026f);
        for(int i=-2;i<=2;i++)
            Part(head,"Grille",black,i*.029f,.074f,.17f,.012f,.074f,.014f);
        for(int i=0;i<3;i++)
            Part(chest,"Rib",gold,0,.04f+i*.055f,.126f,.33f,.015f,.02f);
        foreach(int s in new[]{-1,1})
        {
            string side = s<0 ? "Left" : "Right";
            Part(head,"Eye",light,s*.071f,.202f,.171f,.104f,.026f,.026f,10*s);
            Part(head,"Temple",gold,s*.148f,.15f,0,.024f,.24f,.13f);
            for(int j=0;j<3;j++)
                Part(chest,"Chevron",gold,s*.156f,.331f+j*.067f,.16f,.215f,.017f,.021f,32*s);
            var arm = Joint(chest,side+"Arm",s*.341f,.50f);
            Part(arm,"Pauldron",black,0,0,0,.21f,.204f,.34f,10*s);
            Part(arm,"Epaulette",gold,0,.074f,0,.225f,.045f,.355f,10*s);
            Part(arm,"Upper",steel,0,-.185f,0,.13f,.25f,.15f);
            var elbow = Joint(arm,"Elbow",0,-.325f);
            Part(elbow,"Joint",gold,0,0,0,.143f,.143f,.143f,0,PrimitiveType.Sphere);
            Part(elbow,"Bracer",black,0,-.158f,0,.16f,.238f,.18f);
            Part(elbow,"Cuff",gold,0,-.255f,0,.17f,.039f,.19f);
            Part(elbow,"Hand",steel,0,-.359f,.02f,.136f,.16f,.165f);
            var leg = Joint(hips,side+"Leg",s*.125f,-.04f);
            Part(leg,"Thigh",black,0,-.209f,0,.18f,.37f,.22f);
            var knee = Joint(leg,"Knee",0,-.419f);
            Part(knee,"KneeCap",gold,0,0,.075f,.145f,.145f,.122f,45);
            Part(knee,"Shin",black,0,-.22f,0,.17f,.35f,.20f);
            Part(knee,"Fluting",gold,0,-.222f,.105f,.025f,.3f,.018f);
            Part(knee,"Boot",steel,0,-.45f,.054f,.198f,.142f,.32f);
            Part(knee,"Sole",gold,0,-.50f,.054f,.202f,.034f,.326f);
        }
    }

    static AnimatorController Controller(NPCConfig config)
    {
        string path = Folder + "/CuratorLocomotion.controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing) return existing;
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("Speed",AnimatorControllerParameterType.Float);
        var machine = ac.layers[0].stateMachine;
        var state = machine.AddState("Locomotion");
        machine.defaultState = state;
        var tree = new BlendTree { name = "Idle Walk Run", blendType = BlendTreeType.Simple1D,
            blendParameter = "Speed", useAutomaticThresholds = false };
        AssetDatabase.AddObjectToAsset(tree,ac);
        state.motion = tree;
        tree.AddChild(Clip("Idle",3f,0),0);
        tree.AddChild(Clip("Walk",1f,25),config.patrolSpeed);
        tree.AddChild(Clip("Run",.66f,40),config.chaseSpeed);
        EditorUtility.SetDirty(tree);
        EditorUtility.SetDirty(ac);
        return ac;
    }

    static AnimationClip Clip(string name,float period,float stride)
    {
        var clip = new AnimationClip { name = name, frameRate = 30f };
        foreach (int sign in new[]{-1,1})
        {
            string side = sign < 0 ? "Left" : "Right";
            string arm = "Hips/Chest/" + side + "Arm";
            string leg = "Hips/" + side + "Leg";
            Curve(clip,leg,period,t => sign*stride*Mathf.Sin(t));
            Curve(clip,leg+"/Knee",period,t =>
                stride * Mathf.Max(0, -sign*Mathf.Cos(t)) * .95f);
            Curve(clip,arm,period,t => -sign*stride*.85f*Mathf.Sin(t));
            Curve(clip,arm+"/Elbow",period,t => -8f-stride*.6f+sign*stride*.21f*Mathf.Sin(t));
        }
        Curve(clip,"Hips/Chest",period,t => stride*.14f+1.5f*Mathf.Sin(t));
        Curve(clip,"Hips/Chest/Head",period,t => -stride*.1f-1.2f*Mathf.Sin(t));
        clip.EnsureQuaternionContinuity();
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".anim"));
        return clip;
    }

    static void Curve(AnimationClip clip,string path,float period,System.Func<float,float> angle)
    {
        var x = new AnimationCurve();
        var w = new AnimationCurve();
        for(int i=0;i<=32;i++)
        {
            float t = period*i/32f;
            float half = angle(i*2f*Mathf.PI/32f)*Mathf.Deg2Rad*.5f;
            x.AddKey(t,Mathf.Sin(half));
            w.AddKey(t,Mathf.Cos(half));
        }
        for(int i=0;i<x.length;i++) { x.SmoothTangents(i,0); w.SmoothTangents(i,0); }
        var zero = AnimationCurve.Constant(0,period,0);
        clip.SetCurve(path,typeof(Transform),"localRotation.x",x);
        clip.SetCurve(path,typeof(Transform),"localRotation.y",zero);
        clip.SetCurve(path,typeof(Transform),"localRotation.z",zero);
        clip.SetCurve(path,typeof(Transform),"localRotation.w",w);
    }
}
#endif
