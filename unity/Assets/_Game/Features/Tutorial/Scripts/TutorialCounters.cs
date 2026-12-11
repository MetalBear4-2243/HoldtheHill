using System.Collections.Generic;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>
    /// What the player and the run have done so far, as plain numbers. The
    /// <see cref="TutorialRunner"/> keeps them from the run's events and state; the
    /// <see cref="TutorialSequence"/> reads them. Counts only go up, so "done" means "went up
    /// since the step showed".
    /// </summary>
    public struct TutorialCounters
    {
        public int WavesStarted;
        public int WavesCleared;
        public int Kills;
        public bool QueenHurt;
        public int Honeydew;
        public int PlacementsStarted;
        public int TowersBuilt;
        public int Upgrades;
        public int Sells;
        public int SpeedToggles;

        /// <summary>True when no tower can be upgraded right now (none built, all at top level, or none affordable).</summary>
        public bool UpgradeBlocked;

        // ---- Boot Camp B2 to B4 ----

        /// <summary>Towers standing now.</summary>
        public int TowersStanding;

        /// <summary>Times a tower went under ground.</summary>
        public int Burrows;

        /// <summary>Times a burrowed tower came back up.</summary>
        public int Unburrows;

        /// <summary>Towers under ground now.</summary>
        public int TowersBurrowed;

        /// <summary>Times a standing tower's order changed.</summary>
        public int OrderChanges;

        /// <summary>True when at least one standing tower picks its own targets, so an order can be changed.</summary>
        public bool CanChangeOrder;

        /// <summary>True when no standing tower can take a free upgrade (none built, or all at top level).</summary>
        public bool AllTowersAtTop;

        public int PowerUpsDropped;
        public int PowerUpsCollected;
        public int PowerUpsUsed;

        /// <summary>Drops lying on the map now.</summary>
        public int DropsOnMap;

        /// <summary>True while the slot holds a power-up.</summary>
        public bool SlotFull;

        /// <summary>Silverfish that have died.</summary>
        public int Squashes;

        /// <summary>Silverfish alive now.</summary>
        public int SilverfishAlive;

        /// <summary>True while a name card is open; no new step shows over it.</summary>
        public bool CardOpen;

        /// <summary>
        /// Things that have happened in this run, by name: "enemy:Enemy_Wasp", "hazard:Hazard_BirdShadow",
        /// "hazard-ended:...", "held:RoyalGift", "built:CrazyAnt", "boss:...", "siege", "charged".
        /// A reference, so a copy of the counters shares it. May be null.
        /// </summary>
        public HashSet<string> Flags;

        /// <summary>True when <paramref name="flag"/> has been raised in this run.</summary>
        public readonly bool Has(string flag)
        {
            return Flags != null && flag != null && Flags.Contains(flag);
        }
    }
}
