#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using System.Linq;

public static class InstallProof112
{
    [MenuItem("The Unlived/Diagnostics/Install NPC Monitor 112")]
    static void Install()
    {
        var s=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || s.name!="Museum" || SceneManager.sceneCount!=1)
        {EditorUtility.DisplayDialog("NPC Monitor","Stop Play Mode and open Museum alone.","OK");return;}
        var roots=s.GetRootGameObjects();
        var c=roots.SelectMany(r=>r.GetComponentsInChildren<CuratorAI>(true)).ToArray();
        var e=roots.SelectMany(r=>r.GetComponentsInChildren<LuciaEcho111>(true)).ToArray();
        var old=roots.SelectMany(r=>r.GetComponentsInChildren<MuseumProof112>(true)).FirstOrDefault();
        if(old){Selection.activeGameObject=old.gameObject;return;}
        if(c.Length!=1 || e.Length!=1)
        {EditorUtility.DisplayDialog("NPC Monitor","Expected one CuratorAI and one LuciaEcho111. Check installation 111.","OK");return;}
        var go=new GameObject("NPC Monitor 112");
        var panel=go.AddComponent<MuseumProof112>();
        panel.curator=c[0];panel.echo=e[0];
        Undo.RegisterCreatedObjectUndo(go,"NPC Monitor 112");
        Selection.activeGameObject=go;
        EditorSceneManager.MarkSceneDirty(s);
        EditorUtility.DisplayDialog("NPC Monitor","F3 toggles live data in Play Mode or Development Build.","OK");
    }
}
#endif
