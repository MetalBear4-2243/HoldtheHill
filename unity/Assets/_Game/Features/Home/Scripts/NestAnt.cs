using UnityEngine;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// One worker ant of the nest picture: walks a tunnel's waypoints (<c>rooms.json</c> <c>Nest_View.tunnels[].path</c>,
    /// where its feet go) at <see cref="SpeedPixelsPerSecond"/>, rests a moment at each end, turns round and walks
    /// back, facing the way it goes. A carrier holds a seed while it walks from the path's start to its end and
    /// comes back empty. The Home builder makes eight under "Nest World/Ambience"; <see cref="NestAmbience"/>
    /// drives them on unscaled time and stops them with Reduced motion.
    /// </summary>
    /// <remarks>
    /// Crispness: the feet are rounded to a whole nest pixel every frame, and the frames have even sizes with a
    /// centre pivot, so every edge of the sprite lies on the nest's pixel grid (1/32 unit). Nothing is
    /// allocated per frame: the path's lengths are worked out once, in <see cref="Awake"/>.
    /// </remarks>
    [RequireComponent(typeof(SpriteRenderer))]
    public class NestAnt : MonoBehaviour
    {
        /// <summary>Walking speed along the path, in nest pixels per second (slow: the nest is calm).</summary>
        public const float SpeedPixelsPerSecond = 12f;

        /// <summary>Walk-cycle frames per second (rooms.json gives 6 for both ant sheets).</summary>
        public const float FramesPerSecond = 6f;

        private const int PictureWidth = 640;
        private const int PictureHeight = 360;

        [Tooltip("Where the feet go, in nest-picture pixels (origin top-left, y down), in order along the tunnel.")]
        [SerializeField] private Vector2[] _path = new Vector2[0];

        [Tooltip("The walk cycle (Ant_Walk frames), facing right.")]
        [SerializeField] private Sprite[] _walk = new Sprite[0];

        [Tooltip("The walk cycle carrying a seed (Ant_Carry frames), facing right. Empty: this ant never carries.")]
        [SerializeField] private Sprite[] _carry = new Sprite[0];

        [Tooltip("The frame row the feet stand on, from the top of a frame (rooms.json feet_y).")]
        [Min(0)] [SerializeField] private int _feetRow = 9;

        [Tooltip("Where along the path the ant starts, in pixels from the path's first point.")]
        [Min(0f)] [SerializeField] private float _startDistance;

        [Tooltip("True: the ant starts walking toward the path's end; false: toward its start.")]
        [SerializeField] private bool _startForward = true;

        [Tooltip("How long the ant rests at each end of the path before it turns round, in seconds.")]
        [Min(0f)] [SerializeField] private float _restSeconds = 1.5f;

        private SpriteRenderer _renderer;
        private float[] _lengths; // distance from the first point to each point
        private float _distance;
        private int _direction;
        private float _resting;
        private float _frameTime;
        private int _frame;

        /// <summary>The frame shown now.</summary>
        public Sprite CurrentSprite => _renderer != null ? _renderer.sprite : null;

        /// <summary>The path's length in nest pixels.</summary>
        public float PathLength => _lengths != null && _lengths.Length > 0 ? _lengths[_lengths.Length - 1] : 0f;

        private void Awake()
        {
            Restart();
        }

        /// <summary>
        /// Works out the path's lengths and puts the ant at its start place, walking its start way, on its first
        /// frame. Awake calls it; the Home builder calls it in edit mode so the scene shows where each ant starts.
        /// </summary>
        public void Restart()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _lengths = new float[_path.Length];
            for (int i = 1; i < _path.Length; i++)
            {
                _lengths[i] = _lengths[i - 1] + Vector2.Distance(_path[i - 1], _path[i]);
            }
            _distance = Mathf.Clamp(_startDistance, 0f, PathLength);
            _direction = _startForward ? 1 : -1;
            _resting = 0f;
            _frameTime = 0f;
            _frame = 0;
            Place();
        }

        /// <summary>Walks <paramref name="seconds"/> of unscaled time (called by <see cref="NestAmbience"/>).</summary>
        public void Tick(float seconds)
        {
            if (_path.Length < 2 || seconds <= 0f)
            {
                return;
            }

            if (_resting > 0f)
            {
                _resting -= seconds;
                if (_resting <= 0f)
                {
                    _resting = 0f;
                    _direction = -_direction;
                }
                Place();
                return;
            }

            float length = _lengths[_lengths.Length - 1];
            _distance += _direction * SpeedPixelsPerSecond * seconds;
            if (_distance >= length || _distance <= 0f)
            {
                _distance = Mathf.Clamp(_distance, 0f, length);
                _resting = _restSeconds > 0f ? _restSeconds : float.Epsilon;
            }

            int count = Frames.Length;
            if (count > 0)
            {
                float cycle = count / FramesPerSecond;
                _frameTime = Mathf.Repeat(_frameTime + seconds, cycle);
                _frame = Mathf.Min(count - 1, (int)(_frameTime * FramesPerSecond));
            }
            Place();
        }

        /// <summary>
        /// How far the feet stand from the path now, in nest pixels, worked out from where the sprite really is
        /// (its transform), not from the walk state.
        /// </summary>
        public float DistanceFromPath()
        {
            Vector2 feet = FeetPixel;
            float best = float.MaxValue;
            for (int i = 1; i < _path.Length; i++)
            {
                best = Mathf.Min(best, DistanceToSegment(feet, _path[i - 1], _path[i]));
            }
            return best;
        }

        /// <summary>Where the feet stand now, in nest-picture pixels, read back from the transform.</summary>
        public Vector2 FeetPixel
        {
            get
            {
                float height = FrameHeight();
                Vector3 local = transform.localPosition;
                float centreX = local.x * NestCamera.PixelsPerUnit + PictureWidth / 2f;
                float centreY = PictureHeight / 2f - local.y * NestCamera.PixelsPerUnit;
                return new Vector2(centreX, centreY - height / 2f + _feetRow);
            }
        }

        private Sprite[] Frames => _carry.Length > 0 && _direction > 0 ? _carry : _walk;

        // Feet on a whole pixel; the sprite's centre (an even-sized frame, centre pivot) then lies on a pixel edge.
        private void Place()
        {
            if (_path.Length < 2)
            {
                return;
            }

            int segment = 1;
            while (segment < _path.Length - 1 && _lengths[segment] < _distance)
            {
                segment++;
            }
            Vector2 from = _path[segment - 1];
            Vector2 to = _path[segment];
            float span = _lengths[segment] - _lengths[segment - 1];
            float t = span > 0f ? (_distance - _lengths[segment - 1]) / span : 0f;
            Vector2 feet = Vector2.Lerp(from, to, Mathf.Clamp01(t));

            int feetX = Mathf.RoundToInt(feet.x);
            int feetY = Mathf.RoundToInt(feet.y);
            float height = FrameHeight();
            float centreY = feetY - _feetRow + height / 2f;
            transform.localPosition = new Vector3(
                (feetX - PictureWidth / 2f) / NestCamera.PixelsPerUnit,
                (PictureHeight / 2f - centreY) / NestCamera.PixelsPerUnit,
                0f);

            if (_renderer == null)
            {
                return;
            }
            float dx = (to.x - from.x) * _direction;
            if (dx < 0f)
            {
                _renderer.flipX = true;
            }
            else if (dx > 0f)
            {
                _renderer.flipX = false;
            }

            Sprite[] frames = Frames;
            if (frames.Length > 0)
            {
                Sprite sprite = frames[Mathf.Min(_frame, frames.Length - 1)];
                if (_renderer.sprite != sprite)
                {
                    _renderer.sprite = sprite;
                }
            }
        }

        private float FrameHeight()
        {
            return _walk.Length > 0 && _walk[0] != null ? _walk[0].rect.height : 10f;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;
            float t = lengthSquared > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSquared) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
