using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pokedaichien.Library
{
    /// <summary>
    /// Master ScriptableObject catalog indexing all converted Unity 6 assets from Pokedaichien.
    /// Ready for drag-and-drop use in gameplay systems, UI browsers, and level editors.
    /// </summary>
    [CreateAssetMenu(fileName = "PokedaichienAssetCatalog", menuName = "Pokedaichien/Asset Catalog")]
    public class PokedaichienAssetCatalog : ScriptableObject
    {
        [Serializable]
        public class ModelEntry
        {
            public string id;
            public string category;
            public string zone;
            public string prefabPath;
            public string glbPath;
            public GameObject prefab;
            public Texture2D previewTexture;
            public AnimationClip[] animations;
            public bool isSkinned;
        }

        [Serializable]
        public class AudioEntry
        {
            public string id;
            public string category; // "BGM" or "SFX"
            public string assetPath;
            public AudioClip clip;
        }

        [Serializable]
        public class AnimatedAvatarEntry
        {
            public string id;
            public string sheetPath;
            public AnimationClip clip;
            public Sprite[] frames;
            public float fps;
        }

        [Serializable]
        public class DatabaseEntry
        {
            public string name;
            public string assetPath;
            public TextAsset jsonAsset;
        }

        [Header("Build Info")]
        public string unityVersion = "6000.6.10f1";
        public string buildTimestampUtc;
        public int totalTextures;
        public int totalMaterials;
        public int totalUiSprites;
        public int totalVfxMaterials;

        [Header("Indexed Asset Collections")]
        public List<ModelEntry> models = new List<ModelEntry>();
        public List<AudioEntry> audioClips = new List<AudioEntry>();
        public List<AnimatedAvatarEntry> animatedAvatars = new List<AnimatedAvatarEntry>();
        public List<DatabaseEntry> databases = new List<DatabaseEntry>();

        public List<ModelEntry> GetModelsByCategory(string category)
        {
            var result = new List<ModelEntry>();
            if (models == null) return result;
            for (int i = 0; i < models.Count; i++)
            {
                if (string.Equals(models[i].category, category, StringComparison.OrdinalIgnoreCase))
                    result.Add(models[i]);
            }
            return result;
        }

        public ModelEntry FindModel(string idOrContains)
        {
            if (models == null || string.IsNullOrEmpty(idOrContains)) return null;
            for (int i = 0; i < models.Count; i++)
            {
                if (string.Equals(models[i].id, idOrContains, StringComparison.OrdinalIgnoreCase))
                    return models[i];
            }
            for (int i = 0; i < models.Count; i++)
            {
                if (models[i].id != null && models[i].id.IndexOf(idOrContains, StringComparison.OrdinalIgnoreCase) >= 0)
                    return models[i];
            }
            return null;
        }

        public List<string> GetCategories()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<string>();
            if (models == null) return list;
            for (int i = 0; i < models.Count; i++)
            {
                string cat = models[i].category;
                if (!string.IsNullOrEmpty(cat) && seen.Add(cat))
                    list.Add(cat);
            }
            return list;
        }

        public TextAsset FindDatabase(string nameWithoutExt)
        {
            if (databases == null) return null;
            for (int i = 0; i < databases.Count; i++)
            {
                if (string.Equals(databases[i].name, nameWithoutExt, StringComparison.OrdinalIgnoreCase))
                    return databases[i].jsonAsset;
            }
            return null;
        }
    }
}
