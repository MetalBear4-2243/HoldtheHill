namespace HoldTheHill.Features.PowerUps
{
    /// <summary>
    /// Every word the player reads about a power-up: its name, its one-line description, the tag on
    /// a drop, and the line shown when it is used. Kept here, not in UiStrings, so the power-up work
    /// owns its own text. Numbers in the lines come from <see cref="PowerUpSettings"/>.
    /// </summary>
    public static class PowerUpStrings
    {
        /// <summary>The tag every drop on the map wears.</summary>
        public const string ClickToCollect = "Click to collect";

        /// <summary>Shown in the slot while it holds something and the pointer is on it.</summary>
        public const string ClickToUse = "Click to use";

        /// <summary>Shown in the slot while a Royal Gift waits for its tower.</summary>
        public const string PickTower = "Click a tower";

        public const string FrenzyRunningFormat = "Frenzy {0} s";
        public const string ShellRunningFormat = "Hard Shell {0} s";

        /// <summary>The power-up's name, two words at most.</summary>
        public static string Name(PowerUpKind kind)
        {
            switch (kind)
            {
                case PowerUpKind.SwarmFrenzy: return "Swarm Frenzy";
                case PowerUpKind.RoyalGift: return "Royal Gift";
                case PowerUpKind.RoyalJelly: return "Royal Jelly";
                case PowerUpKind.StickyFlood: return "Sticky Flood";
                case PowerUpKind.AcidRain: return "Acid Rain";
                case PowerUpKind.HardShell: return "Hard Shell";
                default: return kind.ToString();
            }
        }

        /// <summary>
        /// What the power-up does, in one line, with the numbers from <paramref name="settings"/>
        /// (the code defaults when it is null).
        /// </summary>
        public static string Description(PowerUpKind kind, PowerUpSettings settings)
        {
            float frenzyFactor = settings != null ? settings.FrenzyFireRateFactor : 2f;
            float frenzySeconds = settings != null ? settings.FrenzyDuration : 6f;
            float jelly = settings != null ? settings.JellyHeal : 20f;
            float floodSlow = settings != null ? settings.FloodSlow : 0.5f;
            float floodSeconds = settings != null ? settings.FloodDuration : 6f;
            float rain = settings != null ? settings.RainDamage : 30f;
            float shell = settings != null ? settings.ShellDuration : 10f;

            switch (kind)
            {
                case PowerUpKind.SwarmFrenzy:
                    return string.Format("Every ant attacks {0:0.#}x as fast for {1:0.#} s.", frenzyFactor, frenzySeconds);
                case PowerUpKind.RoyalGift:
                    return "Click it, then click an ant: a free upgrade.";
                case PowerUpKind.RoyalJelly:
                    return string.Format("Heals the Queen by {0:0.#}.", jelly);
                case PowerUpKind.StickyFlood:
                    return string.Format("Every bug moves {0:0}% slower for {1:0.#} s.", (1f - floodSlow) * 100f, floodSeconds);
                case PowerUpKind.AcidRain:
                    return string.Format("Every bug takes {0:0.#} damage.", rain);
                case PowerUpKind.HardShell:
                    return string.Format("For {0:0.#} s no hazard can stun, snatch or make your ants miss.", shell);
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// The short line the slot shows right after the power-up was used. FX3 (12-08): each fits three lines of the
        /// rail slot at 21 (92 units wide, inside the widest kit frame and right of the icon); four of the old lines
        /// ran to four and were cut off ("Flood! Every bug is slowed").
        /// </summary>
        public static string Used(PowerUpKind kind, PowerUpSettings settings)
        {
            switch (kind)
            {
                case PowerUpKind.SwarmFrenzy: return "Frenzy! Ants bite faster";
                case PowerUpKind.RoyalGift: return "Gift: free upgrade";
                case PowerUpKind.RoyalJelly: return string.Format("Queen healed +{0:0.#}", settings != null ? settings.JellyHeal : 20f);
                case PowerUpKind.StickyFlood: return "Flood! Bugs slowed";
                case PowerUpKind.AcidRain: return string.Format("Acid! {0:0.#} to every bug", settings != null ? settings.RainDamage : 30f);
                case PowerUpKind.HardShell: return "Shell up! No stuns or misses";
                default: return string.Empty;
            }
        }

        /// <summary>The two lines a drop on the map wears: its name over <see cref="ClickToCollect"/>.</summary>
        public static string DropTag(PowerUpKind kind)
        {
            return Name(kind) + "\n" + ClickToCollect;
        }

        /// <summary>
        /// The art file name of the power-up's 64 px HUD icon (without extension), as the art export
        /// names it: <c>icon_powerup_royal_jelly</c>. The 32 px copy is the same with <c>icon32_</c>.
        /// </summary>
        public static string IconKey(PowerUpKind kind) => "icon_powerup_" + ArtName(kind);

        /// <summary>The art file name of the power-up's 32 px drop sheet: <c>pickup_royal_jelly</c>.</summary>
        public static string PickupKey(PowerUpKind kind) => "pickup_" + ArtName(kind);

        /// <summary>The art file name of the power-up's use effect, or null when the art set has none.</summary>
        public static string FxKey(PowerUpKind kind)
        {
            switch (kind)
            {
                case PowerUpKind.RoyalJelly: return "fx_jelly_heal";
                case PowerUpKind.StickyFlood: return "fx_flood_wave";
                case PowerUpKind.AcidRain: return "fx_acid_rain";
                case PowerUpKind.HardShell: return "fx_shell_cap";
                default: return null;
            }
        }

        private static string ArtName(PowerUpKind kind)
        {
            switch (kind)
            {
                case PowerUpKind.SwarmFrenzy: return "swarm_frenzy";
                case PowerUpKind.RoyalGift: return "royal_gift";
                case PowerUpKind.RoyalJelly: return "royal_jelly";
                case PowerUpKind.StickyFlood: return "sticky_flood";
                case PowerUpKind.AcidRain: return "acid_rain";
                case PowerUpKind.HardShell: return "hard_shell";
                default: return kind.ToString().ToLowerInvariant();
            }
        }
    }
}
