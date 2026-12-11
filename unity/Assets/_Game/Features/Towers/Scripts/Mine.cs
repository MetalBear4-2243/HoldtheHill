using System.Collections.Generic;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Enemies;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// A mine laid by the Carpenter Ant. Waits on the path; the first living enemy to come within
    /// its trigger radius sets it off, and everything within the blast radius takes the damage.
    /// </summary>
    [DisallowMultipleComponent]
    public class Mine : MonoBehaviour
    {
        [Tooltip("An enemy this close sets the mine off.")]
        [SerializeField, Min(0.05f)] private float _triggerRadius = 0.35f;

        [Tooltip("Every enemy this close to the mine takes the damage when it goes off.")]
        [SerializeField, Min(0.05f)] private float _blastRadius = 0.9f;

        [Tooltip("Optional: an effect (a blast) left where the mine goes off. It removes itself.")]
        [SerializeField] private GameObject _explosionEffect;

        private static readonly List<BasicEnemy> s_blastBuffer = new List<BasicEnemy>();

        private double _damage;
        private string _towerId;
        private Tower _source;
        private bool _exploded;

        private static readonly List<Mine> s_live = new List<Mine>();

        /// <summary>Raised when the mine goes off. The layer uses it to count its mines.</summary>
        public event System.Action<Mine> Exploded;

        /// <summary>Raised when any mine goes off, after its own <see cref="Exploded"/>. Chain Reaction listens.</summary>
        public static event System.Action<Mine> AnyExploded;

        /// <summary>Every enabled mine. A mine that is going off stays listed until it is destroyed, just after its Exploded events.</summary>
        public static IReadOnlyList<Mine> Live => s_live;

        private void OnEnable()
        {
            if (!s_live.Contains(this))
            {
                s_live.Add(this);
            }
        }

        private void OnDisable()
        {
            s_live.Remove(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_live.Clear();
            AnyExploded = null;
        }

        /// <summary>Arms the mine with the damage it will deal. Called by the layer.</summary>
        public void Arm(double damage)
        {
            Arm(damage, null);
        }

        /// <summary>Arms the mine and remembers which tower laid it, so its blast radius reads that tower's stats.</summary>
        public void Arm(double damage, string towerId)
        {
            _damage = damage;
            _towerId = towerId;
        }

        /// <summary>
        /// Arms the mine and remembers the tower that laid it: each enemy the blast damages is then
        /// reported to <paramref name="source"/> through <see cref="Tower.RaiseHitAny"/>, unless the
        /// tower is gone by then.
        /// </summary>
        public void Arm(double damage, string towerId, Tower source)
        {
            Arm(damage, towerId);
            _source = source;
        }

        /// <summary>Sets the mine off after <paramref name="delay"/> seconds (0 means now). It never goes off twice.</summary>
        public void Detonate(float delay)
        {
            if (delay <= 0f)
            {
                Explode();
            }
            else
            {
                Invoke(nameof(Explode), delay);
            }
        }

        private void Update()
        {
            if (AnyEnemyWithin(_triggerRadius))
            {
                Explode();
            }
        }

        private bool AnyEnemyWithin(float radius)
        {
            Vector3 here = transform.position;
            float radiusSqr = radius * radius;
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;

            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (Reaches(enemy) && (enemy.transform.position - here).sqrMagnitude <= radiusSqr)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// True for an enemy a mine can catch: alive and on the ground. A flyer over a mine neither
        /// sets it off nor takes its blast ("only Bullet Ants hit flyers").
        /// </summary>
        public static bool Reaches(BasicEnemy enemy)
        {
            return enemy != null && !enemy.IsDead && !(enemy is IFlyingEnemy flyer && flyer.IsFlying);
        }

        private void Explode()
        {
            if (_exploded)
            {
                return;
            }

            _exploded = true;
            Vector3 here = transform.position;
            float blastRadius = Stats.Get(StatId.MineBlastRadius, _blastRadius, _towerId);
            float radiusSqr = blastRadius * blastRadius;
            s_blastBuffer.Clear();

            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (Reaches(enemy) && (enemy.transform.position - here).sqrMagnitude <= radiusSqr)
                {
                    s_blastBuffer.Add(enemy);
                }
            }

            // Damage after collecting: a death removes the enemy from the registry while it is read.
            for (int i = 0; i < s_blastBuffer.Count; i++)
            {
                s_blastBuffer[i].TakeDamage(_damage);
            }

            // A blast counts as a hit on each victim for the tower that laid the mine, if it still stands.
            // Raised after the damage, as Projectile does; an enemy the blast just killed is skipped.
            // A HitAny handler must not set another mine off at once: that would reuse s_blastBuffer mid-loop.
            if (_source != null && _damage > 0.0)
            {
                for (int i = 0; i < s_blastBuffer.Count; i++)
                {
                    if (!s_blastBuffer[i].IsDead)
                    {
                        _source.RaiseHitAny(s_blastBuffer[i]);
                    }
                }
            }

            // Kept in the mine's scene (the level's, where the layer put it), so it goes with the level.
            if (_explosionEffect != null)
            {
                GameObject effect = Instantiate(_explosionEffect, here, Quaternion.identity);
                SceneManager.MoveGameObjectToScene(effect, gameObject.scene);
            }

            Exploded?.Invoke(this);
            AnyExploded?.Invoke(this);
            Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _triggerRadius);
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(transform.position, _blastRadius);
        }
    }
}
