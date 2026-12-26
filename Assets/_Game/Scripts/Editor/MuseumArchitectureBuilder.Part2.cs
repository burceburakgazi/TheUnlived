
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static partial class MuseumArchitectureBuilder
{

    private static void CreateWallPanel(
        Transform parent,
        string panelName,
        float x,
        float z,
        float width,
        float height,
        int side)
    {
        Transform panel =
            CreateGroup(parent, panelName);

        panel.localPosition =
            new Vector3(x, 0.7f + height / 2f, z);

        CreatePart(
            panel,
            "EmeraldBacking",
            Vector3.zero,
            new Vector3(0.06f, height, width),
            emerald
        );

        float frontX = -side * 0.04f;

        CreatePanelBorder(
            panel,
            "OuterBorder",
            frontX,
            width - 0.12f,
            height - 0.12f,
            0.045f
        );

        CreatePanelBorder(
            panel,
            "InnerBorder",
            frontX - side * 0.01f,
            width - 0.38f,
            height - 0.38f,
            0.025f
        );

        float diamondSize =
            Mathf.Min(width * 0.28f, 0.55f);

        GameObject diamond = CreatePart(
            panel,
            "DiamondAccent",
            new Vector3(
                frontX - side * 0.025f,
                height / 2f - 0.55f,
                0f
            ),
            new Vector3(
                0.035f,
                diamondSize,
                diamondSize
            ),
            gold
        );

        diamond.transform.localRotation =
            Quaternion.Euler(45f, 0f, 0f);

        GameObject innerDiamond = CreatePart(
            panel,
            "DiamondCenter",
            new Vector3(
                frontX - side * 0.05f,
                height / 2f - 0.55f,
                0f
            ),
            new Vector3(
                0.02f,
                diamondSize * 0.65f,
                diamondSize * 0.65f
            ),
            navy
        );

        innerDiamond.transform.localRotation =
            Quaternion.Euler(45f, 0f, 0f);
    }

    private static void CreatePanelBorder(
        Transform parent,
        string prefix,
        float x,
        float width,
        float height,
        float thickness)
    {
        CreatePart(
            parent,
            prefix + "_Top",
            new Vector3(x, height / 2f, 0f),
            new Vector3(0.025f, thickness, width),
            gold
        );

        CreatePart(
            parent,
            prefix + "_Bottom",
            new Vector3(x, -height / 2f, 0f),
            new Vector3(0.025f, thickness, width),
            gold
        );

        CreatePart(
            parent,
            prefix + "_Left",
            new Vector3(x, 0f, -width / 2f),
            new Vector3(0.025f, height, thickness),
            gold
        );

        CreatePart(
            parent,
            prefix + "_Right",
            new Vector3(x, 0f, width / 2f),
            new Vector3(0.025f, height, thickness),
            gold
        );
    }

    private static void CreateDoorFrame(
        Transform parent,
        string frameName,
        float z)
    {
        Transform frame =
            CreateGroup(parent, frameName);

        frame.localPosition =
            new Vector3(0f, 0f, z);

        for (int side = -1; side <= 1; side += 2)
        {
            string sideName =
                side < 0 ? "Left" : "Right";

            CreatePart(
                frame,
                sideName + "_MarblePillar",
                new Vector3(
                    side * 1.83f,
                    1.75f,
                    0f
                ),
                new Vector3(0.66f, 3.5f, 0.65f),
                marble
            );

            CreatePart(
                frame,
                sideName + "_GoldBorder",
                new Vector3(
                    side * 1.55f,
                    1.75f,
                    0f
                ),
                new Vector3(0.1f, 3.5f, 0.72f),
                gold
            );

            CreatePart(
                frame,
                sideName + "_EmeraldInset",
                new Vector3(
                    side * 1.85f,
                    1.75f,
                    -0.35f
                ),
                new Vector3(0.28f, 3f, 0.07f),
                emerald
            );

            CreatePart(
                frame,
                sideName + "_GoldInlay",
                new Vector3(
                    side * 1.85f,
                    1.75f,
                    -0.40f
                ),
                new Vector3(0.045f, 2.8f, 0.035f),
                gold
            );

            CreatePart(
                frame,
                sideName + "_Base",
                new Vector3(
                    side * 1.88f,
                    0.12f,
                    0f
                ),
                new Vector3(0.76f, 0.24f, 0.76f),
                gold
            );
        }

        CreatePart(
            frame,
            "MainLintel",
            new Vector3(0f, 3.75f, 0f),
            new Vector3(4.4f, 0.5f, 0.65f),
            marble
        );

        CreatePart(
            frame,
            "LowerGoldLintel",
            new Vector3(0f, 3.55f, 0f),
            new Vector3(4.25f, 0.1f, 0.72f),
            gold
        );

        CreatePart(
            frame,
            "UpperStep",
            new Vector3(0f, 4.08f, 0f),
            new Vector3(3.8f, 0.16f, 0.56f),
            emerald
        );

        CreatePart(
            frame,
            "GoldCrown",
            new Vector3(0f, 4.21f, 0f),
            new Vector3(3.3f, 0.10f, 0.60f),
            gold
        );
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
        string partName,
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
            "Create " + partName
        );

        part.name = partName;

        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = scale;

        Renderer partRenderer =
            part.GetComponent<Renderer>();

        partRenderer.sharedMaterial = material;

        Collider partCollider =
            part.GetComponent<Collider>();

        if (partCollider != null)
        {
            Object.DestroyImmediate(partCollider);
        }

        part.isStatic = true;

        return part;
    }
}
