using System;
using HoldTheHill.Core.Save;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// Amber for a siege (DESIGN 9.5): the "waves cleared" of the usual rule are the quarters of the
    /// hill's health the player broke off (0 to 4), so a failed siege still pays for what it did.
    /// </summary>
    public static class SiegeAmber
    {
        /// <summary>Whole quarters of the hill's health removed: 0 for an untouched hill, 4 for a fallen one.</summary>
        public static int QuartersBroken(double hillHealth, double hillMaxHealth)
        {
            if (hillMaxHealth <= 0.0)
            {
                return 0;
            }

            double broken = 1.0 - Math.Max(0.0, Math.Min(hillMaxHealth, hillHealth)) / hillMaxHealth;
            // A hair of rounding must not turn a fallen hill into three quarters.
            return Math.Max(0, Math.Min(4, (int)Math.Floor(broken * 4.0 + 1e-9)));
        }

        /// <summary>The payout of a siege that ended with the hill at <paramref name="hillHealth"/>.</summary>
        public static AmberBreakdown For(double hillHealth, double hillMaxHealth, bool won, bool firstWin)
        {
            return AmberPayout.For(QuartersBroken(hillHealth, hillMaxHealth), won, won && firstWin, bossLevel: false);
        }
    }
}
