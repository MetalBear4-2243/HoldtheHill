using System;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// The numbers of a siege fight (DESIGN 5 and 9.4), in one place so the balance pass changes
    /// them here. Plain C#: the director holds one, and the tests and the strategy runs read the same.
    /// </summary>
    [Serializable]
    public class SiegeTuning
    {
        /// <summary>Honeydew that drips in each second once the siege clock runs.</summary>
        public float DripPerSecond = 10f;

        /// <summary>Ants the player may send in one siege, before Brood tiles.</summary>
        public int Brood = 50;

        /// <summary>Seconds to break the hill.</summary>
        public float TimerSeconds = 180f;

        /// <summary>Seconds between two "dig in" upgrades of the defence.</summary>
        public float DigInSeconds = 30f;

        /// <summary>Seconds of warning before a dig-in.</summary>
        public float DigInWarningSeconds = 3f;

        /// <summary>Cards the muster queue holds. A full queue refuses more cards; it never charges by itself.</summary>
        public int QueueCap = 12;

        /// <summary>Seconds between two ants leaving the camp.</summary>
        public float ReleaseGap = 0.4f;

        /// <summary>Seconds of "the hill wakes" before the clock and the drip start: the defence goes up.</summary>
        public float WakeSeconds = 3f;

        /// <summary>The enemy hill's health at distance 0, and what each step of distance adds.</summary>
        public int HillHealthBase = 164;
        public int HillHealthPerStep = 6;

        /// <summary>The Moon Hill has this many times a kingdom hill's health.</summary>
        public float MoonHillFactor = 1.25f;

        /// <summary>The defenders' Honeydew at shop prices, at distance 0, and what each step adds.</summary>
        public int DefenceBudgetBase = 500;
        public int DefenceBudgetPerStep = 60;

        /// <summary>The share of the defenders' budget spent on towers; the rest buys upgrades.</summary>
        public float DefenceTowerShare = 0.75f;

        /// <summary>
        /// How hard the spellbound towers hit, against their own numbers. They are towers built to
        /// stop a whole wave of bugs; a swarm bought with dripping Honeydew needs them weaker.
        /// </summary>
        public float DefenderDamageFactor = 1f;

        /// <summary>
        /// Scales every ant's health when it leaves the camp, over the unit table's numbers. The towers
        /// are built to stop a wave of bugs; the balance runs put a swarm's ants at ten times the table.
        /// </summary>
        public float AntHealthFactor = 10f;

        /// <summary>The hill's health below which its moon thread frays.</summary>
        public float ThreadFraysBelow = 0.5f;

        public int HillHealth(int step, bool moon)
        {
            int health = HillHealthBase + HillHealthPerStep * Math.Max(0, step);
            return moon ? (int)Math.Round(health * MoonHillFactor) : health;
        }

        public int DefenceBudget(int step) => DefenceBudgetBase + DefenceBudgetPerStep * Math.Max(0, step);

        /// <summary>The brood for a siege with <paramref name="broodBonus"/> ants from Brood tiles.</summary>
        public int BroodFor(int broodBonus) => Math.Max(0, Brood + broodBonus);

        /// <summary>"2:41" for the rails; never below 0:00.</summary>
        public static string Clock(float seconds)
        {
            int whole = (int)Math.Ceiling(Math.Max(0f, seconds));
            return (whole / 60) + ":" + (whole % 60).ToString("00");
        }
    }
}
