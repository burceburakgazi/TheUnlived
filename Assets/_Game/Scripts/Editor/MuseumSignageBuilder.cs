
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public static partial class MuseumSignageBuilder
{
    private const string MaterialPath =
        "Assets/_Game/Materials/Architecture/";

    private static Material gold;
    private static Material navy;
    private static Material emerald;
    private static Material amethyst;

    private static TMP_FontAsset titleFont;
    private static TMP_FontAsset subtitleFont;

    private static readonly Color TextGold =
        new Color32(229, 201, 148, 255);

    private static readonly Color TextIvory =
        new Color32(230, 222, 204, 255);

    [MenuItem("The Unlived/Museum/Build Museum Signage")]
    public static void BuildSignage()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("Exit Play Mode first.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();

        if (scene.name != "Museum")
        {
            Debug.LogError("Open the Museum scene first.");
            return;
        }

        GameObject environment =
            GameObject.Find("MuseumEnvironment");

        if (environment == null)
        {
            Debug.LogError("MuseumEnvironment was not found.");
            return;
        }

        if (!LoadMaterials())
        {
            Debug.LogError(
                "Architecture materials are missing."
            );

            return;
        }

        titleFont = FindFont("Cinzel", "SemiBold");
        subtitleFont = FindFont("Cinzel", "Regular");

        if (titleFont == null)
        {
            titleFont = TMP_Settings.defaultFontAsset;
        }

        if (subtitleFont == null)
        {
            subtitleFont = titleFont;
        }

        if (titleFont == null)
        {
            Debug.LogError(
                "No TextMeshPro font asset was found."
            );

            return;
        }

        Transform entrance =
            environment.transform.Find("GrandEntrance");

        Transform hall =
            environment.transform.Find("HallOfUnlivedChoices");

        Transform chapter =
            environment.transform.Find("Chapter01_Lucia");

        Transform finalRoom =
            environment.transform.Find("FinalExhibition");

        if (entrance == null ||
            hall == null ||
            chapter == null ||
            finalRoom == null)
        {
            Debug.LogError("Museum room roots are missing.");
            return;
        }

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Build Museum Signage"
        );

        Transform entranceSigns =
            PrepareGroup(entrance, "GE_Signage");

        Transform hallSigns =
            PrepareGroup(hall, "HC_Signage");

        Transform chapterSigns =
            PrepareGroup(chapter, "CH01_Signage");

        Transform finalSigns =
            PrepareGroup(finalRoom, "FE_Signage");

        CreatePlaque(
            entranceSigns,
            "MuseumTitle",
            new Vector3(0f, 4.85f, 9.58f),
            Quaternion.identity,
            4.8f,
            0.95f,
            "THE UNLIVED",
            "MUSEUM OF UNMADE CHOICES",
            emerald
        );

        CreatePlaque(
            hallSigns,
            "MainHallTitle",
            new Vector3(0f, 4.45f, 10.40f),
            Quaternion.Euler(0f, 180f, 0f),
            4.3f,
            0.58f,
            "HALL OF UNLIVED CHOICES",
            "",
            navy
        );

        CreatePlaque(
            chapterSigns,
            "LuciaChapterTitle",
            new Vector3(0f, 4.65f, 25.58f),
            Quaternion.identity,
            4.6f,
            0.65f,
            "CHAPTER I - LUCIA",
            "",
            navy
        );

        CreatePlaque(
            chapterSigns,
            "FinalExhibitionTitle",
            new Vector3(0f, 4.85f, 43.58f),
            Quaternion.identity,
            5.4f,
            0.95f,
            "THE WINDOW THAT STAYED LIT",
            "FINAL EXHIBITION",
            amethyst
        );

        CreatePlaque(
            finalSigns,
            "FinalRoomTitle",
            new Vector3(0f, 4.7f, 53.72f),
            Quaternion.identity,
            4.8f,
            0.75f,
            "THE WINDOW THAT STAYED LIT",
            "THE MEMORY THAT SURVIVED",
            amethyst
        );

        CreateDeviceSign(
            chapterSigns,
            "RealityTerminalLabel",
            new Vector3(-4f, 0f, 29.65f),
            "REALITY TERMINAL",
            "TWO LIVES. ONE DECISION.",
            emerald
        );

        CreateDeviceSign(
            chapterSigns,
            "CausalityEngineLabel",
            new Vector3(4f, 0f, 29.65f),
            "CAUSALITY ENGINE",
            "CAUSE. CHOICE. CONSEQUENCE.",
            amethyst
        );

        CreatePlaque(
            entranceSigns,
            "LuciaLetterLabel",
            new Vector3(0f, 0.55f, 6.73f),
            Quaternion.identity,
            0.65f,
            0.30f,
            "LUCIA",
            "THE UNSENT LETTER",
            navy
        );

        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(scene);

        Selection.activeGameObject = environment;

        Debug.Log("MUSEUM SIGNAGE COMPLETED");
    }

    private static bool LoadMaterials()
    {
        gold = LoadMaterial("MAT_ARCH_AntiqueGold");
        navy = LoadMaterial("MAT_ARCH_MidnightNavy");
        emerald = LoadMaterial("MAT_ARCH_DeepEmerald");
        amethyst = LoadMaterial("MAT_ARCH_RoyalAmethyst");

        return gold != null &&
               navy != null &&
               emerald != null &&
               amethyst != null;
    }

    private static Material LoadMaterial(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(
            MaterialPath + name + ".mat"
        );
    }

    private static TMP_FontAsset FindFont(
        string family,
        string style)
    {
        string[] guids = AssetDatabase.FindAssets(
            "t:TMP_FontAsset",
            new[] { "Assets/_Game/Fonts" }
        );

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            TMP_FontAsset font =
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                    path
                );

            if (font == null)
            {
                continue;
            }

            string normalizedName =
                font.name
                    .Replace(" ", "")
                    .Replace("-", "")
                    .Replace("_", "")
                    .ToLowerInvariant();

            if (normalizedName.Contains(
                    family.ToLowerInvariant()) &&
                normalizedName.Contains(
                    style.ToLowerInvariant()))
            {
                return font;
            }
        }

        Debug.LogWarning(
            "Requested font was not found: " +
            family + " " + style
        );

        return null;
    }
}
