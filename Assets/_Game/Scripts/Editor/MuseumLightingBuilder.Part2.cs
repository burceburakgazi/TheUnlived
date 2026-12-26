
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static partial class MuseumLightingBuilder
{

    private static void CreateRoomSconces(
        Transform parent,
        float width,
        float startZ,
        float endZ,
        int columnCount,
        float height)
    {
        float wallX = width / 2f - 0.15f;

        float firstZ = startZ + 1f;
        float lastZ = endZ - 1f;

        float segmentLength =
            (lastZ - firstZ) / (columnCount - 1);

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < columnCount - 1; i++)
            {
                float z =
                    firstZ +
                    segmentLength * (i + 0.5f);

                CreateWallSconce(
                    parent,
                    "WallSconce_" + side + "_" + i,
                    new Vector3(
                        side * (wallX - 0.13f),
                        height,
                        z
                    ),
                    side
                );
            }
        }
    }

    private static void CreateWallSconce(
        Transform parent,
        string objectName,
        Vector3 position,
        int side)
    {
        Transform lamp =
            CreateGroup(parent, objectName);

        lamp.localPosition = position;

        CreatePart(
            lamp,
            "EmeraldBacking",
            Vector3.zero,
            new Vector3(0.12f, 0.82f, 0.30f),
            emerald
        );

        CreatePart(
            lamp,
            "EmissiveGlass",
            new Vector3(-side * 0.10f, 0f, 0f),
            new Vector3(0.13f, 0.62f, 0.22f),
            glass
        );

        for (int i = -1; i <= 1; i++)
        {
            CreatePart(
                lamp,
                "BrassVerticalBar_" + i,
                new Vector3(
                    -side * 0.175f,
                    0f,
                    i * 0.075f
                ),
                new Vector3(0.035f, 0.65f, 0.025f),
                gold
            );
        }

        for (int end = -1; end <= 1; end += 2)
        {
            CreatePart(
                lamp,
                "GoldEndCap_" + end,
                new Vector3(
                    -side * 0.04f,
                    end * 0.35f,
                    0f
                ),
                new Vector3(0.24f, 0.10f, 0.34f),
                gold
            );

            CreatePart(
                lamp,
                "SteppedEndCap_" + end,
                new Vector3(
                    -side * 0.025f,
                    end * 0.425f,
                    0f
                ),
                new Vector3(0.19f, 0.05f, 0.27f),
                gold
            );
        }

        CreatePointLight(
            lamp,
            "WarmWallLight",
            new Vector3(-side * 0.42f, 0f, 0f),
            WarmGold,
            2.2f,
            6f
        );
    }

    private static void CreateCeilingFixture(
        Transform parent,
        string objectName,
        Vector3 position)
    {
        Transform fixture =
            CreateGroup(parent, objectName);

        fixture.localPosition = position;

        CreatePart(
            fixture,
            "CeilingMount",
            new Vector3(0f, 0.4f, 0f),
            new Vector3(0.55f, 0.2f, 0.55f),
            marble
        );

        CreatePart(
            fixture,
            "SuspensionRod",
            new Vector3(0f, 0.18f, 0f),
            new Vector3(0.07f, 0.28f, 0.07f),
            gold
        );

        CreatePart(
            fixture,
            "UpperGoldFrame",
            Vector3.zero,
            new Vector3(1.2f, 0.08f, 1.2f),
            gold
        );

        CreatePart(
            fixture,
            "EmissiveGlassBody",
            new Vector3(0f, -0.18f, 0f),
            new Vector3(1.02f, 0.30f, 1.02f),
            glass
        );

        CreatePart(
            fixture,
            "LowerGoldFrame",
            new Vector3(0f, -0.35f, 0f),
            new Vector3(1.12f, 0.07f, 1.12f),
            gold
        );

        CreatePart(
            fixture,
            "LowerGlassStep",
            new Vector3(0f, -0.45f, 0f),
            new Vector3(0.74f, 0.14f, 0.74f),
            glass
        );

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = -1; z <= 1; z += 2)
            {
                CreatePart(
                    fixture,
                    "GoldCorner",
                    new Vector3(
                        x * 0.49f,
                        -0.18f,
                        z * 0.49f
                    ),
                    new Vector3(0.06f, 0.35f, 0.06f),
                    gold
                );
            }
        }

        CreatePointLight(
            fixture,
            "CeilingLight",
            new Vector3(0f, -0.65f, 0f),
            SoftIvory,
            4f,
            12f
        );
    }

    private static void CreateOrbSpotlight(
        Transform parent,
        string objectName,
        float x,
        float z)
    {
        CreateSpotLight(
            parent,
            objectName,
            new Vector3(x, 5.6f, z - 0.6f),
            new Vector3(x, 1.3f, z),
            SoftIvory,
            2.8f,
            7f,
            35f,
            false
        );
    }

    private static void CreatePointLight(
        Transform parent,
        string objectName,
        Vector3 position,
        Color color,
        float intensity,
        float range)
    {
        Transform lightTransform =
            CreateGroup(parent, objectName);

        lightTransform.localPosition = position;

        Light light =
            lightTransform.gameObject.AddComponent<Light>();

        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
        light.lightmapBakeType = LightmapBakeType.Realtime;
    }

    private static void CreateSpotLight(
        Transform parent,
        string objectName,
        Vector3 position,
        Vector3 target,
        Color color,
        float intensity,
        float range,
        float angle,
        bool castShadows)
    {
        Transform lightTransform =
            CreateGroup(parent, objectName);

        lightTransform.localPosition = position;

        lightTransform.localRotation =
            Quaternion.LookRotation(
                (target - position).normalized
            );

        Light light =
            lightTransform.gameObject.AddComponent<Light>();

        light.type = LightType.Spot;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.spotAngle = angle;
        light.innerSpotAngle = angle * 0.65f;

        light.shadows = castShadows
            ? LightShadows.Soft
            : LightShadows.None;

        light.shadowStrength = 0.7f;
        light.lightmapBakeType = LightmapBakeType.Realtime;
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

    private static void CreatePart(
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
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = scale;

        part.GetComponent<Renderer>().sharedMaterial =
            material;

        Collider partCollider =
            part.GetComponent<Collider>();

        if (partCollider != null)
        {
            Object.DestroyImmediate(partCollider);
        }

        part.isStatic = true;
    }

    private static Color ParseColor(string hex)
    {
        if (ColorUtility.TryParseHtmlString(
            hex,
            out Color color))
        {
            return color;
        }

        return Color.white;
    }
}
