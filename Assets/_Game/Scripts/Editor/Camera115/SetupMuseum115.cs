using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Callbacks;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

public static class SetupMuseum115
{
    const string Package="com.unity.cinemachine";
    const string Pending="Unlived1151.Install";
    const string Source="Assets/_Game/Scripts/Editor/Camera115/MuseumLens115.txt";
    const string Destination="Assets/_Game/Scripts/Player/MuseumLens115.cs";
    static System.Type FindApi(string name)
    {
        var brainType=TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
            .FirstOrDefault(t=>t.FullName=="Unity.Cinemachine.CinemachineBrain");
        return brainType?.Assembly.GetType("Unity.Cinemachine."+name,false);
    }

    static System.Type MemberType(System.Type owner,string name)
    {
        return owner.GetField(name)?.FieldType ?? owner.GetProperty(name)?.PropertyType;
    }

    static string MissingApi()
    {
        var brain=FindApi("CinemachineBrain");
        var rig=FindApi("CinemachineCamera");
        var lens=FindApi("LensSettings");
        if(brain==null || rig==null || lens==null || FindApi("CinemachineVirtualCameraBase")==null)
            return "Unity.Cinemachine runtime types";
        var mode=brain.GetNestedType("UpdateMethods");
        if(mode==null || !mode.IsEnum || !System.Enum.IsDefined(mode,"ManualUpdate") ||
           MemberType(brain,"UpdateMethod")!=mode || brain.GetMethod("ManualUpdate",System.Type.EmptyTypes)==null)
            return "CinemachineBrain manual update";
        if(MemberType(rig,"Lens")!=lens || MemberType(lens,"NearClipPlane")!=typeof(float) ||
           lens.GetMethod("FromCamera",new[]{typeof(Camera)})?.ReturnType!=lens)
            return "LensSettings camera conversion";
        return null;
    }

    [MenuItem("The Unlived/Museum/Install Camera 115.1")]
    static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        SessionState.SetBool(Pending,true);
        Continue();
    }

    [DidReloadScripts]
    static void Resume()
    {
        if(SessionState.GetBool(Pending,false))EditorApplication.delayCall+=Continue;
    }
    static void Stop(string message)
    {
        SessionState.SetBool(Pending,false);
        EditorUtility.DisplayDialog("Camera 115",message,"OK");
    }

    static void Continue()
    {
        if(!SessionState.GetBool(Pending,false))return;
        if(EditorApplication.isCompiling || EditorApplication.isUpdating)
        { EditorApplication.delayCall+=Continue;return; }
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(scene.name!="Museum" || EditorApplication.isPlayingOrWillChangePlaymode)
        { Stop("Open Museum in Edit Mode and run Install Camera 115 again.");return; }
        var pkg=PackageInfo.GetAllRegisteredPackages().FirstOrDefault(x=>x.name==Package);
        var missing=MissingApi();
        if(missing!=null)
        {
            string version=pkg==null?"not registered":pkg.version;
            Stop("Cinemachine "+version+" — missing "+missing+". Check Package Manager and Console. No changes made.");
            return;
        }
        if(!File.Exists(Source)){ Stop("Missing MuseumLens115.txt");return; }
        if(!File.Exists(Destination))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Destination));
            File.Copy(Source,Destination);
            AssetDatabase.ImportAsset(Destination);
            return;
        }
        if(File.ReadAllText(Source)!=File.ReadAllText(Destination))
        { Stop("MuseumLens115.cs has local changes. No overwrite performed.");return; }
        var script=AssetDatabase.LoadAssetAtPath<MonoScript>(Destination);
        var type=script?script.GetClass():null;
        if(type==null){ Stop("Wait for compilation, check Console and run Install Camera 115 again.");return; }
        var cameras=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Camera>(true))
            .Where(x=>x.CompareTag("MainCamera") && x.GetComponentInParent<CharacterController>()).ToArray();
        if(cameras.Length!=1){ Stop("Expected one MainCamera under Player.");return; }
        var cam=cameras[0];
        var body=cam.GetComponentInParent<CharacterController>();
        var look=cam.GetComponent<MouseLook>();
        if(!look || cam.transform.parent!=body.transform || cam.orthographic ||
           new SerializedObject(look).FindProperty("playerBody")?.objectReferenceValue!=body.transform)
        { Stop("Check Player > Main Camera and its MouseLook playerBody reference.");return; }
        if(cam.GetComponent("CinemachineBrain") ||
           scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<MonoBehaviour>(true))
             .Any(x=>x && x.GetType().Namespace=="Unity.Cinemachine" && x.GetType().Name.Contains("Camera")))
        { Stop("Existing Cinemachine setup detected. No scene changes made.");return; }
        var managers=scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<CuratorContainment>(true)).ToArray();
        if(managers.Length!=1){Stop("Expected one CuratorContainment in Museum.");return;}
        var manager=new SerializedObject(managers[0]);
        var field=manager.FindProperty("cameraController");
        if(field==null){Stop("Missing Curator cameraController field.");return;}
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        if(!cam.GetComponent(type))Undo.AddComponent(cam.gameObject,type);
        field.objectReferenceValue=look;
        manager.ApplyModifiedProperties();
        Undo.SetCurrentGroupName("Install Camera 115.1");
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject=cam.gameObject;
        Stop("Camera 115.1 ready. Save Museum. The Brain and CM player camera appear in Play Mode.");
    }
}
