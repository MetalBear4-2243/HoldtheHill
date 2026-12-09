using System;
using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Progression;
using UnityEngine;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>
    /// The game's door to the kingdom save fields: growing the colony, opening kingdoms through
    /// <see cref="KingdomUnlockRule"/>, and the player's chosen kingdom. Static like
    /// <see cref="SaveStore"/>, whose one save file it reads and writes.
    /// </summary>
    /// <remarks>
    /// Kingdoms open from the world map: winning a kingdom tile's siege cuts its moon thread and
    /// calls <see cref="Unlock"/> with that kingdom's id (MapBattleResult). <see cref="Grow"/>, the
    /// older random-order unlock, is no longer called by a level win; it stays for the dev console,
    /// and what an old save had already opened stays open.
    /// </remarks>
    public static class ColonyGrowth
    {
        /// <summary>Raised once per kingdom that opens, with its id.</summary>
        public static event Action<string> KingdomUnlocked;

        /// <summary>Raised when the chosen kingdom changes, with its id.</summary>
        public static event Action<string> KingdomChosen;

        private static SaveData Data => SaveStore.Data;

        /// <summary>True when the tutorial phase is done, so the kingdom page is open.</summary>
        public static bool KingdomsOpen => TutorialPhase.IsComplete(Data);

        /// <summary>The chosen kingdom's id, or empty when none is chosen.</summary>
        public static string Chosen => Data.chosenKingdom ?? "";

        /// <summary>
        /// True when a kingdom is chosen, still open and in the game. A save that leads a kingdom the
        /// catalogue no longer has reads as "none chosen", so the throne asks again.
        /// </summary>
        public static bool HasChosen => !string.IsNullOrEmpty(Chosen) && IsUnlocked(Chosen);

        /// <summary>
        /// True when the kingdom may be picked: open in the save and in the catalogue. The save's lists are
        /// filtered here, at read, and never trimmed: an id the catalogue does not have (a kingdom cut from
        /// this build) stays in the file and counts again if the kingdom comes back.
        /// </summary>
        public static bool IsUnlocked(string id) => InGame(id) && KingdomUnlockRule.IsUnlocked(Data, id);

        /// <summary>True when the kingdom opened since the kingdom page last showed it.</summary>
        public static bool IsNew(string id) => InGame(id) && Data.newKingdoms != null && Data.newKingdoms.Contains(id);

        /// <summary>Kingdoms opened since the page last showed them.</summary>
        public static int NewCount => CountInGame(Data.newKingdoms);

        /// <summary>How many kingdoms are open.</summary>
        public static int OpenCount => CountInGame(Data.unlockedKingdoms);

        private static bool InGame(string id) => !string.IsNullOrEmpty(id) && KingdomCatalogue.TryFind(id, out _);

        private static int CountInGame(List<string> ids)
        {
            int count = 0;
            if (ids != null)
            {
                foreach (string id in ids)
                {
                    if (InGame(id))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// Brings the open kingdoms up to date (the starters open once the tutorial is won) and saves
        /// when anything changed. Returns the ids it opened.
        /// </summary>
        public static List<string> Refresh()
        {
            List<string> opened = KingdomUnlockRule.Apply(Data, KingdomsOpen, KingdomCatalogue.AllIds(),
                KingdomCatalogue.StarterIds(), FreshSeed());
            if (opened.Count > 0)
            {
                SaveStore.Save();
                foreach (string id in opened)
                {
                    KingdomUnlocked?.Invoke(id);
                }
            }

            return opened;
        }

        /// <summary>
        /// The colony grew by <paramref name="steps"/>: each step opens the next locked kingdom.
        /// Does nothing before the tutorial phase is done. Returns the ids it opened.
        /// </summary>
        public static List<string> Grow(int steps = 1)
        {
            if (steps <= 0 || !KingdomsOpen)
            {
                return new List<string>();
            }

            Data.colonyGrowth += steps;
            List<string> opened = Refresh();
            if (opened.Count == 0)
            {
                SaveStore.Save();
            }

            return opened;
        }

        /// <summary>
        /// Opens one named kingdom (the world map: its moon thread was cut). Saves and raises
        /// <see cref="KingdomUnlocked"/> when it was locked. False when the id is unknown or already open.
        /// </summary>
        public static bool Unlock(string id)
        {
            if (!KingdomCatalogue.TryFind(id, out _) || !KingdomUnlockRule.OpenOne(Data, id))
            {
                return false;
            }

            SaveStore.Save();
            KingdomUnlocked?.Invoke(id);
            return true;
        }

        /// <summary>Picks a kingdom. False (and nothing changes) when it is locked or unknown.</summary>
        public static bool Choose(string id)
        {
            if (!KingdomCatalogue.TryFind(id, out _) || !IsUnlocked(id))
            {
                return false;
            }

            if (Data.chosenKingdom != id)
            {
                Data.chosenKingdom = id;
                SaveStore.Save();
                KingdomChosen?.Invoke(id);
            }

            return true;
        }

        /// <summary>The kingdom page has shown the new kingdoms; clears their "New" tags.</summary>
        public static void MarkAllSeen()
        {
            if (Data.newKingdoms != null && Data.newKingdoms.Count > 0)
            {
                Data.newKingdoms.Clear();
                SaveStore.Save();
            }
        }

        /// <summary>Dev console: forgets every kingdom field (choice, opened, order, growth).</summary>
        public static void ResetForDev()
        {
            Data.chosenKingdom = "";
            Data.unlockedKingdoms.Clear();
            Data.newKingdoms.Clear();
            Data.kingdomOrder.Clear();
            Data.kingdomSeed = 0;
            Data.colonyGrowth = 0;
            SaveStore.Save();
            Refresh();
        }

        // Any non-zero number; the rule saves it, so it only matters the first time.
        private static int FreshSeed()
        {
            int seed = Environment.TickCount ^ (int)DateTime.UtcNow.Ticks;
            return seed != 0 ? seed : 1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            KingdomUnlocked = null;
            KingdomChosen = null;
        }
    }
}
