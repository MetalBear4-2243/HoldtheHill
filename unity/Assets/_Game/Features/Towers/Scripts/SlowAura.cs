using System.Collections.Generic;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Sap Ant: slows every enemy inside the tower's range. Uses Jason's status effects on
    /// <see cref="BasicEnemy"/>, re-applied each tick for a little longer than the tick, so an
    /// enemy that walks out of range, or outlives the tower, gets its speed back on its own.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Tower))]
    public class SlowAura : MonoBehaviour, ITowerAbility
    {
        private const string EffectName = "Sap";

        [Tooltip("Movement speed while inside the aura. 0.5 is half speed.")]
        [SerializeField, Range(0.05f, 1f)] private float _slowMultiplier = 0.5f;

        [Tooltip("Seconds between re-applying the slow to everyone in range.")]
        [SerializeField, Min(0.05f)] private float _tickInterval = 0.25f;

        private Tower _tower;
        private float _untilNextTick;

        /// <summary>Movement speed multiplier applied inside the aura.</summary>
        public float SlowMultiplier => ScaledMultiplier(_slowMultiplier, Stats.Get(StatId.SlowStrength, 1f, _tower != null ? _tower.TowerId : null));

        /// <summary>
        /// Scales how strong a slow is: 1 - (1 - base) x factor, kept between 0.05 (nearly stopped) and 1 (no slow).
        /// A factor of exactly 1 returns the base untouched (no float drift when no modifier is active).
        /// </summary>
        public static float ScaledMultiplier(float baseMultiplier, float strengthFactor)
        {
            if (strengthFactor == 1f)
            {
                return baseMultiplier;
            }

            return Mathf.Clamp(1f - (1f - baseMultiplier) * strengthFactor, 0.05f, 1f);
        }

        private void Awake()
        {
            _tower = GetComponent<Tower>();
        }

        private void Update()
        {
            _untilNextTick -= Time.deltaTime;
            if (_untilNextTick > 0f)
            {
                return;
            }

            _untilNextTick = _tickInterval;
            // A burrowed, stunned or missing tower slows nobody; the effect wears off on its own.
            if (_tower.CanAct && !_tower.IsMissing)
            {
                ApplyToEnemiesInRange();
            }
        }

        private void ApplyToEnemiesInRange()
        {
            // Twice the tick, so the slow never flickers off between two applications.
            string id = _tower.TowerId;
            var effect = new StatusEffectData
            {
                EffectName = EffectName,
                Duration = _tickInterval * 2f * Stats.Get(StatId.SlowDuration, 1f, id),
                SlowMultiplier = ScaledMultiplier(_slowMultiplier, Stats.Get(StatId.SlowStrength, 1f, id)),
            };

            Vector3 here = transform.position;
            float rangeSqr = _tower.Range * _tower.Range;
            IReadOnlyList<BasicEnemy> enemies = EnemyRegistry.All;

            bool slowedAny = false;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy enemy = enemies[i];
                if (enemy != null && !enemy.IsDead && (enemy.transform.position - here).sqrMagnitude <= rangeSqr)
                {
                    enemy.ApplyStatusEffect(effect);
                    slowedAny = true;
                }
            }

            // The Sap Ant casts while something is in its aura; the animation plays once per cast.
            if (slowedAny)
            {
                _tower.ReportAbilityUsed();
            }
        }
    }
}
