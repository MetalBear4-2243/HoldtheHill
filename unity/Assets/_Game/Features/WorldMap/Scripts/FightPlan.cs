using System.Collections.Generic;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>One enemy kind the generator may spend budget on. Plain data, so the generator needs no prefabs.</summary>
    public sealed class RosterLine
    {
        /// <summary>The enemy's prefab name, e.g. <c>Enemy_Tick</c>.</summary>
        public string Enemy;
        public string DisplayName;
        public float Cost = 1f;

        /// <summary>The first wedge (1 to 6) this enemy may appear in.</summary>
        public int MinWedge = 1;
        public float Weight = 1f;

        /// <summary>A neighbour region's enemy: only ever the Elite fight's guest.</summary>
        public bool Guest;
    }

    /// <summary>Everything the generator needs to know about a region, with no Unity objects in it.</summary>
    public sealed class FightSpec
    {
        public string RegionId;
        public List<RosterLine> Roster = new List<RosterLine>();

        /// <summary>The boss that ends wedge 6 on a boss hex (prefab name). The Moon's is the Moon Queen.</summary>
        public string Boss;
        public string BossName;

        /// <summary>The brute that ends wedge 6 on every other hex.</summary>
        public string Champion;
        public string ChampionName;
        public float ChampionHealthFactor = 4f;
        public float ChampionScale = 1.4f;

        /// <summary>An extra champion at the end of one earlier wedge (the Moon's wedge 3: the Queen Mantis). Null for none.</summary>
        public string MidChampion;
        public string MidChampionName;
        public int MidChampionWedge = 3;

        /// <summary>The region's hazard pair, by prefab name; either may be null.</summary>
        public string FirstHazard;
        public string FirstHazardName;
        public string SecondHazard;
        public string SecondHazardName;

        /// <summary>How many battlefields the region has (the plan picks one by wedge).</summary>
        public int FieldCount = 1;

        /// <summary>Hazard spots per battlefield.</summary>
        public int HazardSpotCount = 4;
    }

    /// <summary>A run of one enemy kind inside a wave.</summary>
    public sealed class PlannedGroup
    {
        public string Enemy;
        public string DisplayName;
        public int Count;
        public float Cost;

        /// <summary>Seconds between two enemies of this group.</summary>
        public float Gap;

        /// <summary>Seconds after this group's last enemy before the next group starts.</summary>
        public float GapAfter;
        public bool IsChampion;
    }

    public sealed class PlannedWave
    {
        public float Budget;
        public float Spent;
        public string Description;
        public List<PlannedGroup> Groups = new List<PlannedGroup>();

        public int EnemyCount
        {
            get
            {
                int n = 0;
                foreach (PlannedGroup g in Groups) n += g.Count;
                return n;
            }
        }
    }

    public sealed class PlannedHazard
    {
        /// <summary>0 = the region's first hazard, 1 = its second.</summary>
        public int Slot;
        public string Hazard;
        public string DisplayName;
        public int Wave;
        public float Delay;

        /// <summary>Index into the battlefield's hazard spots.</summary>
        public int Spot;
    }

    /// <summary>
    /// One generated fight: what <see cref="FightGenerator"/> makes from a region, a distance, a wedge
    /// and a seed. Nothing here is saved; the same inputs always give the same plan.
    /// </summary>
    public sealed class FightPlan
    {
        public string RegionId;
        public string TypeName;

        /// <summary>The fight's place on the hex, 1 to 6 (7 for the siege).</summary>
        public int Wedge;

        /// <summary>The wedge whose numbers the fight uses. The same as <see cref="Wedge"/>, except on the
        /// start hex, where fights 5 and 6 play at the difficulty of wedges 1 and 2.</summary>
        public int DifficultyWedge;
        public int Step;
        public int Seed;
        public float HealthFactor = 1f;
        public float TotalBudget;
        public int StartingHoneydew;
        public int FieldIndex;
        public bool IsSiege;

        /// <summary>A siege's hill health against the step's own: 1, or less on the Moon for every thread cut past the ones that open it.</summary>
        public float HillStrength = 1f;
        public List<PlannedWave> Waves = new List<PlannedWave>();
        public List<PlannedHazard> Hazards = new List<PlannedHazard>();

        /// <summary>The enemy that ends the last wave (prefab name), or null.</summary>
        public string Champion;
        public string ChampionName;

        /// <summary>True when the champion is a real boss (its own health, scaled only by <see cref="FightTuning.FarFactor"/>).</summary>
        public bool ChampionIsBoss;

        /// <summary>The champion's health against its prefab's: 4 for a brute (on top of the fight's
        /// <see cref="HealthFactor"/>), the far factor for a boss (1 when it is off), less for a weakened Moon Queen.</summary>
        public float ChampionHealthFactor = 1f;
        public float ChampionScale = 1f;

        /// <summary>Every enemy kind in the fight by display name, in the order they first appear.</summary>
        public List<string> EnemyNames = new List<string>();

        /// <summary>The champion's health multiplier over an ordinary enemy of this fight, as the
        /// spawner applies it: a boss cancels the fight's scaling and keeps only its far factor, a brute stacks on it.</summary>
        public float ChampionOverFightHealth =>
            ChampionIsBoss && HealthFactor > 0f ? ChampionHealthFactor / HealthFactor : ChampionHealthFactor;
    }
}
