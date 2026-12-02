using UnityEngine;
using UnityEngine.UI;

namespace Pokedaichien.Library
{
    /// <summary>
    /// Plays converted animated avatar PNG sprite sheets on a UI Image or SpriteRenderer.
    /// </summary>
    public class AnimatedAvatarPlayer : MonoBehaviour
    {
        public Sprite[] frames;
        [Min(1f)] public float framesPerSecond = 12f;
        public bool loop = true;
        public bool playOnEnable = true;

        private Image _uiImage;
        private SpriteRenderer _spriteRenderer;
        private float _timer;
        private int _frameIndex;
        private bool _playing;

        private void Awake()
        {
            _uiImage = GetComponent<Image>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            if (playOnEnable)
            {
                _timer = 0f;
                _frameIndex = 0;
                _playing = true;
                ApplyFrame();
            }
        }

        private void Update()
        {
            if (!_playing || frames == null || frames.Length == 0) return;

            _timer += Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(1f, framesPerSecond);
            if (_timer >= frameDuration)
            {
                _timer -= frameDuration;
                _frameIndex++;
                if (_frameIndex >= frames.Length)
                {
                    if (loop) _frameIndex = 0;
                    else
                    {
                        _frameIndex = frames.Length - 1;
                        _playing = false;
                    }
                }
                ApplyFrame();
            }
        }

        public void SetFrames(Sprite[] newFrames, float fps)
        {
            frames = newFrames;
            framesPerSecond = Mathf.Max(1f, fps);
            _frameIndex = 0;
            _timer = 0f;
            _playing = frames != null && frames.Length > 0;
            ApplyFrame();
        }

        private void ApplyFrame()
        {
            if (frames == null || frames.Length == 0) return;
            Sprite sp = frames[Mathf.Clamp(_frameIndex, 0, frames.Length - 1)];
            if (_uiImage != null) _uiImage.sprite = sp;
            if (_spriteRenderer != null) _spriteRenderer.sprite = sp;
        }
    }
}
