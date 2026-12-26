
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static partial class MuseumDecorationBuilder
{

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
}
