
using System.IO;
using UnityEngine;
using UnityEditor;

public static class MuseumTextureBuilder
{
    private const int TextureSize = 1024;

    private const string TextureFolder =
        "Assets/_Game/Textures/Architecture";

    private const string MaterialFolder =
        "Assets/_Game/Materials/Architecture/";

    [MenuItem("The Unlived/Museum/Generate Surface Textures")]
    public static void GenerateTextures()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("Exit Play Mode first.");
            return;
        }

        Directory.CreateDirectory(TextureFolder);

        CreateMarbleTexture(
            "TEX_ARCH_BlackMarble",
            ParseColor("#191C22"),
            ParseColor("#35343A"),
            ParseColor("#C1A36D"),
            12f,
            17f
        );

        CreateMarbleTexture(
            "TEX_ARCH_IvoryMarble",
            ParseColor("#D9CFB8"),
            ParseColor("#BEB5A2"),
            ParseColor("#928979"),
            9f,
            35f
        );

        CreateMarbleTexture(
            "TEX_ARCH_EmeraldMarble",
            ParseColor("#123D3B"),
            ParseColor("#24605A"),
            ParseColor("#9D9269"),
            10f,
            58f
        );

        CreateWoodTexture();

        AssetDatabase.Refresh();

        ConfigureTexture(
            "TEX_ARCH_BlackMarble"
        );

        ConfigureTexture(
            "TEX_ARCH_IvoryMarble"
        );

        ConfigureTexture(
            "TEX_ARCH_EmeraldMarble"
        );

        ConfigureTexture(
            "TEX_ARCH_DarkWalnut"
        );

        AssetDatabase.SaveAssets();

        Debug.Log(
            "ARCHITECTURE SURFACE TEXTURES GENERATED: 4"
        );
    }

    [MenuItem("The Unlived/Museum/Apply Surface Textures")]
    public static void ApplyTextures()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("Exit Play Mode first.");
            return;
        }

        AssignTexture(
            "MAT_ARCH_BlackMarble",
            "TEX_ARCH_BlackMarble",
            new Vector2(1f, 1f),
            0.05f,
            0.72f
        );

        AssignTexture(
            "MAT_ARCH_IvoryMarble",
            "TEX_ARCH_IvoryMarble",
            new Vector2(1f, 1f),
            0.03f,
            0.65f
        );

        AssignTexture(
            "MAT_ARCH_DeepEmerald",
            "TEX_ARCH_EmeraldMarble",
            new Vector2(1f, 1f),
            0.10f,
            0.62f
        );

        AssignTexture(
            "MAT_ARCH_DarkWalnut",
            "TEX_ARCH_DarkWalnut",
            new Vector2(1f, 1f),
            0f,
            0.38f
        );

        AssetDatabase.SaveAssets();

        Debug.Log(
            "ARCHITECTURE SURFACE TEXTURES APPLIED"
        );
    }

    private static void CreateMarbleTexture(
        string textureName,
        Color baseColor,
        Color cloudColor,
        Color veinColor,
        float veinFrequency,
        float seed)
    {
        Texture2D texture = new Texture2D(
            TextureSize,
            TextureSize,
            TextureFormat.RGB24,
            false
        );

        Color[] pixels =
            new Color[TextureSize * TextureSize];

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float u =
                    x / (float)TextureSize;

                float v =
                    y / (float)TextureSize;

                float broadNoise = TileableNoise(
                    u, v, 4f, seed
                );

                float mediumNoise = TileableNoise(
                    u, v, 10f, seed + 11f
                );

                float fineNoise = TileableNoise(
                    u, v, 45f, seed + 27f
                );

                float distortion =
                    broadNoise * 3.5f +
                    mediumNoise * 1.4f;

                float phase =
                    (u + v) *
                    veinFrequency *
                    Mathf.PI * 2f +
                    distortion;

                float marblePattern =
                    Mathf.Abs(Mathf.Sin(phase));

                float primaryVein =
                    Mathf.Pow(
                        1f - marblePattern,
                        24f
                    );

                float secondaryPattern =
                    Mathf.Abs(
                        Mathf.Sin(
                            phase * 2f +
                            mediumNoise * 2f
                        )
                    );

                float secondaryVein =
                    Mathf.Pow(
                        1f - secondaryPattern,
                        40f
                    ) * 0.18f;

                float cloudMix =
                    broadNoise * 0.65f +
                    mediumNoise * 0.25f +
                    fineNoise * 0.10f;

                Color pixel = Color.Lerp(
                    baseColor,
                    cloudColor,
                    cloudMix
                );

                float veinStrength =
                    primaryVein * 0.48f +
                    secondaryVein;

                pixel = Color.Lerp(
                    pixel,
                    veinColor,
                    Mathf.Clamp01(veinStrength)
                );

                pixels[y * TextureSize + x] =
                    pixel;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        SaveTexture(texture, textureName);
    }

    private static void CreateWoodTexture()
    {
        Texture2D texture = new Texture2D(
            TextureSize,
            TextureSize,
            TextureFormat.RGB24,
            false
        );

        Color darkWood =
            ParseColor("#26170F");

        Color lightWood =
            ParseColor("#65432D");

        Color[] pixels =
            new Color[TextureSize * TextureSize];

        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float u =
                    x / (float)TextureSize;

                float v =
                    y / (float)TextureSize;

                float distortion = TileableNoise(
                    u, v, 5f, 81f
                ) * 1.5f;

                float grain =
                    Mathf.Sin(
                        u * 65f *
                        Mathf.PI * 2f +
                        distortion
                    );

                grain = grain * 0.5f + 0.5f;

                float fineNoise = TileableNoise(
                    u, v, 60f, 92f
                );

                float variation =
                    grain * 0.55f +
                    fineNoise * 0.25f;

                pixels[y * TextureSize + x] =
                    Color.Lerp(
                        darkWood,
                        lightWood,
                        variation
                    );
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        SaveTexture(
            texture,
            "TEX_ARCH_DarkWalnut"
        );
    }

    private static float TileableNoise(
        float u,
        float v,
        float frequency,
        float seed)
    {
        float a = Mathf.PerlinNoise(
            u * frequency + seed,
            v * frequency + seed
        );

        float b = Mathf.PerlinNoise(
            (u - 1f) * frequency + seed,
            v * frequency + seed
        );

        float c = Mathf.PerlinNoise(
            u * frequency + seed,
            (v - 1f) * frequency + seed
        );

        float d = Mathf.PerlinNoise(
            (u - 1f) * frequency + seed,
            (v - 1f) * frequency + seed
        );

        return Mathf.Lerp(
            Mathf.Lerp(a, b, u),
            Mathf.Lerp(c, d, u),
            v
        );
    }

    private static void SaveTexture(
        Texture2D texture,
        string textureName)
    {
        string filePath =
            TextureFolder + "/" +
            textureName + ".png";

        File.WriteAllBytes(
            filePath,
            texture.EncodeToPNG()
        );

        Object.DestroyImmediate(texture);
    }

    private static void ConfigureTexture(
        string textureName)
    {
        string assetPath =
            TextureFolder + "/" +
            textureName + ".png";

        TextureImporter importer =
            AssetImporter.GetAtPath(assetPath)
            as TextureImporter;

        if (importer == null)
        {
            return;
        }

        importer.textureType =
            TextureImporterType.Default;

        importer.sRGBTexture = true;
        importer.mipmapEnabled = true;

        importer.wrapMode =
            TextureWrapMode.Repeat;

        importer.filterMode =
            FilterMode.Trilinear;

        importer.anisoLevel = 8;
        importer.maxTextureSize = 1024;

        importer.textureCompression =
            TextureImporterCompression.CompressedHQ;

        importer.SaveAndReimport();
    }

    private static void AssignTexture(
        string materialName,
        string textureName,
        Vector2 tiling,
        float metallic,
        float smoothness)
    {
        Material material =
            AssetDatabase.LoadAssetAtPath<Material>(
                MaterialFolder +
                materialName + ".mat"
            );

        Texture2D texture =
            AssetDatabase.LoadAssetAtPath<Texture2D>(
                TextureFolder + "/" +
                textureName + ".png"
            );

        if (material == null || texture == null)
        {
            Debug.LogWarning(
                "Missing material or texture: " +
                materialName
            );

            return;
        }

        Undo.RecordObject(
            material,
            "Apply Surface Texture"
        );

        material.SetTexture(
            "_BaseMap",
            texture
        );

        material.SetTextureScale(
            "_BaseMap",
            tiling
        );

        material.SetColor(
            "_BaseColor",
            Color.white
        );

        material.SetFloat(
            "_Metallic",
            metallic
        );

        material.SetFloat(
            "_Smoothness",
            smoothness
        );

        EditorUtility.SetDirty(material);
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
