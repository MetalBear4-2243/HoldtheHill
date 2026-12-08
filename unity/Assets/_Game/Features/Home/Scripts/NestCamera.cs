using System;
using HoldTheHill.Core.Settings;
using UnityEngine;

namespace HoldTheHill.Features.Home
{
    /// <summary>
    /// The Home camera's glide between the nest view and a room: <see cref="GlideTo"/> slides the camera from
    /// the nest view to the room's framing in <see cref="GlideSeconds"/>, eased in and out, on unscaled time;
    /// <see cref="GlideHome"/> slides it back. The room's own painting then cross-fades in over the nest
    /// (<see cref="NestHome"/> opens the room screen when the glide arrives; the kit fades it in over 0.15 s).
    /// With Reduced motion on, the camera does not move: <c>arrived</c> is called at once.
    /// </summary>
    /// <remarks>
    /// Crispness: the Pixel Perfect Camera fixes the zoom (640x360 at a whole-number scale), and the nest art is
    /// never magnified (spec), so the glide is a move only, no zoom. Every frame the camera sits on a whole
    /// nest pixel (1/32 unit, exact in floating point), so every sprite stays on the same screen-pixel grid
    /// and nothing shimmers. The room's framing is a whole-pixel offset written by the Home builder from
    /// <c>rooms.json</c>. Nothing is allocated per frame.
    /// </remarks>
    public class NestCamera : MonoBehaviour
    {
        /// <summary>How long the camera takes between the nest view and a room.</summary>
        public const float GlideSeconds = 0.5f;

        /// <summary>Nest pixels per world unit (the art's Pixels Per Unit).</summary>
        public const int PixelsPerUnit = 32;

        [Tooltip("The four room hotspots, for each room's framing.")]
        [SerializeField] private NestRoomHotspot[] _hotspots = new NestRoomHotspot[0];

        private Vector3 _home;
        private Vector2Int _framing;
        private float _progress;  // 0 at the nest view, 1 at the room's framing
        private int _direction;   // +1 gliding in, -1 gliding home, 0 still
        private Action _arrived;

        /// <summary>True from a <see cref="GlideTo"/> or <see cref="GlideHome"/> call until its <c>arrived</c>.</summary>
        public bool IsGliding => _direction != 0;

        /// <summary>Where the camera stands for the whole nest view.</summary>
        public Vector3 HomePosition => _home;

        /// <summary>The camera is at the nest view and still.</summary>
        public bool IsHome => _direction == 0 && _progress <= 0f;

        /// <summary>Reduced motion from the saved settings (Bootstrap); off while Bootstrap is not loaded yet.</summary>
        public static bool ReducedMotion
        {
            get
            {
                GameSettingsBridge bridge = GameSettingsBridge.Current;
                return bridge != null && bridge.Host != null && bridge.Host.Model.ReducedMotion;
            }
        }

        private void Awake()
        {
            _home = transform.position;
        }

        /// <summary>
        /// Glides to the room's framing, then calls <paramref name="arrived"/>. With Reduced motion on, the camera
        /// stays where it is and <paramref name="arrived"/> is called at once. A glide already running is replaced
        /// (its <c>arrived</c> is not called).
        /// </summary>
        public void GlideTo(NestRoom room, Action arrived)
        {
            _framing = FramingOf(room);
            _arrived = arrived;
            if (ReducedMotion)
            {
                Arrive();
                return;
            }
            _direction = 1;
            Tick(0f);
        }

        /// <summary>
        /// Glides back to the nest view from wherever the camera is (part-way through a glide in, it turns round),
        /// then calls <paramref name="arrived"/>. With Reduced motion on, it is at the nest view at once.
        /// </summary>
        public void GlideHome(Action arrived)
        {
            _arrived = arrived;
            if (ReducedMotion)
            {
                _progress = 0f;
                Place();
                Arrive();
                return;
            }
            _direction = -1;
            Tick(0f);
        }

        /// <summary>Puts the camera on the room's framing with no glide (coming back from a level).</summary>
        public void JumpTo(NestRoom room)
        {
            _framing = FramingOf(room);
            _progress = 1f;
            _direction = 0;
            _arrived = null;
            Place();
        }

        /// <summary>
        /// The camera's offset from the nest view, in whole nest pixels, at <paramref name="progress"/> (0 to 1) of
        /// the glide toward <paramref name="framing"/>: eased in and out (smoothstep), rounded to whole pixels.
        /// </summary>
        public static Vector2Int GlideOffset(Vector2Int framing, float progress)
        {
            float t = Mathf.Clamp01(progress);
            float eased = t * t * (3f - 2f * t);
            return new Vector2Int(Mathf.RoundToInt(framing.x * eased), Mathf.RoundToInt(framing.y * eased));
        }

        private void Update()
        {
            if (_direction != 0)
            {
                Tick(Time.unscaledDeltaTime);
            }
        }

        private void Tick(float seconds)
        {
            _progress = Mathf.Clamp01(_progress + _direction * seconds / GlideSeconds);
            Place();
            if ((_direction > 0 && _progress >= 1f) || (_direction < 0 && _progress <= 0f))
            {
                Arrive();
            }
        }

        private void Arrive()
        {
            _direction = 0;
            Action arrived = _arrived;
            _arrived = null;
            if (arrived != null)
            {
                arrived();
            }
        }

        private void Place()
        {
            Vector2Int offset = GlideOffset(_framing, _progress);
            transform.position = new Vector3(_home.x + (float)offset.x / PixelsPerUnit, _home.y + (float)offset.y / PixelsPerUnit, _home.z);
        }

        private Vector2Int FramingOf(NestRoom room)
        {
            for (int i = 0; i < _hotspots.Length; i++)
            {
                if (_hotspots[i] != null && _hotspots[i].Room == room)
                {
                    return _hotspots[i].Framing;
                }
            }
            return Vector2Int.zero;
        }
    }
}
