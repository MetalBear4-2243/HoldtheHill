using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Trap-Jaw Ant's snap: every enemy its melee swing hits is knocked back along the road and
    /// held still for a moment (a stop through Jason's status effects, so it wears off on its own).
    /// The tower's own swing does the damage; this only adds the push and the stun.
    /// Bosses (anything with a boss bar, <see cref="BossBars.IsBoss"/>) are never pushed back, only
    /// stunned: a push faster than a slow boss walks held it in reach for ever (balance pass BAL2).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class SnapKnockback : MonoBehaviour
    {
        private const string EffectName = "Snap";

        [Tooltip("How far back along the road a hit enemy is pushed, in world units. Bosses are not pushed.")]
        [SerializeField, Min(0f)] private float _knockback = 0.25f;

        [Tooltip("Seconds a hit enemy stands still afterwards.")]
        [SerializeField, Min(0f)] private float _stunSeconds = 0.2f;

        private Tower _tower;

        public float KnockbackDistance => _knockback;

        public float StunSeconds => _stunSeconds;

        private void Awake()
        {
            _tower = GetComponent<Tower>();
        }

        private void OnEnable()
        {
            _tower.HitEnemy += HandleHit;
        }

        private void OnDisable()
        {
            _tower.HitEnemy -= HandleHit;
        }

        private void HandleHit(BasicEnemy enemy)
        {
            Snap(enemy, _knockback, _stunSeconds);
        }

        /// <summary>
        /// One snap on <paramref name="enemy"/>: pushed back <paramref name="knockback"/> along the road
        /// (not at all if it is a boss) and stunned for <paramref name="stunSeconds"/>.
        /// </summary>
        public static void Snap(BasicEnemy enemy, float knockback, float stunSeconds)
        {
            if (enemy == null || enemy.IsDead)
            {
                return;
            }

            float push = PushFor(enemy, knockback);
            if (push > 0f)
            {
                enemy.Knockback(push);
            }

            if (stunSeconds > 0f)
            {
                enemy.ApplyStatusEffect(StunEffect(stunSeconds));
            }
        }

        /// <summary>How far a snap pushes <paramref name="enemy"/>: <paramref name="knockback"/>, or 0 for a boss.</summary>
        public static float PushFor(Component enemy, float knockback)
        {
            return BossBars.IsBoss(enemy) ? 0f : knockback;
        }

        /// <summary>The stun: speed 0 for <paramref name="seconds"/>, no damage.</summary>
        public static StatusEffectData StunEffect(float seconds)
        {
            return new StatusEffectData { EffectName = EffectName, Duration = seconds, SlowMultiplier = 0f };
        }
    }
}
