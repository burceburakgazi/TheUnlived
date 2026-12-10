
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class MuseumDecorationBuilder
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

    private static void CreateDiamondFloor(
        Transform parent,
        float centerZ,
        int columns,
        int rows,
        float spacing)
    {
        Transform pattern =
            CreateGroup(parent, "DiamondFloorPattern");

        for (int x = 0; x < columns; x++)
        {
            for (int z = 0; z < rows; z++)
            {
                float positionX =
                    (x - (columns - 1) / 2f) * spacing;

                float positionZ =
                    centerZ +
                    (z - (rows - 1) / 2f) * spacing;

                CreateDiamond(
                    pattern,
                    new Vector3(
                        positionX,
                        0f,
                        positionZ
                    ),
                    spacing * 0.66f
                );
            }
        }
    }

    private static void CreateDiamond(
        Transform parent,
        Vector3 position,
        float size)
    {
        GameObject outer = CreatePart(
            parent,
            "IvoryDiamond",
            position + Vector3.up * 0.008f,
            new Vector3(size, 0.01f, size),
            ivoryMarble
        );

        outer.transform.localRotation =
            Quaternion.Euler(0f, 45f, 0f);

        GameObject inner = CreatePart(
            parent,
            "BlackDiamond",
            position + Vector3.up * 0.018f,
            new Vector3(
                size * 0.79f,
                0.01f,
                size * 0.79f
            ),
            blackMarble
        );

        inner.transform.localRotation =
            Quaternion.Euler(0f, 45f, 0f);

        GameObject accent = CreatePart(
            parent,
            "GoldDiamond",
            position + Vector3.up * 0.028f,
            new Vector3(
                size * 0.24f,
                0.01f,
                size * 0.24f
            ),
            gold
        );

        accent.transform.localRotation =
            Quaternion.Euler(0f, 45f, 0f);
    }

    private static void CreateHallRunner(Transform parent)
    {
        Transform runner =
            CreateGroup(parent, "HallFloorRunner");

        CreatePart(
            runner,
            "CentralRunner",
            new Vector3(0f, 0.007f, 18f),
            new Vector3(2.4f, 0.012f, 15f),
            emerald
        );

        for (int side = -1; side <= 1; side += 2)
        {
            CreatePart(
                runner,
                "RunnerGoldBorder",
                new Vector3(
                    side * 1.25f,
                    0.018f,
                    18f
                ),
                new Vector3(0.07f, 0.012f, 15f),
                gold
            );

            CreatePart(
                runner,
                "RunnerIvoryBorder",
                new Vector3(
                    side * 1.43f,
                    0.012f,
                    18f
                ),
                new Vector3(0.15f, 0.012f, 15f),
                ivoryMarble
            );
        }

        for (int i = 0; i < 7; i++)
        {
            CreateDiamond(
                runner,
                new Vector3(
                    0f,
                    0.018f,
                    12f + i * 2f
                ),
                0.85f
            );
        }
    }

    private static void CreateMedallion(
        Transform parent,
        Vector3 position,
        float radius)
    {
        Transform medallion =
            CreateGroup(parent, "FloorMedallion");

        medallion.localPosition = position;

        CreateCylinder(
            medallion,
            "OuterGoldDisc",
            new Vector3(0f, 0.042f, 0f),
            new Vector3(
                radius * 2f,
                0.008f,
                radius * 2f
            ),
            gold
        );

        CreateCylinder(
            medallion,
            "BlackMarbleDisc",
            new Vector3(0f, 0.052f, 0f),
            new Vector3(
                radius * 1.88f,
                0.006f,
                radius * 1.88f
            ),
            blackMarble
        );

        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30f;

            Vector3 direction =
                Quaternion.Euler(0f, angle, 0f) *
                Vector3.forward;

            GameObject ray = CreatePart(
                medallion,
                "SunburstRay_" + i,
                direction * (radius * 0.55f) +
                Vector3.up * 0.07f,
                new Vector3(
                    0.055f,
                    0.012f,
                    radius * 0.68f
                ),
                gold
            );

            ray.transform.localRotation =
                Quaternion.Euler(0f, angle, 0f);
        }

        CreateCylinder(
            medallion,
            "GoldCenter",
            new Vector3(0f, 0.074f, 0f),
            new Vector3(
                radius * 0.46f,
                0.008f,
                radius * 0.46f
            ),
            gold
        );

        CreateCylinder(
            medallion,
            "EmeraldCenter",
            new Vector3(0f, 0.087f, 0f),
            new Vector3(
                radius * 0.36f,
                0.008f,
                radius * 0.36f
            ),
            emerald
        );
    }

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
