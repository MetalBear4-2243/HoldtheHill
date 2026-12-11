using System.Collections.Generic;
using HoldTheHill.Core.Animation;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// Sticky sap left on the floor where the Sap Ant's glob lands. It splats out (the sheet's Hit
    /// row), stays as a puddle, and slows every ground enemy standing in it; then it fades and goes.
    /// A wasp flies over it (the wasp rule). Spawned as the sap shot's hit effect.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public class SapPuddle : MonoBehaviour
    {
        private const string EffectName = "Sap";
        private const string OverlayKind = "Sap";

        [Header("Sap")]
        [Tooltip("Enemies whose centre is this close to the puddle's centre are stuck in it, in world units.")]
        [SerializeField, Min(0.05f)] private float _radius = 0.35f;

        [Tooltip("Movement speed while in the sap. 0.5 is half speed.")]
        [SerializeField, Range(0.05f, 1f)] private float _slowMultiplier = 0.5f;

        [Tooltip("Seconds the puddle lies there, fade included.")]
        [SerializeField, Min(0.1f)] private float _seconds = 4f;

        [Tooltip("Seconds at the end over which it fades out (it still slows while fading).")]
        [SerializeField, Min(0f)] private float _fadeSeconds = 0.6f;

        [Tooltip("Seconds between re-applying the slow to everyone in the puddle.")]
        [SerializeField, Min(0.05f)] private float _tickInterval = 0.2f;

        [Header("Look")]
        [Tooltip("The splat, played once as it lands; its last frame stays as the puddle.")]
        [SerializeField] private Sprite[] _splatFrames = System.Array.Empty<Sprite>();

        [Tooltip("Seconds each splat frame shows.")]
        [SerializeField, Min(0.01f)] private float _splatFrameSeconds = 0.055f;

        [Tooltip("Optional: worn by an enemy while it is stuck (FxStatusOverlay Honey).")]
        [SerializeField] private Sprite[] _overlayFrames = System.Array.Empty<Sprite>();

        [Tooltip("Seconds each overlay frame shows.")]
        [SerializeField, Min(0.01f)] private float _overlayFrameSeconds = 0.2f;

        private SpriteRenderer _renderer;
        private Color _baseColor = Color.white;
        private float _age;
        private float _untilNextTick;

        // On-hit perks: the tower that fired the glob, and when each enemy in the puddle last counted as a hit.
        private struct HitRecord
        {
            public float LastHit;
            public int Tick;
        }

        /// <summary>Seconds between two counted hits on the same enemy standing in a puddle (ruling R14).</summary>
        public const float HitCountInterval = 1f;

        private const float HitCountEpsilon = 0.01f;

        private readonly Dictionary<BasicEnemy, HitRecord> _hits = new Dictionary<BasicEnemy, HitRecord>();
        private readonly List<BasicEnemy> _stale = new List<BasicEnemy>();
        private Tower _source;
        private int _tickNumber;

        /// <summary>
        /// Remembers the tower that fired the glob. An enemy in the puddle then counts as a hit on it
        /// (<see cref="Tower.RaiseHitAny"/>), at most once per <see cref="HitCountInterval"/> per enemy.
        /// </summary>
        public void SetSource(Tower source)
        {
            _source = source;
        }

        /// <summary>The once-per-second rule: true for an enemy never counted (<paramref name="lastHit"/> below 0), or counted at least a second ago.</summary>
        public static bool ShouldCountHit(float now, float lastHit)
        {
            // A hair under the interval: five 0.2 s ticks can sum to 0.99999994, which must still count, not slip to the sixth tick.
            return lastHit < 0f || now - lastHit >= HitCountInterval - HitCountEpsilon;
        }

        /// <summary>
        /// Movement speed while in the sap, with the skill tree's slow strength applied to every tower's
        /// sap (no tower id). Exactly the serialized value when no modifier is active.
        /// </summary>
        public float SlowMultiplier => SlowAura.ScaledMultiplier(_slowMultiplier, Stats.Get(StatId.SlowStrength, 1f));

        /// <summary>
        /// Seconds each application of the slow lasts: twice the tick, times the skill tree's slow
        /// duration factor. Exactly twice the tick when no modifier is active.
        /// </summary>
        public float SlowSeconds
        {
            get
            {
                float seconds = _tickInterval * 2f;
                float factor = Stats.Get(StatId.SlowDuration, 1f);
                return factor == 1f ? seconds : seconds * factor;
            }
        }

        /// <summary>The slow handed to each enemy in the puddle on a tick.</summary>
        public StatusEffectData SlowEffect()
        {
            // Twice the tick, so the slow never flickers off between two applications; it wears off
            // soon after an enemy walks out or the puddle goes.
            return new StatusEffectData
            {
                EffectName = EffectName,
                Duration = SlowSeconds,
                SlowMultiplier = SlowMultiplier,
            };
        }

        /// <summary>The tower that fired the shot, or null.</summary>
        protected Tower Source => _source;

        /// <summary>What every ground enemy in the puddle gets on a tick: the slow. A burning pool gives its burn (<see cref="FirePool"/>).</summary>
        protected virtual StatusEffectData TickEffect() => SlowEffect();

        /// <summary>The overlay an enemy in the puddle wears.</summary>
        protected virtual string OverlayName => OverlayKind;

        /// <summary>Gives one enemy in the puddle this tick's effect and its overlay. A burning pool burns by the burn rule instead (<see cref="FirePool"/>).</summary>
        protected virtual void ApplyTick(BasicEnemy enemy, StatusEffectData effect)
        {
            enemy.ApplyStatusEffect(effect);
            ShowOverlay(enemy, effect.Duration);
        }

        /// <summary>Shows the puddle's overlay on <paramref name="enemy"/> for <paramref name="seconds"/>.</summary>
        protected void ShowOverlay(BasicEnemy enemy, float seconds)
        {
            StatusOverlay.Show(enemy, OverlayName, _overlayFrames, _overlayFrameSeconds, seconds);
        }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _baseColor = _renderer.color;
        }

        private void OnEnable()
        {
            _age = 0f;
            _untilNextTick = 0f;
            _hits.Clear();
            ShowSplat();
        }

        private void OnDisable()
        {
            _hits.Clear();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _seconds)
            {
                Destroy(gameObject);
                return;
            }

            ShowSplat();
            Color color = _baseColor;
            color.a *= FadeAlpha(_age, _seconds, _fadeSeconds);
            _renderer.color = color;

            _untilNextTick -= Time.deltaTime;
            if (_untilNextTick <= 0f)
            {
                _untilNextTick = _tickInterval;
                SlowEnemiesInside();
            }
        }

        /// <summary>How opaque the puddle is <paramref name="age"/> seconds in: whole, then down to nothing over the last <paramref name="fadeSeconds"/>.</summary>
        public static float FadeAlpha(float age, float seconds, float fadeSeconds)
        {
            if (fadeSeconds <= 0f)
            {
                return age < seconds ? 1f : 0f;
            }

            return Mathf.Clamp01((seconds - age) / fadeSeconds);
        }

        // The splat plays once; after it the last frame stays.
        private void ShowSplat()
        {
            int count = _splatFrames != null ? _splatFrames.Length : 0;
            if (count == 0)
            {
                return;
            }

            int index = SpriteRow.FrameAt(_age, _splatFrameSeconds, count);
            Sprite frame = _splatFrames[index >= 0 ? index : count - 1];
            if (frame != null && _renderer.sprite != frame)
            {
                _renderer.sprite = frame;
            }
        }

        private void SlowEnemiesInside()
        {
            StatusEffectData effect = TickEffect();
            bool counting = _source != null;
            _tickNumber++;

            Vector3 here = transform.position;
            float radiusSqr = _radius * _radius;
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                Vector3 offset = enemy.transform.position - here;
                offset.z = 0f;
                if (offset.sqrMagnitude > radiusSqr || (enemy is IFlyingEnemy flyer && flyer.IsFlying))
                {
                    continue;
                }

                ApplyTick(enemy, effect);

                if (counting)
                {
                    CountHit(enemy);
                }
            }

            if (counting)
            {
                ForgetEnemiesThatLeft();
            }
            else if (_hits.Count > 0)
            {
                _hits.Clear();
            }
        }

        // An enemy in the puddle counts as a hit on the source tower, at most once a second.
        private void CountHit(BasicEnemy enemy)
        {
            float now = Time.time;
            float last = _hits.TryGetValue(enemy, out HitRecord record) ? record.LastHit : -1f;
            if (ShouldCountHit(now, last))
            {
                last = now;
                _source.RaiseHitAny(enemy);
            }

            _hits[enemy] = new HitRecord { LastHit = last, Tick = _tickNumber };
        }

        // Drops enemies not found inside on this tick (left, died or disabled): they count at once on re-entry.
        private void ForgetEnemiesThatLeft()
        {
            if (_hits.Count == 0)
            {
                return;
            }

            _stale.Clear();
            foreach (KeyValuePair<BasicEnemy, HitRecord> pair in _hits)
            {
                if (pair.Value.Tick != _tickNumber)
                {
                    _stale.Add(pair.Key);
                }
            }

            for (int i = 0; i < _stale.Count; i++)
            {
                _hits.Remove(_stale[i]);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.75f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
    }
}
