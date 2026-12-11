using System.Collections.Generic;

namespace HoldTheHill.Core
{
    /// <summary>One level the player can pick: its id (the scene pair's name) and its title.</summary>
    public readonly struct LevelInfo
    {
        public LevelInfo(string id, string title, bool showsControlsHelp = false, bool isBossLevel = false)
        {
            Id = id;
            Title = title;
            ShowsControlsHelp = showsControlsHelp;
            IsBossLevel = isBossLevel;
        }

        /// <summary>The scene pair's name, see <see cref="LevelScenes"/>.</summary>
        public string Id { get; }

        /// <summary>What the level select shows.</summary>
        public string Title { get; }

        /// <summary>
        /// The controls help box opens with the level. Only on the tutorial: on later maps it would
        /// cover the road, and F1 still brings it up.
        /// </summary>
        public bool ShowsControlsHelp { get; }

        /// <summary>The level ends with a boss, so its first win pays the boss amber bonus.</summary>
        public bool IsBossLevel { get; }
    }

    /// <summary>
    /// The levels the home screen offers, in order: Boot Camp's four (First Dig, then B2 to B4 on the
    /// same hill), then the Meadow. The result panel's Next Level button follows the same order.
    /// </summary>
    public static class LevelCatalogue
    {
        public static readonly IReadOnlyList<LevelInfo> All = new[]
        {
            // Boot Camp B1. The id stays so old saves still count it as won. The Queen's lessons teach
            // the keys now, so the F1 box stays shut until asked for (docs/TUTORIAL_PLAN.md).
            new LevelInfo("L00_TutorialHill", "First Dig"),
            new LevelInfo("B2_KnowYourAnts", "Know Your Ants"),
            new LevelInfo("B3_WeatherTheHill", "Weather the Hill"),
            new LevelInfo("B4_RoyalDecree", "Royal Decree"),
            new LevelInfo("L01_Meadow", "Meadow", isBossLevel: true),
        };

        /// <summary>The shared battle scene pair that plays any battlefield (campaign fights).</summary>
        public const string FieldLevelId = "L10_Field";

        /// <summary>
        /// Levels that load like any other but have no pin on the classic level list. <see cref="TryFind"/>
        /// knows them; <see cref="All"/> does not, so the Map Room and the level builders skip them.
        /// </summary>
        public static readonly IReadOnlyList<LevelInfo> Unlisted = new[]
        {
            new LevelInfo(FieldLevelId, "Battlefield"),
        };

        /// <summary>
        /// The level after <paramref name="levelId"/> on <see cref="All"/>. False for the last level and
        /// for an id that is not listed (a campaign battlefield has no "next": it goes back to the map).
        /// </summary>
        public static bool TryNext(string levelId, out LevelInfo next)
        {
            for (int i = 0; i < All.Count - 1; i++)
            {
                if (All[i].Id == levelId)
                {
                    next = All[i + 1];
                    return true;
                }
            }

            next = default;
            return false;
        }

        /// <summary>True when the id is a boss level. False for an id that is not on the list.</summary>
        public static bool IsBossLevel(string levelId) => TryFind(levelId, out LevelInfo level) && level.IsBossLevel;

        /// <summary>Finds a level by id, listed or unlisted. False for an id that is on neither list.</summary>
        public static bool TryFind(string levelId, out LevelInfo level)
        {
            foreach (LevelInfo candidate in All)
            {
                if (candidate.Id == levelId)
                {
                    level = candidate;
                    return true;
                }
            }

            foreach (LevelInfo candidate in Unlisted)
            {
                if (candidate.Id == levelId)
                {
                    level = candidate;
                    return true;
                }
            }

            level = default;
            return false;
        }
    }
}
