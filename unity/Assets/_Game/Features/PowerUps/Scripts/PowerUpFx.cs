using UnityEngine;

namespace HoldTheHill.Features.PowerUps
{
    /// <summary>
    /// The picture a used power-up leaves for a moment: a sprite that grows and fades (a burst on a
    /// bug, the Queen or a tower), or one that sits on a tower and breathes for as long as the
    /// power-up lasts (the Frenzy ring, the Hard Shell cap). Made in code by <see cref="LevelPowerUps"/>;
    /// removes itself when its time is up or the thing it follows is gone.
    /// </summary>
    [DisallowMultipleComponent]
    public class PowerUpFx : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Transform _follow;
        private bool _hasFollow;
        private Vector3 _offset;
        private Color _color;
        private float _seconds;
        private float _fromScale;
        private float _toScale;
        private bool _lasting;
        private float _age;

        /// <summary>Which power-up this picture belongs to.</summary>
        public PowerUpKind Kind { get; private set; }

        /// <summary>
        /// Shows <paramref name="sprite"/> at <paramref name="position"/> for <paramref name="seconds"/>.
        /// A burst grows from <paramref name="fromScale"/> to <paramref name="toScale"/> (world units
        /// across) and fades out; a <paramref name="lasting"/> one stays at <paramref name="fromScale"/>,
        /// breathing a little, and fades only at the end. With <paramref name="follow"/> it stays on that object.
        /// </summary>
        public static PowerUpFx Spawn(PowerUpKind kind, Sprite sprite, Color color, Vector3 position, Transform follow,
            Transform parent, float seconds, float fromScale, float toScale, bool lasting, int sortingOrder)
        {
            if (sprite == null || seconds <= 0f)
            {
                return null;
            }

            var go = new GameObject("PowerUpFx_" + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var fx = go.AddComponent<PowerUpFx>();
            fx.Kind = kind;
            fx._renderer = go.AddComponent<SpriteRenderer>();
            fx._renderer.sprite = sprite;
            fx._renderer.color = color;
            fx._renderer.sortingOrder = sortingOrder;
            fx._follow = follow;
            fx._hasFollow = follow != null;
            fx._offset = follow != null ? position - follow.position : Vector3.zero;
            fx._color = color;
            fx._seconds = seconds;
            // Scales are world units across; the sprite's own width is divided out.
            float width = Mathf.Max(0.01f, sprite.bounds.size.x);
            fx._fromScale = fromScale / width;
            fx._toScale = toScale / width;
            fx._lasting = lasting;
            fx.Show();
            return fx;
        }

        private Sprite[] _frames;
        private float _frameSeconds;

        /// <summary>
        /// Gives the effect its own frames: a burst plays them once over its life, a lasting effect
        /// loops them. The effect is then drawn at the art's own pixel size (no growing), and only
        /// fades at the very end.
        /// </summary>
        public void SetFrames(Sprite[] frames, float frameSeconds)
        {
            if (frames == null || frames.Length == 0)
            {
                return;
            }

            _frames = frames;
            _frameSeconds = Mathf.Max(0.01f, frameSeconds);
            if (!_lasting)
            {
                // Long enough to show every frame once.
                _seconds = Mathf.Max(_seconds, _frames.Length * _frameSeconds);
            }

            Show();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _seconds || (_hasFollow && _follow == null))
            {
                Destroy(gameObject);
                return;
            }

            Show();
        }

        private void Show()
        {
            if (_hasFollow && _follow != null)
            {
                transform.position = _follow.position + _offset;
            }

            float share = Mathf.Clamp01(_age / _seconds);
            Color color = _color;
            float scale;
            if (_frames != null)
            {
                int index = (int)(_age / _frameSeconds);
                index = _lasting ? index % _frames.Length : Mathf.Min(index, _frames.Length - 1);
                if (_frames[index] != null)
                {
                    _renderer.sprite = _frames[index];
                }

                color.a = _lasting ? Mathf.Clamp01((_seconds - _age) / 0.5f) : Mathf.Clamp01((1f - share) / 0.2f);
                transform.localScale = Vector3.one;
                _renderer.color = color;
                return;
            }

            if (_lasting)
            {
                // Breathes twice a second so it reads as "still running"; fades over the last half second.
                scale = _fromScale * (1f + 0.08f * Mathf.Sin(_age * Mathf.PI * 4f));
                color.a *= Mathf.Clamp01((_seconds - _age) / 0.5f);
            }
            else
            {
                scale = Mathf.Lerp(_fromScale, _toScale, share);
                color.a *= 1f - share;
            }

            transform.localScale = new Vector3(scale, scale, 1f);
            _renderer.color = color;
        }
    }
}
