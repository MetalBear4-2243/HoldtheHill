using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Enemies
{
    /// <summary>
    /// Every boss walking right now, oldest first; the HUD's boss bar shows the first. A boss adds
    /// itself when it has its road (Start) and removes itself when it is disabled (killed, at the
    /// Queen, or unloaded with its level).
    /// </summary>
    public static class BossBars
    {
        private static readonly List<IBossBarSource> s_live = new List<IBossBarSource>();

        /// <summary>The bosses walking right now, oldest first.</summary>
        public static IReadOnlyList<IBossBarSource> Live => s_live;

        /// <summary>A boss walked in.</summary>
        public static event Action<IBossBarSource> Appeared;

        /// <summary>A boss left. It is already out of <see cref="Live"/> when this is raised.</summary>
        public static event Action<IBossBarSource> Gone;

        /// <summary>Adds a boss. Adding one that is already in does nothing.</summary>
        public static void Add(IBossBarSource boss)
        {
            if (boss == null || s_live.Contains(boss))
            {
                return;
            }

            s_live.Add(boss);
            Appeared?.Invoke(boss);
        }

        /// <summary>Removes a boss. Removing one that is not in does nothing.</summary>
        public static void Remove(IBossBarSource boss)
        {
            if (boss != null && s_live.Remove(boss))
            {
                Gone?.Invoke(boss);
            }
        }

        /// <summary>
        /// True for any boss: an enemy that has a boss bar, because it is an <see cref="IBossBarSource"/>
        /// itself or carries a component that is one (the Centipede's <see cref="CentipedeBossBar"/>).
        /// Rules that spare bosses (Deep Frost's freeze) ask this, so a new boss is covered the day it
        /// gets its bar. Works before the boss has walked in and been added to <see cref="Live"/>.
        /// </summary>
        public static bool IsBoss(Component enemy)
        {
            if (enemy == null)
            {
                return false;
            }

            return enemy is IBossBarSource || enemy.GetComponent<IBossBarSource>() != null;
        }

        // Domain reload is on, but clearing keeps Play mode safe if that ever changes.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_live.Clear();
            Appeared = null;
            Gone = null;
        }
    }
}
