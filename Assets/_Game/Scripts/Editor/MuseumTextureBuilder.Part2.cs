
using System.IO;
using UnityEngine;
using UnityEditor;

public static partial class MuseumTextureBuilder
{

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
