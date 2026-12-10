using HoldTheHill.Features.Combat;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The burning pool the Magma Major's shot leaves where it lands: a <see cref="SapPuddle"/> that
    /// burns in place of slowing. Every ground enemy standing in it is set burning (<see cref="Burn"/>)
    /// on each tick, and burns a little longer after walking out. A flyer passes over it. The burn is
    /// a share of the damage of the tower that fired the shot, so it grows with the tower's levels.
    /// </summary>
    public class FirePool : SapPuddle
    {
        [Header("Fire")]
        [Tooltip("Burn damage per second, as a share of the firing tower's hit damage (0.2 = 20%).")]
        [SerializeField, Min(0f)] private float _burnShare = 0.2f;

        [Tooltip("Burn damage per second when no tower fired the shot (a pool placed by hand).")]
        [SerializeField, Min(0f)] private float _burnPerSecond = 6f;

        [Tooltip("Seconds an enemy keeps burning after its last tick in the pool.")]
        [SerializeField, Min(0.5f)] private float _burnSeconds = 1.5f;

        public float BurnShare => _burnShare;

        /// <summary>Burn damage per second now.</summary>
        public float BurnPerSecond => PerSecondFor(Source != null, Source != null ? Source.Damage : 0f, _burnShare, _burnPerSecond);

        /// <summary>The rule: a share of the firing tower's damage, or the pool's own number with no tower.</summary>
        public static float PerSecondFor(bool hasSource, float sourceDamage, float share, float fallback)
        {
            return hasSource ? Mathf.Max(0f, sourceDamage) * Mathf.Max(0f, share) : Mathf.Max(0f, fallback);
        }

        protected override string OverlayName => Burn.OverlayKind;

        protected override StatusEffectData TickEffect()
        {
            return Burn.Effect(BurnPerSecond, _burnSeconds);
        }
    }
}
