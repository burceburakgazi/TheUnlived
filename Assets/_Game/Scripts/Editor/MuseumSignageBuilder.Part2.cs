
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public static partial class MuseumSignageBuilder
{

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
