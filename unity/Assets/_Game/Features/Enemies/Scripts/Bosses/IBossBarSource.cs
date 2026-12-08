namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// What the HUD's boss bar shows for a boss. Every boss implements it and puts itself in
    /// <see cref="BossBars"/> while it walks, so one bar serves them all.
    /// </summary>
    public interface IBossBarSource
    {
        /// <summary>The boss's name, as the bar shows it.</summary>
        string BossName { get; }

        /// <summary>What the boss is doing right now, in words ("Winded: hit it now"). Empty for nothing to say.</summary>
        string PhaseText { get; }

        /// <summary>Health over maximum health, 0 to 1.</summary>
        float HealthFraction { get; }
    }
}
