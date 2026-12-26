
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public static partial class LuciaLetterBuilder
{
    private const string MaterialFolder =
        "Assets/_Game/Materials/Artifacts/";

    private static Material paper;
    private static Material agedPaper;
    private static Material envelope;
    private static Material wax;
    private static Material gold;
    private static Material walnut;

    private static TMP_FontAsset letterFont;

    [MenuItem("The Unlived/Museum/Build Lucia Letter")]
    public static void BuildLetter()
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

        GameObject artifact =
            GameObject.Find("Lucia_UnsentLetter");

        if (artifact == null)
        {
            Debug.LogError("Lucia_UnsentLetter was not found.");
            return;
        }

        if (artifact.GetComponent<MemoryArtifact>() == null)
        {
            Debug.LogError("MemoryArtifact component is missing.");
            return;
        }

        if (!PrepareMaterials())
        {
            return;
        }

        letterFont = FindLetterFont();

        if (letterFont == null)
        {
            Debug.LogError("No suitable TMP font was found.");
            return;
        }

        Undo.IncrementCurrentGroup();

        int undoGroup = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName("Build Lucia Letter");

        Transform oldVisual =
            artifact.transform.Find("LetterVisual");

        if (oldVisual != null)
        {
            Undo.DestroyObjectImmediate(oldVisual.gameObject);
        }

        Undo.RecordObject(
            artifact.transform,
            "Adjust Letter Transform"
        );

        artifact.transform.position =
            new Vector3(0f, 1.25f, 7f);

        artifact.transform.rotation =
            Quaternion.identity;

        artifact.transform.localScale =
            Vector3.one;

        MeshRenderer oldRenderer =
            artifact.GetComponent<MeshRenderer>();

        if (oldRenderer != null)
        {
            Undo.RecordObject(
                oldRenderer,
                "Hide Prototype Mesh"
            );

            oldRenderer.enabled = false;
        }

        BoxCollider interactionCollider =
            artifact.GetComponent<BoxCollider>();

        if (interactionCollider == null)
        {
            interactionCollider =
                Undo.AddComponent<BoxCollider>(artifact);
        }

        Undo.RecordObject(
            interactionCollider,
            "Adjust Letter Collider"
        );

        interactionCollider.center =
            new Vector3(0f, -0.015f, 0.02f);

        interactionCollider.size =
            new Vector3(0.78f, 0.74f, 0.32f);

        interactionCollider.isTrigger = false;
        interactionCollider.enabled = true;

        Transform visual =
            CreateGroup(artifact.transform, "LetterVisual");

        Transform display =
            CreateGroup(visual, "LetterDisplay");

        display.localRotation =
            Quaternion.Euler(-12f, 0f, 0f);

        CreateDisplaySupport(visual);
        CreateEnvelope(display);
        CreateLetterPaper(display);

        Undo.CollapseUndoOperations(undoGroup);

        EditorSceneManager.MarkSceneDirty(scene);

        AssetDatabase.SaveAssets();

        Selection.activeGameObject = artifact;

        Debug.Log("LUCIA LETTER MODEL COMPLETED");
    }

    private static bool PrepareMaterials()
    {
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Lit"
        );

        if (shader == null)
        {
            Debug.LogError("URP Lit shader was not found.");
            return false;
        }

        if (!AssetDatabase.IsValidFolder(
            "Assets/_Game/Materials/Artifacts"))
        {
            AssetDatabase.CreateFolder(
                "Assets/_Game/Materials",
                "Artifacts"
            );
        }

        paper = CreateMaterial(
            shader,
            "MAT_LETTER_Parchment",
            "#E4D3AC",
            0.22f
        );

        agedPaper = CreateMaterial(
            shader,
            "MAT_LETTER_AgedEdges",
            "#B59B72",
            0.18f
        );

        envelope = CreateMaterial(
            shader,
            "MAT_LETTER_Envelope",
            "#C8B48D",
            0.24f
        );

        wax = CreateMaterial(
            shader,
            "MAT_LETTER_BurgundyWax",
            "#762637",
            0.55f
        );

        gold = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/_Game/Materials/Architecture/" +
            "MAT_ARCH_AntiqueGold.mat"
        );

        walnut = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/_Game/Materials/Architecture/" +
            "MAT_ARCH_DarkWalnut.mat"
        );

        if (gold == null || walnut == null)
        {
            Debug.LogError(
                "Required architecture materials are missing."
            );

            return false;
        }

        return true;
    }

    private static Material CreateMaterial(
        Shader shader,
        string materialName,
        string hex,
        float smoothness)
    {
        string path =
            MaterialFolder + materialName + ".mat";

        Material material =
            AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            material = new Material(shader);

            material.name = materialName;

            AssetDatabase.CreateAsset(material, path);
        }

        ColorUtility.TryParseHtmlString(
            hex,
            out Color color
        );

        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", smoothness);

        EditorUtility.SetDirty(material);

        return material;
    }

    private static void CreateDisplaySupport(
        Transform parent)
    {
        CreatePart(
            parent,
            "WalnutDisplayBase",
            PrimitiveType.Cube,
            new Vector3(0f, -0.345f, 0f),
            new Vector3(0.76f, 0.03f, 0.44f),
            walnut
        );

        CreatePart(
            parent,
            "GoldDisplayEdge",
            PrimitiveType.Cube,
            new Vector3(0f, -0.32f, -0.13f),
            new Vector3(0.70f, 0.025f, 0.045f),
            gold
        );

        CreatePart(
            parent,
            "RearSupport",
            PrimitiveType.Cube,
            new Vector3(0f, -0.12f, 0.13f),
            new Vector3(0.30f, 0.42f, 0.06f),
            walnut
        );
    }
}
