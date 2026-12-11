namespace HoldTheHill.Core.Stats
{
    /// <summary>Every number the skill tree, perks and frenzy can change.</summary>
    public enum StatId
    {
        TowerDamage,
        TowerRange,
        /// <summary>
        /// Every tower's fire rate as one factor (TowerTempo.FireRateFactor). It is read with no tower id
        /// and never goes below 1, so a per-tower or negative effect on it is silently dropped: author
        /// only global, non-negative effects (SkillTreeDataTests checks the catalogue).
        /// </summary>
        TowerFireRate,
        TowerBuildCost,
        TowerUpgradeCost,
        SellRefund,
        SlowStrength,
        SlowDuration,
        PoisonDuration,
        PoisonDamage,
        MineDamage,
        MineBlastRadius,
        FlameCone,
        Bounty,
        WaveReward,
        StartingHoneydew,
        QueenMaxHealth,
    }
}
