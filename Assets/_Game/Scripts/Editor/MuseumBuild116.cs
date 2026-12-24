using System.Linq;
using UnityEditor;
using UnityEngine.SceneManagement;

public static class MuseumBuild116
{
    [MenuItem("The Unlived/Museum/Register Museum for Build 116")]
    static void Register()
    {
        var scene=SceneManager.GetActiveScene();
        if(scene.name!="Museum" || string.IsNullOrEmpty(scene.path))
        {EditorUtility.DisplayDialog("Build 116","Open the saved Museum scene first.","OK");return;}
        var scenes=EditorBuildSettings.scenes.ToList();
        int index=scenes.FindIndex(x=>x.path==scene.path);
        if(index<0)scenes.Add(new EditorBuildSettingsScene(scene.path,true));
        else scenes[index]=new EditorBuildSettingsScene(scene.path,true);
        EditorBuildSettings.scenes=scenes.ToArray();
        EditorUtility.DisplayDialog("Build 116","Museum registered. Check the active Build Profile scene list before building.","OK");
    }
}
