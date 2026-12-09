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
        public const string RewardKingdomFormat = "Frees the {0}";
        public const string RewardKingdomFreedFormat = "The {0} are free";
        // A starter kingdom is open from the start: its tile's siege cuts a thread and frees nobody new.
        public const string RewardThreadFormat = "Cuts the {0}' thread";
        public const string RewardThreadCutFormat = "The {0}' thread is cut";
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
        public const string NoticeFreedFormat = "The thread is cut. The {0} are free.";
        public const string NoticeThreadCutFormat = "The {0}' thread is cut.";
        public const string NoticeSiegeReady = "All six won. Now break their hill.";
        public const string NoticeAmberFormat = "+{0} amber";

        // Ending
        public const string EndingTitle = "The last thread is cut";
        public const string EndingBody = "Every hill is free. The Moon Queen's spell is broken, and the kingdoms march home.";
        public const string EndingKeepPlaying = "Keep playing";

        // Kingdom page
        public const string LockedKingdomHint = "Cut their moon thread on the map to free them.";
    }
}
