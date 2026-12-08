namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// Who the Bombardier Beetle's death blast catches, and when the beetle shows it is about to
    /// blow, as plain C# so EditMode tests can cover it.
    /// </summary>
    public static class BombardierBlast
    {
        /// <summary>
        /// True for a tower <paramref name="dx"/>, <paramref name="dy"/> away from the beetle that is
        /// inside <paramref name="radius"/> (the edge counts) and not burrowed. A burrowed tower is safe.
        /// </summary>
        public static bool Catches(bool burrowed, float dx, float dy, float radius)
        {
            return !burrowed && dx * dx + dy * dy <= radius * radius;
        }

        /// <summary>True while it lives with health at or under <paramref name="share"/> of the maximum: the blast ring shows.</summary>
        public static bool Primed(double currentHealth, double maxHealth, float share)
        {
            return maxHealth > 0.0 && currentHealth > 0.0 && currentHealth <= maxHealth * share;
        }
    }
}
