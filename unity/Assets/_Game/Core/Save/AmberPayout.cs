namespace HoldTheHill.Core.Save
{
    /// <summary>The one rule for how much amber a run pays (spec 6.2). Win or lose, every run pays.</summary>
    public static class AmberPayout
    {
        public const int WavesPerAmber = 2;
        public const int WinBonus = 2;
        public const int FirstWinBonus = 5;
        public const int BossBonus = 5;

        /// <summary>
        /// Amber for a run: one per two waves cleared (rounded down), +2 for a win, +5 more for the
        /// first win of the level, +5 more when that level is a boss level.
        /// </summary>
        public static AmberBreakdown For(int wavesCleared, bool won, bool firstWin, bool bossLevel)
        {
            int waves = wavesCleared > 0 ? wavesCleared / WavesPerAmber : 0;
            int win = won ? WinBonus : 0;
            int first = won && firstWin ? FirstWinBonus : 0;
            int boss = won && firstWin && bossLevel ? BossBonus : 0;
            return new AmberBreakdown(waves, win, first, boss);
        }
    }
}
