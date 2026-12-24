#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using TMPro;

public static class EchoInstaller111
{
    const string Folder="Assets/_Game/Echo111";
    const string Title="Install Echo 111";
    static void Note(string s)=>EditorUtility.DisplayDialog(Title,s,"OK");
    static Transform Node(Transform p,string name,float x=0,float y=0,float z=0)
    {
        var t=new GameObject(name).transform;t.SetParent(p,false);t.localPosition=new Vector3(x,y,z);return t;
    }
    static void Part(Transform p,Material mat,string name,float x,float y,float z,float w,float h,float d,float twist=0,PrimitiveType kind=PrimitiveType.Cube)
    {
        var go=GameObject.CreatePrimitive(kind);Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name=name;go.transform.SetParent(p,false);go.transform.localPosition=new Vector3(x,y,z);
        go.transform.localScale=new Vector3(w,h,d);go.transform.localRotation=Quaternion.Euler(0,0,twist);
        var r=go.GetComponent<Renderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    }
    static Material Tint(Shader shader,string name,Color c)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m)return m;
        m=new Material(shader){name=name};
        m.SetColor("_BaseColor",c);
        if(c.a<1)
        {
            m.SetFloat("_Surface",1);m.SetFloat("_ZWrite",0);
            m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetOverrideTag("RenderType","Transparent");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;
        }
        AssetDatabase.CreateAsset(m,path);return m;
    }
    static AnimationClip Clip(string name,float time,float lean)
    {
        var clip=new AnimationClip{name=name};
        var wave=new AnimationCurve();
        for(int i=0;i<=24;i++)wave.AddKey(time*i/24f,.045f*Mathf.Sin(i*Mathf.PI/12));
        clip.SetCurve("Body",typeof(Transform),"localPosition.y",wave);
        foreach(var side in new[]{"Left","Right"})
        {
            var v=new AnimationCurve();
            for(int i=0;i<=24;i++)
                v.AddKey(time*i/24f,lean*(.75f+.25f*Mathf.Sin(i*Mathf.PI/12))*(side=="Left"?1:-1));
            clip.SetCurve("Body/"+side,typeof(Transform),"localEulerAnglesRaw.x",v);
        }
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
        AssetDatabase.CreateAsset(clip,AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".anim"));return clip;
    }
    static AnimatorController Motion()
    {
        string path=Folder+"/Echo.controller";
        var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if(ac)return ac;
        ac=AnimatorController.CreateAnimatorControllerAtPath(path);
        ac.AddParameter("Speed",AnimatorControllerParameterType.Float);
        var sm=ac.layers[0].stateMachine;
        var state=sm.AddState("Echo locomotion");sm.defaultState=state;
        var tree=new BlendTree{name="Float Glide Retreat",blendParameter="Speed",blendType=BlendTreeType.Simple1D,useAutomaticThresholds=false};
        AssetDatabase.AddObjectToAsset(tree,ac);state.motion=tree;
        tree.AddChild(Clip("Float",3,4),0);
        tree.AddChild(Clip("Glide",1.45f,19),1.8f);
        tree.AddChild(Clip("Retreat",.84f,38),4.5f);
        EditorUtility.SetDirty(tree);EditorUtility.SetDirty(ac);return ac;
    }
    static void Visual(LuciaEcho111 e,Shader shader)
    {
        var ink=Tint(shader,"Ink",new Color(.025f,.11f,.19f,1));
        var cloak=Tint(shader,"SeaGlass",new Color(.07f,.65f,.67f,.72f));
        var moon=Tint(shader,"Moon",new Color(1.24f,2f,1.93f,1));
        var trim=Tint(shader,"Lagoon",new Color(.08f,.36f,.43f,1));
        var fig=e.figure=Node(e.transform,"Echo visual");
        var torso=Node(fig,"Body");
        Part(torso,trim,"Robe",0,1,0,.43f,.72f,.31f,0,PrimitiveType.Capsule);
        Part(torso,cloak,"Hood",0,1.69f,0,.49f,.55f,.48f,0,PrimitiveType.Sphere);
        Part(torso,ink,"Mask",0,1.65f,.145f,.361f,.398f,.239f,0,PrimitiveType.Sphere);
        Part(torso,moon,"Memory",0,1.18f,.19f,.092f,.092f,.023f,45);
        Part(torso,ink,"Collar",0,1.41f,0,.5f,.065f,.44f,0,PrimitiveType.Cylinder);
        for(int i=0;i<16;i++)
        {
            float a=2*Mathf.PI*i/16;
            Part(torso,moon,"Halo",.325f*Mathf.Sin(a),1.75f+.325f*Mathf.Cos(a),-.14f,.123f,.012f,.017f,-360f*i/16);
            var ribbon=Node(torso,"Fold");
            ribbon.localRotation=Quaternion.Euler(0,360f*i/16,0);
            float drop=.11f*Mathf.Cos(a*3);
            Part(ribbon,i%2==0?cloak:trim,"Hem",0,.7f+drop*.5f,.225f,.102f,.85f-drop,.035f);
            Part(ribbon,moon,"Thread",0,.245f+drop,.225f,.042f,.042f,.019f,45);
        }
        foreach(int s in new[]{-1,1})
        {
            Part(torso,moon,"Eye",s*.075f,1.68f,.253f,.02f,.071f,.021f,-s*9);
            var arm=Node(torso,s<0?"Left":"Right",s*.256f,1.34f,0);
            Part(arm,cloak,"Sleeve",s*.062f,-.29f,0,.167f,.32f,.172f,s*11,PrimitiveType.Capsule);
            Part(arm,moon,"Hand",s*.12f,-.59f,.046f,.08f,.14f,.086f,0,PrimitiveType.Sphere);
            Part(torso,cloak,"Mantle",s*.16f,1.29f,0,.396f,.16f,.41f,-s*23);
        }
        e.rig=fig.gameObject.AddComponent<Animator>();e.rig.runtimeAnimatorController=Motion();e.rig.applyRootMotion=false;
        var ps=e.sparks=Node(e.transform,"Last breath",0,1.14f).gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.playOnAwake=false;main.loop=false;main.duration=.3f;
        main.startSpeed=.8f;main.startLifetime=1.7f;main.startSize=.032f;main.gravityModifier=-.075f;
        var em=ps.emission;em.rateOverTime=0;em.SetBursts(new[]{new ParticleSystem.Burst(0f,(short)135)});
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.52f;
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=moon;
    }
    static void Link(Component obj,string key,Object value)
    {
        var data=new SerializedObject(obj);
        var prop=data.FindProperty(key);
        if(prop==null)throw new System.InvalidOperationException("Missing "+obj.GetType().Name+"."+key);
        prop.objectReferenceValue=value;data.ApplyModifiedPropertiesWithoutUndo();
    }
    static void UI(LuciaEcho111 e)
    {
        var go=new GameObject("Echo HUD",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));
        go.transform.SetParent(e.transform,false);
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=68;
        var scale=go.GetComponent<UnityEngine.UI.CanvasScaler>();
        scale.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1920,1080);scale.matchWidthOrHeight=.5f;
        var panel=new GameObject("Echo line",typeof(RectTransform),typeof(UnityEngine.UI.Image));
        var r=(RectTransform)panel.transform;r.SetParent(go.transform,false);
        r.anchorMin=new Vector2(.225f,.035f);r.anchorMax=new Vector2(.775f,.162f);r.offsetMin=r.offsetMax=Vector2.zero;
        var bg=panel.GetComponent<UnityEngine.UI.Image>();bg.color=new Color32(6,19,27,227);bg.raycastTarget=false;
        var label=e.caption=new GameObject("Message",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        r=label.rectTransform;r.SetParent(panel.transform,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
        r.offsetMin=new Vector2(18,5);r.offsetMax=new Vector2(-18,-5);
        label.font=e.journal.goal.font;label.alignment=TextAlignmentOptions.Center;label.raycastTarget=false;
        label.enableAutoSizing=true;label.fontSizeMin=18;label.fontSizeMax=27;
        panel.SetActive(false);
    }
    [MenuItem("The Unlived/Echo/Install Echo 111")]
    static void Install()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.name!="Museum" || SceneManager.sceneCount!=1)
        {Note("Open Museum alone outside Play Mode.");return;}
        var all=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
        var exists=all.FirstOrDefault(t=>t.name=="TheEcho" || t.GetComponent<LuciaEcho111>());
        if(exists){Selection.activeTransform=exists;Note("An Echo already exists. Nothing changed.");return;}
        var j=all.Select(t=>t.GetComponent<LuciaJournal>()).FirstOrDefault(c=>c);
        var guard=all.Select(t=>t.GetComponent<CuratorAI>()).FirstOrDefault(c=>c);
        var engine=all.Select(t=>t.GetComponent<CausalityEngine>()).FirstOrDefault(c=>c);
        var shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(!j || !j.goal || !j.terminal || !j.desk || !j.desk.manager || !j.interaction || !guard || !engine || !shader)
        {Note("Check LuciaJournal, RealityTerminal, CuratorAI, CausalityEngine and URP.");return;}
        var cam=j.interaction.GetComponentInChildren<Camera>(true);
        if(!cam || !NavMesh.SamplePosition(j.terminal.transform.position+new Vector3(-1.55f,0,1.05f),out var start,2f,NavMesh.AllAreas))
        {Note("Check the Player camera and the baked NavMesh near RealityTerminal.");return;}
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/_Game","Echo111");
        string path=Folder+"/EchoConfig111.asset";
        var cfg=AssetDatabase.LoadAssetAtPath<NPCConfig>(path);
        if(!cfg)
        {
            cfg=ScriptableObject.CreateInstance<NPCConfig>();cfg.npcName="Echo";cfg.patrolSpeed=1.8f;cfg.investigateSpeed=3.4f;
            cfg.chaseSpeed=4.5f;cfg.visionRange=10;cfg.visionAngle=115;cfg.hearingRange=7;cfg.waypointWaitTime=3;
            AssetDatabase.CreateAsset(cfg,path);
        }
        var root=new GameObject("TheEcho");root.transform.position=start.position;
        try
        {
            var e=root.AddComponent<LuciaEcho111>();
            e.journal=j;e.guard=guard;e.engine=engine;e.config=cfg;
            var eye=Node(root.transform,"Eye",0,1.65f,.18f);
            e.agent=root.AddComponent<NavMeshAgent>();e.agent.radius=.24f;e.agent.height=1.9f;e.agent.stoppingDistance=.38f;
            e.agent.angularSpeed=310;e.agent.acceleration=12;e.agent.avoidancePriority=90;e.agent.enabled=false;
            e.sight=root.AddComponent<NPCPerception>();e.sight.enabled=false;
            Link(e.sight,"config",cfg);Link(e.sight,"eyePoint",eye);Link(e.sight,"targetRoot",j.interaction.transform);Link(e.sight,"visionTarget",cam.transform);
            e.ears=root.AddComponent<NPCHearing>();e.ears.enabled=false;
            Link(e.ears,"config",cfg);Link(e.ears,"earPoint",eye);
            Visual(e,shader);UI(e);
            AssetDatabase.SaveAssets();
        }
        catch{Object.DestroyImmediate(root);throw;}
        Undo.RegisterCreatedObjectUndo(root,Title);
        Selection.activeGameObject=root;EditorSceneManager.MarkSceneDirty(scene);
        Note("Echo installed. Power the Reality Terminal. Watch State in TheEcho and filter the Console by ECHO /.");
    }
}
#endif
