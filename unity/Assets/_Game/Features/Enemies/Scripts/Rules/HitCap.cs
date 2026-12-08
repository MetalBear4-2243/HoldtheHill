using System;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// The Tick's armour, as plain C# so EditMode tests can cover it: no single hit takes more than
    /// the cap. Many small hits get through whole; one big hit is mostly wasted.
    /// </summary>
    public static class HitCap
    {
        /// <summary>
        /// The part of <paramref name="damage"/> that lands under <paramref name="cap"/>.
        /// <paramref name="capped"/> is true when some of the hit was thrown away. A cap of zero or
        /// less means no cap.
        /// </summary>
        public static double Apply(double damage, double cap, out bool capped)
        {
            capped = false;
            if (damage <= 0.0)
            {
                return 0.0;
            }

            if (cap <= 0.0 || damage <= cap)
            {
                return damage;
            }

            capped = true;
            return Math.Min(damage, cap);
        }
    }
}
