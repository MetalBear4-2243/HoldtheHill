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
    /// The 19 ant kingdoms, in the art source's order (kingdoms.py). Plain C# so the unlock rule and
    /// its tests need no assets; the art and trait text are on each kingdom's <see cref="KingdomData"/>.
    /// </summary>
    public static class KingdomCatalogue
    {
        public static readonly IReadOnlyList<KingdomInfo> All = new[]
        {
            new KingdomInfo("fire", "Fire Ants", isStarter: true),
            new KingdomInfo("carpenter", "Carpenter Ants", isStarter: true),
            new KingdomInfo("crazy", "Crazy Ants"),
            new KingdomInfo("pharaoh", "Pharaoh Ants"),
            new KingdomInfo("grease", "Grease Ants"),
            new KingdomInfo("argentine", "Argentine Ants"),
            new KingdomInfo("field", "Field Ants"),
            new KingdomInfo("odorous", "Odorous Ants"),
            new KingdomInfo("bull", "Bull Ants"),
            new KingdomInfo("sugar", "Sugar Ants"),
            new KingdomInfo("acrobat", "Acrobat Ants"),
            new KingdomInfo("bighead", "Big-Head Ants"),
            new KingdomInfo("leafcutter", "Leaf Cutter Ants"),
            new KingdomInfo("trapjaw", "Trap Jaw Ants"),
            new KingdomInfo("winter", "Winter Ants", isStarter: true),
            new KingdomInfo("redwood", "Red Wood Ants"),
            new KingdomInfo("turtle", "Turtle Ants"),
            new KingdomInfo("army", "Army Ants"),
            new KingdomInfo("goo", "Yellow Goo Ants"),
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
