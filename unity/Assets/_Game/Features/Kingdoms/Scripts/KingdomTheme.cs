using System;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// The UI kit the game is dressed in: the chosen kingdom's, or none (the team's own art) before a kingdom is
    /// chosen. <see cref="KingdomThemeSource"/> sets it; every <see cref="KitElement"/> follows it unless a
    /// <see cref="KitScope"/> above it shows another kit (the kingdom page's preview).
    /// </summary>
    public static class KingdomTheme
    {
        public static event Action Changed;

        public static KingdomUiKit Current { get; private set; }

        public static void Set(KingdomUiKit kit)
        {
            if (kit == Current)
            {
                return;
            }

            Current = kit;
            Changed?.Invoke();
        }

        // Domain reload is off on enter Play: statics keep last run's values without this.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Changed = null;
        }
    }
}
