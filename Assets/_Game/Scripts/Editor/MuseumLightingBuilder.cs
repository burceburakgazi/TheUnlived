
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

public static partial class MuseumLightingBuilder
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
}
