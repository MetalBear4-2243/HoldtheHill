using System;
using System.Collections.Generic;
using System.Text;

namespace HoldTheHill.Features.WorldMap
{
    /// <summary>Player-facing text of the six-fights campaign (the older map text stays in <see cref="WorldMapStrings"/>).</summary>
    public static class CampaignStrings
    {
        // Side panel
        public const string Fight = "Fight";
        public const string Siege = "Siege";
        public const string SiegeTypeName = "Siege";
        public const string FightOfFormat = "Fight {0} of 6: {1}";
        public const string SiegeHeader = "Fight 7: break the hill";
        public const string AllWon = "All six won";
        public const string Claimed = "Yours";
        public const string RowWon = "Won";
        public const string RowNext = "Next";
        public const string RowLocked = "Later";
        public const string RowTried = "Lost";
        public const string RowTitleFormat = "{0}. {1}";
        public const string RowDetailFormat = "{0}";
        public const string RowDetailHazardFormat = "{0}  |  {1}";
        public const string HazardJoin = " + ";
        public const string BootCampDetail = "Boot Camp lesson";
        public const string SiegeDetailFormat = "Break their hill to cut the thread";
        public const string MoonSiegeDetail = "Break the Moon Hill: the last thread";
        // A kingdom tile is a rival hill (owner, 2026-12-09): its siege cuts a moon thread and frees nobody.
        public const string RewardThreadFormat = "Cuts the {0}' thread";
        public const string RewardThreadCutFormat = "The {0}' thread is cut";

        // What a hex unlocks (HexEntry.Unlocks), on its own line under the reward.
        public const string RewardUnlocksFormat = "Unlocks {0}";
        public const string UnlockLevelFormat = "level {0} for {1}";
        public const string UnlockJoin = ", ";
        public const string UnlockGroupJoin = "; ";

        // The tile gate (TowerGateRule): a tower hex, a boss or the first rival hill opens level 3 for one roster tower.
        public const string RewardLevel3Format = "Unlocks level 3: {0}";
        public const string RewardLevel3Plain = "Unlocks level 3 for a tower";
        public const string RewardLevel3Owned = "Yours: a tower's level 3";
        public const string NoticeLevel3Format = "Level 3 unlocked: {0}.";
        public const string NoticeLevel3Plain = "Level 3 unlocked for a tower.";
        public const string TowerLandTitle = "Tower land";

        /// <summary>
        /// The panel line for a hex that opens level 3 for roster slot <paramref name="slot"/> (from 1) when taken:
        /// "Unlocks level 3: Bivouac", with the tower's name in the leading kingdom. Empty when it opens nothing.
        /// </summary>
        public static string Level3Line(int slot, string towerName)
        {
            if (slot <= 0) return "";
            return string.IsNullOrEmpty(towerName) ? RewardLevel3Plain : string.Format(RewardLevel3Format, towerName);
        }

        /// <summary>The win notice with what the claim opened after it: "The land is yours. Level 3 unlocked: Bivouac."</summary>
        public static string NoticeWithLevel3(string notice, int slot, string towerName)
        {
            if (slot <= 0) return notice ?? "";
            string line = string.IsNullOrEmpty(towerName) ? NoticeLevel3Plain : string.Format(NoticeLevel3Format, towerName);
            return string.IsNullOrEmpty(notice) ? line : notice + " " + line;
        }
        public const string GateHintLand = "Take a tower land or beat a boss on the map to unlock";
        public const string GateHintSiege = "Break a rival hill on the map to unlock";

        /// <summary>
        /// The side panel's line for what a hex unlocks: "Unlocks Trap Jaw Ant", "Unlocks level 3 for Ant, Sap Ant",
        /// or both joined with "; ". Empty when the list is empty, so the panel shows no line.
        /// </summary>
        /// <param name="towerName">The tower's name on screen for its id; null spells the id out ("TrapJawAnt" as "Trap Jaw Ant").</param>
        public static string UnlocksLine(IReadOnlyList<TowerUnlock> unlocks, Func<string, string> towerName = null)
        {
            if (unlocks == null || unlocks.Count == 0) return "";

            var groups = new List<string>();
            var towers = new List<string>();
            var levels = new SortedDictionary<int, List<string>>();
            foreach (TowerUnlock unlock in unlocks)
            {
                // A slot unlock (the tile gate) has its own line, Level3Line: it names a roster slot, not a tower.
                if (unlock == null || unlock.IsSlots || string.IsNullOrEmpty(unlock.TowerId)) continue;
                string name = towerName != null ? towerName(unlock.TowerId) : null;
                if (string.IsNullOrEmpty(name)) name = SpellOut(unlock.TowerId);
                if (!unlock.IsLevel)
                {
                    towers.Add(name);
                    continue;
                }

                if (!levels.TryGetValue(unlock.Level, out List<string> names)) levels[unlock.Level] = names = new List<string>();
                names.Add(name);
            }

            if (towers.Count > 0) groups.Add(string.Join(UnlockJoin, towers));
            foreach (KeyValuePair<int, List<string>> level in levels)
            {
                groups.Add(string.Format(UnlockLevelFormat, level.Key, string.Join(UnlockJoin, level.Value)));
            }

            return groups.Count == 0 ? "" : string.Format(RewardUnlocksFormat, string.Join(UnlockGroupJoin, groups));
        }

        /// <summary>The reward line with the unlock line under it; the reward alone when the hex unlocks nothing.</summary>
        public static string RewardWithUnlocks(string reward, string unlocksLine)
        {
            if (string.IsNullOrEmpty(unlocksLine)) return reward ?? "";
            return string.IsNullOrEmpty(reward) ? unlocksLine : reward + "\n" + unlocksLine;
        }

        // "TrapJawAnt" reads "Trap Jaw Ant".
        private static string SpellOut(string id)
        {
            var text = new StringBuilder(id.Length + 4);
            for (int i = 0; i < id.Length; i++)
            {
                if (i > 0 && char.IsUpper(id[i]) && !char.IsUpper(id[i - 1])) text.Append(' ');
                text.Append(id[i]);
            }

            return text.ToString();
        }
        public const string RewardBuffFormat = "Gives {0}";
        public const string RewardBuffOwnedFormat = "Yours: {0}";
        public const string RewardStart = "Your home hill";

        /// <summary>A bonus hex's title: the bonus it gives (the region and distance go on the line under it).</summary>
        public static string BuffTitle(HexBuffKind kind)
        {
            switch (kind)
            {
                case HexBuffKind.StartingHoneydew: return "Honeydew Cache";
                case HexBuffKind.TowerDamagePercent: return "Sharp Jaws";
                case HexBuffKind.AttackSpeedPercent: return "Quick Jaws";
                case HexBuffKind.QueenHealth: return "Royal Jelly";
                case HexBuffKind.BuildCostPercent: return "Builder Ants";
                case HexBuffKind.WaveReward: return "Honeypot Ants";
                case HexBuffKind.SiegeBrood: return "Brood Chamber";
                case HexBuffKind.AmberCache: return "Amber Find";
                case HexBuffKind.StartPowerUp: return "Forager Gifts";
                default: return "Bonus";
            }
        }
        public const string RewardStartLine = "Home ground: no prize, but every campaign starts here";
        public const string RewardNone = "Plain land: no prize";
        public const string RewardMoon = "The Moon Queen";
        public const string RewardMoonDone = "The last thread is cut";
        public const string RegionLineFormat = "{0}, {1} from home";
        // The Moon's fight is planned at a fixed far step (FightTuning.MoonMinStep) from every start, so its
        // distance from home would mislead: the Dunes start is 3 steps away and the fight is as hard as step 6.
        public const string MoonRegionLineFormat = "{0}, always a far fight";

        /// <summary>The line under a hex's title: its region and how far from home it is.</summary>
        public static string RegionLine(string regionName, int step, bool moon)
        {
            if (moon) return string.Format(MoonRegionLineFormat, regionName);
            if (step <= 0) return regionName;
            return string.Format(RegionLineFormat, regionName, step == 1 ? StepsOne : string.Format(StepsFormat, step));
        }

        public const string StepsOne = "1 step";
        public const string StepsFormat = "{0} steps";
        public const string ThreadsFormat = "Threads cut {0} / {1}";
        public const string MoonHeldFormat = "{0} threads hold the Moon Queen. Cut {1} more to reach her.";
        public const string MoonHeldAllFormat = "{0} threads hold the Moon Queen. Cut them all to reach her.";
        public const string MoonHeldOne = "1 thread holds the Moon Queen. Cut it to reach her.";

        /// <summary>The Moon's locked line: how many threads still hold her and how many more must be cut.</summary>
        public static string MoonHeld(int threadsLeft, int threadsToCut)
        {
            if (threadsLeft == 1 && threadsToCut == 1) return MoonHeldOne;
            if (threadsLeft == threadsToCut) return string.Format(MoonHeldAllFormat, threadsLeft);
            return string.Format(MoonHeldFormat, threadsLeft, threadsToCut);
        }
        public const string MoonNeedsLand = "Win land next to the Moon to reach her.";
        public const string NotReachable = "Win a land next to this one first.";
        public const string ContestedFormat = "{0} of 6 won";
        public const string ChooseStartNote = "Six fights make this land yours. The first four are Boot Camp.";
        public const string ChampionSuffixFormat = "{0} (champion)";
        public const string BossSuffixFormat = "{0} (boss)";

        // Start hex fights (Boot Camp B1 to B4)
        public static readonly string[] BootCampNames = { "First Dig", "Know Your Ants", "Weather the Hill", "Royal Decree" };

        // Wave descriptions
        public const string WaveGroupFormat = "{0} x{1}";
        public const string WaveChampionFormat = "the {0}!";
        // Groups are listed with commas; only the champion gets "then", so a long wave stays one short line.
        public const string WaveGroupJoin = ", ";
        public const string WaveChampionJoin = ", then ";
        public const string WaveNameFormat = "Wave {0}";

        // Colony line and rail rows for the new buff kinds
        public const string ColonyBuildCostFormat = "-{0}% build cost";
        public const string ColonyWaveRewardFormat = "+{0} wave pay";
        public const string ColonySiegeBroodFormat = "+{0} siege ants";
        public const string ColonyStartPowerUp = "a starting power-up";
        public const string RailBuildCostFormat = "-{0}% build cost";
        public const string RailWaveRewardFormat = "+{0} per wave";
        public const string RailStartPowerUp = "Start power-up";

        // Result panel
        public const string NextFight = "Next fight";
        public const string ToSiege = "To the siege";

        // After a fight, back on the map
        public const string NoticeClaimedFormat = "The land is yours: {0}.";
        public const string NoticeClaimedPlain = "The land is yours.";
        public const string NoticeThreadCutFormat = "The {0}' thread is cut.";
        public const string NoticeSiegeReady = "All six won. Now break their hill.";
        public const string NoticeAmberFormat = "+{0} amber";

        // Ending
        public const string EndingTitle = "The last thread is cut";
        public const string EndingBody = "Every hill is free. The Moon Queen's spell is broken, and the kingdoms march home.";
        public const string EndingKeepPlaying = "Keep playing";
    }
}
