
using System.IO;
using UnityEngine;
using UnityEditor;

public static partial class MuseumTextureBuilder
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
}
