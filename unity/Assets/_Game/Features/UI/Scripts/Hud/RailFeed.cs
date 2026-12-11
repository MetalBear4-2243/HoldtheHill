using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.UI
{
    /// <summary>
    /// The one door other systems use to put things in the battle screen's rails. The rail blocks
    /// (<see cref="RailObjective"/>, <see cref="RailHazardForecast"/>, <see cref="RailTriangleBadge"/>,
    /// <see cref="RailBuffList"/>, <see cref="RailWaveTracker"/>) read from here and redraw on
    /// <see cref="Changed"/>; nothing here knows who feeds it.
    /// <list type="bullet">
    /// <item>Run-scoped (the objective line, the announced hazard) is forgotten when the run ends.</item>
    /// <item>Battle-scoped (the triangle badge, extra buff rows) stays through a Restart; its owner clears it.</item>
    /// </list>
    /// </summary>
    public static class RailFeed
    {
        /// <summary>One row of the right rail's buff list.</summary>
        public readonly struct BuffRow
        {
            public readonly Sprite Icon;
            public readonly string Text;

            public BuffRow(Sprite icon, string text)
            {
                Icon = icon;
                Text = text;
            }
        }

        private static readonly List<BuffRow> s_extraBuffs = new List<BuffRow>();

        /// <summary>Raised after any value here changes.</summary>
        public static event Action Changed;

        /// <summary>The objective plate's line, or null to let the plate write its own ("Hold 5 waves").</summary>
        public static string Objective { get; private set; }

        /// <summary>True while a hazard has been announced and has not been cleared.</summary>
        public static bool HazardAnnounced { get; private set; }
        public static string HazardName { get; private set; }
        public static Sprite HazardIcon { get; private set; }

        /// <summary>The <see cref="Time.time"/> at which the announced hazard starts.</summary>
        public static float HazardStartsAt { get; private set; }

        /// <summary>True while the campaign has given the badge something to show.</summary>
        public static bool TrianglesShown { get; private set; }

        /// <summary>Fights already won on this hex (0 to <see cref="TrianglesTotal"/>).</summary>
        public static int TrianglesWon { get; private set; }

        /// <summary>The fight being played, from 1; 0 when none is.</summary>
        public static int TriangleCurrent { get; private set; }
        public static int TrianglesTotal { get; private set; } = 6;

        /// <summary>Buff rows shown after the hex buffs the list reads for itself (new buff kinds, run perks).</summary>
        public static IReadOnlyList<BuffRow> ExtraBuffs => s_extraBuffs;

        /// <summary>
        /// Optional: the icon the wave tracker shows for an enemy prefab. Null, or a null result, falls
        /// back to the prefab's own sprite.
        /// </summary>
        public static Func<GameObject, Sprite> EnemyIcon { get; set; }

        /// <summary>Art wiring: gives the icon for an art key (icon_hazard_bird). Null or a null result means no icon.</summary>
        public static Func<string, Sprite> IconByKey { get; set; }

        /// <summary>Sets the objective plate's line ("Break the hill  2:41"). Null or empty gives the plate back its own line.</summary>
        public static void SetObjective(string line)
        {
            line = string.IsNullOrEmpty(line) ? null : line;
            if (line != Objective)
            {
                Objective = line;
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// A hazard's warning has begun: the forecast shows its icon, name and the seconds until it
        /// starts (game time). Stays until <see cref="ClearHazard"/> or a few seconds after it starts.
        /// </summary>
        public static void AnnounceHazard(string name, Sprite icon, float secondsUntilStart)
        {
            HazardAnnounced = true;
            HazardName = name;
            HazardIcon = icon;
            HazardStartsAt = Time.time + Mathf.Max(0f, secondsUntilStart);
            Changed?.Invoke();
        }

        public static void ClearHazard()
        {
            if (HazardAnnounced)
            {
                HazardAnnounced = false;
                HazardName = null;
                HazardIcon = null;
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Shows the triangle badge: <paramref name="won"/> wedges filled and wedge
        /// <paramref name="current"/> (from 1) pulsing. The badge still hides itself outside map battles.
        /// </summary>
        public static void SetTriangles(int won, int current, int total = 6)
        {
            TrianglesShown = true;
            TrianglesTotal = Mathf.Max(1, total);
            TrianglesWon = Mathf.Clamp(won, 0, TrianglesTotal);
            TriangleCurrent = Mathf.Clamp(current, 0, TrianglesTotal);
            Changed?.Invoke();
        }

        public static void HideTriangles()
        {
            if (TrianglesShown)
            {
                TrianglesShown = false;
                Changed?.Invoke();
            }
        }

        /// <summary>Replaces the extra buff rows. Null or empty removes them.</summary>
        public static void SetExtraBuffs(IReadOnlyList<BuffRow> rows)
        {
            s_extraBuffs.Clear();
            if (rows != null)
            {
                s_extraBuffs.AddRange(rows);
            }

            Changed?.Invoke();
        }

        /// <summary>Forgets what belongs to one run. The rail blocks call it when the run ends.</summary>
        public static void ClearRunScoped()
        {
            bool changed = Objective != null || HazardAnnounced;
            Objective = null;
            HazardAnnounced = false;
            HazardName = null;
            HazardIcon = null;
            if (changed)
            {
                Changed?.Invoke();
            }
        }

        // Statics outlive a level restart and a PlayMode test run: start each Play from nothing.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            Objective = null;
            HazardAnnounced = false;
            HazardName = null;
            HazardIcon = null;
            HazardStartsAt = 0f;
            TrianglesShown = false;
            TrianglesWon = 0;
            TriangleCurrent = 0;
            TrianglesTotal = 6;
            s_extraBuffs.Clear();
            EnemyIcon = null;
            IconByKey = null;
        }
    }
}
