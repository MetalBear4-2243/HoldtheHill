namespace HoldTheHill.Features.WorldMap
{
    /// <summary>What a bonus hex gives once it is claimed. New kinds go on the end: assets store the number.</summary>
    public enum HexBuffKind
    {
        StartingHoneydew,
        TowerDamagePercent,
        AttackSpeedPercent,
        QueenHealth,

        /// <summary>Towers cost this many percent less to build.</summary>
        BuildCostPercent,

        /// <summary>Extra Honeydew for every wave cleared.</summary>
        WaveReward,

        /// <summary>Extra ants in the siege brood (read by the siege package).</summary>
        SiegeBrood,

        /// <summary>Amber paid once, when the hex is claimed. Nothing ongoing.</summary>
        AmberCache,

        /// <summary>Every map fight starts with a random power-up in the slot.</summary>
        StartPowerUp,
    }
}
