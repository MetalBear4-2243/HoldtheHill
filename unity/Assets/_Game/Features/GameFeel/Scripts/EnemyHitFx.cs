using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.GameFeel
{
    /// <summary>
    /// Hit feedback on the map: a small spark where a hit takes health off an enemy, and a puff of
    /// dust where one dies. (The white flash on the bug itself is its sheet's Hurt row.)
    /// One per level scene; it listens to every enemy through the static events.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHitFx : MonoBehaviour
    {
        [Header("Hit spark")]
        [SerializeField] private Sprite[] _sparkFrames = System.Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float _sparkFrameSeconds = 0.05f;

        [Tooltip("At most one spark per this many seconds over the whole map, so a fast tower does not bury a bug in sparks.")]
        [SerializeField, Min(0f)] private float _sparkGapSeconds = 0.06f;

        [Tooltip("How far from the bug's centre a spark may land, in world units.")]
        [SerializeField, Min(0f)] private float _sparkScatter = 0.18f;

        [Header("Death puff")]
        [SerializeField] private Sprite[] _puffFrames = System.Array.Empty<Sprite>();
        [SerializeField, Min(0.01f)] private float _puffFrameSeconds = 0.07f;

        [Tooltip("Over the enemies and the shots.")]
        [SerializeField] private int _sortingOrder = 22;

        private float _nextSparkAt;

        /// <summary>Sparks made since this component was enabled (for tests).</summary>
        public int SparkCount { get; private set; }

        /// <summary>Puffs made since this component was enabled (for tests).</summary>
        public int PuffCount { get; private set; }

        private void OnEnable()
        {
            BasicEnemy.OnAnyDamaged += HandleDamaged;
            BasicEnemy.OnAnyDied += HandleDied;
        }

        private void OnDisable()
        {
            BasicEnemy.OnAnyDamaged -= HandleDamaged;
            BasicEnemy.OnAnyDied -= HandleDied;
        }

        private void HandleDamaged(BasicEnemy enemy, DamageInfo hit, float applied)
        {
            if (applied <= 0f || enemy == null || Time.time < _nextSparkAt)
            {
                return;
            }

            _nextSparkAt = Time.time + _sparkGapSeconds;
            Vector3 where = enemy.transform.position + (Vector3)(Random.insideUnitCircle * _sparkScatter);
            if (SpriteOneShot.Spawn(_sparkFrames, _sparkFrameSeconds, where, _sortingOrder, transform, "Fx_HitSpark") != null)
            {
                SparkCount++;
            }
        }

        private void HandleDied(BasicEnemy enemy)
        {
            if (enemy == null)
            {
                return;
            }

            if (SpriteOneShot.Spawn(_puffFrames, _puffFrameSeconds, enemy.transform.position, _sortingOrder, transform, "Fx_DeathPuff") != null)
            {
                PuffCount++;
            }
        }
    }
}
