namespace HoldTheHill.Features.UI
{
    /// <summary>Every string the frame HUD shows: the two rails, the selected tower's stat lines and the shop's "too dear" mark.</summary>
    public static class FrameStrings
    {
        // Left rail: objective plate.
        public const string ObjectiveTitle = "Objective";
        public const string ObjectiveHoldFormat = "Hold {0} waves";
        public const string ObjectiveHoldOne = "Hold 1 wave";
        public const string ObjectiveDefend = "Defend the hill";

        // Left rail: wave tracker.
        public const string WavesTitle = "Waves";
        public const string NextTitle = "Next:";
        public const string NextNone = "Last wave is out";
        public const string EnemyCountFormat = "x{0}";
        public const string MoreKindsFormat = "+{0} more";

        // Left rail: hazard forecast.
        public const string HazardTitle = "Hazard";
        public const string HazardClear = "Clear skies";
        // The space before "s" does not break, so the rail never leaves an "s" alone on a row.
        public const string HazardSecondsFormat = "{0} in {1}\u00A0s";
        public const string HazardNow = "{0} now!";
        public const string HazardWaveFormat = "{0}, wave {1}";

        // Left rail: triangle badge.
        public const string TriangleFormat = "Fight {0} of {1}";
        public const string TriangleDone = "Land held";

        // Right rail.
        public const string BuffsTitle = "Colony";
        public const string BuffHoneydewFormat = "+{0} Honeydew";
        public const string BuffDamageFormat = "+{0}% damage";
        public const string BuffSpeedFormat = "+{0}% attack speed";
        public const string BuffQueenFormat = "+{0} Queen health";
        public const string BuffMoreFormat = "+{0} more";
        public const string BurrowAll = "Burrow all";
        public const string BurrowAllKey = "B";
        public const string NextWaveKey = "Space";

        // Result panel: on to the next level of the level list after a win.
        public const string NextLevel = "Next level";

        // Selected tower card: stat lines.
        public const string StatDamageFormat = "Damage {0}";
        public const string StatNoDamage = "Damage none";
        public const string StatRateFormat = "Rate {0} s";
        public const string StatRangeFormat = "Range {0}";
        public const string StatHitsFlyingYes = "Hits flyers: yes";
        public const string StatHitsFlyingNo = "Hits flyers: no";
        // The Matabele Ant attacks nothing: its "damage" is how much faster it makes the towers near it.
        public const string StatRallyFormat = "Rally +{0}%";
        public const string StatRallyEveryFormat = "Every {0} s";

        // Shop: the mark on a card the player cannot pay for.
        public const string TooDearMark = "X";

        /// <summary>
        /// A hazard prefab's name as the forecast shows it: "Hazard_WindGust" and "PesticideHuman" read
        /// "Wind Gust" and "Pesticide". Names the game already uses for the four old hazards are fixed here.
        /// </summary>
        public static string HazardName(string prefabName)
        {
            if (string.IsNullOrEmpty(prefabName))
            {
                return HazardTitle;
            }

            string name = prefabName.StartsWith("Hazard_") ? prefabName.Substring("Hazard_".Length) : prefabName;
            switch (name)
            {
                // One name per hazard: the same words its own warning uses (HazardStrings).
                case "DiatomaceousEarth": return HoldTheHill.Features.Hazards.HazardStrings.Name(HoldTheHill.Features.Hazards.HazardKind.Dust);
                case "PesticideHuman": return HoldTheHill.Features.Hazards.HazardStrings.Name(HoldTheHill.Features.Hazards.HazardKind.Pesticide);
                case "BirdShadow": return HoldTheHill.Features.Hazards.HazardStrings.Name(HoldTheHill.Features.Hazards.HazardKind.Bird);
                case "WaspStinger": return HoldTheHill.Features.Hazards.HazardStrings.Name(HoldTheHill.Features.Hazards.HazardKind.Stinger);
                case "SandPit": return HoldTheHill.Features.Hazards.HazardStrings.Name(HoldTheHill.Features.Hazards.HazardKind.SandPit);
            }

            // "WindGust" -> "Wind Gust".
            var spaced = new System.Text.StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '_')
                {
                    spaced.Append(' ');
                    continue;
                }

                if (i > 0 && char.IsUpper(c) && !char.IsUpper(name[i - 1]) && name[i - 1] != '_')
                {
                    spaced.Append(' ');
                }

                spaced.Append(c);
            }

            return spaced.ToString();
        }
    }
}
