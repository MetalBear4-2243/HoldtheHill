using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// A healer's ring: every <see cref="Interval"/> seconds it heals the other hurt enemies within
    /// <see cref="Radius"/> with Jason's <see cref="BasicEnemy.Heal"/> (never its own carrier, the
    /// Queen Mantis's <see cref="QueenMantisHealRule"/>), and a <see cref="QueenMantisPulse"/> ring
    /// shows each heal. Sits beside any <see cref="BasicEnemy"/>: the Medic Mite carries one, and so
    /// does the siege's Field Medic.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BasicEnemy))]
    public class EnemyHealAura : MonoBehaviour
    {
        /// <summary>The sprite state played at each heal; the Medic Mite sheet's tag.</summary>
        public const string HealState = "Heal";

        [Tooltip("Enemies this close are healed.")]
        [SerializeField, Min(0.1f)] private float _radius = 2f;

        [Tooltip("Health given to each hurt enemy in reach at every heal.")]
        [SerializeField, Min(0f)] private float _healAmount = 5f;

        [Tooltip("Seconds between heals.")]
        [SerializeField, Min(0.1f)] private float _interval = 1f;

        [Tooltip("The ring on a child object that grows out to the radius at each heal.")]
        [SerializeField] private QueenMantisPulse _pulse;

        [Tooltip("Colour of the heal ring.")]
        [SerializeField] private Color _pulseColor = new Color(0.35f, 1f, 0.45f, 0.85f);

        private BasicEnemy _carrier;
        private EnemySpriteStates _states;
        private float _timer;

        public float Radius => _radius;
        public float HealAmount => _healAmount;
        public float Interval => _interval;

        /// <summary>It healed; the number is how many enemies it reached (0 when none were near and hurt).</summary>
        public event Action<int> Healed;

        private void Awake()
        {
            _carrier = GetComponent<BasicEnemy>();
            _states = GetComponent<EnemySpriteStates>();
        }

        private void Update()
        {
            if (!_carrier.IsActive)
            {
                return;
            }

            _timer += Time.deltaTime;
            if (_timer < _interval)
            {
                return;
            }
            _timer -= _interval;

            int healed = HealAround(EnemyRegistry.All);

            // The ring shows every heal, even an empty one, so the healer reads on screen.
            if (_pulse != null)
            {
                _pulse.Play(_radius, _pulseColor);
            }

            if (_states != null)
            {
                _states.Replay(HealState);
            }
            Healed?.Invoke(healed);
        }

        /// <summary>Heals every hurt, living enemy of <paramref name="enemies"/> in reach, except the carrier. Returns how many.</summary>
        public int HealAround(IReadOnlyList<BasicEnemy> enemies)
        {
            if (_carrier == null)
            {
                _carrier = GetComponent<BasicEnemy>();
            }

            int healed = 0;
            Vector3 here = transform.position;
            for (int i = 0; i < enemies.Count; i++)
            {
                BasicEnemy other = enemies[i];
                if (other == null)
                {
                    continue;
                }

                Vector3 offset = other.transform.position - here;
                if (QueenMantisHealRule.ShouldHeal(other == _carrier, !other.IsActive, other.CurrentHealth, other.MaxHealth,
                        offset.x, offset.y, _radius))
                {
                    other.Heal(_healAmount);
                    healed++;
                }
            }
            return healed;
        }
    }
}
