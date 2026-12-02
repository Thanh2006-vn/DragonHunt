using UnityEditor;
using UnityEngine;

namespace KnightsJn.Editor
{
    /// <summary>Keep the included pixel-art sources crisp at a shared world scale.</summary>
    [InitializeOnLoad]
    public sealed class PixelKnightsTextureImporter : AssetPostprocessor
    {
        static PixelKnightsTextureImporter()
        {
            EditorApplication.delayCall += ConfigureImportedPixelArt;
        }

        private void OnPreprocessTexture()
        {
            if (!(assetImporter is TextureImporter importer)) return;

            bool pixelKnights = assetPath.StartsWith("Assets/Resources/PixelKnights/") ||
                                assetPath.StartsWith("Assets/Art/PixelKnights/Source/");
            bool dragon = assetPath.StartsWith("Assets/Art/Dragons/Source/") ||
                          assetPath.StartsWith("Assets/Resources/Dragons/");
            if (!pixelKnights && !dragon) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = assetPath.StartsWith("Assets/Resources/");
        }

        private static void ConfigureImportedPixelArt()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            string[] roots =
            {
                "Assets/Resources/PixelKnights",
                "Assets/Resources/Dragons",
                "Assets/Art/PixelKnights/Source",
                "Assets/Art/Dragons/Source"
            };

            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", roots))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool runtimeTexture = path.StartsWith("Assets/Resources/");

                bool changed = importer.textureType != TextureImporterType.Sprite ||
                               importer.spriteImportMode != SpriteImportMode.Single ||
                               !Mathf.Approximately(importer.spritePixelsPerUnit, 32f) ||
                               importer.filterMode != FilterMode.Point ||
                               importer.textureCompression != TextureImporterCompression.Uncompressed ||
                               importer.mipmapEnabled ||
                               importer.isReadable != runtimeTexture;
                if (!changed) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.isReadable = runtimeTexture;
                importer.SaveAndReimport();
            }
        }
    }
}
