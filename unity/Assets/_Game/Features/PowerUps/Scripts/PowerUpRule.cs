using System;
using System.Collections.Generic;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Towers;

namespace HoldTheHill.Features.PowerUps
{
    /// <summary>
    /// The power-up rules as plain C#, so EditMode tests can cover them: whether a kill drops one and
    /// which, whether a Royal Gift can do anything for a tower, and what each of the others does in
    /// numbers. <see cref="LevelPowerUps"/> applies them.
    /// </summary>
    public static class PowerUpRule
    {
        /// <summary>The name of the slow a Sticky Flood leaves on an enemy. Re-applying it refreshes it.</summary>
        public const string FloodEffectName = "Sticky Flood";

        /// <summary>How many kinds there are.</summary>
        public static readonly int KindCount = Enum.GetValues(typeof(PowerUpKind)).Length;

        /// <summary>
        /// Decides from one random <paramref name="roll"/> in [0, 1) whether a kill drops a power-up and
        /// which: a roll under <paramref name="dropChance"/> drops, and that range is split evenly between
        /// all the kinds, so one roll does both jobs and a chance of zero never drops.
        /// </summary>
        public static bool RollDrop(double roll, float dropChance, out PowerUpKind kind)
        {
            return RollDrop(roll, dropChance, null, null, out kind);
        }

        /// <summary>
        /// The weighted roll. A roll under <paramref name="dropChance"/> drops; that range is split
        /// between the kinds <paramref name="allowed"/> says yes to (null allows all), each taking a
        /// share as wide as its entry in <paramref name="weights"/> (one per kind in enum order; a
        /// missing entry counts 1, zero or less never drops). When nothing is allowed, nothing drops.
        /// </summary>
        public static bool RollDrop(double roll, float dropChance, IReadOnlyList<float> weights,
            Func<PowerUpKind, bool> allowed, out PowerUpKind kind)
        {
            kind = default;
            // The chance is a float from the data asset; compare in float so 0.1 is not "under 0.1f".
            float r = (float)roll;
            if (dropChance <= 0f || r < 0f || r >= dropChance)
            {
                return false;
            }

            float total = 0f;
            for (int i = 0; i < KindCount; i++)
            {
                total += Share(i, weights, allowed);
            }

            if (total <= 0f)
            {
                return false;
            }

            // Where the roll sits inside the dropping range, as a length along the summed weights.
            float at = r / dropChance * total;
            int last = -1;
            float sum = 0f;
            for (int i = 0; i < KindCount; i++)
            {
                float share = Share(i, weights, allowed);
                if (share <= 0f)
                {
                    continue;
                }

                last = i;
                sum += share;
                if (at < sum)
                {
                    kind = (PowerUpKind)i;
                    return true;
                }
            }

            // Float rounding at the very top of the range: the last kind that can drop takes it.
            kind = (PowerUpKind)last;
            return true;
        }

        private static float Share(int index, IReadOnlyList<float> weights, Func<PowerUpKind, bool> allowed)
        {
            if (allowed != null && !allowed((PowerUpKind)index))
            {
                return 0f;
            }

            float weight = weights != null && index < weights.Count ? weights[index] : 1f;
            return Math.Max(0f, weight);
        }

        /// <summary>
        /// A Royal Gift is a free upgrade, so it helps any tower that is not at its last level.
        /// Reuses the upgrade rule with nothing to pay.
        /// </summary>
        /// <param name="openLevel">The highest level open to the tower (<see cref="TowerGate.OpenLevel"/>): a gift opens no locked level.</param>
        public static bool CanGift(int level, int maxLevel, int openLevel = int.MaxValue)
        {
            return TowerUpgradeRule.Check(level, maxLevel, cost: 0, honeydew: 0, openLevel) == TowerUpgradeRule.Verdict.Ready;
        }

        /// <summary>
        /// Royal Jelly: the health the Queen really gains from <paramref name="heal"/>, which is never
        /// more than what she is missing and never less than nothing.
        /// </summary>
        public static double JellyGain(double current, double max, double heal)
        {
            if (heal <= 0.0 || current >= max)
            {
                return 0.0;
            }

            return Math.Min(heal, max - current);
        }

        /// <summary>
        /// Sticky Flood: the slow put on every enemy. <paramref name="slowMultiplier"/> is the speed
        /// that is left (0.5 is half speed). Same shape as the Sap Ant's puddle slow.
        /// </summary>
        public static StatusEffectData FloodEffect(float slowMultiplier, float seconds)
        {
            return new StatusEffectData
            {
                EffectName = FloodEffectName,
                Duration = seconds,
                SlowMultiplier = Math.Min(1f, Math.Max(0f, slowMultiplier)),
            };
        }

        /// <summary>
        /// Hard Shell: the moment the shell ends when it is used at <paramref name="now"/>. A second
        /// shell during the first never cuts it short.
        /// </summary>
        public static float ShellUntil(float now, float currentUntil, float seconds)
        {
            return Math.Max(currentUntil, now + Math.Max(0f, seconds));
        }
    }
}
