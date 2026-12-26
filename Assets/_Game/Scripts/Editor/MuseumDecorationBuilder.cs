
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static partial class MuseumDecorationBuilder
{
    private const string MaterialPath =
        "Assets/_Game/Materials/Architecture/";

    private static Material gold;
    private static Material blackMarble;
    private static Material ivoryMarble;
    private static Material emerald;
    private static Material amethyst;

    [MenuItem("The Unlived/Museum/Build Floors and Pedestals")]
    public static void BuildDecorations()
    {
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
            "Build Museum Decorations"
        );

        Transform entranceDecor =
            PrepareGroup(entrance, "GE_Decorations");

        Transform hallDecor =
            PrepareGroup(hall, "HC_Decorations");

        Transform chapterDecor =
            PrepareGroup(chapter, "CH01_Decorations");

        Transform finalDecor =
            PrepareGroup(finalRoom, "FE_Decorations");

        CreateFloorBorder(
            entranceDecor, 12f, 10f, 5f
        );

        CreateFloorBorder(
            hallDecor, 8f, 16f, 18f
        );

        CreateFloorBorder(
            chapterDecor, 24f, 18f, 35f
        );

        CreateFloorBorder(
            finalDecor, 12f, 10f, 49f
        );

        CreateDiamondFloor(
            entranceDecor, 5f, 3, 3, 2f
        );

        CreateHallRunner(hallDecor);

        CreateDiamondFloor(
            chapterDecor, 35f, 7, 5, 2.6f
        );

        CreateMedallion(
            entranceDecor,
            new Vector3(0f, 0f, 5f),
            1.6f
        );

        CreateMedallion(
            finalDecor,
            new Vector3(0f, 0f, 49f),
            2f
        );

        CreateOrbPedestal(
            chapterDecor,
            "Pedestal_Reality_A",
            new Vector3(-7f, 0f, 34f),
            emerald
        );

        CreateOrbPedestal(
            chapterDecor,
            "Pedestal_Reality_B",
            new Vector3(-3f, 0f, 36f),
            emerald
        );

        CreateOrbPedestal(
            chapterDecor,
            "Pedestal_Amber",
            new Vector3(3f, 0f, 35f),
            amethyst
        );

        CreateOrbPedestal(
            chapterDecor,
            "Pedestal_Amethyst",
            new Vector3(7f, 0f, 37f),
            amethyst
        );

        CreateOrbPedestal(
            chapterDecor,
            "Pedestal_Sapphire",
            new Vector3(0f, 0f, 40f),
            amethyst
        );

        CreateMemoryStand(entranceDecor);

        MoveOrbToPedestal(
            "RealityOrb_A",
            new Vector3(-7f, 0f, 34f)
        );

        MoveOrbToPedestal(
            "RealityOrb_B",
            new Vector3(-3f, 0f, 36f)
        );

        MoveOrbToPedestal(
            "DecisionOrb_Amber",
            new Vector3(3f, 0f, 35f)
        );

        MoveOrbToPedestal(
            "DecisionOrb_Amethyst",
            new Vector3(7f, 0f, 37f)
        );

        MoveOrbToPedestal(
            "DecisionOrb_Sapphire",
            new Vector3(0f, 0f, 40f)
        );

        GameObject letter =
            GameObject.Find("Lucia_UnsentLetter");

        if (letter != null)
        {
            Undo.RecordObject(
                letter.transform,
                "Place Lucia Letter"
            );

            letter.transform.position =
                new Vector3(0f, 1.25f, 7f);
        }

        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log(
            "MUSEUM FLOORS AND PEDESTALS COMPLETED"
        );
    }

    private static bool LoadMaterials()
    {
        gold = LoadMaterial("MAT_ARCH_AntiqueGold");
        blackMarble = LoadMaterial("MAT_ARCH_BlackMarble");
        ivoryMarble = LoadMaterial("MAT_ARCH_IvoryMarble");
        emerald = LoadMaterial("MAT_ARCH_DeepEmerald");
        amethyst = LoadMaterial("MAT_ARCH_RoyalAmethyst");

        return gold != null &&
               blackMarble != null &&
               ivoryMarble != null &&
               emerald != null &&
               amethyst != null;
    }

    private static Material LoadMaterial(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(
            MaterialPath + name + ".mat"
        );
    }

    private static void CreateFloorBorder(
        Transform parent,
        float width,
        float length,
        float centerZ)
    {
        Transform border =
            CreateGroup(parent, "FloorBorders");

        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * (width / 2f - 0.7f);

            CreatePart(
                border,
                "IvorySideBorder",
                new Vector3(x, 0.006f, centerZ),
                new Vector3(0.38f, 0.012f, length - 1.4f),
                ivoryMarble
            );

            CreatePart(
                border,
                "GoldOuterBorder",
                new Vector3(
                    x + side * 0.22f,
                    0.014f,
                    centerZ
                ),
                new Vector3(0.045f, 0.012f, length - 0.96f),
                gold
            );

            CreatePart(
                border,
                "GoldInnerBorder",
                new Vector3(
                    x - side * 0.22f,
                    0.014f,
                    centerZ
                ),
                new Vector3(0.045f, 0.012f, length - 1.84f),
                gold
            );

            float z =
                centerZ + side * (length / 2f - 0.7f);

            CreatePart(
                border,
                "IvoryEndBorder",
                new Vector3(0f, 0.006f, z),
                new Vector3(width - 1.4f, 0.012f, 0.38f),
                ivoryMarble
            );

            CreatePart(
                border,
                "GoldEndBorder",
                new Vector3(
                    0f,
                    0.014f,
                    z + side * 0.22f
                ),
                new Vector3(width - 0.96f, 0.012f, 0.045f),
                gold
            );
        }
    }
}
