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
        public const int CurrentVersion = 4;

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
            RemoveDuplicateNodes(data);
            return true;
        }

        // A node id listed twice (a hand-edited or merged file) would pay and refund twice: keep the first.
        private static void RemoveDuplicateNodes(SaveData data)
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            data.ownedNodes.RemoveAll(id => !seen.Add(id ?? ""));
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
