using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Pokedaichien.Library
{
    /// <summary>
    /// Interactive Unity 6 Runtime 3D Asset Library Browser for inspecting all converted
    /// Pokemon, Characters/Fashion, Mounts, Dolls, Maps, VFX, Animations, and Audio.
    /// </summary>
    public class PokedaichienShowcaseBrowser : MonoBehaviour
    {
        public PokedaichienAssetCatalog catalog;
        public Transform stageRoot;
        public Camera orbitCamera;
        public AudioSource audioSource;
        public string defaultCategory = "Pokemon";
        public bool autoRotate = true;
        public float autoRotateSpeed = 18f;

        private List<string> _categories = new List<string>();
        private int _catIndex;
        private List<PokedaichienAssetCatalog.ModelEntry> _filtered = new List<PokedaichienAssetCatalog.ModelEntry>();
        private int _selectedIndex = -1;
        private string _searchQuery = string.Empty;
        private Vector2 _listScroll;
        private Vector2 _audioScroll;
        private bool _showAudioPanel;

        private GameObject _currentInstance;
        private PokedaichienAssetMetadata _currentMeta;

        private float _yaw = 180f;
        private float _pitch = 16f;
        private float _distance = 4.2f;
        private Vector3 _focusPoint = new Vector3(0f, 1f, 0f);
        private Vector2 _lastMousePos;
        private bool _draggingOrbit;

        private void Start()
        {
            if (orbitCamera == null) orbitCamera = Camera.main;
            if (stageRoot == null)
            {
                var go = new GameObject("ShowcaseStageRoot");
                stageRoot = go.transform;
            }
            if (audioSource == null)
            {
                audioSource = gameObject.GetComponent<AudioSource>();
                if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            }

            RefreshCategories();
            if (_filtered.Count > 0)
                SelectModel(0);
        }

        private void RefreshCategories()
        {
            _categories = catalog != null ? catalog.GetCategories() : new List<string>();
            _catIndex = 0;
            for (int i = 0; i < _categories.Count; i++)
            {
                if (string.Equals(_categories[i], defaultCategory, StringComparison.OrdinalIgnoreCase))
                {
                    _catIndex = i;
                    break;
                }
            }
            RebuildFilter();
        }

        private void RebuildFilter()
        {
            _filtered.Clear();
            if (catalog == null || _categories.Count == 0) return;
            string cat = _categories[Mathf.Clamp(_catIndex, 0, _categories.Count - 1)];
            string q = (_searchQuery ?? string.Empty).Trim();

            for (int i = 0; i < catalog.models.Count; i++)
            {
                var m = catalog.models[i];
                if (!string.Equals(m.category, cat, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrEmpty(q) &&
                    (m.id == null || m.id.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) &&
                    (m.zone == null || m.zone.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0))
                    continue;
                _filtered.Add(m);
            }
        }

        public void SelectModel(int index)
        {
            if (index < 0 || index >= _filtered.Count) return;
            _selectedIndex = index;
            var entry = _filtered[index];

            if (_currentInstance != null)
                Destroy(_currentInstance);

            if (entry.prefab == null) return;

            _currentInstance = Instantiate(entry.prefab, stageRoot);
            _currentInstance.name = entry.id;
            _currentInstance.transform.localPosition = Vector3.zero;
            _currentInstance.transform.localRotation = Quaternion.identity;

            _currentMeta = _currentInstance.GetComponent<PokedaichienAssetMetadata>();
            if (_currentMeta != null)
                _currentMeta.PlayDefaultAnimation();

            FrameCurrentInstance();
        }

        private void FrameCurrentInstance()
        {
            if (_currentInstance == null) return;
            var renderers = _currentInstance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                _focusPoint = Vector3.up;
                _distance = 4f;
                return;
            }

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);

            // Ground bottom onto Y = 0
            Vector3 offset = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            _currentInstance.transform.position += offset;
            b.center += offset;

            _focusPoint = b.center;
            float radius = Mathf.Max(0.35f, b.extents.magnitude);
            _distance = Mathf.Clamp(radius * 2.6f, 1.2f, 220f);
            _yaw = 180f;
            _pitch = radius > 15f ? 32f : 16f;
        }

        private void Update()
        {
            HandleCameraInput();

            if (autoRotate && _currentInstance != null && !_draggingOrbit)
            {
                string cat = _categories.Count > 0 ? _categories[_catIndex] : string.Empty;
                if (!cat.StartsWith("Maps_Complete", StringComparison.OrdinalIgnoreCase))
                    _yaw += autoRotateSpeed * Time.deltaTime;
            }

            if (orbitCamera != null)
            {
                Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
                orbitCamera.transform.position = _focusPoint + rot * new Vector3(0f, 0f, -_distance);
                orbitCamera.transform.LookAt(_focusPoint);
            }
        }

        private void HandleCameraInput()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pos = mouse.position.ReadValue();
            bool inUiPanel = pos.x < 330f || (_showAudioPanel && pos.x > Screen.width - 300f);

            if (mouse.leftButton.wasPressedThisFrame && !inUiPanel)
            {
                _draggingOrbit = true;
                _lastMousePos = pos;
            }
            if (mouse.leftButton.wasReleasedThisFrame)
                _draggingOrbit = false;

            if (_draggingOrbit)
            {
                Vector2 delta = pos - _lastMousePos;
                _lastMousePos = pos;
                _yaw += delta.x * 0.35f;
                _pitch = Mathf.Clamp(_pitch - delta.y * 0.35f, -30f, 82f);
            }

            if (!inUiPanel)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    float factor = scroll > 0 ? 0.88f : 1.14f;
                    _distance = Mathf.Clamp(_distance * factor, 0.5f, 400f);
                }
            }
#endif
        }

        private void OnGUI()
        {
            if (catalog == null)
            {
                GUI.Box(new Rect(12, 12, 420, 70),
                    "Pokedaichien Asset Catalog chưa được gán.\nMở menu: Pokedaichien -> 1. Build All Prefabs, Animations, Catalog & Scenes");
                return;
            }

            // Left Asset Browser Panel
            GUILayout.BeginArea(new Rect(10, 10, 315, Screen.height - 20), GUI.skin.box);
            GUILayout.Label($"<b>POKEDAICHIEN UNITY 6 LIBRARY</b>", new GUIStyle(GUI.skin.label) { richText = true, fontSize = 14 });
            GUILayout.Label($"Models: {catalog.models.Count} | Audio: {catalog.audioClips.Count} | DBs: {catalog.databases.Count}");

            // Category Switcher
            if (_categories.Count > 0)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("<", GUILayout.Width(28)))
                {
                    _catIndex = (_catIndex - 1 + _categories.Count) % _categories.Count;
                    RebuildFilter();
                    if (_filtered.Count > 0) SelectModel(0);
                }
                GUILayout.Label($"{_categories[_catIndex]} ({_filtered.Count})", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
                if (GUILayout.Button(">", GUILayout.Width(28)))
                {
                    _catIndex = (_catIndex + 1) % _categories.Count;
                    RebuildFilter();
                    if (_filtered.Count > 0) SelectModel(0);
                }
                GUILayout.EndHorizontal();
            }

            // Search bar
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search:", GUILayout.Width(50));
            string nextQ = GUILayout.TextField(_searchQuery);
            if (nextQ != _searchQuery)
            {
                _searchQuery = nextQ;
                RebuildFilter();
            }
            GUILayout.EndHorizontal();

            // Controls
            GUILayout.BeginHorizontal();
            autoRotate = GUILayout.Toggle(autoRotate, "Rotate", GUILayout.Width(70));
            _showAudioPanel = GUILayout.Toggle(_showAudioPanel, "Audio Panel", GUILayout.Width(100));
            if (GUILayout.Button("Reset Cam")) FrameCurrentInstance();
            GUILayout.EndHorizontal();

            // Selected model info + animation controls
            if (_currentMeta != null)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label($"Model: {_currentMeta.displayName}");
                GUILayout.Label($"Verts: {_currentMeta.vertexCount:N0} | Mats: {_currentMeta.materialCount} | Anims: {_currentMeta.AnimationCount}");
                if (_currentMeta.AnimationCount > 0)
                {
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Prev Anim")) _currentMeta.PlayPreviousAnimation();
                    if (GUILayout.Button("Next Anim")) _currentMeta.PlayNextAnimation();
                    GUILayout.EndHorizontal();
                    GUILayout.Label($"Playing: {_currentMeta.CurrentAnimationName}");
                }
                GUILayout.EndVertical();
            }

            // Model list (paginated virtual window up to 250 items shown cleanly)
            _listScroll = GUILayout.BeginScrollView(_listScroll);
            int maxShow = Mathf.Min(_filtered.Count, 250);
            for (int i = 0; i < maxShow; i++)
            {
                var item = _filtered[i];
                string label = string.IsNullOrEmpty(item.zone) ? item.id : $"[{item.zone}] {item.id}";
                GUI.color = (i == _selectedIndex) ? Color.cyan : Color.white;
                if (GUILayout.Button(label, new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft }))
                    SelectModel(i);
            }
            GUI.color = Color.white;
            if (_filtered.Count > maxShow)
                GUILayout.Label($"... {_filtered.Count - maxShow} more (use Search to filter)");
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // Right Audio Panel
            if (_showAudioPanel)
            {
                GUILayout.BeginArea(new Rect(Screen.width - 295, 10, 285, Screen.height - 20), GUI.skin.box);
                GUILayout.Label("<b>AUDIO LIBRARY (BGM & SFX)</b>", new GUIStyle(GUI.skin.label) { richText = true });
                if (GUILayout.Button("Stop Audio") && audioSource != null) audioSource.Stop();
                _audioScroll = GUILayout.BeginScrollView(_audioScroll);
                int maxAudio = Mathf.Min(catalog.audioClips.Count, 150);
                for (int i = 0; i < maxAudio; i++)
                {
                    var a = catalog.audioClips[i];
                    if (GUILayout.Button($"[{a.category}] {a.id}", new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleLeft }))
                    {
                        if (audioSource != null && a.clip != null)
                        {
                            audioSource.clip = a.clip;
                            audioSource.loop = string.Equals(a.category, "BGM", StringComparison.OrdinalIgnoreCase);
                            audioSource.Play();
                        }
                    }
                }
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
        }
    }
}
