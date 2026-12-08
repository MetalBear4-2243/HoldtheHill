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
    }
}
