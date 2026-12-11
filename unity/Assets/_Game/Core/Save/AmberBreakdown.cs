namespace HoldTheHill.Core.Save
{
    /// <summary>What one run paid in amber, split by reason, for the result panel.</summary>
    public readonly struct AmberBreakdown
    {
        public AmberBreakdown(int waves, int win, int firstWin, int boss)
        {
            Waves = waves;
            Win = win;
            FirstWin = firstWin;
            Boss = boss;
        }

        /// <summary>One amber for every two waves cleared.</summary>
        public int Waves { get; }

        /// <summary>Paid for any win.</summary>
        public int Win { get; }

        /// <summary>Paid for the first win of a level.</summary>
        public int FirstWin { get; }

        /// <summary>Paid for the first win of a boss level.</summary>
        public int Boss { get; }

        public int Total => Waves + Win + FirstWin + Boss;
    }
}
