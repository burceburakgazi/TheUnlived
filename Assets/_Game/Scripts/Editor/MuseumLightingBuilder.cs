
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static class MuseumLightingBuilder
{
    private const string MaterialPath =
        "Assets/_Game/Materials/Architecture/";

    private static Material gold;
    private static Material emerald;
    private static Material glass;
    private static Material marble;

    private static readonly Color WarmGold =
        ParseColor("#FFD39A");

    private static readonly Color SoftIvory =
        ParseColor("#FFF0D8");

    private static readonly Color RealityTeal =
        ParseColor("#56E8D5");

    private static readonly Color CausalityViolet =
        ParseColor("#C16AFF");

    [MenuItem("The Unlived/Museum/Build Cinematic Lighting")]
    public static void BuildLighting()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (Application.isPlaying)
        {
            Debug.LogError("Exit Play Mode first.");
            return;
        }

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
            "Build Cinematic Museum Lighting"
        );

        Transform entranceLights =
            PrepareGroup(entrance, "GE_Lighting");

        Transform hallLights =
            PrepareGroup(hall, "HC_Lighting");

        Transform chapterLights =
            PrepareGroup(chapter, "CH01_Lighting");

        Transform finalLights =
            PrepareGroup(finalRoom, "FE_Lighting");

        ConfigureEnvironmentLighting();

        CreateRoomSconces(
            entranceLights,
            12f,
            0f,
            10f,
            3,
            2.65f
        );

        CreateRoomSconces(
            hallLights,
            8f,
            10f,
            26f,
            5,
            2.5f
        );

        CreateRoomSconces(
            chapterLights,
            24f,
            26f,
            44f,
            5,
            3.1f
        );

        CreateRoomSconces(
            finalLights,
            12f,
            44f,
            54f,
            3,
            2.65f
        );

        CreateCeilingFixture(
            entranceLights,
            "EntranceChandelier",
            new Vector3(0f, 5.5f, 5f)
        );

        for (int i = 0; i < 3; i++)
        {
            CreateCeilingFixture(
                hallLights,
                "HallChandelier_" + (i + 1),
                new Vector3(
                    0f,
                    4.5f,
                    13f + i * 5f
                )
            );
        }

        for (int x = -1; x <= 1; x += 2)
        {
            for (int z = 0; z < 2; z++)
            {
                CreateCeilingFixture(
                    chapterLights,
                    "GalleryChandelier_" + x + "_" + z,
                    new Vector3(
                        x * 5f,
                        6.5f,
                        31f + z * 8f
                    )
                );
            }
        }

        CreateSpotLight(
            entranceLights,
            "LetterSpotlight",
            new Vector3(0f, 4.8f, 5.5f),
            new Vector3(0f, 1.1f, 7f),
            SoftIvory,
            4.5f,
            9f,
            42f,
            true
        );

        CreateSpotLight(
            chapterLights,
            "RealityTerminalSpotlight",
            new Vector3(-4f, 4.8f, 29f),
            new Vector3(-4f, 0.8f, 31f),
            RealityTeal,
            5f,
            10f,
            48f,
            true
        );

        CreateSpotLight(
            chapterLights,
            "CausalityEngineSpotlight",
            new Vector3(4f, 4.8f, 29f),
            new Vector3(4f, 0.8f, 31f),
            CausalityViolet,
            5f,
            10f,
            48f,
            true
        );

        CreateOrbSpotlight(
            chapterLights,
            "Reality_A_Spotlight",
            -7f,
            34f
        );

        CreateOrbSpotlight(
            chapterLights,
            "Reality_B_Spotlight",
            -3f,
            36f
        );

        CreateOrbSpotlight(
            chapterLights,
            "AmberSpotlight",
            3f,
            35f
        );

        CreateOrbSpotlight(
            chapterLights,
            "AmethystSpotlight",
            7f,
            37f
        );

        CreateOrbSpotlight(
            chapterLights,
            "SapphireSpotlight",
            0f,
            40f
        );

        CreateSpotLight(
            finalLights,
            "FinalPaintingSpotlight",
            new Vector3(0f, 5.3f, 49f),
            new Vector3(0f, 2.2f, 53.6f),
            WarmGold,
            6f,
            12f,
            38f,
            true
        );

        CreatePointLight(
            finalLights,
            "FinalRoomFill",
            new Vector3(0f, 3.8f, 47f),
            SoftIvory,
            1.5f,
            9f
        );

        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(scene);

        Selection.activeGameObject = environment;

        Debug.Log(
            "CINEMATIC MUSEUM LIGHTING COMPLETED"
        );
    }

    private static void ConfigureEnvironmentLighting()
    {
        GameObject sun =
            GameObject.Find("Directional Light");

        if (sun != null)
        {
            Light sunLight =
                sun.GetComponent<Light>();

            if (sunLight != null)
            {
                Undo.RecordObject(
                    sunLight,
                    "Adjust Museum Directional Light"
                );

                sunLight.intensity = 0.1f;
                sunLight.color = SoftIvory;
                sunLight.shadows = LightShadows.None;
            }
        }

        RenderSettings.ambientMode =
            AmbientMode.Flat;

        RenderSettings.ambientLight =
            ParseColor("#55505A");

        RenderSettings.ambientIntensity = 0.65f;

        RenderSettings.reflectionIntensity = 0.8f;
    }

    private static bool LoadMaterials()
    {
        gold = LoadMaterial("MAT_ARCH_AntiqueGold");
        emerald = LoadMaterial("MAT_ARCH_DeepEmerald");
        glass = LoadMaterial("MAT_ARCH_WarmLight");
        marble = LoadMaterial("MAT_ARCH_BlackMarble");

        return gold != null &&
               emerald != null &&
               glass != null &&
               marble != null;
    }

    private static Material LoadMaterial(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(
            MaterialPath + name + ".mat"
        );
    }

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
