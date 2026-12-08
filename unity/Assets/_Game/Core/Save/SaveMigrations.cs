using System;
using System.Collections.Generic;
using HoldTheHill.Core;

namespace HoldTheHill.Core.Save
{
    /// <summary>
    /// Brings save data written by an older build up to <see cref="CurrentVersion"/>. When the
    /// layout changes, raise <see cref="CurrentVersion"/> and add one step to <see cref="Upgrade"/>.
    /// </summary>
    public static class SaveMigrations
    {
        /// <summary>The layout this build writes.</summary>
        public const int CurrentVersion = 5;

        /// <summary>
        /// Upgrades <paramref name="data"/> in place, one version at a time, then tidies what a
        /// hand-edited or damaged file can hold (see <see cref="Tidy"/>). Returns false (and leaves the
        /// data alone) when it was written by a newer build, which this one can't read safely.
        /// </summary>
        public static bool Upgrade(SaveData data)
        {
            if (data.version > CurrentVersion)
            {
                return false;
            }

            while (data.version < CurrentVersion)
            {
                switch (data.version)
                {
                    // 0: a file with no version field. Version 1 added nothing it lacks; the
                    // missing list is filled in below.
                    case 0:
                        data.version = 1;
                        break;

                    // 1 to 2: the ant kingdom fields. All start empty; the lists are filled in below.
                    case 1:
                        data.version = 2;
                        break;

                    // 2 to 3: the skill tree. Every level already won is paid its first-win (and
                    // boss) amber once, so an old save does not start behind.
                    case 2:
                        BackPayAmber(data);
                        data.version = 3;
                        break;

                    // 3 to 4: the world map campaign moves into this file (CampaignSave copies an
                    // old campaign.json in on first use), and the tutorial's seen name cards.
                    case 3:
                        data.version = 4;
                        break;

                    // 4 to 5: the lessons the player has been taught. A save that already won First
                    // Dig was taught its lessons, so they never hold the game again on a replay.
                    case 4:
                        MarkFirstDigLessons(data);
                        data.version = 5;
                        break;

                    default:
                        // A gap in the steps (or a negative version): no way to upgrade from here.
                        return false;
                }
            }

            Tidy(data);
            return true;
        }

        /// <summary>
        /// Makes loaded data safe for the game to read, keeping all progress: missing lists become
        /// empty, empty and repeated ids go (the first stays), a level listed twice keeps its best
        /// record, hill health stays within 0..1, and amber and colony growth are never negative.
        /// </summary>
        private static void Tidy(SaveData data)
        {
            data.levels ??= new List<LevelRecord>();
            data.chosenKingdom ??= "";
            data.unlockedKingdoms ??= new List<string>();
            data.newKingdoms ??= new List<string>();
            data.kingdomOrder ??= new List<string>();
            data.ownedNodes ??= new List<string>();
            data.campaignJson ??= "";
            data.seenCards ??= new List<string>();
            data.seenLessons ??= new List<string>();

            MergeLevels(data.levels);
            // A node id listed twice would pay and refund twice; a kingdom twice would skip a later one.
            KeepFirstOfEach(data.unlockedKingdoms);
            KeepFirstOfEach(data.newKingdoms);
            KeepFirstOfEach(data.kingdomOrder);
            KeepFirstOfEach(data.ownedNodes);
            KeepFirstOfEach(data.seenCards);
            KeepFirstOfEach(data.seenLessons);
            data.amber = Math.Max(0, data.amber);
            data.colonyGrowth = Math.Max(0, data.colonyGrowth);
        }

        private static void KeepFirstOfEach(List<string> ids)
        {
            var seen = new HashSet<string>();
            ids.RemoveAll(id => string.IsNullOrEmpty(id) || !seen.Add(id));
        }

        private static void MergeLevels(List<LevelRecord> levels)
        {
            var byId = new Dictionary<string, LevelRecord>();
            levels.RemoveAll(record =>
            {
                if (record == null || string.IsNullOrEmpty(record.id))
                {
                    return true;
                }

                record.bestHillHealth = float.IsNaN(record.bestHillHealth) ? 0f : Math.Max(0f, Math.Min(1f, record.bestHillHealth));
                if (!byId.TryGetValue(record.id, out LevelRecord first))
                {
                    byId.Add(record.id, record);
                    return false;
                }

                first.completed |= record.completed;
                first.bestHillHealth = Math.Max(first.bestHillHealth, record.bestHillHealth);
                return true;
            });
        }

        /// <summary>The level id of Boot Camp B1, First Dig (kept from Tutorial Hill so old saves count it).</summary>
        public const string FirstDigLevelId = "L00_TutorialHill";

        /// <summary>
        /// The lessons First Dig taught before lessons were remembered (the ids are LessonStrings keys;
        /// Core cannot read that table, and a test keeps the two in step).
        /// </summary>
        public static readonly string[] FirstDigLessons =
        {
            "place", "place-square", "upgrade", "second-ant", "next-wave", "honeydew",
            "queen-bar", "wave-pay", "scarabs", "sell", "speed", "class-sniper",
        };

        private static void MarkFirstDigLessons(SaveData data)
        {
            data.seenLessons ??= new List<string>();
            if (data.levels == null)
            {
                return;
            }

            foreach (LevelRecord record in data.levels)
            {
                if (record != null && record.completed && record.id == FirstDigLevelId)
                {
                    foreach (string lesson in FirstDigLessons)
                    {
                        if (!data.seenLessons.Contains(lesson))
                        {
                            data.seenLessons.Add(lesson);
                        }
                    }
                }
            }
        }

        private static void BackPayAmber(SaveData data)
        {
            if (data.levels == null)
            {
                return;
            }

            // Once per level id, so a level listed twice is not paid twice.
            var paid = new HashSet<string>();
            foreach (LevelRecord record in data.levels)
            {
                if (record != null && record.completed && !string.IsNullOrEmpty(record.id) && paid.Add(record.id))
                {
                    AmberBreakdown pay = AmberPayout.For(0, true, true, LevelCatalogue.IsBossLevel(record.id));
                    data.amber += pay.FirstWin + pay.Boss;
                }
            }
        }
    }
}
