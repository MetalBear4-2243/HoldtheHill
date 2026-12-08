using System.Collections.Generic;
using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Hazards
{
    /// <summary>
    /// A gust that rips across one strip of the map. It is placed at the strip's height; the band
    /// shows for a warning spell (time to burrow), then the gust blows once: every enemy in the band
    /// is pushed back along the road, and every tower in it that is not burrowed misses for a while.
    /// </summary>
    [DisallowMultipleComponent]
    public class WindGust : MonoBehaviour
    {
        [Tooltip("Seconds the band shows before the gust blows. Time enough to burrow.")]
        [SerializeField, Min(0f)] private float _warningSeconds = 2f;

        [Tooltip("Half the band's height in world units. 1.5 makes a band 3 tiles tall.")]
        [SerializeField, Min(0.1f)] private float _bandHalfHeight = 1.5f;

        [Tooltip("How far each enemy in the band is pushed back along the road, in world units.")]
        [SerializeField, Min(0f)] private float _knockback = 1.5f;

        [Tooltip("Seconds every unburrowed tower in the band keeps missing.")]
        [SerializeField, Min(0.1f)] private float _missSeconds = 5f;

        [Tooltip("Seconds the band stays, fading, after the gust has blown.")]
        [SerializeField, Min(0f)] private float _fadeSeconds = 0.8f;

        [Tooltip("The band's picture (art: hazard_gust_streak). Stretched to the band's height; fades in over the warning.")]
        [SerializeField] private SpriteRenderer _band;

        [Tooltip("How opaque the band is at its strongest.")]
        [SerializeField, Range(0f, 1f)] private float _peakAlpha = 0.4f;

        [Tooltip("The band's frames while it warns (dashed edges and arrows: the area to burrow in). Empty: the band plays its blow frames throughout.")]
        [SerializeField] private Sprite[] _warnFrames = new Sprite[0];

        [SerializeField, Min(0.01f)] private float _warnFrameSeconds = 0.14f;

        private SpriteFlipbook _flipbook;
        private Sprite[] _blowFrames;
        private float _blowFrameSeconds;

        private readonly List<BasicEnemy> _pushed = new List<BasicEnemy>();
        private float _age;
        private bool _blown;

        /// <summary>True once the gust has blown.</summary>
        public bool Blown => _blown;

        /// <summary>True when a thing at height <paramref name="y"/> is inside a band centred on <paramref name="bandY"/>.</summary>
        public static bool InBand(float y, float bandY, float halfHeight)
        {
            return Mathf.Abs(y - bandY) <= halfHeight;
        }

        private void Start()
        {
            if (_band != null)
            {
                // The band's sprite is drawn one unit tall; it is stretched to the band's real height.
                // A tiled sprite (the leaf-streak art) is laid out in rows instead, at its own pixel size.
                if (_band.drawMode == SpriteDrawMode.Tiled)
                {
                    _band.size = new Vector2(_band.size.x, _bandHalfHeight * 2f / Mathf.Max(0.0001f, _band.transform.localScale.y));
                }
                else
                {
                    Vector3 scale = _band.transform.localScale;
                    scale.y = _bandHalfHeight * 2f;
                    _band.transform.localScale = scale;
                }
                // The band crosses the whole map whatever x the schedule gave.
                Vector3 centre = _band.transform.position;
                centre.x = 0f;
                _band.transform.position = centre;
                SetAlpha(0f);

                // The warning shows the strip's edges (VC 6, 12-08); the streaks come when it blows.
                _flipbook = _band.GetComponent<SpriteFlipbook>();
                if (_flipbook != null && _warnFrames != null && _warnFrames.Length > 0)
                {
                    _blowFrames = _flipbook.Frames;
                    _blowFrameSeconds = _flipbook.FrameSeconds;
                    _flipbook.SetFrames(_warnFrames, _warnFrameSeconds);
                }
            }

            HazardAnnouncer.Warn(HazardKind.WindGust, _warningSeconds, transform.position);
        }

        private void Update()
        {
            _age += Time.deltaTime;

            if (!_blown && _age >= _warningSeconds)
            {
                _blown = true;
                if (_flipbook != null && _blowFrames != null && _blowFrames.Length > 0)
                {
                    _flipbook.SetFrames(_blowFrames, _blowFrameSeconds);
                }

                Blow();
                HazardAnnouncer.Start(HazardKind.WindGust, transform.position);
            }

            if (_blown)
            {
                float left = _fadeSeconds > 0f ? 1f - (_age - _warningSeconds) / _fadeSeconds : 0f;
                SetAlpha(_peakAlpha * Mathf.Clamp01(left));
                if (_age >= _warningSeconds + _fadeSeconds)
                {
                    Destroy(gameObject);
                }
            }
            else
            {
                SetAlpha(_peakAlpha * (_warningSeconds > 0f ? Mathf.Clamp01(_age / _warningSeconds) : 1f));
            }
        }

        private void SetAlpha(float alpha)
        {
            if (_band == null)
            {
                return;
            }

            Color colour = _band.color;
            colour.a = alpha;
            _band.color = colour;
        }

        private void Blow()
        {
            float bandY = transform.position.y;

            // Collect first: a push moves enemies while the registry is read.
            _pushed.Clear();
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (enemy != null && enemy.IsActive && InBand(enemy.transform.position.y, bandY, _bandHalfHeight))
                {
                    _pushed.Add(enemy);
                }
            }

            for (int i = 0; i < _pushed.Count; i++)
            {
                _pushed[i].Knockback(_knockback);
            }

            IReadOnlyList<Tower> towers = TowerRegistry.All;
            for (int i = 0; i < towers.Count; i++)
            {
                Tower tower = towers[i];
                if (tower != null && !tower.Burrowed && InBand(tower.transform.position.y, bandY, _bandHalfHeight))
                {
                    tower.Miss(_missSeconds);
                }
            }
        }
    }
}
