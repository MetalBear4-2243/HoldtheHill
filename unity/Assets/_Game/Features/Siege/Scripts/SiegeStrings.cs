namespace HoldTheHill.Features.Siege
{
    /// <summary>Every line the siege shows, in one place.</summary>
    public static class SiegeStrings
    {
        public const string Banner = "Siege: break their hill";
        public const string BannerMoon = "Siege: break the Moon Hill";
        public const string BannerSub = "Roles reversed. Your ants attack. Their towers defend.";
        public const string Objective = "Break their hill";
        /// <summary>{0} = time left, e.g. "2:41".</summary>
        public const string ObjectiveFormat = "Break their hill\n{0} left";
        /// <summary>{0} = the whole time. Shown until the first charge starts the clock.</summary>
        public const string ObjectiveWaitingFormat = "Break their hill\n{0}, from your first charge";

        public const string EnemyHill = "Enemy hill";
        public const string MoonHill = "Moon Hill";
        /// <summary>{0} = kingdom name.</summary>
        public const string EnemyHillFormat = "{0} hill";
        /// <summary>
        /// {0} = kingdom name. The besieged hill is of the player's own kingdom (every kingdom has a tile since
        /// the five-kingdom board, so Fire can besiege Fire): the two hills look the same, so the words tell them apart.
        /// </summary>
        public const string RivalHillFormat = "Rival {0} hill";

        /// <summary>The words under the besieged hill.</summary>
        public static string HillName(string kingdomName, bool moon, bool playersOwnKingdom)
        {
            if (moon) return MoonHill;
            if (string.IsNullOrEmpty(kingdomName)) return EnemyHill;
            return string.Format(playersOwnKingdom ? RivalHillFormat : EnemyHillFormat, kingdomName);
        }
        public const string YourCamp = "Your swarm";
        public const string TopBarTag = "Siege";
        /// <summary>{0} = time left.</summary>
        public const string TopBarFormat = "Siege  {0}";
        /// <summary>{0} = left, {1} = of.</summary>
        public const string BroodValueFormat = "{0} / {1}";
        public const string HillValueFormat = "{0} / {1}";
        public const string WonTitle = "The hill is broken";
        public const string LostTitle = "The siege failed";
        // The result panel's title.
        public const string ResultWon = "Their hill is broken!";
        public const string ResultLost = "The siege failed";

        public const string RailTitle = "Siege";
        public const string TimeLabel = "Time";
        public const string BroodLabel = "Brood";
        public const string HillLabel = "Hill";
        // The right rail's block (P1a-4): your ants on the road now, and the towers that stand against them.
        public const string RoadLabel = "On the road";
        public const string TowersLabel = "Their towers";
        public const string QueueTitle = "Muster";
        /// <summary>{0} = cards queued, {1} = cap.</summary>
        public const string QueueCountFormat = "Muster {0}/{1}";
        public const string QueueHint = "Click a card below to muster. Click one here to send it back.";

        public const string Charge = "Charge!";
        public const string ChargeKey = "Space";

        /// <summary>{0} name, {1} description, {2} cost, {3} ants.</summary>
        public const string CardTipFormat = "<b>{0}</b>  {2} Honeydew, {3} brood\n{1}";
        public const string NoBrood = "No brood left for this one.";
        public const string QueueFull = "The muster is full. Charge!";

        public const string Wake = "The hill wakes. Their towers are digging in.";
        public const string DigInWarning = "They are digging in! One of their towers grows stronger.";
        public const string LastMinute = "One minute left!";

        /// <summary>{0} = kingdom name.</summary>
        public const string WonFormat = "The thread is cut. The {0} are free.";
        public const string WonMoon = "The last thread is cut. Every hill is free.";
        public const string WonPlain = "The thread is cut.";
        public const string LostTime = "The sun set before the hill broke.";
        public const string LostBrood = "The brood is spent. The hill still stands.";

        public static readonly string[] UnitNames =
        {
            "Worker", "Runner", "Crazy Swarm", "Fire Sapper", "Sap Carrier", "Shield Bearer", "Jaw Roller", "Field Medic",
        };

        public static readonly string[] UnitDescriptions =
        {
            "A cheap, sturdy body.",
            "Fast. Outruns slow-firing towers.",
            "Four tiny ants. They soak single shots.",
            "Hits the hill very hard, if it arrives.",
            "When it dies, towers near it miss for a while.",
            "Carries a shield that grows back.",
            "Curls up when hit: takes less and rolls fast.",
            "Heals the ants around it as it walks.",
        };
    }
}
