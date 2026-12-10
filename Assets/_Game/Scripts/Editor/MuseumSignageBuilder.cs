
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public static class MuseumSignageBuilder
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

    private static void CreatePlaque(
        Transform parent,
        string plaqueName,
        Vector3 position,
        Quaternion rotation,
        float width,
        float height,
        string title,
        string subtitle,
        Material backgroundMaterial)
    {
        Transform plaque =
            CreateGroup(parent, plaqueName);

        plaque.localPosition = position;
        plaque.localRotation = rotation;

        float border = Mathf.Min(
            0.035f,
            height * 0.06f
        );

        CreatePart(
            plaque,
            "GoldBacking",
            Vector3.zero,
            new Vector3(width, height, 0.08f),
            gold
        );

        CreatePart(
            plaque,
            "InsetPanel",
            new Vector3(0f, 0f, -0.045f),
            new Vector3(
                width - border * 2f,
                height - border * 2f,
                0.035f
            ),
            backgroundMaterial
        );

        CreateBorder(
            plaque,
            width - border * 5f,
            height - border * 5f,
            border * 0.45f
        );

        bool hasSubtitle =
            !string.IsNullOrWhiteSpace(subtitle);

        CreateText(
            plaque,
            "Title",
            title,
            titleFont,
            TextGold,
            new Vector3(
                0f,
                hasSubtitle ? height * 0.13f : 0f,
                -0.075f
            ),
            width * 0.86f,
            height * (hasSubtitle ? 0.48f : 0.65f),
            height * 4f
        );

        if (hasSubtitle)
        {
            CreateText(
                plaque,
                "Subtitle",
                subtitle,
                subtitleFont,
                TextIvory,
                new Vector3(
                    0f,
                    -height * 0.23f,
                    -0.075f
                ),
                width * 0.84f,
                height * 0.24f,
                height * 2f
            );
        }

        if (width >= 2f)
        {
            CreateDiamondAccent(
                plaque,
                -width * 0.46f,
                height
            );

            CreateDiamondAccent(
                plaque,
                width * 0.46f,
                height
            );
        }
    }

    private static void CreateBorder(
        Transform parent,
        float width,
        float height,
        float thickness)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePart(
                parent,
                "HorizontalBorder_" + side,
                new Vector3(
                    0f,
                    side * height / 2f,
                    -0.066f
                ),
                new Vector3(
                    width,
                    thickness,
                    0.012f
                ),
                gold
            );

            CreatePart(
                parent,
                "VerticalBorder_" + side,
                new Vector3(
                    side * width / 2f,
                    0f,
                    -0.066f
                ),
                new Vector3(
                    thickness,
                    height,
                    0.012f
                ),
                gold
            );
        }
    }

    private static void CreateDiamondAccent(
        Transform parent,
        float x,
        float height)
    {
        float size = height * 0.13f;

        GameObject diamond = CreatePart(
            parent,
            "DiamondAccent",
            new Vector3(x, 0f, -0.075f),
            new Vector3(size, size, 0.015f),
            gold
        );

        diamond.transform.localRotation =
            Quaternion.Euler(0f, 0f, 45f);
    }

    private static void CreateDeviceSign(
        Transform parent,
        string signName,
        Vector3 position,
        string title,
        string subtitle,
        Material bodyMaterial)
    {
        Transform stand =
            CreateGroup(parent, signName);

        stand.localPosition = position;

        CreatePart(
            stand,
            "Base",
            new Vector3(0f, 0.045f, 0f),
            new Vector3(0.8f, 0.09f, 0.45f),
            gold
        );

        CreatePart(
            stand,
            "Support",
            new Vector3(0f, 0.48f, 0f),
            new Vector3(0.12f, 0.82f, 0.12f),
            bodyMaterial
        );

        CreatePlaque(
            stand,
            "DevicePlaque",
            new Vector3(0f, 0.94f, 0f),
            Quaternion.identity,
            1.65f,
            0.40f,
            title,
            subtitle,
            bodyMaterial
        );
    }

    private static void CreateText(
        Transform parent,
        string objectName,
        string content,
        TMP_FontAsset font,
        Color color,
        Vector3 position,
        float width,
        float height,
        float maxFontSize)
    {
        GameObject textObject =
            new GameObject(objectName);

        Undo.RegisterCreatedObjectUndo(
            textObject,
            "Create Museum Text"
        );

        textObject.transform.SetParent(parent, false);

        textObject.transform.localPosition = position;
        textObject.transform.localRotation =
            Quaternion.identity;

        TextMeshPro text =
            textObject.AddComponent<TextMeshPro>();

        text.font = font;
        text.text = content;
        text.color = color;

        text.alignment =
            TextAlignmentOptions.Center;

        text.enableAutoSizing = true;
        text.fontSizeMin = 0.1f;
        text.fontSizeMax = maxFontSize;

        text.textWrappingMode =
            TextWrappingModes.NoWrap;

        text.overflowMode =
            TextOverflowModes.Overflow;

        text.margin = Vector4.zero;

        text.rectTransform.sizeDelta =
            new Vector2(width, height);

        text.ForceMeshUpdate();
    }

    private static Transform PrepareGroup(
        Transform parent,
        string groupName)
    {
        Transform existing = parent.Find(groupName);

        if (existing != null)
        {
            Undo.DestroyObjectImmediate(
                existing.gameObject
            );
        }

        return CreateGroup(parent, groupName);
    }

    private static Transform CreateGroup(
        Transform parent,
        string groupName)
    {
        GameObject group = new GameObject(groupName);

        Undo.RegisterCreatedObjectUndo(
            group,
            "Create " + groupName
        );

        group.transform.SetParent(parent, false);

        return group.transform;
    }

    private static GameObject CreatePart(
        Transform parent,
        string objectName,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject part =
            GameObject.CreatePrimitive(
                PrimitiveType.Cube
            );

        Undo.RegisterCreatedObjectUndo(
            part,
            "Create " + objectName
        );

        part.name = objectName;

        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation =
            Quaternion.identity;

        part.transform.localScale = scale;

        part.GetComponent<Renderer>().sharedMaterial =
            material;

        Collider collider =
            part.GetComponent<Collider>();

        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        part.isStatic = true;

        return part;
    }
}
