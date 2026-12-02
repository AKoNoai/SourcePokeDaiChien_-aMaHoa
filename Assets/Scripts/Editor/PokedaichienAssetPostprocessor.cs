using UnityEditor;
using UnityEngine;

namespace Pokedaichien.Editor
{
    /// <summary>
    /// Enforces consistent Unity 6 import settings for UI Sprites, 3D Textures, and Audio
    /// across the Pokedaichien_Unity library whenever assets are added or reimported.
    /// </summary>
    public class PokedaichienAssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (importer == null) return;

            string path = assetPath.Replace('\\', '/');

            // Preserve Multiple Sprite slicing on animated avatar sprite sheets
            if (path.StartsWith("Assets/UI/Avatars_Animated/SpriteSheets/"))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                return;
            }

            if (path.StartsWith("Assets/UI/") || path.StartsWith("Assets/Textures/Previews/"))
            {
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                }
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                return;
            }

            if (path.StartsWith("Assets/Textures/") || path.StartsWith("Assets/Effects/VFX_Textures/"))
            {
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                if (importer.maxTextureSize < 2048)
                    importer.maxTextureSize = 2048;
            }
        }

        private void OnPreprocessAudio()
        {
            var importer = (AudioImporter)assetImporter;
            if (importer == null) return;

            string path = assetPath.Replace('\\', '/');
            var settings = importer.defaultSampleSettings;

            if (path.StartsWith("Assets/Audio/BGM/"))
            {
                settings.loadType = AudioClipLoadType.Streaming;
                importer.loadInBackground = true;
                importer.defaultSampleSettings = settings;
            }
            else if (path.StartsWith("Assets/Audio/SFX/"))
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = settings;
            }
        }
    }
}
