#if UNITY_EDITOR
using UnityEditor;

// Adds the project's named physics layers once.
[InitializeOnLoad]
public static class MuseumLayers
{
    static MuseumLayers()
    {
        EditorApplication.delayCall += () =>
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets.Length == 0) return;
            var manager = new SerializedObject(assets[0]);
            var layer = manager.FindProperty("layers").GetArrayElementAtIndex(6);
            if (!string.IsNullOrEmpty(layer.stringValue)) return;
            layer.stringValue = "Throwable";
            manager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        };
    }
}
#endif
