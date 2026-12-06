using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Trap-Jaw Ant's snap: every enemy its melee swing hits is knocked back along the road and
    /// held still for a moment (a stop through Jason's status effects, so it wears off on its own).
    /// The tower's own swing does the damage; this only adds the push and the stun.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class SnapKnockback : MonoBehaviour
    {
        private const string EffectName = "Snap";

        [Tooltip("How far back along the road a hit enemy is pushed, in world units.")]
        [SerializeField, Min(0f)] private float _knockback = 0.6f;

        [Tooltip("Seconds a hit enemy stands still afterwards.")]
        [SerializeField, Min(0f)] private float _stunSeconds = 0.5f;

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
            if (enemy == null || enemy.IsDead)
            {
                return;
            }

            enemy.Knockback(_knockback);
            if (_stunSeconds > 0f)
            {
                enemy.ApplyStatusEffect(StunEffect(_stunSeconds));
            }
        }

        /// <summary>The stun: speed 0 for <paramref name="seconds"/>, no damage.</summary>
        public static StatusEffectData StunEffect(float seconds)
        {
            return new StatusEffectData { EffectName = EffectName, Duration = seconds, SlowMultiplier = 0f };
        }
    }
}
