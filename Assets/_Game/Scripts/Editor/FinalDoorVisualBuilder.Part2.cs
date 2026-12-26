
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static partial class FinalDoorVisualBuilder
{

    private static void CreateVerticalAccents(
        Transform parent,
        float width,
        float height,
        float z)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 3; i++)
            {
                float x =
                    side *
                    (width / 2f - 0.22f - i * 0.07f);

                float length =
                    0.45f + i * 0.12f;

                for (int end = -1; end <= 1; end += 2)
                {
                    float y =
                        end *
                        (height / 2f - 0.27f -
                         length / 2f);

                    CreatePart(
                        parent,
                        "SteppedGoldAccent",
                        new Vector3(x, y, z),
                        new Vector3(
                            0.025f,
                            length,
                            0.025f
                        ),
                        gold
                    );
                }
            }
        }
    }

    private static void CreateSunburst(
        Transform parent,
        float width,
        float z,
        bool isLeft)
    {
        float centerX = isLeft
            ? width / 2f
            : -width / 2f;

        Vector3 center =
            new Vector3(centerX, 0.25f, z);

        float radius = 0.85f;

        float startAngle =
            isLeft ? 90f : -90f;

        CreateArc(
            parent,
            "OuterSunburstRing",
            center,
            radius,
            startAngle,
            180f,
            28,
            0.045f
        );

        CreateArc(
            parent,
            "InnerSunburstRing",
            center + Vector3.back * 0.005f,
            radius - 0.10f,
            startAngle,
            180f,
            28,
            0.022f
        );

        CreateArc(
            parent,
            "CentralSunRing",
            center + Vector3.back * 0.01f,
            0.22f,
            startAngle,
            180f,
            20,
            0.05f
        );

        for (int i = 1; i < 12; i++)
        {
            float angle =
                startAngle + i * 15f;

            float radians =
                angle * Mathf.Deg2Rad;

            Vector3 direction =
                new Vector3(
                    Mathf.Cos(radians),
                    Mathf.Sin(radians),
                    0f
                );

            float innerRadius = 0.28f;

            float outerRadius =
                i % 2 == 0
                ? 0.69f
                : 0.58f;

            Vector3 start =
                center +
                direction * innerRadius;

            Vector3 end =
                center +
                direction * outerRadius;

            CreateLine(
                parent,
                "SunburstRay_" + i,
                start,
                end,
                i % 2 == 0 ? 0.045f : 0.025f
            );
        }
    }

    private static void CreateArc(
        Transform parent,
        string objectName,
        Vector3 center,
        float radius,
        float startAngle,
        float sweepAngle,
        int segments,
        float thickness)
    {
        Transform arc =
            CreateGroup(parent, objectName);

        for (int i = 0; i < segments; i++)
        {
            float angleA =
                startAngle +
                sweepAngle * i / segments;

            float angleB =
                startAngle +
                sweepAngle * (i + 1) / segments;

            Vector3 pointA =
                CirclePoint(center, radius, angleA);

            Vector3 pointB =
                CirclePoint(center, radius, angleB);

            CreateLine(
                arc,
                "ArcSegment_" + i,
                pointA,
                pointB,
                thickness
            );
        }
    }

    private static Vector3 CirclePoint(
        Vector3 center,
        float radius,
        float angle)
    {
        float radians =
            angle * Mathf.Deg2Rad;

        return center + new Vector3(
            Mathf.Cos(radians) * radius,
            Mathf.Sin(radians) * radius,
            0f
        );
    }

    private static void CreateLine(
        Transform parent,
        string objectName,
        Vector3 start,
        Vector3 end,
        float thickness)
    {
        Vector3 direction = end - start;

        GameObject line = CreatePart(
            parent,
            objectName,
            (start + end) / 2f,
            new Vector3(
                thickness,
                direction.magnitude + 0.002f,
                0.03f
            ),
            gold
        );

        line.transform.localRotation =
            Quaternion.FromToRotation(
                Vector3.up,
                direction.normalized
            );
    }

    private static Transform CreateGroup(
        Transform parent,
        string objectName)
    {
        GameObject group =
            new GameObject(objectName);

        Undo.RegisterCreatedObjectUndo(
            group,
            "Create " + objectName
        );

        group.transform.SetParent(
            parent,
            false
        );

        return group.transform;
    }

    private static GameObject CreatePart(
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

        part.transform.SetParent(
            parent,
            false
        );

        part.transform.localPosition =
            position;

        part.transform.localRotation =
            Quaternion.identity;

        part.transform.localScale =
            scale;

        part.GetComponent<Renderer>()
            .sharedMaterial = material;

        Collider collider =
            part.GetComponent<Collider>();

        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        part.isStatic = false;

        return part;
    }
}
