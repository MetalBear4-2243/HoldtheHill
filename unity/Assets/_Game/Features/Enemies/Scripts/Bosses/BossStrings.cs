namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The words the boss bar shows: each boss's name and what each of its phases is called. A phase
    /// line names the phase and, after the colon, what it means for the player, so the bar never
    /// relies on colour alone.
    /// </summary>
    public static class BossStrings
    {
        public const string QueenMantis = "Queen Mantis";
        public const string MantisWhite = "White: heals";
        public const string MantisBlack = "Black: raises the fallen";
        public const string MantisPraying = "Praying: hit her now";

        public const string StagBeetle = "Stag Beetle";
        public const string StagWalking = "Marching";
        public const string StagWindUp = "Antlers down: it will charge";
        public const string StagCharging = "Charging: hits glance off";
        public const string StagWinded = "Winded: hit it now";

        public const string MarshToad = "Marsh Toad";
        public const string ToadWalking = "Hopping";
        public const string ToadTongue = "Tongue: burrow!";

        public const string Antlion = "Antlion";
        public const string AntlionWalking = "Shield up";
        public const string AntlionDigging = "Digging: shield down";

        public const string MoonQueen = "Moon Queen";
        public const string MoonFull = "Full Moon: shield up, bugs hurry";
        public const string MoonNew = "New Moon: shield down, hit her now";

        public const string Centipede = "Centipede";
        public const string CentipedePartsFormat = "{0} of {1} parts left";
    }
}
