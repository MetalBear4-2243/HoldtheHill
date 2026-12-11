using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using UnityEngine;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// The Fire kingdom's burn: damage over time on an enemy, as one "Burn" status effect (the Wildfire perk
    /// and the Magma pool set it through <see cref="Set"/> too), so burns never stack and the hotter one wins. The flames over the
    /// enemy are a <see cref="StatusOverlay"/>.
    /// </summary>
    public static class Burn
    {
        public const string EffectName = "Burn";
        public const string OverlayKind = "Burn";
        public const float TickInterval = 0.5f;

        /// <summary>A burn of <paramref name="damagePerSecond"/> for <paramref name="seconds"/>, in half-second ticks.</summary>
        public static StatusEffectData Effect(float damagePerSecond, float seconds)
        {
            return new StatusEffectData
            {
                EffectName = EffectName,
                DamagePerTick = Mathf.Max(0f, damagePerSecond) * TickInterval,
                TickInterval = TickInterval,
                Duration = seconds,
                SlowMultiplier = 1f,
            };
        }

        /// <summary>Total damage one burn deals if it runs its whole time: one tick each half second.</summary>
        public static float TotalDamage(float damagePerSecond, float seconds)
        {
            return Mathf.Floor(Mathf.Max(0f, seconds) / TickInterval + 0.0001f) * Mathf.Max(0f, damagePerSecond) * TickInterval;
        }

        /// <summary>The rule for a burn set on a burning enemy: the hotter of the two stays.</summary>
        public static float Hotter(float newPerSecond, float currentPerSecond)
        {
            return Mathf.Max(newPerSecond, currentPerSecond);
        }

        /// <summary>True while <paramref name="enemy"/> burns.</summary>
        public static bool IsBurning(BasicEnemy enemy)
        {
            return enemy != null && enemy.TryGetStatusEffect(EffectName, out _, out float left) && left > 0f;
        }

        /// <summary>Sets <paramref name="enemy"/> burning and shows the flames on it. A dead enemy is left alone.</summary>
        public static void Ignite(BasicEnemy enemy, float damagePerSecond, float seconds, Sprite[] overlayFrames, float overlayFrameSeconds)
        {
            float burning = Set(enemy, damagePerSecond, seconds);
            if (burning > 0f)
            {
                StatusOverlay.Show(enemy, OverlayKind, overlayFrames, overlayFrameSeconds, burning);
            }
        }

        /// <summary>
        /// Sets <paramref name="enemy"/> burning with no flames shown, by the one rule every burn goes through
        /// (towers, the Magma pool, the Wildfire perk): a cooler burn never puts out a hotter one; the hotter of
        /// the two goes on, for the longer time. Returns the seconds the burn now runs, or 0 when nothing was set.
        /// </summary>
        public static float Set(BasicEnemy enemy, float damagePerSecond, float seconds)
        {
            if (enemy == null || !enemy.IsActive || damagePerSecond <= 0f || seconds <= 0f)
            {
                return 0f;
            }

            if (enemy.TryGetStatusEffect(EffectName, out StatusEffectData current, out float left) && left > 0f)
            {
                damagePerSecond = Hotter(damagePerSecond, current.DamagePerTick / current.SafeTickInterval);
                seconds = Mathf.Max(seconds, left);
            }

            enemy.ApplyStatusEffect(Effect(damagePerSecond, seconds));
            return seconds;
        }
    }
}
