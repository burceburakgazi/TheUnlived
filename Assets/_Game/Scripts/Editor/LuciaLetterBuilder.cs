
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public static class LuciaLetterBuilder
{
    private const string MaterialFolder =
        "Assets/_Game/Materials/Artifacts/";

    private static Material paper;
    private static Material agedPaper;
    private static Material envelope;
    private static Material wax;
    private static Material gold;
    private static Material walnut;

    private static TMP_FontAsset letterFont;

    [MenuItem("The Unlived/Museum/Build Lucia Letter")]
    public static void BuildLetter()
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

        GameObject artifact =
            GameObject.Find("Lucia_UnsentLetter");

        if (artifact == null)
        {
            Debug.LogError("Lucia_UnsentLetter was not found.");
            return;
        }

        if (artifact.GetComponent<MemoryArtifact>() == null)
        {
            Debug.LogError("MemoryArtifact component is missing.");
            return;
        }

        if (!PrepareMaterials())
        {
            return;
        }

        letterFont = FindLetterFont();

        if (letterFont == null)
        {
            Debug.LogError("No suitable TMP font was found.");
            return;
        }

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName("Build Lucia Letter");

        Transform oldVisual =
            artifact.transform.Find("LetterVisual");

        if (oldVisual != null)
        {
            Undo.DestroyObjectImmediate(oldVisual.gameObject);
        }

        Undo.RecordObject(
            artifact.transform,
            "Adjust Letter Transform"
        );

        artifact.transform.position =
            new Vector3(0f, 1.25f, 7f);

        artifact.transform.rotation =
            Quaternion.identity;

        artifact.transform.localScale =
            Vector3.one;

        MeshRenderer oldRenderer =
            artifact.GetComponent<MeshRenderer>();

        if (oldRenderer != null)
        {
            Undo.RecordObject(
                oldRenderer,
                "Hide Prototype Mesh"
            );

            oldRenderer.enabled = false;
        }

        BoxCollider interactionCollider =
            artifact.GetComponent<BoxCollider>();

        if (interactionCollider == null)
        {
            interactionCollider =
                Undo.AddComponent<BoxCollider>(artifact);
        }

        Undo.RecordObject(
            interactionCollider,
            "Adjust Letter Collider"
        );

        interactionCollider.center =
            new Vector3(0f, -0.015f, 0.02f);

        interactionCollider.size =
            new Vector3(0.78f, 0.74f, 0.32f);

        interactionCollider.isTrigger = false;
        interactionCollider.enabled = true;

        Transform visual =
            CreateGroup(artifact.transform, "LetterVisual");

        Transform display =
            CreateGroup(visual, "LetterDisplay");

        display.localRotation =
            Quaternion.Euler(-12f, 0f, 0f);

        CreateDisplaySupport(visual);
        CreateEnvelope(display);
        CreateLetterPaper(display);

        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(scene);

        AssetDatabase.SaveAssets();

        Selection.activeGameObject = artifact;

        Debug.Log("LUCIA LETTER MODEL COMPLETED");
    }

    private static bool PrepareMaterials()
    {
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Lit"
        );

        if (shader == null)
        {
            Debug.LogError("URP Lit shader was not found.");
            return false;
        }

        if (!AssetDatabase.IsValidFolder(
            "Assets/_Game/Materials/Artifacts"))
        {
            AssetDatabase.CreateFolder(
                "Assets/_Game/Materials",
                "Artifacts"
            );
        }

        paper = CreateMaterial(
            shader,
            "MAT_LETTER_Parchment",
            "#E4D3AC",
            0.22f
        );

        agedPaper = CreateMaterial(
            shader,
            "MAT_LETTER_AgedEdges",
            "#B59B72",
            0.18f
        );

        envelope = CreateMaterial(
            shader,
            "MAT_LETTER_Envelope",
            "#C8B48D",
            0.24f
        );

        wax = CreateMaterial(
            shader,
            "MAT_LETTER_BurgundyWax",
            "#762637",
            0.55f
        );

        gold = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/_Game/Materials/Architecture/" +
            "MAT_ARCH_AntiqueGold.mat"
        );

        walnut = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/_Game/Materials/Architecture/" +
            "MAT_ARCH_DarkWalnut.mat"
        );

        if (gold == null || walnut == null)
        {
            Debug.LogError(
                "Required architecture materials are missing."
            );

            return false;
        }

        return true;
    }

    private static Material CreateMaterial(
        Shader shader,
        string materialName,
        string hex,
        float smoothness)
    {
        string path =
            MaterialFolder + materialName + ".mat";

        Material material =
            AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            material = new Material(shader);

            material.name = materialName;

            AssetDatabase.CreateAsset(material, path);
        }

        ColorUtility.TryParseHtmlString(
            hex,
            out Color color
        );

        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", smoothness);

        EditorUtility.SetDirty(material);

        return material;
    }

    private static void CreateDisplaySupport(
        Transform parent)
    {
        CreatePart(
            parent,
            "WalnutDisplayBase",
            PrimitiveType.Cube,
            new Vector3(0f, -0.345f, 0f),
            new Vector3(0.76f, 0.03f, 0.44f),
            walnut
        );

        CreatePart(
            parent,
            "GoldDisplayEdge",
            PrimitiveType.Cube,
            new Vector3(0f, -0.32f, -0.13f),
            new Vector3(0.70f, 0.025f, 0.045f),
            gold
        );

        CreatePart(
            parent,
            "RearSupport",
            PrimitiveType.Cube,
            new Vector3(0f, -0.12f, 0.13f),
            new Vector3(0.30f, 0.42f, 0.06f),
            walnut
        );
    }

    private static void CreateEnvelope(
        Transform parent)
    {
        Transform envelopeRoot =
            CreateGroup(parent, "SealedEnvelope");

        envelopeRoot.localPosition =
            new Vector3(0.15f, -0.035f, 0.045f);

        envelopeRoot.localRotation =
            Quaternion.Euler(0f, 0f, -9f);

        CreatePart(
            envelopeRoot,
            "EnvelopeBody",
            PrimitiveType.Cube,
            Vector3.zero,
            new Vector3(0.36f, 0.49f, 0.025f),
            envelope
        );

        CreateLine(
            envelopeRoot,
            "LeftFold",
            new Vector3(-0.17f, 0.22f, -0.015f),
            new Vector3(0f, -0.01f, -0.015f),
            0.005f,
            agedPaper
        );

        CreateLine(
            envelopeRoot,
            "RightFold",
            new Vector3(0.17f, 0.22f, -0.015f),
            new Vector3(0f, -0.01f, -0.015f),
            0.005f,
            agedPaper
        );

        CreateLine(
            envelopeRoot,
            "LowerLeftFold",
            new Vector3(-0.17f, -0.22f, -0.015f),
            new Vector3(0f, -0.01f, -0.015f),
            0.003f,
            agedPaper
        );

        CreateLine(
            envelopeRoot,
            "LowerRightFold",
            new Vector3(0.17f, -0.22f, -0.015f),
            new Vector3(0f, -0.01f, -0.015f),
            0.003f,
            agedPaper
        );

        GameObject seal = CreatePart(
            envelopeRoot,
            "BurgundyWaxSeal",
            PrimitiveType.Cylinder,
            new Vector3(0.12f, -0.01f, -0.024f),
            new Vector3(0.085f, 0.008f, 0.085f),
            wax
        );

        seal.transform.localRotation =
            Quaternion.Euler(90f, 0f, 0f);

        CreateText(
            envelopeRoot,
            "WaxSealMonogram",
            "L",
            new Vector3(0.12f, -0.01f, -0.035f),
            new Vector2(0.06f, 0.06f),
            0.35f,
            new Color32(222, 171, 166, 255),
            TextAlignmentOptions.Center
        );
    }

    private static void CreateLetterPaper(
        Transform parent)
    {
        Transform page =
            CreateGroup(parent, "HandwrittenPage");

        page.localPosition =
            new Vector3(-0.09f, 0f, -0.045f);

        page.localRotation =
            Quaternion.Euler(0f, 0f, 4f);

        CreatePart(
            page,
            "AgedPaperBacking",
            PrimitiveType.Cube,
            Vector3.zero,
            new Vector3(0.43f, 0.62f, 0.012f),
            agedPaper
        );

        CreatePart(
            page,
            "ParchmentSurface",
            PrimitiveType.Cube,
            new Vector3(0f, 0f, -0.006f),
            new Vector3(0.414f, 0.604f, 0.008f),
            paper
        );

        CreateText(
            page,
            "LetterHeading",
            "<i>Tomorrow...</i>",
            new Vector3(-0.015f, 0.235f, -0.013f),
            new Vector2(0.34f, 0.065f),
            0.55f,
            new Color32(89, 64, 45, 255),
            TextAlignmentOptions.Left
        );

        string excerpt =
            "<i>I thought leaving would mean " +
            "losing everything.\n\n" +
            "Perhaps staying was another way " +
            "of losing myself.</i>";

        CreateText(
            page,
            "LetterExcerpt",
            excerpt,
            new Vector3(0f, 0.045f, -0.013f),
            new Vector2(0.34f, 0.28f),
            0.32f,
            new Color32(89, 64, 45, 255),
            TextAlignmentOptions.TopLeft
        );

        CreateLine(
            page,
            "PaperFold",
            new Vector3(-0.195f, -0.11f, -0.011f),
            new Vector3(0.195f, -0.11f, -0.011f),
            0.002f,
            agedPaper
        );

        CreateText(
            page,
            "LuciaSignature",
            "<i>Lucia</i>",
            new Vector3(0.09f, -0.235f, -0.013f),
            new Vector2(0.18f, 0.07f),
            0.65f,
            new Color32(78, 49, 36, 255),
            TextAlignmentOptions.Right
        );
    }

    private static TMP_FontAsset FindLetterFont()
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

            if (font != null &&
                font.name.ToLowerInvariant()
                    .Contains("cormorant"))
            {
                return font;
            }
        }

        return TMP_Settings.defaultFontAsset;
    }

    private static void CreateText(
        Transform parent,
        string objectName,
        string content,
        Vector3 position,
        Vector2 size,
        float maxFontSize,
        Color color,
        TextAlignmentOptions alignment)
    {
        Transform textRoot =
            CreateGroup(parent, objectName);

        textRoot.localPosition = position;

        TextMeshPro text =
            textRoot.gameObject.AddComponent<TextMeshPro>();

        text.font = letterFont;
        text.text = content;
        text.color = color;
        text.alignment = alignment;
        text.richText = true;

        text.enableAutoSizing = true;
        text.fontSizeMin = 0.1f;
        text.fontSizeMax = maxFontSize;

        text.margin = Vector4.zero;

        text.rectTransform.sizeDelta = size;

        text.ForceMeshUpdate();
    }

    private static void CreateLine(
        Transform parent,
        string objectName,
        Vector3 start,
        Vector3 end,
        float thickness,
        Material material)
    {
        Vector3 direction = end - start;

        GameObject line = CreatePart(
            parent,
            objectName,
            PrimitiveType.Cube,
            (start + end) / 2f,
            new Vector3(
                thickness,
                direction.magnitude,
                0.002f
            ),
            material
        );

        line.transform.localRotation =
            Quaternion.FromToRotation(
                Vector3.up,
                direction.normalized
            );
    }

    private static Transform CreateGroup(
        Transform parent,
        string objectName)
    {
        GameObject group =
            new GameObject(objectName);

        Undo.RegisterCreatedObjectUndo(
            group,
            "Create " + objectName
        );

        group.transform.SetParent(parent, false);

        return group.transform;
    }

    private static GameObject CreatePart(
        Transform parent,
        string objectName,
        PrimitiveType type,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        GameObject part =
            GameObject.CreatePrimitive(type);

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

        return part;
    }
}