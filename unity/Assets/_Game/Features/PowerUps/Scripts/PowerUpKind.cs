namespace HoldTheHill.Features.PowerUps
{
    /// <summary>
    /// Every power-up a kill can drop. New kinds are added at the end, so a saved or serialized
    /// index never changes its meaning.
    /// </summary>
    public enum PowerUpKind
    {
        /// <summary>Every tower fires faster for a while.</summary>
        SwarmFrenzy,

        /// <summary>Pick a standing tower; it gets its next level for free.</summary>
        RoyalGift,

        /// <summary>Heals the Queen.</summary>
        RoyalJelly,

        /// <summary>Slows every enemy on the map for a while.</summary>
        StickyFlood,

        /// <summary>Hurts every enemy on the map once.</summary>
        AcidRain,

        /// <summary>For a while no tower can be stunned, made to miss or snatched.</summary>
        HardShell
    }
}
