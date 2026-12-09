using System.Collections.Generic;

namespace HoldTheHill.Features.Kingdoms
{
    /// <summary>One ant kingdom: its id (the art folder's name), what the screens call it, and whether it is open from the start.</summary>
    public readonly struct KingdomInfo
    {
        public KingdomInfo(string id, string displayName, bool isStarter = false)
        {
            Id = id;
            DisplayName = displayName;
            IsStarter = isStarter;
        }

        /// <summary>Lower-case id, e.g. "fire"; the same as the art source's kingdom folder.</summary>
        public string Id { get; }

        /// <summary>What the kingdom page shows, e.g. "Fire Ants".</summary>
        public string DisplayName { get; }

        /// <summary>Pickable as soon as the tutorial phase is done. The rest open as the colony grows.</summary>
        public bool IsStarter { get; }
    }

    /// <summary>
    /// The five ant kingdoms of the Beta, in the art source's order (kingdoms.py). The other 14 are kept
    /// whole on the branch nilly/kingdoms-all-20; a save that names one is read as if it did not (ColonyGrowth). Plain C# so the unlock rule and
    /// its tests need no assets; the art and trait text are on each kingdom's <see cref="KingdomData"/>.
    /// </summary>
    public static class KingdomCatalogue
    {
        public static readonly IReadOnlyList<KingdomInfo> All = new[]
        {
            new KingdomInfo("fire", "Fire Ants", isStarter: true),
            new KingdomInfo("carpenter", "Carpenter Ants", isStarter: true),
            new KingdomInfo("sugar", "Sugar Ants"),
            new KingdomInfo("winter", "Winter Ants", isStarter: true),
            new KingdomInfo("army", "Army Ants"),
        };

        /// <summary>The ids of every kingdom, in catalogue order.</summary>
        public static List<string> AllIds()
        {
            var ids = new List<string>(All.Count);
            foreach (KingdomInfo kingdom in All)
            {
                ids.Add(kingdom.Id);
            }

            return ids;
        }

        /// <summary>The ids of the kingdoms open from the start, in catalogue order.</summary>
        public static List<string> StarterIds()
        {
            var ids = new List<string>();
            foreach (KingdomInfo kingdom in All)
            {
                if (kingdom.IsStarter)
                {
                    ids.Add(kingdom.Id);
                }
            }

            return ids;
        }

        /// <summary>Finds a kingdom by id. False for an id that is not on the list.</summary>
        public static bool TryFind(string id, out KingdomInfo kingdom)
        {
            foreach (KingdomInfo candidate in All)
            {
                if (candidate.Id == id)
                {
                    kingdom = candidate;
                    return true;
                }
            }

            kingdom = default;
            return false;
        }

        /// <summary>The display name for an id, or the id itself when it is not on the list.</summary>
        public static string NameOf(string id) => TryFind(id, out KingdomInfo kingdom) ? kingdom.DisplayName : id;
    }
}
