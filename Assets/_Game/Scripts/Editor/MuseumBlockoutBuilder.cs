
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class MuseumBlockoutBuilder
{
    private const float WallThickness = 0.30f;
    private const float DoorWidth = 3f;
    private const float DoorHeight = 3.5f;
    private const float CeilingThickness = 0.30f;

    [MenuItem("The Unlived/Museum/Build Walls and Ceilings")]
    public static void BuildMuseum()
    {
        Scene activeScene = SceneManager.GetActiveScene();

        if (activeScene.name != "Museum")
        {
            Debug.LogError(
                "Open the Museum scene before running the builder."
            );

            return;
        }

        GameObject environment =
            GameObject.Find("MuseumEnvironment");

        if (environment == null)
        {
            Debug.LogError(
                "MuseumEnvironment was not found."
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
            Debug.LogError(
                "One or more museum room roots are missing."
            );

            return;
        }

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Build Museum Blockout"
        );

        Transform entranceWalls =
            PrepareGroup(entrance, "GE_Walls");

        Transform hallWalls =
            PrepareGroup(hall, "HC_Walls");

        Transform chapterWalls =
            PrepareGroup(chapter, "CH01_Walls");

        Transform finalWalls =
            PrepareGroup(finalRoom, "FE_Walls");

        CreateSideWalls(
            entranceWalls, "GE", 12f, 10f, 5f, 6f
        );

        CreateSideWalls(
            hallWalls, "HC", 8f, 16f, 18f, 5f
        );

        CreateSideWalls(
            chapterWalls, "CH01", 24f, 18f, 35f, 7f
        );

        CreateSideWalls(
            finalWalls, "FE", 12f, 10f, 49f, 6f
        );

        CreateSolidWall(
            entranceWalls,
            "GE_BackWall",
            12f,
            6f,
            0f
        );

        CreateDoorwayWall(
            entranceWalls,
            "GE_HallEntrance",
            12f,
            6f,
            10f
        );

        CreateDoorwayWall(
            chapterWalls,
            "CH01_Entrance",
            24f,
            7f,
            26f
        );

        CreateDoorwayWall(
            chapterWalls,
            "CH01_FinalDoorway",
            24f,
            7f,
            44f
        );

        CreateSolidWall(
            finalWalls,
            "FE_EndWall",
            12f,
            6f,
            54f
        );

        CreateCeiling(
            entrance, "GE", 12f, 10f, 5f, 6f
        );

        CreateCeiling(
            hall, "HC", 8f, 16f, 18f, 5f
        );

        CreateCeiling(
            chapter, "CH01", 24f, 18f, 35f, 7f
        );

        CreateCeiling(
            finalRoom, "FE", 12f, 10f, 49f, 6f
        );

        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(activeScene);

        Debug.Log(
            "MUSEUM BLOCKOUT COMPLETED"
        );

        Selection.activeGameObject = environment;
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

        GameObject group = new GameObject(groupName);

        Undo.RegisterCreatedObjectUndo(
            group,
            "Create " + groupName
        );

        group.transform.SetParent(parent, false);

        return group.transform;
    }

    private static void CreateSideWalls(
        Transform parent,
        string prefix,
        float width,
        float length,
        float centerZ,
        float height)
    {
        float sideX = width * 0.5f;

        CreateCube(
            parent,
            prefix + "_Wall_Left",
            new Vector3(-sideX, height / 2f, centerZ),
            new Vector3(
                WallThickness,
                height,
                length
            )
        );

        CreateCube(
            parent,
            prefix + "_Wall_Right",
            new Vector3(sideX, height / 2f, centerZ),
            new Vector3(
                WallThickness,
                height,
                length
            )
        );
    }

    private static void CreateSolidWall(
        Transform parent,
        string wallName,
        float width,
        float height,
        float positionZ)
    {
        CreateCube(
            parent,
            wallName,
            new Vector3(
                0f,
                height / 2f,
                positionZ
            ),
            new Vector3(
                width + WallThickness,
                height,
                WallThickness
            )
        );
    }

    private static void CreateDoorwayWall(
        Transform parent,
        string prefix,
        float width,
        float height,
        float positionZ)
    {
        float sideWidth =
            (width - DoorWidth) / 2f;

        float sideCenter =
            (DoorWidth + sideWidth) / 2f;

        float headerHeight =
            height - DoorHeight;

        CreateCube(
            parent,
            prefix + "_Left",
            new Vector3(
                -sideCenter,
                height / 2f,
                positionZ
            ),
            new Vector3(
                sideWidth,
                height,
                WallThickness
            )
        );

        CreateCube(
            parent,
            prefix + "_Right",
            new Vector3(
                sideCenter,
                height / 2f,
                positionZ
            ),
            new Vector3(
                sideWidth,
                height,
                WallThickness
            )
        );

        CreateCube(
            parent,
            prefix + "_Header",
            new Vector3(
                0f,
                DoorHeight + headerHeight / 2f,
                positionZ
            ),
            new Vector3(
                DoorWidth,
                headerHeight,
                WallThickness
            )
        );
    }

    private static void CreateCeiling(
        Transform parent,
        string prefix,
        float width,
        float length,
        float centerZ,
        float height)
    {
        string objectName = prefix + "_Ceiling";

        Transform existing = parent.Find(objectName);

        if (existing != null)
        {
            Undo.DestroyObjectImmediate(
                existing.gameObject
            );
        }

        CreateCube(
            parent,
            objectName,
            new Vector3(
                0f,
                height + CeilingThickness / 2f,
                centerZ
            ),
            new Vector3(
                width,
                CeilingThickness,
                length
            )
        );
    }

    private static GameObject CreateCube(
        Transform parent,
        string objectName,
        Vector3 position,
        Vector3 scale)
    {
        GameObject cube =
            GameObject.CreatePrimitive(
                PrimitiveType.Cube
            );

        Undo.RegisterCreatedObjectUndo(
            cube,
            "Create " + objectName
        );

        cube.name = objectName;

        cube.transform.SetParent(parent, false);

        cube.transform.localPosition = position;

        cube.transform.localRotation =
            Quaternion.identity;

        cube.transform.localScale = scale;

        cube.isStatic = true;

        return cube;
    }
}
