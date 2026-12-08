using System;
using System.Globalization;
using HoldTheHill.Features.GameFlow;

namespace HoldTheHill.Features.HoneydewDrops
{
    /// <summary>The plain rules behind honeydew clusters, kept apart from Unity so they can be tested.</summary>
    public static class HoneydewDropRule
    {
        /// <summary>True if a kill with this <paramref name="roll"/> (0 to 1) leaves a cluster.</summary>
        public static bool Drops(double roll, float dropChance)
        {
            return roll < dropChance;
        }

        /// <summary>True if a dropped cluster with this <paramref name="roll"/> (0 to 1) is rotten.</summary>
        public static bool IsRotten(double roll, float rottenChance)
        {
            return roll < rottenChance;
        }

        /// <summary>True if clicking a rotten cluster with this <paramref name="roll"/> (0 to 1) poisons the supply.</summary>
        public static bool Poisons(double roll, float poisonChance)
        {
            return roll < poisonChance;
        }

        /// <summary>What a poisoning takes from <paramref name="held"/>: up to <paramref name="maxLoss"/>, never more than is held.</summary>
        public static int PoisonLoss(int held, int maxLoss)
        {
            return Math.Max(0, Math.Min(held, maxLoss));
        }

        /// <summary>Clicks on clusters count only while the run is being played and not paused.</summary>
        public static bool AcceptsClicks(RunOutcome outcome, bool paused)
        {
            return outcome == RunOutcome.Playing && !paused;
        }

        /// <summary>The popup's words for a good cluster, such as "+25 Honeydew".</summary>
        public static string PopupText(int amount)
        {
            return string.Format(CultureInfo.InvariantCulture, "+{0} Honeydew", amount);
        }

        /// <summary>The popup's words for a poisoning, such as "Poisoned! -100 Honeydew", or just "Poisoned!" when nothing was held.</summary>
        public static string PoisonText(int loss)
        {
            return loss > 0
                ? string.Format(CultureInfo.InvariantCulture, "Poisoned! -{0} Honeydew", loss)
                : "Poisoned!";
        }
    }
}
