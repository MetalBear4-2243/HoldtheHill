using System;
using HoldTheHill.Features.Combat;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The Pond Skater: a <see cref="BasicEnemy"/> that nothing slows (<see cref="SlowImmunity"/>).
    /// Sap and any other slow slide off it; poison, knockback and plain damage still work. A slow
    /// that slid off plays the <see cref="NoGripState"/> look and raises <see cref="SlowShrugged"/>.
    /// </summary>
    public class PondSkaterEnemy : BasicEnemy
    {
        /// <summary>The sprite state played when a slow slides off.</summary>
        public const string NoGripState = "NoGrip";

        private EnemySpriteStates _states;

        /// <summary>How many slows have slid off this Pond Skater.</summary>
        public int SlowsShrugged { get; private set; }

        /// <summary>A slow slid off. The number is how many have so far; 1 is the first ("No grip!").</summary>
        public event Action<int> SlowShrugged;

        protected override void Awake()
        {
            base.Awake();
            _states = GetComponent<EnemySpriteStates>();
        }

        /// <inheritdoc />
        public override void ApplyStatusEffect(StatusEffectData status)
        {
            if (!IsActive)
            {
                return;
            }

            if (SlowImmunity.Strip(status, out StatusEffectData kept))
            {
                SlowsShrugged++;
                if (_states != null)
                {
                    _states.Replay(NoGripState);
                }
                SlowShrugged?.Invoke(SlowsShrugged);
            }

            if (kept.IsValid)
            {
                base.ApplyStatusEffect(kept);
            }
        }
    }
}
