using HoldTheHill.Features.Combat;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The Pond Skater's rule, as plain C# so EditMode tests can cover it: nothing slows it. The slow
    /// part of a status effect is dropped; a damage-over-time part (poison) still lands.
    /// </summary>
    public static class SlowImmunity
    {
        /// <summary>
        /// Takes the slow out of <paramref name="status"/>. Returns true when it had one.
        /// <paramref name="kept"/> is what is left; check its <see cref="StatusEffectData.IsValid"/>
        /// before applying it (a pure slow leaves nothing).
        /// </summary>
        public static bool Strip(StatusEffectData status, out StatusEffectData kept)
        {
            kept = status;
            if (status.SlowMultiplier >= 1f)
            {
                return false;
            }

            kept.SlowMultiplier = 1f;
            return true;
        }
    }
}
