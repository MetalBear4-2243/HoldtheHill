using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Ash Raider: a burning bug it has bitten in the last few seconds (or that dies within its reach)
    /// bursts into flame when it dies. The burst damages every ground bug near it and sets them burning;
    /// they count as bitten too, so a pack of burning bugs can go off one after another. The raider
    /// sets no burn itself: the kingdom's other towers do.
    /// </summary>
    [DisallowMultipleComponent]
    public class AshBurst : TowerTrait
    {
        [Tooltip("Seconds a bite counts: a bitten bug that dies burning within this time bursts.")]
        [SerializeField, Min(0.5f)] private float _biteSeconds = 4f;

        [Tooltip("Every ground bug this close to the dead one takes the burst, in world units.")]
        [SerializeField, Min(0.1f)] private float _radius = 1f;

        [Tooltip("The burst's damage, as a share of the tower's bite (2.5 = two and a half bites).")]
        [SerializeField, Min(0f)] private float _damageShare = 2.5f;

        [Tooltip("Burn the burst sets: damage per second as a share of the burst's damage.")]
        [SerializeField, Min(0f)] private float _burnShare = 0.3f;

        [Tooltip("Seconds that burn lasts.")]
        [SerializeField, Min(0.1f)] private float _burnSeconds = 2.5f;

        [Header("Look")]
        [Tooltip("Left where a bug bursts (a blast). It removes itself.")]
        [SerializeField] private GameObject _burstEffect;

        [Tooltip("How much larger than its prefab the burst is drawn, so it covers the burst's reach.")]
        [SerializeField, Min(0.1f)] private float _burstScale = 1.8f;

        [Tooltip("Worn by a bug the burst set burning (FxStatusOverlay Burn).")]
        [SerializeField] private Sprite[] _overlayFrames = System.Array.Empty<Sprite>();

        [Tooltip("Seconds each overlay frame shows.")]
        [SerializeField, Min(0.01f)] private float _overlayFrameSeconds = 0.12f;

        // One burst per death, however many raiders saw it: the last death any raider took.
        private static BasicEnemy s_claimed;

        private readonly Dictionary<BasicEnemy, float> _bitten = new Dictionary<BasicEnemy, float>();
        private readonly List<BasicEnemy> _scratch = new List<BasicEnemy>();
        private readonly List<Vector3> _pending = new List<Vector3>();
        private float _untilSweep;

        public float Radius => _radius;
        public float DamageShare => _damageShare;
        public float BurnShare => _burnShare;
        public float BiteSeconds => _biteSeconds;

        /// <summary>Bursts so far, for tests and the tower's feedback.</summary>
        public int Bursts { get; private set; }

        /// <summary>What a burst does to each bug it catches now.</summary>
        public float BurstDamage => DamageFor(Tower != null ? Tower.Damage : 0f, _damageShare);

        /// <summary>The rule: a burst hits for the bite times the share.</summary>
        public static float DamageFor(float bite, float share)
        {
            return Mathf.Max(0f, bite) * Mathf.Max(0f, share);
        }

        /// <summary>
        /// The rule for which deaths burst: the bug was burning, and the raider had bitten it within the
        /// bite time or it died within the raider's reach.
        /// </summary>
        public static bool ShouldBurst(bool burning, bool bittenInTime, bool inReach)
        {
            return burning && (bittenInTime || inReach);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_claimed = null;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            BasicEnemy.OnAnyDying += HandleDying;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            BasicEnemy.OnAnyDying -= HandleDying;
            _bitten.Clear();
            _pending.Clear();
        }

        protected override void OnHit(BasicEnemy enemy)
        {
            if (enemy != null && enemy.IsActive)
            {
                _bitten[enemy] = Time.time + _biteSeconds;
            }
        }

        // Only notes the death: the burst goes off on the raider's next Update, never inside another hit.
        private void HandleDying(BasicEnemy enemy)
        {
            if (enemy == null || s_claimed == enemy || !Tower.CanAct)
            {
                return;
            }

            bool bitten = _bitten.TryGetValue(enemy, out float until) && Time.time <= until;
            _bitten.Remove(enemy);
            float range = Tower.Range;
            bool inReach = ((Vector2)(enemy.transform.position - transform.position)).sqrMagnitude <= range * range;
            if (ShouldBurst(Burn.IsBurning(enemy), bitten, inReach))
            {
                s_claimed = enemy;
                _pending.Add(enemy.transform.position);
            }
        }

        private void Update()
        {
            // Only the deaths noted before this frame: a bug one burst kills goes off on the next frame.
            int due = _pending.Count;
            for (int i = 0; i < due; i++)
            {
                Burst(_pending[i]);
            }

            _pending.RemoveRange(0, due);

            // Bugs that reached the Queen or whose bite ran out are forgotten once a second.
            _untilSweep -= Time.deltaTime;
            if (_untilSweep <= 0f && _bitten.Count > 0)
            {
                _untilSweep = 1f;
                _scratch.Clear();
                foreach (KeyValuePair<BasicEnemy, float> pair in _bitten)
                {
                    if (pair.Key == null || !pair.Key.IsActive || Time.time > pair.Value)
                    {
                        _scratch.Add(pair.Key);
                    }
                }

                for (int i = 0; i < _scratch.Count; i++)
                {
                    _bitten.Remove(_scratch[i]);
                }
            }
        }

        private void Burst(Vector3 at)
        {
            Bursts++;
            float damage = BurstDamage;
            float radiusSqr = _radius * _radius;
            _scratch.Clear();
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (Mine.Reaches(enemy) && ((Vector2)(enemy.transform.position - at)).sqrMagnitude <= radiusSqr)
                {
                    _scratch.Add(enemy);
                }
            }

            // Damage after collecting: a death removes the enemy from the registry while it is read.
            for (int i = 0; i < _scratch.Count; i++)
            {
                BasicEnemy enemy = _scratch[i];
                if (damage > 0f)
                {
                    // Lit before the hit, so a bug the burst kills dies burning and bursts in its turn.
                    Burn.Ignite(enemy, damage * _burnShare, _burnSeconds, _overlayFrames, _overlayFrameSeconds);
                    _bitten[enemy] = Time.time + _biteSeconds;
                    enemy.TakeDamage(damage);
                    Tower.RaiseHitAny(enemy);
                }
            }

            _scratch.Clear();
            if (_burstEffect != null)
            {
                GameObject effect = Instantiate(_burstEffect, at, Quaternion.identity);
                effect.transform.localScale *= _burstScale;
                SceneManager.MoveGameObjectToScene(effect, gameObject.scene);
            }
        }
    }
}
