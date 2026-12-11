using System;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The Tick: a <see cref="BasicEnemy"/> in a shell that no single hit gets far through
    /// (<see cref="HitCap"/>). Many small hits are the answer; one big hit is mostly wasted. Both of
    /// Jason's damage entry points end in <see cref="TakeDamage(double)"/>, so overriding that one
    /// covers them. A capped hit plays the <see cref="ClinkState"/> look and raises
    /// <see cref="HitCapped"/>, so the player sees the shell hold.
    /// </summary>
    public class TickEnemy : BasicEnemy
    {
        /// <summary>The sprite state played on a capped hit; the Tick sheet's tag.</summary>
        public const string ClinkState = "Clink";

        [Header("Shell")]
        [Tooltip("The most damage one hit can deal. 0 means no cap.")]
        [SerializeField, Min(0f)] private float _hitCap = 6f;

        private EnemySpriteStates _states;

        /// <summary>The most damage one hit can deal.</summary>
        public float HitCapAmount => _hitCap;

        /// <summary>A hit was cut down by the shell: the damage it came with, and what landed.</summary>
        public event Action<double, double> HitCapped;

        protected override void Awake()
        {
            base.Awake();
            _states = GetComponent<EnemySpriteStates>();
        }

        /// <inheritdoc />
        public override void TakeDamage(double damageAmount)
        {
            if (damageAmount <= 0.0 || !IsActive)
            {
                return;
            }

            double landed = HitCap.Apply(damageAmount, _hitCap, out bool capped);
            if (capped)
            {
                // Before the hit lands: a killing blow removes the Tick at once.
                if (_states != null)
                {
                    _states.Replay(ClinkState);
                }
                HitCapped?.Invoke(damageAmount, landed);
            }

            base.TakeDamage(landed);
        }
    }
}
