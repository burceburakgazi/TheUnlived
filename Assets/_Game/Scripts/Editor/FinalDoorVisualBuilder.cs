
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static partial class FinalDoorVisualBuilder
{
    private const string MaterialPath =
        "Assets/_Game/Materials/Architecture/";

    private static Material gold;
    private static Material amethyst;
    private static Material marble;

    [MenuItem("The Unlived/Museum/Build Art Deco Final Door")]
    public static void BuildDoor()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("Exit Play Mode first.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();

        if (scene.name != "Museum")
        {
            Debug.LogError("Open the Museum scene first.");
            return;
        }

        GameObject door =
            GameObject.Find("FinalExhibitionDoor");

        if (door == null)
        {
            Debug.LogError(
                "FinalExhibitionDoor was not found."
            );

            return;
        }

        Transform leftDoor =
            door.transform.Find("Door_Left");

        Transform rightDoor =
            door.transform.Find("Door_Right");

        if (leftDoor == null || rightDoor == null)
        {
            Debug.LogError("Door panels are missing.");
            return;
        }

        if (!LoadMaterials())
        {
            Debug.LogError(
                "Architecture materials are missing."
            );

            return;
        }

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Build Art Deco Final Door"
        );

        BuildPanel(leftDoor, true);
        BuildPanel(rightDoor, false);

        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(scene);

        Selection.activeGameObject = door;

        Debug.Log(
            "ART DECO FINAL DOOR COMPLETED"
        );
    }

    private static bool LoadMaterials()
    {
        gold = LoadMaterial(
            "MAT_ARCH_AntiqueGold"
        );

        amethyst = LoadMaterial(
            "MAT_ARCH_RoyalAmethyst"
        );

        marble = LoadMaterial(
            "MAT_ARCH_BlackMarble"
        );

        return gold != null &&
               amethyst != null &&
               marble != null;
    }

    private static Material LoadMaterial(
        string materialName)
    {
        return AssetDatabase.LoadAssetAtPath<Material>(
            MaterialPath + materialName + ".mat"
        );
    }

    private static void BuildPanel(
        Transform doorPanel,
        bool isLeft)
    {
        Transform oldVisual =
            doorPanel.Find("ArtDecoVisual");

        if (oldVisual != null)
        {
            Undo.DestroyObjectImmediate(
                oldVisual.gameObject
            );
        }

        Renderer doorRenderer =
            doorPanel.GetComponent<Renderer>();

        if (doorRenderer != null)
        {
            Undo.RecordObject(
                doorRenderer,
                "Apply Door Material"
            );

            doorRenderer.sharedMaterial =
                amethyst;
        }

        Transform visual =
            CreateGroup(
                doorPanel,
                "ArtDecoVisual"
            );

        Vector3 panelScale =
            doorPanel.localScale;

        float width =
            Mathf.Abs(panelScale.x);

        float height =
            Mathf.Abs(panelScale.y);

        float depth =
            Mathf.Abs(panelScale.z);

        visual.localScale = new Vector3(
            1f / Mathf.Max(width, 0.001f),
            1f / Mathf.Max(height, 0.001f),
            1f / Mathf.Max(depth, 0.001f)
        );

        float frontZ =
            -depth / 2f - 0.02f;

        CreatePart(
            visual,
            "DarkInsetPanel",
            new Vector3(0f, 0f, frontZ),
            new Vector3(
                width - 0.14f,
                height - 0.14f,
                0.025f
            ),
            amethyst
        );

        CreateBorder(
            visual,
            "OuterBorder",
            width - 0.13f,
            height - 0.13f,
            frontZ - 0.025f,
            0.055f
        );

        CreateBorder(
            visual,
            "InnerBorder",
            width - 0.29f,
            height - 0.29f,
            frontZ - 0.028f,
            0.022f
        );

        CreateVerticalAccents(
            visual,
            width,
            height,
            frontZ - 0.035f
        );

        CreateSunburst(
            visual,
            width,
            frontZ - 0.045f,
            isLeft
        );

        float handleX = isLeft
            ? width / 2f - 0.15f
            : -width / 2f + 0.15f;

        CreatePart(
            visual,
            "GoldHandleBacking",
            new Vector3(
                handleX,
                -0.55f,
                frontZ - 0.04f
            ),
            new Vector3(
                0.12f,
                0.42f,
                0.035f
            ),
            marble
        );

        CreatePart(
            visual,
            "GoldHandle",
            new Vector3(
                handleX,
                -0.55f,
                frontZ - 0.095f
            ),
            new Vector3(
                0.055f,
                0.32f,
                0.07f
            ),
            gold
        );
    }

    private static void CreateBorder(
        Transform parent,
        string prefix,
        float width,
        float height,
        float z,
        float thickness)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            CreatePart(
                parent,
                prefix + "_Horizontal_" + side,
                new Vector3(
                    0f,
                    side * height / 2f,
                    z
                ),
                new Vector3(
                    width,
                    thickness,
                    0.025f
                ),
                gold
            );

            CreatePart(
                parent,
                prefix + "_Vertical_" + side,
                new Vector3(
                    side * width / 2f,
                    0f,
                    z
                ),
                new Vector3(
                    thickness,
                    height,
                    0.025f
                ),
                gold
            );
        }
    }
}
