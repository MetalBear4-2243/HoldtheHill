namespace HoldTheHill.Features.UI
{
    /// <summary>Every string the HUD and menus show, in one place, so they can be checked and later localized.</summary>
    public static class UiStrings
    {
        public const string HoneydewFormat = "Honeydew {0}";
        public const string WaveFormat = "Wave {0} / {1}";
        public const string QueenHealth = "Queen";
        // AX 2 (12-08): the bar's title and its numbers ("Queen 14/20"), and the mark added at low health.
        public const string QueenHealthFormat = "{0}  {1}/{2}";
        public const string QueenHealthLowMark = "  !";
        public const string NextWave = "Next wave";
        public const string Paused = "Paused";
        public const string Resume = "Resume";
        public const string RestartLevel = "Restart level";
        public const string Home = "Home";
        public const string Victory = "The hill is held!";
        public const string Defeat = "The Queen has fallen";

        // Result panel amber line, and its breakdown (parts that paid nothing are left out).
        public const string AmberEarnedFormat = "+{0} amber";
        public const string AmberWavesFormat = "waves +{0}";
        public const string AmberWinFormat = "win +{0}";
        public const string AmberFirstWinFormat = "first win +{0}";
        public const string AmberBossFormat = "boss +{0}";
        // Top bar buttons (plain ASCII: the kit fonts carry printable ASCII only).
        public const string SpeedFormat = "{0}x";
        public const string PauseButton = "II";
        public const string HelpButton = "?";

        // Tower card, for the selected standing tower.
        public const string TowerLevelFormat = "Level {0} / {1}";
        public const string UpgradeFormat = "Upgrade  {0}";
        public const string MaxLevel = "Max level";
        public const string LevelLockedFormat = "Level {0}: locked";
        public const string StandingOrder = "Target order";
        public const string OrderFirst = "First";
        public const string OrderLast = "Last";
        public const string OrderClosest = "Closest";
        // Plain ASCII: the HUD font (LiberationSans) has no arrow glyphs.
        public const string CurrentOrderMark = "> ";
        public const string Burrow = "Burrow";
        public const string Unburrow = "Come up";
        public const string UnknownTower = "Tower";
        public const string SellFormat = "Sell  +{0}";

        // Developer help box listing the controls.
        public const string ControlsTitle = "Controls  (F1 hides this)";
        public static readonly string[] ControlsLines =
        {
            "1-8 or click a card  pick a tower",
            "Left click  build, or select a placed tower",
            "Right click  cancel",
            "Space  next wave",
            "T  speed 1x / 2x",
            "Esc  pause",
            "U  upgrade the selected tower",
            "B  burrow or raise all towers",
            "Click a silverfish to squash it",
            "Click a drop to collect it, click the slot to use it",
        };

        /// <summary>The whole help box: the title over one line per control. After <see cref="ControlsLines"/>, which it reads.</summary>
        public static readonly string ControlsText = ControlsTitle + "\n" + string.Join("\n", ControlsLines);

        // The power-up slot.
        // "power-up" stays on one row (the slot is narrow, and the hyphen would break it).
        public const string PowerUpEmpty = "No <nobr>power-up</nobr>";
        public const string SwarmFrenzy = "Swarm Frenzy";
        public const string RoyalGift = "Royal Gift";
        public const string PickTowerForGift = "Pick a tower";
        public const string GiftAtMaxLevel = "Already max level";
        public const string SlotFull = "Slot full";
        public const string FrenzyActiveFormat = "Frenzy {0} s";

        // The Queen Mantis boss bar: her name, then what her shade does, in words as well as colour.
        public const string MantisBarFormat = "{0} - {1}";
        public const string QueenMantis = "Queen Mantis";
        public const string MantisWhite = "White: heals";
        public const string MantisBlack = "Black: raises the dead";
        public const string MantisPraying = "Praying: hit her now";

        // The nest home screen. Level titles come from Core's LevelCatalogue, beside their scene ids.
        public const string GameTitle = "Hold the Hill";
        public const string Back = "Back";

        // Kingdom page. Kingdom names come from KingdomCatalogue; trait lines from each KingdomData.
        public const string Kingdom = "Kingdom";
        public const string ChooseKingdom = "Choose your kingdom";
        public const string ChooseKingdomToast = "Boot Camp is won! Choose your kingdom.";
        public const string KingdomButtonLockedHint = "Finish Boot Camp to choose your kingdom.";
        public const string Choose = "Choose";
        public const string Chosen = "Chosen";
        public const string Locked = "Locked";
        public const string NewTag = "New";
        public const string LockedHint = "Coming soon.";
        public const string StartersHeading = "Ready to lead";
        public const string OthersHeading = "More kingdoms: coming soon";
        public const string LeadingFormat = "Leading the {0}";
        public const string NewKingdomsFormat = "{0} new kingdoms have joined your colony!";
        public const string NewKingdomOne = "A new kingdom has joined your colony!";
        public const string KingdomJoinedFormat = "{0} have joined your colony!";

        // Amber Sky, the skill tree page. Node names and effect lines come from each SkillNodeData.
        public const string AmberSky = "Amber Sky";
        public const string RefundAll = "Refund all";
        public const string Buy = "Set in amber";
        public const string Refund = "Refund";
        public const string AmberCountFormat = "{0} amber";
        public const string UnchartedCrown = "Uncharted";
        public const string CrownNameFormat = "{0} Crown";
        public const string Owned = "Owned";
        public const string NotEnoughAmber = "Not enough amber";
        public const string NeedsFormat = "Needs {0}";
        public const string OrSeparator = " or ";
        public const string NeededByFormat = "Needed by {0}";
        public const string NeededByCrownFormat = "Needed by {0} ({1} crown)";
        public const string AmountPointsFormat = "{0} points";
        // The Settings panel (home screen and pause menu).
        public const string Settings = "Settings";
        public const string MasterVolume = "Master";
        public const string MusicVolume = "Music";
        public const string SfxVolume = "Sound effects";
        public const string MapRoom = "Map Room";
        public const string Workshop = "Workshop";
        public const string QueensChamber = "Queen's Chamber";
        public const string Surface = "Surface";
        public const string DefendHill = "Defend this hill";
        public const string LeaveColony = "Leave the colony?";
        public const string Stay = "Stay";
        public const string Leave = "Leave";
        public const string ComingSoon = "Coming soon";

        // Names of the things in the room close-ups, shown beside their focus brackets: the Workshop's objects
        // by the Settings tab they open, the Queen's stations by what they open or will hold (the table opens the
        // Amber Sky, so it carries that name: "Upgrade" already means a tower upgrade in battle). The Surface's
        // tunnel exit is labelled Leave; Map Room pins carry their hill's title.
        public const string AudioSettings = "Audio";
        public const string DisplaySettings = "Display";
        public const string AccessibilitySettings = "Accessibility";
        public const string Brood = "Brood";
    }
}
