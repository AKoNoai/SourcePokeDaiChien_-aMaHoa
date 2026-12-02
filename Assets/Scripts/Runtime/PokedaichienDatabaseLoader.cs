using System;
using System.IO;
using UnityEngine;

namespace Pokedaichien.Library
{
    /// <summary>
    /// Helper for reading the converted Pokedaichien JSON game databases at runtime or in Editor.
    /// </summary>
    public static class PokedaichienDatabaseLoader
    {
        public static string LoadRawJson(PokedaichienAssetCatalog catalog, string databaseName)
        {
            if (catalog != null)
            {
                TextAsset ta = catalog.FindDatabase(databaseName);
                if (ta != null) return ta.text;
            }

            string fileName = databaseName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? databaseName
                : databaseName + ".json";

            string fullPath = Path.Combine(Application.dataPath, "Data", "Databases_JSON", fileName);
            if (File.Exists(fullPath))
                return File.ReadAllText(fullPath);

            Debug.LogWarning($"[PokedaichienDatabaseLoader] Database not found: {databaseName}");
            return null;
        }

        public static T LoadJson<T>(PokedaichienAssetCatalog catalog, string databaseName)
        {
            string raw = LoadRawJson(catalog, databaseName);
            if (string.IsNullOrEmpty(raw)) return default;
            return JsonUtility.FromJson<T>(raw);
        }
    }
}
