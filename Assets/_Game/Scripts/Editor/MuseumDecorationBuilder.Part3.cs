
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static partial class MuseumDecorationBuilder
{

    private static void CreateOrbPedestal(
        Transform parent,
        string pedestalName,
        Vector3 position,
        Material bodyMaterial)
    {
        Transform pedestal =
            CreateGroup(parent, pedestalName);

        pedestal.localPosition = position;

        CreatePart(
            pedestal,
            "MarbleBase",
            new Vector3(0f, 0.08f, 0f),
            new Vector3(0.90f, 0.16f, 0.90f),
            blackMarble
        );

        CreatePart(
            pedestal,
            "GoldBase",
            new Vector3(0f, 0.195f, 0f),
            new Vector3(0.80f, 0.07f, 0.80f),
            gold
        );

        CreatePart(
            pedestal,
            "PedestalBody",
            new Vector3(0f, 0.55f, 0f),
            new Vector3(0.65f, 0.64f, 0.65f),
            bodyMaterial
        );

        for (int sideX = -1; sideX <= 1; sideX += 2)
        {
            for (int sideZ = -1; sideZ <= 1; sideZ += 2)
            {
                CreatePart(
                    pedestal,
                    "GoldCorner",
                    new Vector3(
                        sideX * 0.31f,
                        0.55f,
                        sideZ * 0.31f
                    ),
                    new Vector3(0.035f, 0.62f, 0.035f),
                    gold
                );
            }
        }

        CreatePart(
            pedestal,
            "UpperGoldTrim",
            new Vector3(0f, 0.90f, 0f),
            new Vector3(0.76f, 0.06f, 0.76f),
            gold
        );

        CreatePart(
            pedestal,
            "DisplaySurface",
            new Vector3(0f, 0.98f, 0f),
            new Vector3(0.84f, 0.10f, 0.84f),
            blackMarble,
            true
        );

        BoxCollider bodyCollider =
            pedestal.gameObject.AddComponent<BoxCollider>();

        bodyCollider.center =
            new Vector3(0f, 0.49f, 0f);

        bodyCollider.size =
            new Vector3(0.65f, 0.98f, 0.65f);
    }

    private static void CreateMemoryStand(
        Transform parent)
    {
        Transform stand =
            CreateGroup(parent, "LuciaLetterStand");

        stand.localPosition =
            new Vector3(0f, 0f, 7f);

        CreatePart(
            stand,
            "MarbleBase",
            new Vector3(0f, 0.08f, 0f),
            new Vector3(0.95f, 0.16f, 0.70f),
            blackMarble
        );

        CreatePart(
            stand,
            "GoldBaseTrim",
            new Vector3(0f, 0.20f, 0f),
            new Vector3(0.78f, 0.08f, 0.58f),
            gold
        );

        CreatePart(
            stand,
            "StandBody",
            new Vector3(0f, 0.50f, 0f),
            new Vector3(0.62f, 0.52f, 0.45f),
            emerald,
            true
        );

        CreatePart(
            stand,
            "GoldTopTrim",
            new Vector3(0f, 0.79f, 0f),
            new Vector3(0.88f, 0.06f, 0.65f),
            gold
        );

        CreatePart(
            stand,
            "DisplaySurface",
            new Vector3(0f, 0.85f, 0f),
            new Vector3(0.95f, 0.08f, 0.72f),
            blackMarble,
            true
        );
    }

    private static void MoveOrbToPedestal(
        string orbName,
        Vector3 pedestalPosition)
    {
        GameObject orb = GameObject.Find(orbName);

        if (orb == null)
        {
            Debug.LogWarning("Orb not found: " + orbName);
            return;
        }

        Undo.RecordObject(
            orb.transform,
            "Place " + orbName
        );

        float bottomOffset = 0.25f;

        Collider orbCollider =
            orb.GetComponent<Collider>();

        if (orbCollider != null)
        {
            bottomOffset =
                orb.transform.position.y -
                orbCollider.bounds.min.y;
        }

        orb.transform.position =
            new Vector3(
                pedestalPosition.x,
                1.03f + bottomOffset + 0.015f,
                pedestalPosition.z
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
        Material material,
        bool keepCollider = false)
    {
        return CreatePrimitive(
            parent,
            partName,
            PrimitiveType.Cube,
            position,
            scale,
            material,
            keepCollider
        );
    }

    private static GameObject CreateCylinder(
        Transform parent,
        string partName,
        Vector3 position,
        Vector3 scale,
        Material material)
    {
        return CreatePrimitive(
            parent,
            partName,
            PrimitiveType.Cylinder,
            position,
            scale,
            material,
            false
        );
    }

    private static GameObject CreatePrimitive(
        Transform parent,
        string partName,
        PrimitiveType primitiveType,
        Vector3 position,
        Vector3 scale,
        Material material,
        bool keepCollider)
    {
        GameObject part =
            GameObject.CreatePrimitive(primitiveType);

        Undo.RegisterCreatedObjectUndo(
            part,
            "Create " + partName
        );

        part.name = partName;

        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = scale;

        part.GetComponent<Renderer>().sharedMaterial =
            material;

        if (!keepCollider)
        {
            Collider partCollider =
                part.GetComponent<Collider>();

            if (partCollider != null)
            {
                Object.DestroyImmediate(partCollider);
            }
        }

        part.isStatic = true;

        return part;
    }
}
