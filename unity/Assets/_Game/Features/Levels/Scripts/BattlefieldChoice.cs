using System.Collections.Generic;
using HoldTheHill.Features.Hazards;
using UnityEngine;

namespace HoldTheHill.Features.Levels
{
    /// <summary>
    /// Hand-off to the shared battle scene: which battlefield the next fight is on and which hazards
    /// it brings. Set it, then load <c>LevelCatalogue.FieldLevelId</c>. It stays until
    /// <see cref="Clear"/>, so Restart plays the same battlefield again.
    /// </summary>
    public static class BattlefieldChoice
    {
        /// <summary>The battlefield to load, or null (the scene then shows its own default).</summary>
        public static BattlefieldData Field { get; private set; }

        /// <summary>The fight's hazards, or null (the battlefield's own default hazards, if any).</summary>
        public static IReadOnlyList<LevelHazardSchedule.Entry> Hazards { get; private set; }

        /// <summary>Chooses the battlefield and hazards of the next fight. An empty hazard list means none.</summary>
        public static void Set(BattlefieldData field, IReadOnlyList<LevelHazardSchedule.Entry> hazards = null)
        {
            Field = field;
            Hazards = hazards != null ? new List<LevelHazardSchedule.Entry>(hazards) : null;
        }

        /// <summary>Forgets the choice. Call it when the fight is left for the map or home.</summary>
        public static void Clear()
        {
            Field = null;
            Hazards = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Clear();
    }
}
