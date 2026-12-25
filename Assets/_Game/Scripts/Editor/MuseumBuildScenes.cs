#if UNITY_EDITOR
using UnityEditor;

// A standalone build starts with the first enabled scene, so that must be the museum.
[InitializeOnLoad]
public static class MuseumBuildScenes
{
    const string Museum = "Assets/_Game/Scenes/Museum.unity";

    static MuseumBuildScenes()
    {
        EditorApplication.delayCall += () =>
        {
            var scenes = EditorBuildSettings.scenes;
            bool ready = scenes.Length > 0 && scenes[0].enabled && scenes[0].path == Museum;
            if (ready || !System.IO.File.Exists(Museum)) return;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Museum, true) };
            UnityEngine.Debug.Log("Build settings: the Museum scene is now the start scene.");
        };
    }
}
#endif
