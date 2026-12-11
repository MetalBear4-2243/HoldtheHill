using System;
using UnityEngine;

namespace HoldTheHill.Features.PowerUps
{
    /// <summary>
    /// Which power-ups may drop right now. Two gates, both open by default:
    /// <see cref="IsTaught"/> (the tutorial's save data: has the player been shown this one?) and
    /// <see cref="FightAllows"/> (the fight's own list: a map fight opens kinds wedge by wedge).
    /// A kind drops only when both say yes. The drop roll reads <see cref="Allows"/>.
    /// </summary>
    public static class PowerUpTeaching
    {
        private static Func<PowerUpKind, bool> s_isTaught;
        private static Func<PowerUpKind, bool> s_fightAllows;

        /// <summary>
        /// The "taught" predicate. The tutorial sets it to read its save data
        /// (for example <c>kind => save.seenLessons.Contains(LessonId(kind))</c>). Null means all taught.
        /// </summary>
        public static Func<PowerUpKind, bool> IsTaught
        {
            get => s_isTaught;
            set => s_isTaught = value;
        }

        /// <summary>
        /// The fight's own gate. A map fight sets it from <see cref="AllowedInWedge"/> before the level
        /// loads and puts it back to null when the fight is over. Null means the fight allows all.
        /// </summary>
        public static Func<PowerUpKind, bool> FightAllows
        {
            get => s_fightAllows;
            set => s_fightAllows = value;
        }

        /// <summary>True when <paramref name="kind"/> may drop: taught, and allowed by the fight.</summary>
        public static bool Allows(PowerUpKind kind)
        {
            return (s_isTaught == null || s_isTaught(kind)) && (s_fightAllows == null || s_fightAllows(kind));
        }

        /// <summary>
        /// The tutorial lesson that teaches <paramref name="kind"/> (DESIGN 8.2): <c>pu-frenzy</c>,
        /// <c>pu-gift</c>, <c>pu-jelly</c>, <c>pu-flood</c>, <c>pu-rain</c>, <c>pu-shell</c>.
        /// </summary>
        public static string LessonId(PowerUpKind kind)
        {
            switch (kind)
            {
                case PowerUpKind.SwarmFrenzy: return "pu-frenzy";
                case PowerUpKind.RoyalGift: return "pu-gift";
                case PowerUpKind.RoyalJelly: return "pu-jelly";
                case PowerUpKind.StickyFlood: return "pu-flood";
                case PowerUpKind.AcidRain: return "pu-rain";
                case PowerUpKind.HardShell: return "pu-shell";
                default: return "pu-" + kind.ToString().ToLowerInvariant();
            }
        }

        /// <summary>
        /// The first wedge (1 to 6) of a map hex in which <paramref name="kind"/> may drop (DESIGN 7.3):
        /// Frenzy and Gift from the first, Jelly and Shell from wedge 2 (the first fight with a
        /// hazard), Flood from 3, Rain from 4.
        /// </summary>
        public static int FirstWedge(PowerUpKind kind)
        {
            switch (kind)
            {
                case PowerUpKind.RoyalJelly: return 2;
                case PowerUpKind.HardShell: return 2;
                case PowerUpKind.StickyFlood: return 3;
                case PowerUpKind.AcidRain: return 4;
                default: return 1;
            }
        }

        /// <summary>True when <paramref name="kind"/> may drop in wedge <paramref name="wedge"/> of a map hex.</summary>
        public static bool AllowedInWedge(PowerUpKind kind, int wedge)
        {
            return wedge >= FirstWedge(kind);
        }

        // Statics outlive a level and a test run: both gates open again on every Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_isTaught = null;
            s_fightAllows = null;
        }
    }
}
