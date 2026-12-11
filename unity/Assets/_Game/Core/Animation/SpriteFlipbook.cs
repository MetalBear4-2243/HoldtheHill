using UnityEngine;

namespace HoldTheHill.Core.Animation
{
    /// <summary>
    /// Plays a looping row of sprites on one <see cref="SpriteRenderer"/>, at a fixed time per frame.
    /// No Animator: the frames and their timing come from the sheet (see AlphaSpritesBuilder). Runs on
    /// scaled time, so a paused game holds the frame.
    /// </summary>
    [DisallowMultipleComponent]
    public class SpriteFlipbook : MonoBehaviour
    {
        [Tooltip("The renderer to animate. Empty means the one on this object.")]
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("The loop, in order.")]
        [SerializeField] private Sprite[] _frames = System.Array.Empty<Sprite>();

        [Tooltip("Seconds each frame shows (the sheet's frame duration).")]
        [SerializeField, Min(0.01f)] private float _frameSeconds = 0.1f;

        [Tooltip("Start each copy on a random frame, so a crowd does not step in time.")]
        [SerializeField] private bool _randomStart = true;

        private float _clock;
        private int _shown = -1;
        private bool _held;

        /// <summary>How many frames the loop has.</summary>
        public int FrameCount => _frames != null ? _frames.Length : 0;

        /// <summary>
        /// While held, the loop keeps time but leaves the sprite alone, so a one-shot row (a hurt
        /// flash) can show over it without the walk starting again from a new frame. Released, it
        /// shows its current frame at once.
        /// </summary>
        public bool Held
        {
            get => _held;
            set
            {
                if (_held == value)
                {
                    return;
                }

                _held = value;
                if (!_held)
                {
                    _shown = -1;
                    Show();
                }
            }
        }

        /// <summary>The loop being played.</summary>
        public Sprite[] Frames => _frames;

        /// <summary>Seconds each frame shows.</summary>
        public float FrameSeconds => _frameSeconds;

        /// <summary>
        /// Swaps the loop (a tower taking its kingdom's look). Keeps the clock inside the new loop
        /// and shows the new frame at once, unless the loop is held.
        /// </summary>
        public void SetFrames(Sprite[] frames, float frameSeconds)
        {
            _frames = frames ?? System.Array.Empty<Sprite>();
            _frameSeconds = Mathf.Max(0.01f, frameSeconds);
            int count = FrameCount;
            _clock = count > 0 ? _clock % (count * _frameSeconds) : 0f;
            _shown = -1;
            if (!_held && isActiveAndEnabled)
            {
                if (_renderer == null)
                {
                    _renderer = GetComponent<SpriteRenderer>();
                }

                Show();
            }
        }

        private void Awake()
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }
        }

        private void OnEnable()
        {
            _clock = _randomStart && FrameCount > 1 ? Random.Range(0f, FrameCount * _frameSeconds) : 0f;
            _shown = -1;
            Show();
        }

        private void Update()
        {
            int count = FrameCount;
            if (count == 0)
            {
                return;
            }

            // Kept inside one loop, so a long run never loses float precision.
            _clock = (_clock + Time.deltaTime) % (count * _frameSeconds);
            if (!_held)
            {
                Show();
            }
        }

        private void Show()
        {
            int count = FrameCount;
            if (_renderer == null || count == 0)
            {
                return;
            }

            int index = Mathf.Clamp((int)(_clock / _frameSeconds), 0, count - 1);
            if (index != _shown && _frames[index] != null)
            {
                _shown = index;
                _renderer.sprite = _frames[index];
            }
        }
    }
}
