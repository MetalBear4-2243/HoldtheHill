namespace HoldTheHill.Features.Hazards
{
    /// <summary>
    /// Every word the player reads about a hazard: its name, and the one-line answer to "what do I
    /// do?" that its warning carries. Kept here, not in UiStrings, so the hazard work owns its own
    /// text. Also the name of each hazard's icon in the art export.
    /// </summary>
    public static class HazardStrings
    {
        /// <summary>"{name} in {seconds} s", the first line of a warning that has not landed yet.</summary>
        public const string WarningFormat = "{0} in {1} s";

        /// <summary>"{name}!", the first line once it lands.</summary>
        public const string LandedFormat = "{0}!";

        /// <summary>The hazard's name as the warning shows it: one name per hazard, in Title Case, the same on its name card.</summary>
        public static string Name(HazardKind kind)
        {
            switch (kind)
            {
                case HazardKind.Dust: return "Dust";
                case HazardKind.Pesticide: return "Pesticide";
                case HazardKind.Bird: return "Bird";
                case HazardKind.Stinger: return "Stinger";
                case HazardKind.RottenHoneydew: return "Rotten Honeydew";
                case HazardKind.WindGust: return "Wind Gust";
                case HazardKind.SapDrip: return "Sap Drip";
                case HazardKind.Sunbeam: return "Sunbeam";
                case HazardKind.Eclipse: return "Eclipse";
                case HazardKind.SandPit: return "Sand Pit";
                default: return kind.ToString();
            }
        }

        /// <summary>What to do about it, in one line. Names the key where there is one.</summary>
        public static string Answer(HazardKind kind)
        {
            switch (kind)
            {
                case HazardKind.Dust: return "Ants in the dust are stunned, even burrowed. Wait it out.";
                case HazardKind.Pesticide: return "Press B to burrow. Burrowed ants are safe.";
                case HazardKind.Bird: return "Press B to burrow, or it takes the ant under its shadow.";
                case HazardKind.Stinger: return "Ants near it miss for 4 s. Spread them out.";
                case HazardKind.RottenHoneydew: return "Dark Honeydew may be poisoned. Leave it.";
                case HazardKind.WindGust: return "Press B to burrow, or ants in the strip miss for 5 s.";
                case HazardKind.SapDrip: return "Burrow the ant under the shadow. On the road, it slows bugs.";
                case HazardKind.Sunbeam: return "Burrow ants in its path. It burns bugs too.";
                case HazardKind.Eclipse: return "Every ant's reach is shorter until it passes.";
                case HazardKind.SandPit: return "Burrow ants beside the pit, or they are stunned.";
                default: return string.Empty;
            }
        }

        /// <summary>
        /// The art file name of the hazard's 64 px warning icon (without extension), as the art export
        /// names it: <c>icon_hazard_gust</c>. The 32 px copy is the same with <c>icon32_</c>.
        /// </summary>
        public static string IconKey(HazardKind kind)
        {
            switch (kind)
            {
                case HazardKind.Dust: return "icon_hazard_dust";
                case HazardKind.Pesticide: return "icon_hazard_pesticide";
                case HazardKind.Bird: return "icon_hazard_bird";
                case HazardKind.Stinger: return "icon_hazard_stinger";
                case HazardKind.RottenHoneydew: return "icon_hazard_rotten";
                case HazardKind.WindGust: return "icon_hazard_gust";
                case HazardKind.SapDrip: return "icon_hazard_sap";
                case HazardKind.Sunbeam: return "icon_hazard_sunbeam";
                case HazardKind.Eclipse: return "icon_hazard_eclipse";
                case HazardKind.SandPit: return "icon_hazard_sandpit";
                default: return "icon_hazard_" + kind.ToString().ToLowerInvariant();
            }
        }

        /// <summary>
        /// The tutorial lesson for the hazard's first warning (DESIGN 8.2): <c>haz-dust</c>,
        /// <c>burrow</c> (the pesticide teaches burrowing), <c>haz-bird</c>, <c>haz-gust</c>, ...
        /// </summary>
        public static string LessonId(HazardKind kind)
        {
            switch (kind)
            {
                case HazardKind.Dust: return "haz-dust";
                case HazardKind.Pesticide: return "burrow";
                case HazardKind.Bird: return "haz-bird";
                case HazardKind.Stinger: return "flyers";
                case HazardKind.RottenHoneydew: return "cluster";
                case HazardKind.WindGust: return "haz-gust";
                case HazardKind.SapDrip: return "haz-sap";
                case HazardKind.Sunbeam: return "haz-sun";
                case HazardKind.Eclipse: return "haz-eclipse";
                case HazardKind.SandPit: return "haz-sandpit";
                default: return "haz-" + kind.ToString().ToLowerInvariant();
            }
        }
    }
}
