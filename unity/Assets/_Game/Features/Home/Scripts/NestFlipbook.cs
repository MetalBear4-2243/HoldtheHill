using UnityEngine;
using UnityEngine.UI;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// A slow looping sprite animation laid exactly over a thing baked into a painting: a lantern's flame, the
    /// Queen's breath. Frame 0 is the baked picture, so the overlay never shows a seam. Shows its frames on a
    /// <see cref="SpriteRenderer"/> (the nest picture) or a uGUI <see cref="Image"/> (a room painting).
    /// <see cref="NestAmbience"/> drives it on unscaled time, and only while it is active.
    /// </summary>
    public class NestFlipbook : MonoBehaviour
    {
        [Tooltip("The frames, in order; frame 0 matches the painting under it.")]
        [SerializeField] private Sprite[] _frames = new Sprite[0];

        [Tooltip("Seconds for one whole loop of the frames.")]
        [Min(0.1f)] [SerializeField] private float _period = 3f;

        [Tooltip("Where in its loop this one starts (0 to 1), so lanterns side by side do not flicker together.")]
        [Range(0f, 1f)] [SerializeField] private float _phase;

        [Tooltip("Shows the frames in the nest picture (or leave empty and set Image).")]
        [SerializeField] private SpriteRenderer _renderer;

        [Tooltip("Shows the frames in a room painting on the kit canvas (or leave empty and set Renderer).")]
        [SerializeField] private Image _image;

        private float _time = -1f;

        /// <summary>Seconds for one whole loop.</summary>
        public float Period => _period;

        /// <summary>The frame shown now.</summary>
        public Sprite CurrentSprite => _renderer != null ? _renderer.sprite : _image != null ? _image.sprite : null;

        /// <summary>Moves the loop on by <paramref name="seconds"/> of unscaled time.</summary>
        public void Tick(float seconds)
        {
            if (_frames.Length == 0)
            {
                return;
            }
            if (_time < 0f)
            {
                _time = _phase * _period;
            }
            _time = Mathf.Repeat(_time + seconds, _period);
            Show(_frames[Mathf.Min(_frames.Length - 1, (int)(_time / _period * _frames.Length))]);
        }

        private void Show(Sprite sprite)
        {
            if (_renderer != null)
            {
                if (_renderer.sprite != sprite)
                {
                    _renderer.sprite = sprite;
                }
            }
            else if (_image != null && _image.sprite != sprite)
            {
                _image.sprite = sprite;
            }
        }
    }
}
