using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Pokedaichien.Library;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pokedaichien.Editor
{
    /// <summary>
    /// Automated Unity 6 Asset Library Builder & Validator for Pokedaichien_Unity.
    /// Automatically builds ready-to-use Prefabs, standalone AnimationClips, Animated Avatar Clips,
    /// ScriptableObject Asset Catalog, and 4 Showcase Scenes from all converted source assets,
    /// then validates every Prefab, Material, Animation, and Scene.
    /// </summary>
    [InitializeOnLoad]
    public static class PokedaichienLibraryBuilder
    {
        private const string BuildMarkerPath = "Assets/Data/Catalog/.unity_library_built_v1";
        private const string CatalogAssetPath = "Assets/Data/Catalog/PokedaichienAssetCatalog.asset";
        private const string AnimatedAvatarsManifestPath = "Assets/Data/Catalog/animated_avatars_manifest.json";
        private const string ValidationReportPath = "Assets/Data/Catalog/unity_validation_report.json";
        private const string SessionAutoKey = "Pokedaichien_Unity6_AutoBuilt_v1";

        static PokedaichienLibraryBuilder()
        {
            if (SessionState.GetBool(SessionAutoKey, false))
                return;

            bool needsBuild = !File.Exists(BuildMarkerPath) || !File.Exists(CatalogAssetPath);
            if (needsBuild && Directory.Exists("Assets/Models"))
            {
                SessionState.SetBool(SessionAutoKey, true);
                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlayingOrWillChangePlaymode)
                    {
                        BuildAllAndValidate();
                    }
                };
            }
        }

        [MenuItem("Pokedaichien/1. Build All Prefabs, Animations, Catalog & Scenes (Full Pipeline)")]
        public static void BuildAllAndValidate()
        {
            double t0 = EditorApplication.timeSinceStartup;
            Debug.Log("[PokedaichienLibraryBuilder] Starting full Unity 6 library build & validation...");

            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                var catalog = LoadOrCreateCatalog();
                BuildAllModelPrefabsAndAnimations(catalog);
                BuildVfxParticlePrefabs();
                BuildAllAnimatedAvatarClips(catalog);
                IndexAudioAndDatabases(catalog);

                catalog.unityVersion = Application.unityVersion;
                catalog.buildTimestampUtc = DateTime.UtcNow.ToString("o");
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();

                BuildAllShowcaseScenes(catalog);
                ValidateAllAssetsAndReport();

                EnsureFolder("Assets/Data/Catalog");
                File.WriteAllText(BuildMarkerPath, $"Built {DateTime.UtcNow:o} on Unity {Application.unityVersion}", Encoding.UTF8);
                AssetDatabase.Refresh();

                double elapsed = EditorApplication.timeSinceStartup - t0;
                Debug.Log($"[PokedaichienLibraryBuilder] DONE in {elapsed:F1}s! Models={catalog.models.Count}, Audio={catalog.audioClips.Count}, AnimatedAvatars={catalog.animatedAvatars.Count}, DBs={catalog.databases.Count}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PokedaichienLibraryBuilder] Build failed: {ex}");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Pokedaichien/2. Build Prefabs & Animations Only")]
        public static void BuildPrefabsMenu()
        {
            try
            {
                var catalog = LoadOrCreateCatalog();
                BuildAllModelPrefabsAndAnimations(catalog);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Pokedaichien/3. Build Animated Avatar Clips (.anim)")]
        public static void BuildAnimatedAvatarsMenu()
        {
            try
            {
                var catalog = LoadOrCreateCatalog();
                BuildAllAnimatedAvatarClips(catalog);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Pokedaichien/4. Build Showcase Scenes (4 Scenes)")]
        public static void BuildScenesMenu()
        {
            var catalog = LoadOrCreateCatalog();
            BuildAllShowcaseScenes(catalog);
        }

        [MenuItem("Pokedaichien/5. Validate All Assets & Fix Missing Links")]
        public static void ValidateAllAssetsAndReport()
        {
            var report = new ValidationReportDto
            {
                unityVersion = Application.unityVersion,
                timestampUtc = DateTime.UtcNow.ToString("o"),
                issues = new List<string>()
            };

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpParticle = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            // 1. Validate Materials
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" });
            report.totalMaterials = matGuids.Length;
            int fixedMats = 0;
            for (int i = 0; i < matGuids.Length; i++)
            {
                string p = AssetDatabase.GUIDToAssetPath(matGuids[i]);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (mat == null)
                {
                    report.brokenMaterials++;
                    report.issues.Add($"Null Material: {p}");
                    continue;
                }
                if (mat.shader == null || mat.shader.name == "Hidden/InternalErrorShader" || mat.shader.name == "Standard")
                {
                    mat.shader = p.Contains("Effects") && urpParticle != null ? urpParticle : urpLit;
                    EditorUtility.SetDirty(mat);
                    fixedMats++;
                }
            }
            report.repairedMaterials = fixedMats;

            // 2. Validate Prefabs
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" });
            report.totalPrefabs = prefabGuids.Length;
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                if (i % 50 == 0)
                    EditorUtility.DisplayProgressBar("Validating Pokedaichien Prefabs", $"{i}/{prefabGuids.Length}", (float)i / Mathf.Max(1, prefabGuids.Length));

                string p = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (go == null)
                {
                    report.brokenPrefabs++;
                    report.issues.Add($"Null Prefab: {p}");
                    continue;
                }

                // Missing MonoBehaviour scripts check
                var comps = go.GetComponentsInChildren<Component>(true);
                for (int c = 0; c < comps.Length; c++)
                {
                    if (comps[c] == null)
                    {
                        report.missingScripts++;
                        report.issues.Add($"Missing script on Prefab: {p}");
                    }
                }

                // Missing mesh / shader check
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null)
                    {
                        report.missingMeshes++;
                        report.issues.Add($"Missing MeshFilter.sharedMesh on: {p}");
                    }
                }
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (smr.sharedMesh == null)
                    {
                        report.missingMeshes++;
                        report.issues.Add($"Missing SkinnedMeshRenderer.sharedMesh on: {p}");
                    }
                }
                foreach (var rend in go.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = rend.sharedMaterials;
                    if (mats == null || mats.Length == 0)
                    {
                        report.pinkOrNullRendererMaterials++;
                        report.issues.Add($"Empty materials on renderer in: {p}");
                        continue;
                    }
                    for (int m = 0; m < mats.Length; m++)
                    {
                        if (mats[m] == null || mats[m].shader == null || mats[m].shader.name == "Hidden/InternalErrorShader")
                        {
                            report.pinkOrNullRendererMaterials++;
                            report.issues.Add($"Broken/pink material on {p} ({rend.name}[{m}])");
                        }
                    }
                }
            }

            // 3. Count Animations, Audio, Scenes, Textures, UI Sprites
            report.totalAnimationClips = AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/Animations" }).Length;
            report.totalAudioClips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }).Length;
            report.totalScenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Length;
            report.totalTextures = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures", "Assets/Effects/VFX_Textures" }).Length;
            report.totalUiSprites = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/UI" }).Length;

            if (fixedMats > 0) AssetDatabase.SaveAssets();

            EnsureFolder("Assets/Data/Catalog");
            File.WriteAllText(ValidationReportPath, JsonUtility.ToJson(report, true), Encoding.UTF8);
            AssetDatabase.ImportAsset(ValidationReportPath);
            EditorUtility.ClearProgressBar();

            Debug.Log($"[PokedaichienValidator] Prefabs={report.totalPrefabs} (broken={report.brokenPrefabs}), Mats={report.totalMaterials} (repaired={report.repairedMaterials}), Anims={report.totalAnimationClips}, Audio={report.totalAudioClips}, Scenes={report.totalScenes}, Issues={report.issues.Count}");
        }

        private static PokedaichienAssetCatalog LoadOrCreateCatalog()
        {
            EnsureFolder("Assets/Data/Catalog");
            var catalog = AssetDatabase.LoadAssetAtPath<PokedaichienAssetCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<PokedaichienAssetCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }
            return catalog;
        }

        private static void BuildAllModelPrefabsAndAnimations(PokedaichienAssetCatalog catalog)
        {
            catalog.models.Clear();

            var glbPaths = new List<string>();
            CollectFiles("Assets/Models", ".glb", glbPaths);
            CollectFiles("Assets/Effects/VFX_Meshes", ".glb", glbPaths);
            glbPaths.Sort(StringComparer.OrdinalIgnoreCase);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpParticle = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            int builtCount = 0;
            int total = glbPaths.Count;

            for (int i = 0; i < total; i++)
            {
                string glbPath = glbPaths[i];
                if (i % 10 == 0)
                    EditorUtility.DisplayProgressBar("Building Pokedaichien Prefabs & Animations", $"({i + 1}/{total}) {Path.GetFileNameWithoutExtension(glbPath)}", (float)i / Mathf.Max(1, total));

                ParseModelCategoryAndZone(glbPath, out string category, out string zone);
                string stem = Path.GetFileNameWithoutExtension(glbPath);

                var srcRoot = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
                if (srcRoot == null)
                {
                    Debug.LogWarning($"[PokedaichienLibraryBuilder] GLB did not import as GameObject (check com.unity.cloud.gltfast): {glbPath}");
                    continue;
                }

                string prefabFolder = string.IsNullOrEmpty(zone)
                    ? $"Assets/Prefabs/{category}"
                    : $"Assets/Prefabs/{category}/{zone}";
                EnsureFolder(prefabFolder);
                string prefabPath = $"{prefabFolder}/{stem}.prefab";

                // Load sub-assets (AnimationClips) from the imported GLB
                UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(glbPath);
                var extractedClips = new List<AnimationClip>();
                var clipNames = new List<string>();

                foreach (var obj in subAssets)
                {
                    if (obj is AnimationClip srcClip && !srcClip.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase))
                    {
                        string animFolder = string.IsNullOrEmpty(zone)
                            ? $"Assets/Animations/{category}"
                            : $"Assets/Animations/{category}/{zone}";
                        EnsureFolder(animFolder);

                        string safeClipName = SanitizeName(srcClip.name);
                        string animPath = $"{animFolder}/{stem}_{safeClipName}.anim";

                        var existingClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath);
                        if (existingClip == null)
                        {
                            var clone = UnityEngine.Object.Instantiate(srcClip);
                            clone.name = safeClipName;
                            clone.legacy = true;
                            string low = safeClipName.ToLowerInvariant();
                            if (low.Contains("idle") || low.Contains("stand") || low.Contains("wait") ||
                                low.Contains("walk") || low.Contains("run") || low.Contains("fly") ||
                                low.Contains("swim") || low.Contains("xiuxian") || low.Contains("loop"))
                            {
                                clone.wrapMode = WrapMode.Loop;
                            }
                            AssetDatabase.CreateAsset(clone, animPath);
                            existingClip = clone;
                        }
                        extractedClips.Add(existingClip);
                        clipNames.Add(existingClip.name);
                    }
                }

                // Instantiate GLB cleanly to construct Prefab
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(srcRoot);
                if (instance == null) instance = UnityEngine.Object.Instantiate(srcRoot);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = stem;
                instance.transform.position = Vector3.zero;
                instance.transform.rotation = Quaternion.identity;

                // Validate & upgrade materials on every Renderer (zero pink/Standard/null materials!)
                int totalVerts = 0;
                int totalMatSlots = 0;
                bool isSkinned = false;

                string fallbackMatPath = string.IsNullOrEmpty(zone)
                    ? $"Assets/Materials/{category}/{stem}_Mat.mat"
                    : $"Assets/Materials/{category}/{zone}/{stem}_Mat.mat";
                Material prebuiltMat = AssetDatabase.LoadAssetAtPath<Material>(fallbackMatPath);

                foreach (var mf in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh != null) totalVerts += mf.sharedMesh.vertexCount;
                }
                foreach (var smr in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    isSkinned = true;
                    if (smr.sharedMesh != null) totalVerts += smr.sharedMesh.vertexCount;
                }

                foreach (var rend in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = rend.sharedMaterials;
                    bool changed = false;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        totalMatSlots++;
                        var mat = mats[m];
                        bool broken = mat == null || mat.shader == null ||
                                      mat.shader.name == "Hidden/InternalErrorShader" ||
                                      mat.shader.name == "Standard";
                        if (broken)
                        {
                            if (prebuiltMat != null)
                            {
                                mats[m] = prebuiltMat;
                            }
                            else
                            {
                                var safeMat = new Material(category.Contains("Effects") && urpParticle != null ? urpParticle : urpLit);
                                safeMat.name = $"{stem}_AutoURP_{m}";
                                if (mat != null && mat.HasProperty("_MainTex") && mat.mainTexture != null)
                                    safeMat.SetTexture("_BaseMap", mat.mainTexture);
                                string autoMatDir = $"Assets/Materials/{category}";
                                EnsureFolder(autoMatDir);
                                string autoMatPath = $"{autoMatDir}/{stem}_AutoURP_{m}.mat";
                                AssetDatabase.CreateAsset(safeMat, autoMatPath);
                                mats[m] = safeMat;
                            }
                            changed = true;
                        }
                    }
                    if (changed) rend.sharedMaterials = mats;
                }

                // Add MeshCollider on complete 3D maps for immediate gameplay navigation
                if (category == "Maps_Complete")
                {
                    foreach (var mf in instance.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (mf.sharedMesh != null && mf.gameObject.GetComponent<Collider>() == null)
                        {
                            var mc = mf.gameObject.AddComponent<MeshCollider>();
                            mc.sharedMesh = mf.sharedMesh;
                        }
                    }
                }

                // Wire Animation component with all extracted clips so playback works out of the box
                if (extractedClips.Count > 0)
                {
                    var animComp = instance.GetComponent<Animation>();
                    if (animComp == null) animComp = instance.AddComponent<Animation>();
                    animComp.playAutomatically = true;
                    foreach (var clip in extractedClips)
                    {
                        if (clip != null) animComp.AddClip(clip, clip.name);
                    }
                    animComp.clip = FindDefaultClip(extractedClips);
                }

                // Attach metadata component
                var meta = instance.GetComponent<PokedaichienAssetMetadata>();
                if (meta == null) meta = instance.AddComponent<PokedaichienAssetMetadata>();
                meta.assetId = stem;
                meta.displayName = stem;
                meta.category = category;
                meta.zone = zone;
                meta.sourceGlbPath = glbPath;
                meta.animationNames = clipNames.ToArray();
                meta.animationClips = extractedClips.ToArray();
                meta.isSkinned = isSkinned;
                meta.vertexCount = totalVerts;
                meta.materialCount = totalMatSlots;

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                UnityEngine.Object.DestroyImmediate(instance);

                if (savedPrefab != null)
                {
                    builtCount++;
                    Texture2D preview = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Previews/{category}/{stem}.png");
                    catalog.models.Add(new PokedaichienAssetCatalog.ModelEntry
                    {
                        id = stem,
                        category = category,
                        zone = zone,
                        prefabPath = prefabPath,
                        glbPath = glbPath,
                        prefab = savedPrefab,
                        previewTexture = preview,
                        animations = extractedClips.ToArray(),
                        isSkinned = isSkinned
                    });
                }

                if (builtCount % 120 == 0)
                    AssetDatabase.SaveAssets();
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[PokedaichienLibraryBuilder] Built {builtCount}/{total} ready-to-use Prefabs & extracted standalone animations.");
        }

        private static void BuildAllAnimatedAvatarClips(PokedaichienAssetCatalog catalog)
        {
            catalog.animatedAvatars.Clear();
            if (!File.Exists(AnimatedAvatarsManifestPath)) return;

            var manifest = JsonUtility.FromJson<AnimatedAvatarsManifestDto>(File.ReadAllText(AnimatedAvatarsManifestPath, Encoding.UTF8));
            if (manifest?.avatars == null) return;

            EnsureFolder("Assets/Animations/UI_Avatars");
            EnsureFolder("Assets/Prefabs/UI_Avatars");

            foreach (var av in manifest.avatars)
            {
                if (string.IsNullOrEmpty(av.sheetPath)) continue;
                var sprites = AssetDatabase.LoadAllAssetsAtPath(av.sheetPath).OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
                if (sprites.Length == 0) continue;

                float fps = Mathf.Max(1f, av.fps);
                string clipPath = $"Assets/Animations/UI_Avatars/{av.name}.anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null)
                {
                    clip = new AnimationClip { name = av.name, frameRate = fps };
                    var binding = EditorCurveBinding.PPtrCurve("", typeof(Image), "m_Sprite");
                    var keyframes = new ObjectReferenceKeyframe[sprites.Length];
                    for (int k = 0; k < sprites.Length; k++)
                    {
                        keyframes[k] = new ObjectReferenceKeyframe
                        {
                            time = k / fps,
                            value = sprites[k]
                        };
                    }
                    AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
                    var settings = AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime = true;
                    AnimationUtility.SetAnimationClipSettings(clip, settings);
                    AssetDatabase.CreateAsset(clip, clipPath);
                }

                // Also create ready-to-drop UI Prefab with AnimatedAvatarPlayer
                string uiPrefabPath = $"Assets/Prefabs/UI_Avatars/{av.name}_Avatar.prefab";
                var go = new GameObject(av.name, typeof(RectTransform), typeof(Image), typeof(AnimatedAvatarPlayer));
                var img = go.GetComponent<Image>();
                img.sprite = sprites[0];
                img.preserveAspect = true;
                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(av.frameWidth > 0 ? av.frameWidth : 128, av.frameHeight > 0 ? av.frameHeight : 128);
                var player = go.GetComponent<AnimatedAvatarPlayer>();
                player.frames = sprites;
                player.framesPerSecond = fps;
                player.loop = true;
                PrefabUtility.SaveAsPrefabAsset(go, uiPrefabPath);
                UnityEngine.Object.DestroyImmediate(go);

                catalog.animatedAvatars.Add(new PokedaichienAssetCatalog.AnimatedAvatarEntry
                {
                    id = av.name,
                    sheetPath = av.sheetPath,
                    clip = clip,
                    frames = sprites,
                    fps = fps
                });
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[PokedaichienLibraryBuilder] Built {catalog.animatedAvatars.Count} Animated Avatar clips & UI prefabs.");
        }

        private static void IndexAudioAndDatabases(PokedaichienAssetCatalog catalog)
        {
            catalog.audioClips.Clear();
            catalog.databases.Clear();

            string[] audioGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" });
            foreach (string g in audioGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
                if (clip == null) continue;
                string cat = p.Contains("/BGM/") ? "BGM" : "SFX";
                catalog.audioClips.Add(new PokedaichienAssetCatalog.AudioEntry
                {
                    id = Path.GetFileNameWithoutExtension(p),
                    category = cat,
                    assetPath = p,
                    clip = clip
                });
            }

            string[] dbGuids = AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/Data/Databases_JSON" });
            foreach (string g in dbGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(p);
                if (ta == null) continue;
                catalog.databases.Add(new PokedaichienAssetCatalog.DatabaseEntry
                {
                    name = Path.GetFileNameWithoutExtension(p),
                    assetPath = p,
                    jsonAsset = ta
                });
            }

            catalog.totalTextures = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures" }).Length;
            catalog.totalMaterials = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" }).Length;
            catalog.totalUiSprites = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/UI" }).Length;
            catalog.totalVfxMaterials = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials/Effects_VFX", "Assets/Materials/Effects_3D" }).Length;
        }

        private static void BuildAllShowcaseScenes(PokedaichienAssetCatalog catalog)
        {
            EnsureFolder("Assets/Scenes");
            var scenePaths = new List<string>();

            // Scene 1: Interactive 3D Asset Library Showcase
            scenePaths.Add(CreateInteractiveShowcaseScene("Assets/Scenes/01_AssetLibraryShowcase.unity", catalog, "Pokemon"));

            // Scene 2: Curated 3D Pokemon Gallery (12 iconic Pokemon)
            scenePaths.Add(CreateGalleryScene("Assets/Scenes/02_PokemonGallery.unity", catalog, "Pokemon",
                new[] { "PiKaQiu", "PenHuoLong", "ChaoMeng", "AErZhouSi", "LieKongZuo", "DiYaLuKa", "PaLuQiYa", "QiLaDiNa", "LuKaLiOu", "GengGui", "ShaNaiDuo", "GaiOuKa" }));

            // Scene 3: Characters, Fashion, Mounts & Dolls Gallery
            scenePaths.Add(CreateMixedGalleryScene("Assets/Scenes/03_CharactersAndMountsGallery.unity", catalog));

            // Scene 4: Complete 3D World Maps Showcase
            scenePaths.Add(CreateInteractiveShowcaseScene("Assets/Scenes/04_WorldMapsShowcase.unity", catalog, "Maps_Complete"));

            // Register all 4 scenes in Build Settings
            EditorBuildSettings.scenes = scenePaths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
            Debug.Log($"[PokedaichienLibraryBuilder] Created & registered {scenePaths.Count} URP Showcase Scenes in Assets/Scenes/.");
        }

        private static string CreateInteractiveShowcaseScene(string scenePath, PokedaichienAssetCatalog catalog, string defaultCategory)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupUrpLightingAndCamera(out Camera cam, defaultCategory == "Maps_Complete" ? new Vector3(0, 28, -42) : new Vector3(0, 2.2f, -4.5f));

            // Ground floor for non-map browser
            if (defaultCategory != "Maps_Complete")
            {
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                floor.name = "ShowcasePedestalBase";
                floor.transform.position = new Vector3(0f, -0.1f, 0f);
                floor.transform.localScale = new Vector3(5.5f, 0.1f, 5.5f);
                var rend = floor.GetComponent<Renderer>();
                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit != null)
                {
                    var m = new Material(lit);
                    m.SetColor("_BaseColor", new Color(0.14f, 0.18f, 0.26f, 1f));
                    m.SetFloat("_Smoothness", 0.35f);
                    EnsureFolder("Assets/Materials/SceneDefaults");
                    string mp = "Assets/Materials/SceneDefaults/ShowcaseFloor.mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(mp) == null) AssetDatabase.CreateAsset(m, mp);
                    rend.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(mp);
                }
            }

            var stageRoot = new GameObject("ShowcaseStageRoot");
            var browserGo = new GameObject("PokedaichienShowcaseBrowser");
            var browser = browserGo.AddComponent<PokedaichienShowcaseBrowser>();
            browser.catalog = catalog;
            browser.stageRoot = stageRoot.transform;
            browser.orbitCamera = cam;
            browser.defaultCategory = defaultCategory;
            browser.audioSource = browserGo.AddComponent<AudioSource>();

            // Place initial preview model directly in Edit Mode so Scene View isn't empty!
            var list = catalog.GetModelsByCategory(defaultCategory);
            if (list.Count > 0 && list[0].prefab != null)
            {
                var previewInst = (GameObject)PrefabUtility.InstantiatePrefab(list[0].prefab, stageRoot.transform);
                if (previewInst != null) previewInst.name = $"{list[0].id}_EditorPreview";
            }

            EditorSceneManager.SaveScene(scene, scenePath);
            return scenePath;
        }

        private static string CreateGalleryScene(string scenePath, PokedaichienAssetCatalog catalog, string category, string[] preferredKeywords)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupUrpLightingAndCamera(out Camera cam, new Vector3(0f, 5.5f, -15f));
            cam.transform.LookAt(new Vector3(0f, 1.2f, 2f));

            var picks = new List<PokedaichienAssetCatalog.ModelEntry>();
            var all = catalog.GetModelsByCategory(category);
            foreach (string kw in preferredKeywords)
            {
                var match = all.FirstOrDefault(e => e.prefab != null && e.id.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 && !picks.Contains(e));
                if (match != null) picks.Add(match);
            }
            for (int i = 0; i < all.Count && picks.Count < 12; i++)
            {
                if (all[i].prefab != null && !picks.Contains(all[i])) picks.Add(all[i]);
            }

            var galleryRoot = new GameObject($"{category}_GalleryRoot");
            for (int i = 0; i < picks.Count; i++)
            {
                int col = i % 6;
                int row = i / 6;
                Vector3 pos = new Vector3((col - 2.5f) * 3.4f, 0f, row * 4.5f);
                PlaceGroundedPrefab(picks[i].prefab, galleryRoot.transform, pos, Quaternion.Euler(0f, 180f, 0f));
            }

            EditorSceneManager.SaveScene(scene, scenePath);
            return scenePath;
        }

        private static string CreateMixedGalleryScene(string scenePath, PokedaichienAssetCatalog catalog)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupUrpLightingAndCamera(out Camera cam, new Vector3(0f, 4.5f, -12f));
            cam.transform.LookAt(new Vector3(0f, 1.2f, 2f));

            var root = new GameObject("Characters_Mounts_Dolls_Gallery");
            string[] cats = { "Characters_Fashion", "Mounts", "Dolls" };
            for (int row = 0; row < cats.Length; row++)
            {
                var list = catalog.GetModelsByCategory(cats[row]);
                int count = Mathf.Min(5, list.Count);
                for (int col = 0; col < count; col++)
                {
                    if (list[col].prefab == null) continue;
                    Vector3 pos = new Vector3((col - 2f) * 3.4f, 0f, row * 4.2f);
                    PlaceGroundedPrefab(list[col].prefab, root.transform, pos, Quaternion.Euler(0f, 180f, 0f));
                }
            }

            EditorSceneManager.SaveScene(scene, scenePath);
            return scenePath;
        }

        private static void PlaceGroundedPrefab(GameObject prefab, Transform parent, Vector3 targetPos, Quaternion rot)
        {
            if (prefab == null) return;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (inst == null) return;
            inst.transform.position = targetPos;
            inst.transform.rotation = rot;

            var rends = inst.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                float maxDim = Mathf.Max(b.size.x, b.size.y, b.size.z);
                if (maxDim > 3.2f)
                {
                    float s = 2.2f / maxDim;
                    inst.transform.localScale *= s;
                    b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                }
                inst.transform.position += new Vector3(targetPos.x - b.center.x, -b.min.y, targetPos.z - b.center.z);
            }
        }

        private static void SetupUrpLightingAndCamera(out Camera cam, Vector3 camPos)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = camPos;
            camGo.transform.LookAt(new Vector3(0f, 1f, 0f));
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.10f, 0.16f, 1f);
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1500f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var lightGo = new GameObject("Directional Light");
            lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            light.color = new Color(1f, 0.97f, 0.92f, 1f);
            light.shadows = LightShadows.Soft;
            lightGo.AddComponent<UniversalAdditionalLightData>();

            var fillGo = new GameObject("Fill Light");
            fillGo.transform.rotation = Quaternion.Euler(25f, 145f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.5f;
            fill.color = new Color(0.65f, 0.80f, 1f, 1f);
            fill.shadows = LightShadows.None;
            fillGo.AddComponent<UniversalAdditionalLightData>();

            // Attach URP DefaultVolumeProfile if present
            var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/DefaultVolumeProfile.asset");
            if (volProfile != null)
            {
                var volGo = new GameObject("Global Volume");
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = volProfile;
            }
        }

        private static AnimationClip FindDefaultClip(List<AnimationClip> clips)
        {
            foreach (var c in clips)
            {
                string low = c.name.ToLowerInvariant();
                if (low.Contains("idle") || low.Contains("stand") || low.Contains("wait") || low.Contains("xiuxian"))
                    return c;
            }
            return clips.Count > 0 ? clips[0] : null;
        }

        private static void ParseModelCategoryAndZone(string assetPath, out string category, out string zone)
        {
            string norm = assetPath.Replace('\\', '/');
            zone = string.Empty;
            if (norm.StartsWith("Assets/Effects/VFX_Meshes/", StringComparison.OrdinalIgnoreCase))
            {
                category = "VFX_Meshes";
                return;
            }
            string[] parts = norm.Split('/');
            // Assets/Models/<Category>/<optional Zone>/<file>.glb
            category = parts.Length >= 3 ? parts[2] : "Misc";
            if (parts.Length >= 5)
                zone = parts[3];
        }

        private static void CollectFiles(string rootDir, string ext, List<string> results)
        {
            if (!Directory.Exists(rootDir)) return;
            foreach (string f in Directory.GetFiles(rootDir, "*" + ext, SearchOption.AllDirectories))
            {
                results.Add(f.Replace('\\', '/'));
            }
        }

        private static string SanitizeName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "Clip";
            var sb = new StringBuilder(raw.Length);
            foreach (char ch in raw)
                sb.Append(char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_');
            return sb.ToString();
        }

        private static void EnsureFolder(string folderPath)
        {
            string norm = folderPath.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(norm)) return;
            string[] parts = norm.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        private static void BuildVfxParticlePrefabs()
        {
            string[] vfxMatGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials/Effects_VFX" });
            if (vfxMatGuids.Length == 0) return;

            EnsureFolder("Assets/Prefabs/Effects_VFX");
            int created = 0;

            for (int i = 0; i < vfxMatGuids.Length; i++)
            {
                string matPath = AssetDatabase.GUIDToAssetPath(vfxMatGuids[i]);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) continue;

                string stem = Path.GetFileNameWithoutExtension(matPath);
                string prefabPath = $"Assets/Prefabs/Effects_VFX/{stem}_VFX.prefab";
                if (File.Exists(prefabPath)) continue;

                var go = new GameObject(stem);
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.duration = 1.5f;
                main.loop = true;
                main.startLifetime = 0.85f;
                main.startSpeed = 1.6f;
                main.startSize = 0.8f;
                main.maxParticles = 64;

                var emission = ps.emission;
                emission.rateOverTime = 18f;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.35f;

                var psr = go.GetComponent<ParticleSystemRenderer>();
                psr.sharedMaterial = mat;

                PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                UnityEngine.Object.DestroyImmediate(go);
                created++;

                if (created % 100 == 0)
                    EditorUtility.DisplayProgressBar("Building VFX Particle Prefabs", $"{i + 1}/{vfxMatGuids.Length}", (float)i / vfxMatGuids.Length);
            }

            if (created > 0) AssetDatabase.SaveAssets();
            Debug.Log($"[PokedaichienLibraryBuilder] Built {created} URP ParticleSystem VFX Prefabs in Assets/Prefabs/Effects_VFX/.");
        }

        [Serializable]
        private class AnimatedAvatarsManifestDto
        {
            public AnimatedAvatarItemDto[] avatars = Array.Empty<AnimatedAvatarItemDto>();
        }

        [Serializable]
        private class AnimatedAvatarItemDto
        {
            public string name = string.Empty;
            public string sheetPath = string.Empty;
            public int frameCount = 0;
            public int frameWidth = 0;
            public int frameHeight = 0;
            public float fps = 12f;
        }

        [Serializable]
        private class ValidationReportDto
        {
            public string unityVersion;
            public string timestampUtc;
            public int totalPrefabs;
            public int brokenPrefabs;
            public int totalMaterials;
            public int brokenMaterials;
            public int repairedMaterials;
            public int totalAnimationClips;
            public int totalAudioClips;
            public int totalScenes;
            public int totalTextures;
            public int totalUiSprites;
            public int missingScripts;
            public int missingMeshes;
            public int pinkOrNullRendererMaterials;
            public List<string> issues;
        }
    }
}
