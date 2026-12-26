
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public static partial class LuciaLetterBuilder
{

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
