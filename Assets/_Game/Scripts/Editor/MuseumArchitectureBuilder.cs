
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static partial class MuseumArchitectureBuilder
{
    private const string MaterialPath =
        "Assets/_Game/Materials/Architecture/";

    private static Material gold;
    private static Material emerald;
    private static Material marble;
    private static Material navy;

    [MenuItem("The Unlived/Museum/Build Art Deco Architecture")]
    public static void BuildArchitecture()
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
                "Generate architecture materials first."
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
            "Build Art Deco Architecture"
        );

        Transform entranceDecor =
            PrepareGroup(entrance, "GE_Architecture");

        Transform hallDecor =
            PrepareGroup(hall, "HC_Architecture");

        Transform chapterDecor =
            PrepareGroup(chapter, "CH01_Architecture");

        Transform finalDecor =
            PrepareGroup(finalRoom, "FE_Architecture");

        BuildRoomDecor(
            entranceDecor,
            12f,
            0f,
            10f,
            6f,
            3
        );

        BuildRoomDecor(
            hallDecor,
            8f,
            10f,
            26f,
            5f,
            5
        );

        BuildRoomDecor(
            chapterDecor,
            24f,
            26f,
            44f,
            7f,
            5
        );

        BuildRoomDecor(
            finalDecor,
            12f,
            44f,
            54f,
            6f,
            3
        );

        CreateDoorFrame(
            entranceDecor,
            "EntrancePortal",
            10f
        );

        CreateDoorFrame(
            chapterDecor,
            "ChapterPortal",
            26f
        );

        CreateDoorFrame(
            chapterDecor,
            "FinalExhibitionPortal",
            44f
        );

        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(scene);

        Selection.activeGameObject = environment;

        Debug.Log("ART DECO ARCHITECTURE COMPLETED");
    }

    private static bool LoadMaterials()
    {
        gold = LoadMaterial("MAT_ARCH_AntiqueGold");
        emerald = LoadMaterial("MAT_ARCH_DeepEmerald");
        marble = LoadMaterial("MAT_ARCH_BlackMarble");
        navy = LoadMaterial("MAT_ARCH_MidnightNavy");

        return gold != null &&
               emerald != null &&
               marble != null &&
               navy != null;
    }

    private static Material LoadMaterial(string materialName)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(
            MaterialPath + materialName + ".mat"
        );
    }

    private static void BuildRoomDecor(
        Transform parent,
        float width,
        float startZ,
        float endZ,
        float height,
        int columnCount)
    {
        float wallX = width / 2f - 0.15f;

        Transform columns =
            CreateGroup(parent, "Columns");

        Transform panels =
            CreateGroup(parent, "WallPanels");

        Transform trims =
            CreateGroup(parent, "HorizontalTrims");

        for (int side = -1; side <= 1; side += 2)
        {
            string sideName =
                side < 0 ? "Left" : "Right";

            float columnX = side * (wallX - 0.28f);

            float panelX = side * (wallX - 0.05f);

            float firstZ = startZ + 1f;

            float lastZ = endZ - 1f;

            for (int i = 0; i < columnCount; i++)
            {
                float progress =
                    i / (float)(columnCount - 1);

                float z = Mathf.Lerp(
                    firstZ,
                    lastZ,
                    progress
                );

                CreateColumn(
                    columns,
                    "Column_" + sideName + "_" + (i + 1),
                    new Vector3(columnX, 0f, z),
                    height,
                    side
                );
            }

            for (int i = 0; i < columnCount - 1; i++)
            {
                float segmentLength =
                    (lastZ - firstZ) /
                    (columnCount - 1);

                float z =
                    firstZ +
                    segmentLength * (i + 0.5f);

                float panelWidth =
                    segmentLength - 0.85f;

                CreateWallPanel(
                    panels,
                    "Panel_" + sideName + "_" + (i + 1),
                    panelX,
                    z,
                    panelWidth,
                    height - 1.4f,
                    side
                );
            }

            float length = endZ - startZ;
            float centerZ = (startZ + endZ) / 2f;

            CreatePart(
                trims,
                "BaseTrim_" + sideName,
                new Vector3(
                    side * (wallX - 0.06f),
                    0.15f,
                    centerZ
                ),
                new Vector3(0.12f, 0.3f, length),
                marble
            );

            CreatePart(
                trims,
                "GoldBaseLine_" + sideName,
                new Vector3(
                    side * (wallX - 0.13f),
                    0.32f,
                    centerZ
                ),
                new Vector3(0.04f, 0.04f, length),
                gold
            );

            CreatePart(
                trims,
                "UpperCornice_" + sideName,
                new Vector3(
                    side * (wallX - 0.12f),
                    height - 0.15f,
                    centerZ
                ),
                new Vector3(0.24f, 0.3f, length),
                marble
            );

            CreatePart(
                trims,
                "GoldCorniceLine_" + sideName,
                new Vector3(
                    side * (wallX - 0.25f),
                    height - 0.32f,
                    centerZ
                ),
                new Vector3(0.04f, 0.07f, length),
                gold
            );
        }
    }

    private static void CreateColumn(
        Transform parent,
        string columnName,
        Vector3 position,
        float height,
        int side)
    {
        Transform column =
            CreateGroup(parent, columnName);

        column.localPosition = position;

        CreatePart(
            column,
            "MarblePlinth",
            new Vector3(0f, 0.12f, 0f),
            new Vector3(0.68f, 0.24f, 0.9f),
            marble
        );

        CreatePart(
            column,
            "GoldBase",
            new Vector3(0f, 0.29f, 0f),
            new Vector3(0.62f, 0.10f, 0.82f),
            gold
        );

        CreatePart(
            column,
            "LowerStep",
            new Vector3(0f, 0.41f, 0f),
            new Vector3(0.54f, 0.14f, 0.74f),
            emerald
        );

        float shaftHeight = height - 1.05f;

        CreatePart(
            column,
            "EmeraldShaft",
            new Vector3(
                0f,
                0.48f + shaftHeight / 2f,
                0f
            ),
            new Vector3(0.48f, shaftHeight, 0.62f),
            emerald
        );

        for (int i = -2; i <= 2; i++)
        {
            CreatePart(
                column,
                "BrassInlay_" + (i + 3),
                new Vector3(
                    -side * 0.25f,
                    0.48f + shaftHeight / 2f,
                    i * 0.115f
                ),
                new Vector3(
                    0.035f,
                    shaftHeight - 0.25f,
                    0.025f
                ),
                gold
            );
        }

        CreatePart(
            column,
            "UpperGoldCollar",
            new Vector3(0f, height - 0.51f, 0f),
            new Vector3(0.56f, 0.12f, 0.72f),
            gold
        );

        CreatePart(
            column,
            "UpperEmeraldStep",
            new Vector3(0f, height - 0.37f, 0f),
            new Vector3(0.62f, 0.16f, 0.82f),
            emerald
        );

        CreatePart(
            column,
            "GoldCapital",
            new Vector3(0f, height - 0.24f, 0f),
            new Vector3(0.7f, 0.10f, 0.92f),
            gold
        );

        CreatePart(
            column,
            "MarbleCapital",
            new Vector3(0f, height - 0.095f, 0f),
            new Vector3(0.8f, 0.19f, 1f),
            marble
        );
    }
}
