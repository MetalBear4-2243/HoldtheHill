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
        /// Amber for a run: one per two waves cleared (rounded down); the first win of a level (or of a
        /// campaign fight) adds +2 for the win and +5 for being the first, and +5 more when it is a boss
        /// level. A replayed win pays its waves only (owner, 2026-12-08: the +2 on every win made a First
        /// Dig replay the best amber farm). The caller reads "first win" from the save before recording the win.
        /// </summary>
        public static AmberBreakdown For(int wavesCleared, bool won, bool firstWin, bool bossLevel)
        {
            int waves = wavesCleared > 0 ? wavesCleared / WavesPerAmber : 0;
            int win = won && firstWin ? WinBonus : 0;
            int first = won && firstWin ? FirstWinBonus : 0;
            int boss = won && firstWin && bossLevel ? BossBonus : 0;
            return new AmberBreakdown(waves, win, first, boss);
        }
    }
}
