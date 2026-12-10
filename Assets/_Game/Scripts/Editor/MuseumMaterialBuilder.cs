
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class MuseumMaterialBuilder
{
    private const string MaterialFolder =
        "Assets/_Game/Materials/Architecture";

    [MenuItem("The Unlived/Museum/Generate Architecture Materials")]
    public static void GenerateMaterials()
    {
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Lit"
        );

        if (shader == null)
        {
            Debug.LogError(
                "Universal Render Pipeline Lit shader was not found."
            );

            return;
        }

        EnsureFolder("Assets/_Game", "Materials");
        EnsureFolder(
            "Assets/_Game/Materials",
            "Architecture"
        );

        CreateMaterial(
            shader,
            "MAT_ARCH_MidnightNavy",
            "#101A27",
            0.00f,
            0.45f
        );

        CreateMaterial(
            shader,
            "MAT_ARCH_DeepEmerald",
            "#123D3B",
            0.15f,
            0.65f
        );

        CreateMaterial(
            shader,
            "MAT_ARCH_AntiqueGold",
            "#BFA168",
            0.85f,
            0.70f
        );

        CreateMaterial(
            shader,
            "MAT_ARCH_BlackMarble",
            "#191C22",
            0.10f,
            0.80f
        );

        CreateMaterial(
            shader,
            "MAT_ARCH_IvoryMarble",
            "#D9CFB8",
            0.05f,
            0.75f
        );

        CreateMaterial(
            shader,
            "MAT_ARCH_RoyalAmethyst",
            "#422A58",
            0.15f,
            0.55f
        );

        CreateMaterial(
            shader,
            "MAT_ARCH_DarkWalnut",
            "#39261E",
            0.00f,
            0.35f
        );

        Material lightMaterial = CreateMaterial(
            shader,
            "MAT_ARCH_WarmLight",
            "#FFE0A0",
            0.00f,
            0.30f
        );

        lightMaterial.EnableKeyword("_EMISSION");

        lightMaterial.SetColor(
            "_EmissionColor",
            ParseColor("#FFE0A0") * 2.5f
        );

        EditorUtility.SetDirty(lightMaterial);

        CreateMaterial(
            shader,
            "MAT_ARCH_CeilingNavy",
            "#0C111A",
            0.00f,
            0.25f
        );

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            "ARCHITECTURE MATERIALS GENERATED: 9"
        );
    }

    [MenuItem("The Unlived/Museum/Apply Base Architecture Materials")]
    public static void ApplyBaseMaterials()
    {
        Scene activeScene =
            SceneManager.GetActiveScene();

        if (activeScene.name != "Museum")
        {
            Debug.LogError(
                "Open the Museum scene first."
            );

            return;
        }

        GameObject environment =
            GameObject.Find("MuseumEnvironment");

        if (environment == null)
        {
            Debug.LogError(
                "MuseumEnvironment was not found."
            );

            return;
        }

        Material navy =
            LoadMaterial("MAT_ARCH_MidnightNavy");

        Material emerald =
            LoadMaterial("MAT_ARCH_DeepEmerald");

        Material marble =
            LoadMaterial("MAT_ARCH_BlackMarble");

        Material amethyst =
            LoadMaterial("MAT_ARCH_RoyalAmethyst");

        Material ceiling =
            LoadMaterial("MAT_ARCH_CeilingNavy");

        if (navy == null ||
            emerald == null ||
            marble == null ||
            amethyst == null ||
            ceiling == null)
        {
            Debug.LogError(
                "Generate architecture materials first."
            );

            return;
        }

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Apply Museum Materials"
        );

        ApplyRoomMaterials(
            environment.transform.Find("GrandEntrance"),
            "GE",
            emerald,
            marble,
            ceiling
        );

        ApplyRoomMaterials(
            environment.transform.Find("HallOfUnlivedChoices"),
            "HC",
            navy,
            marble,
            ceiling
        );

        ApplyRoomMaterials(
            environment.transform.Find("Chapter01_Lucia"),
            "CH01",
            navy,
            marble,
            ceiling
        );

        ApplyRoomMaterials(
            environment.transform.Find("FinalExhibition"),
            "FE",
            amethyst,
            marble,
            ceiling
        );

        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(activeScene);

        Debug.Log(
            "BASE ARCHITECTURE MATERIALS APPLIED"
        );
    }

    private static Material CreateMaterial(
        Shader shader,
        string materialName,
        string hexColor,
        float metallic,
        float smoothness)
    {
        string assetPath =
            MaterialFolder + "/" +
            materialName + ".mat";

        Material existing =
            AssetDatabase.LoadAssetAtPath<Material>(
                assetPath
            );

        Material material = existing;

        if (material == null)
        {
            material = new Material(shader);

            material.name = materialName;

            AssetDatabase.CreateAsset(
                material,
                assetPath
            );
        }

        material.shader = shader;

        material.SetColor(
            "_BaseColor",
            ParseColor(hexColor)
        );

        material.SetFloat(
            "_Metallic",
            metallic
        );

        material.SetFloat(
            "_Smoothness",
            smoothness
        );

        EditorUtility.SetDirty(material);

        return material;
    }

    private static Material LoadMaterial(
        string materialName)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(
            MaterialFolder + "/" +
            materialName + ".mat"
        );
    }

    private static void ApplyRoomMaterials(
        Transform room,
        string prefix,
        Material wallMaterial,
        Material floorMaterial,
        Material ceilingMaterial)
    {
        if (room == null)
        {
            Debug.LogWarning(
                "Room was not found: " + prefix
            );

            return;
        }

        ApplyMaterial(
            room.Find(prefix + "_Floor"),
            floorMaterial
        );

        ApplyMaterial(
            room.Find(prefix + "_Ceiling"),
            ceilingMaterial
        );

        Transform walls =
            room.Find(prefix + "_Walls");

        if (walls != null)
        {
            Renderer[] renderers =
                walls.GetComponentsInChildren<Renderer>(
                    true
                );

            foreach (Renderer targetRenderer in renderers)
            {
                Undo.RecordObject(
                    targetRenderer,
                    "Apply Wall Material"
                );

                targetRenderer.sharedMaterial =
                    wallMaterial;
            }
        }
    }

    private static void ApplyMaterial(
        Transform target,
        Material material)
    {
        if (target == null)
        {
            return;
        }

        Renderer targetRenderer =
            target.GetComponent<Renderer>();

        if (targetRenderer == null)
        {
            return;
        }

        Undo.RecordObject(
            targetRenderer,
            "Apply Architecture Material"
        );

        targetRenderer.sharedMaterial = material;
    }

    private static Color ParseColor(
        string hexColor)
    {
        if (ColorUtility.TryParseHtmlString(
            hexColor,
            out Color parsedColor))
        {
            return parsedColor;
        }

        return Color.white;
    }

    private static void EnsureFolder(
        string parent,
        string folderName)
    {
        string folderPath =
            parent + "/" + folderName;

        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder(
                parent,
                folderName
            );
        }
    }
}
