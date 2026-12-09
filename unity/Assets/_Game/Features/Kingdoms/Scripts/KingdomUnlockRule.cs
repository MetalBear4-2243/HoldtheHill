using System;
using System.Collections.Generic;
using HoldTheHill.Core.Save;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// Which ant kingdoms the player may pick. Nothing is open before the tutorial phase is done;
    /// then the starters open. Every other kingdom is opened by name from the world map
    /// (<see cref="OpenOne"/>: its tile's siege was won). The older rule is kept for old saves and the
    /// dev console: every step of colony growth opens the next kingdom in a shuffled order. The shuffle runs once and is saved, so it feels random but a save always opens the same
    /// kingdom next, every step opens one (no dry spells), and an open kingdom never locks again.
    /// Plain C# over <see cref="SaveData"/>, so the tests reach it without a scene.
    /// </summary>
    public static class KingdomUnlockRule
    {
        /// <summary>Growth steps per newly opened kingdom.</summary>
        public const int GrowthPerUnlock = 1;

        /// <summary>
        /// Brings the save's kingdom fields up to date and returns the ids opened by this call, in the
        /// order they opened (empty when nothing changed). New ids are also added to
        /// <see cref="SaveData.newKingdoms"/>.
        /// </summary>
        /// <param name="data">The save data; changed in place.</param>
        /// <param name="tutorialDone">The tutorial phase is won (or skipped).</param>
        /// <param name="allIds">Every kingdom id, in catalogue order.</param>
        /// <param name="starterIds">The ids open from the start.</param>
        /// <param name="freshSeed">Seeds the shuffle the first time it runs; 0 is replaced by 1.</param>
        public static List<string> Apply(SaveData data, bool tutorialDone, IReadOnlyList<string> allIds,
            IReadOnlyList<string> starterIds, int freshSeed)
        {
            var opened = new List<string>();
            if (data == null || !tutorialDone)
            {
                return opened;
            }

            data.unlockedKingdoms ??= new List<string>();
            data.newKingdoms ??= new List<string>();
            data.kingdomOrder ??= new List<string>();

            foreach (string id in starterIds)
            {
                Open(data, id, opened);
            }

            EnsureOrder(data, allIds, starterIds, freshSeed);

            int due = Math.Min(Math.Max(0, data.colonyGrowth) / GrowthPerUnlock, data.kingdomOrder.Count);
            for (int i = 0; i < due; i++)
            {
                // An old save's line can name a kingdom this build does not have: it keeps its place in
                // the line (and its growth step) but is never opened.
                if (Contains(allIds, data.kingdomOrder[i]))
                {
                    Open(data, data.kingdomOrder[i], opened);
                }
            }

            return opened;
        }

        /// <summary>
        /// Opens one kingdom by id, whatever the shuffled order says (the world map names the kingdom
        /// each tile frees). Adds it to the opened and "new" lists. False when it was already open.
        /// </summary>
        public static bool OpenOne(SaveData data, string id)
        {
            if (data == null || string.IsNullOrEmpty(id))
            {
                return false;
            }

            data.unlockedKingdoms ??= new List<string>();
            data.newKingdoms ??= new List<string>();
            var opened = new List<string>();
            Open(data, id, opened);
            return opened.Count > 0;
        }

        /// <summary>True when the id is open in this save.</summary>
        public static bool IsUnlocked(SaveData data, string id) =>
            data != null && data.unlockedKingdoms != null && data.unlockedKingdoms.Contains(id);

        /// <summary>The non-starter kingdoms still locked, in the order they will open.</summary>
        public static List<string> StillLocked(SaveData data)
        {
            var locked = new List<string>();
            if (data?.kingdomOrder == null)
            {
                return locked;
            }

            foreach (string id in data.kingdomOrder)
            {
                if (!IsUnlocked(data, id))
                {
                    locked.Add(id);
                }
            }

            return locked;
        }

        private static void Open(SaveData data, string id, List<string> opened)
        {
            if (string.IsNullOrEmpty(id) || data.unlockedKingdoms.Contains(id))
            {
                return;
            }

            data.unlockedKingdoms.Add(id);
            if (!data.newKingdoms.Contains(id))
            {
                data.newKingdoms.Add(id);
            }

            opened.Add(id);
        }

        // Shuffles the non-starters once. A kingdom added to the game later goes on the end, so an
        // existing order never changes under a player.
        private static void EnsureOrder(SaveData data, IReadOnlyList<string> allIds, IReadOnlyList<string> starterIds, int freshSeed)
        {
            var missing = new List<string>();
            foreach (string id in allIds)
            {
                if (!Contains(starterIds, id) && !data.kingdomOrder.Contains(id))
                {
                    missing.Add(id);
                }
            }

            if (missing.Count == 0)
            {
                return;
            }

            if (data.kingdomOrder.Count == 0)
            {
                if (data.kingdomSeed == 0)
                {
                    data.kingdomSeed = freshSeed != 0 ? freshSeed : 1;
                }

                Shuffle(missing, data.kingdomSeed);
            }

            data.kingdomOrder.AddRange(missing);
        }

        // Fisher-Yates with System.Random, which gives the same sequence for the same seed on every platform.
        private static void Shuffle(List<string> ids, int seed)
        {
            var random = new Random(seed);
            for (int i = ids.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (ids[i], ids[j]) = (ids[j], ids[i]);
            }
        }

        private static bool Contains(IReadOnlyList<string> list, string id)
        {
            foreach (string candidate in list)
            {
                if (candidate == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
