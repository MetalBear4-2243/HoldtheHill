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

        /// <summary>Pickable as soon as the tutorial phase is done. Every kingdom of the Beta is.</summary>
        public bool IsStarter { get; }
    }

    /// <summary>
    /// The three playable ant kingdoms of the Beta (owner, 2026-12-09): Fire, Carpenter and Army, all open
    /// from the end of Boot Camp. The other 16 show on the kingdom page as locked "coming soon" icons
    /// (<see cref="LockedKingdoms"/>: a crest and a description box each, nothing to play); 14 of them are kept
    /// whole on the branch nilly/kingdoms-all-20. A save that names one is read as if it did not
    /// (ColonyGrowth). Plain C# so the unlock rule and its tests need no assets; the art and trait text are
    /// on each kingdom's <see cref="KingdomData"/>.
    /// </summary>
    public static class KingdomCatalogue
    {
        public static readonly IReadOnlyList<KingdomInfo> All = new[]
        {
            new KingdomInfo("fire", "Fire Ants", isStarter: true),
            new KingdomInfo("carpenter", "Carpenter Ants", isStarter: true),
            new KingdomInfo("army", "Army Ants", isStarter: true),
        };

        /// <summary>What the first tower of a fight is called when no kingdom leads.</summary>
        public const string PlainStarterTower = "Ant";

        /// <summary>
        /// The name of a kingdom's roster tower 1, its starter (the Founding Swarm's free build): text that has no
        /// kingdom asset at hand reads it here. The roster on the kingdom's data is the truth; a test keeps the two equal.
        /// </summary>
        public static string StarterTowerName(string kingdomId)
        {
            switch (kingdomId)
            {
                case "fire": return "Ember Guard";
                case "carpenter": return "Chisel Bite";
                case "army": return "Bivouac";
                default: return PlainStarterTower;
            }
        }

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
