using UnityEngine;

namespace Pokedaichien.Library
{
    /// <summary>
    /// Metadata and playback helper attached to every converted 3D Prefab in Pokedaichien_Unity.
    /// Preserves original source identity, category, animations, and geometry stats.
    /// </summary>
    [DisallowMultipleComponent]
    public class PokedaichienAssetMetadata : MonoBehaviour
    {
        public string assetId;
        public string displayName;
        public string category;
        public string zone;
        public string sourceGlbPath;
        public string[] animationNames;
        public AnimationClip[] animationClips;
        public bool isSkinned;
        public int vertexCount;
        public int materialCount;

        private Animation _legacyAnim;
        private Animator _animator;
        private int _currentAnimIndex = -1;

        private void Awake()
        {
            _legacyAnim = GetComponentInChildren<Animation>(true);
            _animator = GetComponentInChildren<Animator>(true);
        }

        public int AnimationCount => animationClips != null ? animationClips.Length : 0;

        public string CurrentAnimationName =>
            (animationNames != null && _currentAnimIndex >= 0 && _currentAnimIndex < animationNames.Length)
                ? animationNames[_currentAnimIndex]
                : "None";

        public void PlayDefaultAnimation()
        {
            if (animationNames == null || animationNames.Length == 0) return;

            for (int i = 0; i < animationNames.Length; i++)
            {
                string low = (animationNames[i] ?? string.Empty).ToLowerInvariant();
                if (low.Contains("idle") || low.Contains("stand") || low.Contains("wait") || low.Contains("xiuxian"))
                {
                    PlayAnimationByIndex(i);
                    return;
                }
            }
            PlayAnimationByIndex(0);
        }

        public void PlayAnimationByIndex(int index)
        {
            if (animationClips == null || animationClips.Length == 0) return;
            index = ((index % animationClips.Length) + animationClips.Length) % animationClips.Length;
            _currentAnimIndex = index;

            AnimationClip clip = animationClips[index];
            if (clip == null) return;

            if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.enabled = true;
                _animator.Play(clip.name, 0, 0f);
                return;
            }

            if (_legacyAnim == null) _legacyAnim = GetComponentInChildren<Animation>(true);
            if (_legacyAnim != null)
            {
                if (_legacyAnim.GetClip(clip.name) == null)
                {
                    clip.legacy = true;
                    _legacyAnim.AddClip(clip, clip.name);
                }
                _legacyAnim.Play(clip.name);
            }
        }

        public void PlayNextAnimation()
        {
            if (AnimationCount <= 0) return;
            PlayAnimationByIndex(_currentAnimIndex + 1);
        }

        public void PlayPreviousAnimation()
        {
            if (AnimationCount <= 0) return;
            PlayAnimationByIndex(_currentAnimIndex - 1);
        }
    }
}
