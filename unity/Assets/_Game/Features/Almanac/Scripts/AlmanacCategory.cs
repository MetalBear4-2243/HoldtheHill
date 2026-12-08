namespace HoldTheHill.Features.Almanac
{
    /// <summary>The almanac's sections, in the order they are listed.</summary>
    public enum AlmanacCategory
    {
        Tower = 0,
        Enemy = 1,

        /// <summary>A map hazard (12-08, tutorial package): name, what it does and what to do about it.</summary>
        Hazard = 2,

        /// <summary>A power-up (12-08, tutorial package).</summary>
        PowerUp = 3,
    }
}
