using System.Collections.Generic;
using HoldTheHill.Features.PowerUps;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>How a lesson is shown.</summary>
    public enum LessonKind
    {
        /// <summary>One line from the Queen, in the queen corner's speech box.</summary>
        Line,

        /// <summary>A name card (art, name, what it does, one tip) that pauses once, then the Queen's line.</summary>
        Card,

        /// <summary>A Queen bubble with a pointer, for screens outside a battle (map, nest, skill tree).</summary>
        Coach,
    }

    /// <summary>The words of one lesson.</summary>
    public readonly struct LessonText
    {
        public LessonText(string key, LessonKind kind, string line, string title = null, string what = null, string tip = null, bool quiet = false)
        {
            Key = key;
            Kind = kind;
            Line = line;
            Title = title;
            What = what;
            Tip = tip;
            Quiet = quiet;
        }

        /// <summary>The id other code asks for, and the id kept in the save file.</summary>
        public string Key { get; }

        public LessonKind Kind { get; }

        /// <summary>The Queen's line: one sentence, 90 characters at most.</summary>
        public string Line { get; }

        /// <summary>A card's name.</summary>
        public string Title { get; }

        /// <summary>A card's "what it does".</summary>
        public string What { get; }

        /// <summary>A card's one tip.</summary>
        public string Tip { get; }

        /// <summary>A card that is only an Almanac entry: nothing pops up for it (the plain Basic Beetle).</summary>
        public bool Quiet { get; }

        /// <summary>The same lesson with another "what it does" (a power-up card's line from the level's own numbers).</summary>
        public LessonText WithWhat(string what)
        {
            return new LessonText(Key, Kind, Line, Title, what, Tip, Quiet);
        }
    }

    /// <summary>
    /// Every lesson's words, by key: Boot Camp's lines, the name cards, the coach marks, the HUD
    /// tooltips, the hint after a loss and the role tags on the shop cards. One table, so the cards
    /// and the Almanac never disagree and a test can check that no key is left without text.
    /// Plain ASCII: the kit fonts carry printable ASCII only.
    /// </summary>
    public static class LessonStrings
    {
        /// <summary>The objective, shown before wave 1 of every fight.</summary>
        public const string Objective = "Hold the Hill: don't let them reach your Queen";

        public const string ObjectiveWavesFormat = "Hold {0} waves";
        public const string ObjectiveSiege = "Break the hill";
        public const string CardContinue = "Click to go on";
        public const string CardTipFormat = "Tip: {0}";
        public const string Speaker = "The Queen";
        public const string LockedTag = "LOCKED";
        public const string LockedFormat = "Taught in {0}";
        public const string TooDearMark = "X";
        public const string HitsFlyersYes = "Hits flyers: yes";
        public const string HitsFlyersNo = "Hits flyers: no";

        /// <summary>The longest a Queen's line may be.</summary>
        public const int MaxLineLength = 90;

        private static readonly LessonText[] Table =
        {
            // ---- Boot Camp B1, First Dig ----
            Line("objective", "They want me. Keep every bug off this hill."),
            Line("place", "Enemies are marching on our hill. Build a Bivouac: press 1 or click its card."),
            Line("place-square", "Click a bright square beside the road. Red means you can't build there."),
            Line("upgrade", "One Bivouac is weak. Click it, then press U to make it stronger."),
            Line("second-ant", "Build a second Bivouac beside the first. Side by side, both bite faster."),
            Line("next-wave", "Ready? Press Space to send the wave."),
            Line("honeydew", "Each kill pays Honeydew. Spend it on more ants."),
            Line("queen-bar", "That bar is me. If it empties, the hill falls."),
            Line("wave-pay", "Clearing a wave pays {0} more. Spend it before the next one."),
            Line("tracker", "The left rail shows what is coming next. Plan for it."),
            Line("scarabs", "Scarabs! Fast, weak, and many. More ants help more than bigger ones."),
            Line("sell", "Ants in the wrong place? Select one and press Sell for 75% back."),
            Line("speed", "Press T to double the speed. Press it again to slow down."),
            Line("class-tank", "The Bivouac is your tank: cheap and steady. It bites whatever walks past."),
            Line("class-sniper", "The Flare Stinger shoots from far away. Try one on a long straight."),
            Line("too-dear", "Not enough Honeydew yet. The cost turns red when you're short."),

            // ---- Boot Camp B2, Know Your Ants ----
            Line("roles", "Every ant has a job. Point at a card to read it."),
            Line("class-assassin", "Rhino shields grow back. Swarm Raider poison bites through them."),
            Line("class-alchemist", "A swarm! The Kiln Brewer's cone burns a whole crowd at once."),
            Line("target-order", "Click a tower and change its order: First, Last, or Closest."),
            Line("class-artificer", "A boss is coming. Gallery Wright puddles slow it down. Build one now."),
            Line("class-knight", "The Timber Major plants mines on the road. Build one before the bugs come."),
            Line("class-monk", "The Chisel Bite snaps bugs back down the road. Put it by a bend."),

            // ---- Boot Camp B3, Weather the Hill ----
            Line("burrow", "Pesticide! Press B to burrow. Burrowed ants are safe but stop fighting."),
            Line("unburrow", "Press B again to come back up."),
            Line("forecast", "The left rail warns you before each hazard. Watch it."),
            Line("flyers", "Wasps fly over the road. The Flare Stinger's flare bursts in the air."),
            Line("squash", "Silverfish! Click them to squash them."),

            // ---- Boot Camp B4, Royal Decree ----
            Line("powerup", "A gift fell! Click it before it fades."),
            Line("cluster", "Honeydew on the ground! Click the gold drops. Leave the dark ones."),
            Line("class-cleric", "The Raid Bugler rallies ants near it. Build it between your best ones."),
            Line("mantis-spawn", "Mantis Spawn are small but come in numbers. You know what to do."),
            Line("boss", "A boss! The Centipede splits when it dies, and each piece is faster."),

            // ---- Coach marks, outside battles ----
            Coach("amber", "Every fight pays amber, win or lose. Spend it in the Amber Sky."),
            Coach("kingdoms", "Choose a kingdom to lead. Its towers wear its colours and names."),
            Coach("map", "Each land is six fights. Win all six to hold it and take its prize."),
            Coach("map-reward", "The picture shows the prize. This one starts every fight with more Honeydew."),
            Coach("map-distance", "The farther from home, the tougher the bugs."),
            Coach("map-thread", "That hill is tied to the Moon Queen. Win the land, then break the hill."),
            Coach("map-border", "Her captain holds this border. Beat it to pass."),
            Coach("moon-open", "Three threads cut. She can be reached. March on the Moon."),

            // ---- The siege ----
            Line("siege-1", "Now we attack. Click cards to muster ants, then press Charge."),
            Line("siege-2", "Their towers shoot. Send tough ants first, sappers behind."),
            Line("siege-3", "Break the hill before the sun sets."),

            // ---- Name cards: enemies ----
            Card("enemy-basic", "Basic Beetle", "Walks the road to the hill.", "Any ant can stop it.",
                "A plain beetle. Any ant can stop it.", quiet: true),
            Card("enemy-scarab", "Scarab", "Fast and fragile; comes in swarms.", "Fire and mines clear the crowd.",
                "Scarabs! Fast, weak, and many."),
            Card("enemy-rhino", "Rhino Beetle", "Has a shield that grows back if you stop hitting it.", "Swarm Raider poison gets through.",
                "Rhino shields grow back. Poison bites through them."),
            Card("enemy-rolly", "Rolly Polly", "Curls up when hit: takes less damage and rolls fast.", "Sap slows it; mines catch it.",
                "Rolly Pollies race when hit. Sap slows them; mines catch them."),
            Card("enemy-wasp", "Wasp", "Flies over everything and drops stingers.", "Only ants that hit flyers can reach it.",
                "Wasps fly over the road. Only some ants can hit them."),
            Card("enemy-silverfish", "Silverfish", "Quick and slippery.", "Click it to squash it.",
                "Silverfish! Click them to squash them."),
            Card("enemy-mantis-spawn", "Mantis Spawn", "Small, cheap, many.", "Splash and poison clear them.",
                "Mantis Spawn are small but come in numbers."),
            Card("enemy-tick", "Tick", "No single hit deals more than 6 damage to it.", "Use many small hits: fast bites, fire and poison.",
                "A Tick! Big hits bounce off. Sting it with many small ones."),
            Card("enemy-wolf-spider", "Wolf Spider", "Splits into 4 Spiderlings when she dies.", "Kill her where fire or mines are waiting.",
                "A Wolf Spider carries her young. Kill her where your fire waits."),
            Card("enemy-spiderling", "Spiderling", "The Wolf Spider's young: tiny and quick.", "Splash damage clears them.",
                "Spiderlings! Burn them before they scatter."),
            Card("enemy-pond-skater", "Pond Skater", "Cannot be slowed.", "Knock it back with a Chisel Bite, or catch it with mines.",
                "Pond Skaters glide over sap. Snap them back or mine the road."),
            Card("enemy-bombardier", "Bombardier Beetle", "Stuns the towers near it when it dies.", "Kill it at range, or burrow as it pops.",
                "A Bombardier! Kill it far from your ants, or burrow as it pops."),
            Card("enemy-medic-mite", "Medic Mite", "Heals the bugs around it every second.", "Set a tower to Last or Closest to pick it out.",
                "A Medic Mite heals the others. Pick it out first."),
            Card("enemy-moon-ant", "Moon Ant", "A spellbound ant that marches for the Moon Queen.", "Any ant can stop it.",
                "Moon Ants. Her spell drives them. Stop them like any bug."),

            // ---- Name cards: bosses ----
            Card("boss-centipede", "Centipede", "Splits into faster pieces each time it dies.", "Keep damage on the road behind it.",
                "The Centipede splits when it dies, and the pieces are faster."),
            Card("boss-queen-mantis", "Queen Mantis", "White: heals her kind. Black: raises the dead.", "Hit her while she prays between shades.",
                "The Queen Mantis! Hit her while she prays between shades."),
            Card("boss-stag-beetle", "Stag Beetle", "Winds up, charges 4 tiles taking less damage, then stands winded.", "Put your damage after a long straight.",
                "The Stag Beetle charges! Hit it when it stands winded."),
            Card("boss-marsh-toad", "Marsh Toad", "Marks a tower, then swallows it for 6 s.", "Burrow the marked tower.",
                "The Marsh Toad marks a tower. Burrow it before the tongue lands."),
            Card("boss-antlion", "Antlion", "Stops to dig a sand pit that stuns towers. Its shield is down while it digs.", "Hit it while it digs.",
                "The Antlion drops its shield to dig. Hit it then."),
            Card("boss-moon-queen", "Moon Queen", "Full Moon: shielded, and bugs near her speed up. New Moon: no shield, and she calls Moon Ants.", "Save your power-ups for New Moon.",
                "The Moon Queen! Strike at New Moon, when her shield is gone."),

            // ---- Name cards: hazards ----
            Card("haz-dust", "Dust", "Stuns towers inside it; hurts enemies inside it.", "Build away from the ring, or wait it out.",
                "Dust is settling! Towers in it are stunned. Bugs in it get hurt."),
            Card("haz-pesticide", "Pesticide", "Stuns every tower that isn't burrowed.", "Press B before the cloud lands.",
                "Pesticide! Press B to burrow before it lands."),
            Card("haz-stinger", "Stinger", "Makes towers nearby miss for a moment.", "Spread your ants out.",
                "Stingers make nearby towers miss for a moment. Spread your ants out."),
            Card("haz-bird", "Bird shadow", "Snatches any tower under it.", "Burrow before it lands.",
                "A bird's shadow! Burrow before it lands or it takes your tower."),
            Card("haz-gust", "Wind Gust", "Pushes bugs back, and makes unburrowed towers in its strip miss for 5 s.", "Burrow in the strip, or build outside it.",
                "Wind! Ants in that strip will miss. Burrow them or let it blow."),
            Card("haz-sap", "Sap Drip", "Lands as a sap puddle that slows bugs, and gums towers close by for 3 s.", "Burrow a tower under the shadow.",
                "Sap is falling. On the road, it's a gift."),
            Card("haz-sun", "Sunbeam", "A creeping spot of light: it burns bugs and stuns unburrowed towers.", "Burrow what is in its path.",
                "Sunlight is creeping. Burrow what's in its path."),
            Card("haz-eclipse", "Eclipse", "Every tower's reach is a quarter shorter for 8 s.", "Build close to the road.",
                "She's hiding the sun! Our reach is shorter."),
            Card("haz-pit", "Sand Pit", "The Antlion leaves it behind: towers beside it are stunned.", "Burrow through it, or keep off the road's edge.",
                "A Sand Pit! Towers beside it are stuck. Burrow through it."),

            // ---- Name cards: power-ups ----
            // Name and "what it does" come from PowerUpStrings, the words the slot uses. These are the code
            // defaults; the card in a run reads the level's own PowerUpSettings (Lessons.ShowOnceFor with
            // PowerUpStrings.Description), so a balance change can't make a card wrong.
            PowerUpCard("pu-frenzy", PowerUpKind.SwarmFrenzy, "Save it for a big wave.",
                "Gifts wait in this slot. It holds one. Click it to use it."),
            PowerUpCard("pu-gift", PowerUpKind.RoyalGift, "Spend it on your best ant.",
                "Royal Gift: click the slot, then a tower, for a free upgrade."),
            PowerUpCard("pu-jelly", PowerUpKind.RoyalJelly, "Hold it until the Queen is under half.",
                "Royal Jelly heals me. Save it for when I'm hurt."),
            PowerUpCard("pu-flood", PowerUpKind.StickyFlood, "Use it when a fast pack is past your best towers.",
                "Sticky Flood slows every bug."),
            PowerUpCard("pu-rain", PowerUpKind.AcidRain, "Best on a swarm; wasted on one big bug.",
                "Acid Rain hurts every bug at once."),
            PowerUpCard("pu-shell", PowerUpKind.HardShell, "Press it when a hazard's warning starts.",
                "Hard Shell: no stuns, misses or snatches for a while."),
        };

        private static readonly Dictionary<string, LessonText> ByKey = Index();

        // Prefab and kind names are fixed in DESIGN.md section 11, so the cards need no code in those packages.
        private static readonly Dictionary<string, string> KeyByName = new Dictionary<string, string>
        {
            ["Enemy_Basic"] = "enemy-basic",
            ["Enemy_Scarab"] = "enemy-scarab",
            ["Enemy_RhinoBeetle"] = "enemy-rhino",
            ["Enemy_RollyPolly"] = "enemy-rolly",
            ["Enemy_Wasp"] = "enemy-wasp",
            ["Enemy_Silverfish"] = "enemy-silverfish",
            ["Enemy_MantisSpawn"] = "enemy-mantis-spawn",
            ["Enemy_Centipede"] = "boss-centipede",
            ["Enemy_QueenMantis"] = "boss-queen-mantis",
            ["Enemy_Tick"] = "enemy-tick",
            ["Enemy_WolfSpider"] = "enemy-wolf-spider",
            ["Enemy_Spiderling"] = "enemy-spiderling",
            ["Enemy_PondSkater"] = "enemy-pond-skater",
            ["Enemy_Bombardier"] = "enemy-bombardier",
            ["Enemy_MedicMite"] = "enemy-medic-mite",
            ["Enemy_MoonAnt"] = "enemy-moon-ant",
            ["Enemy_StagBeetle"] = "boss-stag-beetle",
            ["Enemy_MarshToad"] = "boss-marsh-toad",
            ["Enemy_Antlion"] = "boss-antlion",
            ["Enemy_MoonQueen"] = "boss-moon-queen",
            ["Hazard_DiatomaceousEarth"] = "haz-dust",
            ["Hazard_PesticideHuman"] = "haz-pesticide",
            ["Hazard_WaspStinger"] = "haz-stinger",
            ["Hazard_BirdShadow"] = "haz-bird",
            ["Hazard_WindGust"] = "haz-gust",
            ["Hazard_SapDrip"] = "haz-sap",
            ["Hazard_Sunbeam"] = "haz-sun",
            ["Hazard_Eclipse"] = "haz-eclipse",
            ["Hazard_SandPit"] = "haz-pit",
            ["SwarmFrenzy"] = "pu-frenzy",
            ["RoyalGift"] = "pu-gift",
            ["RoyalJelly"] = "pu-jelly",
            ["StickyFlood"] = "pu-flood",
            ["AcidRain"] = "pu-rain",
            ["HardShell"] = "pu-shell",
        };

        private static readonly Dictionary<string, string> Tooltips = new Dictionary<string, string>
        {
            ["tip-queen"] = "The Queen's health. If it empties, the hill falls.",
            ["tip-honeydew"] = "Honeydew. Kills and cleared waves pay it; towers cost it.",
            ["tip-wave"] = "The wave you are on, and how many this fight has.",
            ["tip-kingdom"] = "The kingdom you lead.",
            ["tip-speed"] = "Game speed. T switches between 1x and 2x.",
            ["tip-help"] = "Shows the controls. F1 does the same.",
            ["tip-pause"] = "Pause. Esc does the same.",
            ["tip-next-wave"] = "Sends the next wave. Space does the same.",
            ["tip-slot"] = "Your power-up. Click a drop to collect it, click here to use it.",
            ["tip-objective"] = "What wins this fight.",
            ["tip-tracker"] = "Waves cleared, and the bugs coming next.",
            ["tip-forecast"] = "The next hazard and how long until it starts.",
            ["tip-triangle"] = "Fights won on this land. Win all six (and a kingdom's siege) to hold it.",
            ["tip-buffs"] = "Bonuses from the lands you hold.",
            ["tip-burrow-all"] = "Burrows every tower, or brings them all up. B does the same.",
            ["tip-almanac"] = "Every tower, bug, hazard and power-up you can meet.",
            ["tip-upgrade"] = "Makes this tower stronger. U does the same.",
            ["tip-sell"] = "Removes this tower and pays back part of what it cost.",
            ["tip-burrow"] = "Burrowed: safe from Pesticide, birds, wind and sap, but it can't attack.",
            ["tip-order"] = "Which bug this tower picks: First, Last or Closest.",
        };

        // The hint after a loss, by the kind of enemy that hurt the Queen most.
        private static readonly Dictionary<string, string> LossHints = new Dictionary<string, string>
        {
            ["Enemy_Wasp"] = "Wasps got through. Check which of your ants hit flyers.",
            ["Enemy_RhinoBeetle"] = "Rhinos shrugged you off. Swarm Raider poison ignores shields.",
            ["Enemy_Scarab"] = "The swarm got through. Fire and mines clear crowds.",
            ["Enemy_MantisSpawn"] = "The swarm got through. Fire and mines clear crowds.",
            ["Enemy_RollyPolly"] = "Rolly Pollies rolled past. Slow them with sap, or mine the road.",
            ["Enemy_Centipede"] = "Each Centipede piece is faster. Put more damage near the hill.",
            ["Enemy_Silverfish"] = "Silverfish slipped by. Click them to squash them.",
            ["Enemy_QueenMantis"] = "The Queen Mantis walked in. Hit her while she prays.",
            ["Enemy_Tick"] = "Ticks shrugged off your big hits. Use fast bites, fire and poison.",
            ["Enemy_WolfSpider"] = "The Wolf Spider's young got through. Kill her where fire waits.",
            ["Enemy_Spiderling"] = "Spiderlings got through. Fire and mines clear crowds.",
            ["Enemy_PondSkater"] = "Pond Skaters ignore sap. Use Chisel Bites and mines.",
            ["Enemy_Bombardier"] = "Bombardiers stunned your ants. Kill them at range, or burrow.",
            ["Enemy_MedicMite"] = "Medic Mites kept them alive. Set a tower to Last to pick them out.",
            ["Enemy_MoonAnt"] = "Moon Ants marched in. Put more ants near the hill.",
            ["Enemy_StagBeetle"] = "The Stag Beetle charged past. Hit it when it stands winded.",
            ["Enemy_MarshToad"] = "The Marsh Toad swallowed your ants. Burrow the marked one in time.",
            ["Enemy_Antlion"] = "The Antlion's shield held. Hit it while it digs.",
            ["Enemy_MoonQueen"] = "The Moon Queen's shield held. Strike at New Moon.",
        };

        public const string LossHintDefault = "Try upgrading fewer towers and building more.";

        // Role tag and flyer rule per tower, by its TowerData asset name. The roles are plain jobs (the
        // approved TUTORIAL_PLAN tags, plus Snapper and Rallier for the two towers it did not have), not the
        // art's class words. Of the old eight only the Bullet Ant hits flyers: Carpenter mines skip them (12-08).
        private static readonly Dictionary<string, (string role, string flyers)> Towers = new Dictionary<string, (string, string)>
        {
            ["Ant"] = ("Brawler", HitsFlyersNo),
            ["BulletAnt"] = ("Sniper", HitsFlyersYes),
            ["CrazyAnt"] = ("Poisoner", HitsFlyersNo),
            ["FireAnt"] = ("Flamer", HitsFlyersNo),
            ["SapAnt"] = ("Slower", HitsFlyersNo),
            ["CarpenterAnt"] = ("Trapper", HitsFlyersNo),
            ["TrapJawAnt"] = ("Snapper", HitsFlyersNo),
            ["MatabeleAnt"] = ("Rallier", HitsFlyersNo),
            // The kingdoms' own towers (rosters, 12-09).
            ["EmberGuard"] = ("Burner", HitsFlyersNo),
            ["FlareStinger"] = ("Flare", HitsFlyersYes),
            ["MagmaMajor"] = ("Mortar", HitsFlyersNo),
            ["NailLancer"] = ("Piercer", HitsFlyersYes),
            // The six that fill the rosters (12-10).
            ["AshRaider"] = ("Igniter", HitsFlyersNo),
            ["HearthDrummer"] = ("Kindler", HitsFlyersNo),
            ["OakDoorkeeper"] = ("Blocker", HitsFlyersNo),
            ["MalletDrummer"] = ("Scaffolder", HitsFlyersNo),
            ["SabreSoldier"] = ("Marcher", HitsFlyersNo),
            ["GasSapper"] = ("Marker", HitsFlyersNo),
        };

        /// <summary>Every lesson, in table order.</summary>
        public static IReadOnlyList<LessonText> All => Table;

        /// <summary>Every tooltip key.</summary>
        public static IEnumerable<string> TooltipKeys => Tooltips.Keys;

        /// <summary>The prefab and kind names that have a card, with the card's key.</summary>
        public static IReadOnlyDictionary<string, string> KeysByName => KeyByName;

        /// <summary>Finds a lesson by key.</summary>
        public static bool TryGet(string key, out LessonText text)
        {
            if (key == null)
            {
                text = default;
                return false;
            }

            return ByKey.TryGetValue(key, out text);
        }

        /// <summary>The Queen's line for <paramref name="key"/>, or null for an unknown key.</summary>
        public static string LineFor(string key)
        {
            return TryGet(key, out LessonText text) ? text.Line : null;
        }

        /// <summary>
        /// The card key for an enemy or hazard prefab ("Enemy_Tick", with or without "(Clone)") or a
        /// PowerUpKind name ("RoyalJelly"); null when it has none.
        /// </summary>
        public static string KeyFor(string prefabOrKindName)
        {
            if (string.IsNullOrEmpty(prefabOrKindName))
            {
                return null;
            }

            return KeyByName.TryGetValue(CleanName(prefabOrKindName), out string key) ? key : null;
        }

        /// <summary>A prefab instance's name without Unity's "(Clone)" and without spaces.</summary>
        public static string CleanName(string objectName)
        {
            if (string.IsNullOrEmpty(objectName))
            {
                return objectName;
            }

            int clone = objectName.IndexOf('(');
            return (clone >= 0 ? objectName.Substring(0, clone) : objectName).Trim();
        }

        /// <summary>The one-line tooltip for a HUD piece, or null for an unknown key.</summary>
        public static string Tooltip(string key)
        {
            return key != null && Tooltips.TryGetValue(key, out string text) ? text : null;
        }

        /// <summary>The loss panel's hint, from the prefab name of the enemy kind that hurt the Queen most (null: none did).</summary>
        public static string LossHint(string enemyPrefabName)
        {
            return enemyPrefabName != null && LossHints.TryGetValue(CleanName(enemyPrefabName), out string hint) ? hint : LossHintDefault;
        }

        /// <summary>The role tag for a tower, by its TowerData asset name; null when unknown.</summary>
        public static string TowerRole(string towerAssetName)
        {
            return towerAssetName != null && Towers.TryGetValue(towerAssetName, out (string role, string flyers) info) ? info.role : null;
        }

        /// <summary>The "Hits flyers" line for a tower, by its TowerData asset name; null when unknown.</summary>
        public static string TowerFlyers(string towerAssetName)
        {
            return towerAssetName != null && Towers.TryGetValue(towerAssetName, out (string role, string flyers) info) ? info.flyers : null;
        }

        /// <summary>The objective line under the banner: "Hold 4 waves".</summary>
        public static string ObjectiveWaves(int waves)
        {
            return string.Format(ObjectiveWavesFormat, waves);
        }

        private static LessonText Line(string key, string line) => new LessonText(key, LessonKind.Line, line);

        private static LessonText Coach(string key, string line) => new LessonText(key, LessonKind.Coach, line);

        private static LessonText Card(string key, string title, string what, string tip, string line, bool quiet = false)
        {
            return new LessonText(key, LessonKind.Card, line, title, what, tip, quiet);
        }

        private static LessonText PowerUpCard(string key, PowerUpKind kind, string tip, string line)
        {
            return Card(key, PowerUpStrings.Name(kind), PowerUpStrings.Description(kind, null), tip, line);
        }

        private static Dictionary<string, LessonText> Index()
        {
            var index = new Dictionary<string, LessonText>();
            foreach (LessonText text in Table)
            {
                index[text.Key] = text;
            }

            return index;
        }
    }
}
