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
        /// Upgrades <paramref name="data"/> in place, one version at a time. Returns false (and
        /// leaves the data alone) when it was written by a newer build, which this one can't read safely.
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
                        // A gap in the steps: no way to upgrade from here.
                        return false;
                }
            }

            data.levels ??= new System.Collections.Generic.List<LevelRecord>();
            data.chosenKingdom ??= "";
            data.unlockedKingdoms ??= new System.Collections.Generic.List<string>();
            data.newKingdoms ??= new System.Collections.Generic.List<string>();
            data.kingdomOrder ??= new System.Collections.Generic.List<string>();
            data.ownedNodes ??= new System.Collections.Generic.List<string>();
            data.campaignJson ??= "";
            data.seenCards ??= new System.Collections.Generic.List<string>();
            data.seenLessons ??= new System.Collections.Generic.List<string>();
            RemoveDuplicateNodes(data);
            return true;
        }

        // A node id listed twice (a hand-edited or merged file) would pay and refund twice: keep the first.
        private static void RemoveDuplicateNodes(SaveData data)
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            data.ownedNodes.RemoveAll(id => !seen.Add(id ?? ""));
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
            data.seenLessons ??= new System.Collections.Generic.List<string>();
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

            foreach (LevelRecord record in data.levels)
            {
                if (record != null && record.completed)
                {
                    AmberBreakdown pay = AmberPayout.For(0, true, true, LevelCatalogue.IsBossLevel(record.id));
                    data.amber += pay.FirstWin + pay.Boss;
                }
            }
        }
    }
}
