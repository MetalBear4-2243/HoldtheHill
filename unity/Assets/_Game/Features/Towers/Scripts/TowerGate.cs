using System.Collections.Generic;

namespace HoldTheHill.Features.Towers
{
    /// <summary>
    /// What the run in play keeps closed, by tower id (the TowerData asset's name). Two lists:
    /// towers not banked yet (a kingdom's roster towers waiting on Boot Camp wins: the card shows locked),
    /// and upgrade levels not open yet (level 3 waits on map tiles: the tower panel's button says so).
    /// Empty means everything is open. Whoever starts the run fills it and clears it; the shop card, the
    /// tower panel and <see cref="TowerUpgradeRule"/> read it. Plain C#, so EditMode tests cover it.
    /// </summary>
    public static class TowerGate
    {
        private static readonly Dictionary<string, string> s_towers = new Dictionary<string, string>();
        private static readonly Dictionary<string, LevelLock> s_levels = new Dictionary<string, LevelLock>();

        private struct LevelLock
        {
            public int From;
            public string Hint;
        }

        /// <summary>True when nothing is closed.</summary>
        public static bool IsEmpty => s_towers.Count == 0 && s_levels.Count == 0;

        /// <summary>True when no upgrade level is closed (Boot Camp, classic levels, sieges).</summary>
        public static bool NoLevelLocked => s_levels.Count == 0;

        /// <summary>Opens everything.</summary>
        public static void Clear()
        {
            s_towers.Clear();
            s_levels.Clear();
        }

        /// <summary>Opens every upgrade level; locked towers stay.</summary>
        public static void ClearLevels()
        {
            s_levels.Clear();
        }

        /// <summary>Closes a tower: its card shows locked and <paramref name="hint"/> on hover.</summary>
        public static void LockTower(string towerId, string hint)
        {
            if (!string.IsNullOrEmpty(towerId))
            {
                s_towers[towerId] = hint ?? "";
            }
        }

        /// <summary>True when the tower's card is locked; <paramref name="hint"/> then says how to open it.</summary>
        public static bool IsTowerLocked(string towerId, out string hint)
        {
            hint = null;
            return towerId != null && s_towers.TryGetValue(towerId, out hint);
        }

        /// <summary>Closes <paramref name="level"/> and every level above it for a tower.</summary>
        public static void LockLevel(string towerId, int level, string hint)
        {
            if (!string.IsNullOrEmpty(towerId))
            {
                s_levels[towerId] = new LevelLock { From = level, Hint = hint ?? "" };
            }
        }

        /// <summary>True when the tower may not be upgraded to <paramref name="level"/>; <paramref name="hint"/> then says how to open it.</summary>
        public static bool IsLevelLocked(string towerId, int level, out string hint)
        {
            hint = null;
            if (towerId == null || !s_levels.TryGetValue(towerId, out LevelLock locked) || level < locked.From)
            {
                return false;
            }

            hint = locked.Hint;
            return true;
        }

        /// <summary>The highest level the tower may reach now; <see cref="int.MaxValue"/> when nothing is closed for it.</summary>
        public static int OpenLevel(string towerId)
        {
            return towerId != null && s_levels.TryGetValue(towerId, out LevelLock locked) ? locked.From - 1 : int.MaxValue;
        }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Clear();
    }
}
