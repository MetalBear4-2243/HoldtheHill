using System;
using System.Collections.Generic;
using HoldTheHill.Features.Towers;
using UnityEngine;

namespace HoldTheHill.Features.Tutorial
{
    /// <summary>
    /// Boot Camp written down as data: the four levels, their waves, hazards, locked towers and
    /// lessons (docs/TUTORIAL_PLAN.md, DESIGN.md section 8). The Boot Camp builder writes the assets
    /// and scenes from this, and the EditMode tests play each level's lessons straight from it.
    /// </summary>
    public static class BootCampPlan
    {
        public const string B1 = "L00_TutorialHill";
        public const string B2 = "B2_KnowYourAnts";
        public const string B3 = "B3_WeatherTheHill";
        public const string B4 = "B4_RoyalDecree";

        public const string Ant = "Ant";
        public const string FlareStinger = "FlareStinger";
        public const string BulletAnt = "BulletAnt";
        public const string CrazyAnt = "CrazyAnt";
        public const string FireAnt = "FireAnt";
        public const string SapAnt = "SapAnt";
        public const string CarpenterAnt = "CarpenterAnt";
        public const string TrapJawAnt = "TrapJawAnt";
        public const string MatabeleAnt = "MatabeleAnt";

        public const string Basic = "Enemy_Basic";
        public const string Scarab = "Enemy_Scarab";
        public const string Rhino = "Enemy_RhinoBeetle";
        public const string Rolly = "Enemy_RollyPolly";
        public const string Wasp = "Enemy_Wasp";
        public const string Silverfish = "Enemy_Silverfish";
        public const string MantisSpawn = "Enemy_MantisSpawn";
        public const string Centipede = "Enemy_Centipede";

        public const string Dust = "Hazard_DiatomaceousEarth";
        public const string Pesticide = "Hazard_PesticideHuman";
        public const string Bird = "Hazard_BirdShadow";

        /// <summary>The HUD objects the tracker and forecast lessons point at (the left rail's blocks, by name).</summary>
        public const string TrackerBlock = "Enemy Tracker";
        public const string ForecastBlock = "Hazard Forecast";

        // The road runs along y = 0.5 to x = 0.5, then turns down. This cell sits just above it,
        // where an Ant reaches both legs of the first bend.
        public static readonly Vector2 FirstBuildCell = new Vector2(-0.5f, 1.5f);

        /// <summary>A run of one enemy kind inside a wave.</summary>
        public readonly struct Group
        {
            public Group(string prefab, int count, float delay)
            {
                Prefab = prefab;
                Count = count;
                Delay = delay;
            }

            public string Prefab { get; }
            public int Count { get; }
            public float Delay { get; }
        }

        /// <summary>A hazard on a level's schedule.</summary>
        public readonly struct HazardSpec
        {
            public HazardSpec(int wave, float delay, string prefab, float x, float y)
            {
                Wave = wave;
                Delay = delay;
                Prefab = prefab;
                Position = new Vector2(x, y);
            }

            public int Wave { get; }
            public float Delay { get; }
            public string Prefab { get; }
            public Vector2 Position { get; }
        }

        /// <summary>A tower a level shows but does not sell yet.</summary>
        public readonly struct Lock
        {
            public Lock(string tower, string taughtIn)
            {
                Tower = tower;
                TaughtIn = taughtIn;
            }

            public string Tower { get; }
            public string TaughtIn { get; }
        }

        /// <summary>One Boot Camp level.</summary>
        public sealed class Level
        {
            public string Id;
            public string Short;
            public string Title;
            public int StartHoneydew;
            public float DropChance;
            public Group[][] Waves;
            public HazardSpec[] Hazards = Array.Empty<HazardSpec>();
            public Lock[] Locked = Array.Empty<Lock>();
            public string[] PromisedDrops = Array.Empty<string>();

            /// <summary>How many enemies wave <paramref name="number"/> (from 1) sends.</summary>
            public int EnemiesIn(int number)
            {
                int total = 0;
                foreach (Group group in Waves[number - 1])
                {
                    total += group.Count;
                }

                return total;
            }
        }

        private const string KnowYourAnts = "Know Your Ants";
        private const string WeatherTheHillTitle = "Weather the Hill";
        private const string RoyalDecree = "Royal Decree";

        /// <summary>
        /// The six teaser towers, two from each kingdom, in the order their cards stand (owner, 12-09): the Army's
        /// Bivouac and Fire's Flare Stinger from the start, then the Army's Swarm Raider, Fire's Kiln Brewer and the
        /// Carpenters' Timber Major and Gallery Wright. A lesson sells the ones it teaches with; the rest show locked.
        /// </summary>
        public static readonly IReadOnlyList<string> Teaser = new[] { Ant, FlareStinger, CrazyAnt, FireAnt, CarpenterAnt, SapAnt };

        public const string NewTowerFormat = "New tower: {0}.";
        public const string NewTowersFormat = "New towers: {0}.";
        public const string NewTowersJoin = " and ";
        public const string KingdomTowerLine = "One more tower for your kingdom.";

        /// <summary>The teaser towers a lesson sells, in card order.</summary>
        public static List<string> OpenIn(string levelId)
        {
            var open = new List<string>();
            Level level = Find(levelId);
            if (level == null)
            {
                return open;
            }

            foreach (string tower in Teaser)
            {
                bool locked = false;
                foreach (Lock l in level.Locked)
                {
                    locked |= l.Tower == tower;
                }

                if (!locked)
                {
                    open.Add(tower);
                }
            }

            return open;
        }

        /// <summary>The teaser towers that winning a lesson opens: the ones the next lesson sells and this one does not.</summary>
        public static List<string> OpenedByWinning(string levelId)
        {
            var opened = new List<string>();
            for (int i = 0; i < Levels.Count - 1; i++)
            {
                if (Levels[i].Id != levelId)
                {
                    continue;
                }

                List<string> now = OpenIn(levelId);
                foreach (string tower in OpenIn(Levels[i + 1].Id))
                {
                    if (!now.Contains(tower))
                    {
                        opened.Add(tower);
                    }
                }
            }

            return opened;
        }

        /// <summary>
        /// What the result screen says after a lesson is won: the teaser towers that opened, by the name
        /// <paramref name="nameOf"/> gives each, then the kingdom line when the win banked a tower
        /// (<see cref="TowerBanking"/>: the first win of that lesson). Empty for any other level.
        /// </summary>
        public static string WinLine(string levelId, Func<string, string> nameOf, bool banksATower)
        {
            if (Find(levelId) == null)
            {
                return "";
            }

            List<string> opened = OpenedByWinning(levelId);
            var names = new List<string>();
            foreach (string tower in opened)
            {
                string name = nameOf != null ? nameOf(tower) : null;
                names.Add(string.IsNullOrEmpty(name) ? tower : name);
            }

            string line = names.Count == 0 ? ""
                : string.Format(names.Count == 1 ? NewTowerFormat : NewTowersFormat, string.Join(NewTowersJoin, names));
            if (banksATower)
            {
                line = line.Length == 0 ? KingdomTowerLine : line + " " + KingdomTowerLine;
            }

            return line;
        }

        /// <summary>
        /// The four levels, in order. Play-test round 3 (12-11, owner: "all of the other waves need to be harder /
        /// have more enemies"): First Dig 30 to 35 bugs, Know Your Ants 48 to 67, Weather the Hill 40 to 53,
        /// Royal Decree 31 to 43, closer together, later waves raised the most. Each wave keeps its kinds and their
        /// order, so every lesson step still meets the bug it waits for. The wave assets carry the same numbers.
        /// </summary>
        public static readonly IReadOnlyList<Level> Levels = new[]
        {
            new Level
            {
                Id = B1, Short = "B1", Title = "First Dig", StartHoneydew = 200, DropChance = 0f,
                Waves = new[]
                {
                    // Three Basics, spaced so one upgraded Ant finishes each before the next arrives.
                    new[] { new Group(Basic, 3, 2.6f) },
                    new[] { new Group(Basic, 3, 1.2f), new Group(Scarab, 10, 0.32f) },
                    new[] { new Group(Basic, 3, 1f), new Group(Scarab, 6, 0.33f), new Group(Basic, 4, 0.95f), new Group(Scarab, 6, 0.33f) },
                },
                Locked = new[]
                {
                    new Lock(CrazyAnt, KnowYourAnts), new Lock(FireAnt, KnowYourAnts),
                    new Lock(CarpenterAnt, WeatherTheHillTitle), new Lock(SapAnt, RoyalDecree),
                },
            },
            new Level
            {
                Id = B2, Short = "B2", Title = KnowYourAnts, StartHoneydew = 300, DropChance = 0f,
                Waves = new[]
                {
                    new[] { new Group(Rhino, 4, 2f), new Group(Basic, 5, 1.1f) },
                    new[] { new Group(Scarab, 22, 0.25f) },
                    new[] { new Group(Rolly, 5, 1.4f), new Group(Basic, 6, 0.95f) },
                    new[] { new Group(Rhino, 3, 1.8f), new Group(Scarab, 12, 0.25f), new Group(Rolly, 4, 1.2f), new Group(Basic, 6, 0.85f) },
                },
                Locked = new[] { new Lock(CarpenterAnt, WeatherTheHillTitle), new Lock(SapAnt, RoyalDecree) },
            },
            new Level
            {
                Id = B3, Short = "B3", Title = WeatherTheHillTitle, StartHoneydew = 300, DropChance = 0f,
                Waves = new[]
                {
                    new[] { new Group(Basic, 7, 1.35f) },
                    new[] { new Group(Basic, 11, 1.05f) },
                    new[] { new Group(Wasp, 6, 1.5f), new Group(Basic, 8, 0.95f) },
                    new[] { new Group(Scarab, 12, 0.3f), new Group(Silverfish, 5, 1.3f), new Group(Wasp, 4, 1.4f) },
                },
                Hazards = new[]
                {
                    new HazardSpec(1, 3f, Dust, -4.5f, 1.5f),
                    new HazardSpec(2, 4f, Pesticide, 0f, 0f),
                    new HazardSpec(4, 2f, Bird, -0.5f, 1.5f),
                },
                Locked = new[] { new Lock(SapAnt, RoyalDecree) },
            },
            new Level
            {
                Id = B4, Short = "B4", Title = RoyalDecree, StartHoneydew = 300, DropChance = 0.25f,
                Waves = new[]
                {
                    new[] { new Group(Basic, 13, 1f) },
                    new[] { new Group(MantisSpawn, 17, 0.48f) },
                    new[] { new Group(Scarab, 9, 0.35f), new Group(Centipede, 1, 2f), new Group(Silverfish, 3, 1.3f) },
                },
                Hazards = new[] { new HazardSpec(2, 4f, Dust, -4.5f, 1.5f) },
                PromisedDrops = new[] { "SwarmFrenzy", "RoyalGift" },
            },
        };

        /// <summary>
        /// The Meadow's wave lines that were wrong or still the placeholder: the wave (from 1), the
        /// line as it was, and the line it becomes. The builder changes a line only while it still reads as it was.
        /// </summary>
        public static readonly (int wave, string was, string line)[] MeadowWaveLines =
        {
            (1, "Default Description", "The Meadow is wide. Spread your ants along the road."),
            (2, "Watch out! Scarabs move quick!", "Scarabs! Fast, weak, and many."),
            (3, "Rhino Beetles have a regenerating shield.", "Rhino Beetles! Their shields grow back."),
            (4, "Bees can only be targeted by bullets.", "Wasps fly. Only ants that hit flyers can reach them."),
            (5, "Rolly Pollies curl up for defense and speed.", "Rolly Pollies! They curl and race when hit."),
            (6, "Silverfish can be clicked on for a quick kill.", "Silverfish! Click them to squash them."),
            (7, "Default Description", "Two roads of trouble. Check your target orders."),
            (8, "Default Description", "Dust again. Build where it can't reach."),
            (9, "Default Description", "The bird is back. Keep a finger on B."),
            (10, "Queen Mantis incoming! Watch out for its healing and resurrection powers!", "The Queen Mantis! Hit her while she prays."),
        };

        /// <summary>Finds a level by id; null for any other.</summary>
        public static Level Find(string levelId)
        {
            foreach (Level level in Levels)
            {
                if (level.Id == levelId)
                {
                    return level;
                }
            }

            return null;
        }

        /// <summary>
        /// The lessons of a level, in order. <paramref name="tower"/> turns a tower asset name
        /// ("Ant") into its data, for the pointer and the cost checks; it may give null.
        /// </summary>
        /// <param name="wavePay">The Honeydew a cleared wave pays, said in the wave-pay line.</param>
        public static List<TutorialStep> Steps(string levelId, Func<string, TowerData> tower, int wavePay = 50)
        {
            tower ??= _ => null;
            switch (levelId)
            {
                case B1: return FirstDig(tower, wavePay);
                case B2: return KnowYourAntsSteps(tower);
                case B3: return WeatherTheHill(tower);
                case B4: return RoyalDecreeSteps(tower);
                default: return new List<TutorialStep>();
            }
        }

        // One lesson whose words come from LessonStrings by its key.
        private static TutorialStep Lesson(string key, TutorialTrigger trigger, TutorialDone done)
        {
            return new TutorialStep { Id = key, LessonId = key, Line = LessonStrings.LineFor(key), Trigger = trigger, Done = done };
        }

        private static List<TutorialStep> FirstDig(Func<string, TowerData> tower, int wavePay)
        {
            TowerData ant = tower(Ant);
            TowerData bullet = tower(FlareStinger);

            var steps = new List<TutorialStep>();

            TutorialStep s = Lesson("place", TutorialTrigger.Immediately, TutorialDone.PlacementStarted);
            s.Target = TutorialTarget.ShopCard; s.Tower = ant; s.Gate = true;
            steps.Add(s);

            s = Lesson("place-square", TutorialTrigger.PlacementStarted, TutorialDone.TowerBuilt);
            s.Target = TutorialTarget.MapPoint; s.WorldPoint = FirstBuildCell; s.Gate = true;
            steps.Add(s);

            // Upgrade before the first fight: a fresh Ant alone can't finish a Basic.
            s = Lesson("upgrade", TutorialTrigger.TowersBuilt, TutorialDone.TowerUpgraded);
            s.Amount = 1; s.Target = TutorialTarget.UpgradeFlow; s.Gate = true;
            steps.Add(s);

            s = Lesson("second-ant", TutorialTrigger.Immediately, TutorialDone.TowerBuilt);
            s.Target = TutorialTarget.ShopCard; s.Tower = ant; s.Seconds = 12f;
            steps.Add(s);

            s = Lesson("next-wave", TutorialTrigger.Immediately, TutorialDone.WaveSent);
            s.Target = TutorialTarget.NextWaveButton; s.Gate = true;
            steps.Add(s);

            s = Lesson("honeydew", TutorialTrigger.FirstKill, TutorialDone.Timer);
            s.Target = TutorialTarget.Honeydew; s.Seconds = 3f;
            steps.Add(s);

            s = Lesson("queen-bar", TutorialTrigger.QueenHurt, TutorialDone.Timer);
            s.Wave = 1; s.Target = TutorialTarget.QueenBar; s.Seconds = 3.5f;
            steps.Add(s);

            s = Lesson("wave-pay", TutorialTrigger.WaveCleared, TutorialDone.Timer);
            s.Wave = 1; s.Target = TutorialTarget.Honeydew; s.Seconds = 4f;
            s.Line = string.Format(LessonStrings.LineFor("wave-pay"), wavePay);
            steps.Add(s);

            s = Lesson("tracker", TutorialTrigger.WaveCleared, TutorialDone.Timer);
            s.Wave = 1; s.Target = TutorialTarget.RailBlock; s.Key2 = TrackerBlock; s.Seconds = 4f; s.SkipAtWave = 2;
            steps.Add(s);

            s = Lesson("scarabs", TutorialTrigger.WaveStarted, TutorialDone.Timer);
            s.Wave = 2; s.Seconds = 4f;
            steps.Add(s);

            s = Lesson("sell", TutorialTrigger.WaveCleared, TutorialDone.TowerSold);
            s.Wave = 2; s.Target = TutorialTarget.SellFlow; s.Seconds = 8f;
            steps.Add(s);

            s = Lesson("speed", TutorialTrigger.WaveStarted, TutorialDone.SpeedToggled);
            s.Wave = 3; s.Seconds = 8f;
            steps.Add(s);

            s = Lesson("class-sniper", TutorialTrigger.HoneydewAtLeast, TutorialDone.Timer);
            s.Amount = bullet != null ? bullet.honeydewCost : 100; s.Target = TutorialTarget.ShopCard; s.Tower = bullet; s.Seconds = 5f;
            steps.Add(s);

            return steps;
        }

        private static List<TutorialStep> KnowYourAntsSteps(Func<string, TowerData> tower)
        {
            var steps = new List<TutorialStep>();

            TutorialStep s = Lesson("roles", TutorialTrigger.Immediately, TutorialDone.Timer);
            s.Seconds = 4f;
            steps.Add(s);

            // The answer comes before the question: the Crazy Ant is built before the Rhinos walk.
            s = Lesson("class-assassin", TutorialTrigger.Immediately, TutorialDone.TowerBuilt);
            s.Target = TutorialTarget.ShopCard; s.Tower = tower(CrazyAnt); s.DoneKey = CrazyAnt; s.Gate = true;
            steps.Add(s);

            s = Lesson("class-alchemist", TutorialTrigger.WaveStarted, TutorialDone.TowerBuilt);
            s.Wave = 2; s.Target = TutorialTarget.ShopCard; s.Tower = tower(FireAnt); s.DoneKey = FireAnt; s.Gate = true;
            steps.Add(s);

            s = Lesson("target-order", TutorialTrigger.WaveCleared, TutorialDone.TargetOrderChanged);
            s.Wave = 2; s.Target = TutorialTarget.TargetOrderButton; s.Gate = true;
            steps.Add(s);

            // Mines and puddles wait for their own lessons (12-09): this one is shields and poison, swarms and the cone.
            return steps;
        }

        private static List<TutorialStep> WeatherTheHill(Func<string, TowerData> tower)
        {
            var steps = new List<TutorialStep>();

            // The Timber Major opens here: its mines go down before the first bug walks.
            TutorialStep s = Lesson("class-knight", TutorialTrigger.Immediately, TutorialDone.TowerBuilt);
            s.Target = TutorialTarget.ShopCard; s.Tower = tower(CarpenterAnt); s.DoneKey = CarpenterAnt; s.Gate = true; s.SkipAtWave = 2;
            steps.Add(s);

            // The hazard's name card pauses the first time; this line then points at the ring.
            s = Lesson("haz-dust", TutorialTrigger.HazardWarning, TutorialDone.Timer);
            s.Key = Dust; s.Target = TutorialTarget.HazardSpot; s.Seconds = 5f; s.SkipAtWave = 2;
            steps.Add(s);

            s = Lesson("forecast", TutorialTrigger.WaveCleared, TutorialDone.Timer);
            s.Wave = 1; s.Target = TutorialTarget.RailBlock; s.Key2 = ForecastBlock; s.Seconds = 5f; s.SkipAtWave = 2;
            steps.Add(s);

            s = Lesson("burrow", TutorialTrigger.HazardWarning, TutorialDone.Burrowed);
            s.Key = Pesticide; s.Target = TutorialTarget.BurrowButton; s.Gate = true; s.SkipAtWave = 3;
            steps.Add(s);

            s = Lesson("unburrow", TutorialTrigger.HazardEnded, TutorialDone.Unburrowed);
            s.Key = Pesticide; s.Target = TutorialTarget.BurrowButton; s.Seconds = 8f; s.SkipAtWave = 3;
            steps.Add(s);

            s = Lesson("flyers", TutorialTrigger.EnemyFirstSeen, TutorialDone.TowerBuilt);
            s.Key = Wasp; s.Target = TutorialTarget.ShopCard; s.Tower = tower(FlareStinger); s.DoneKey = FlareStinger; s.Gate = true; s.SkipAtWave = 4;
            steps.Add(s);

            s = Lesson("haz-bird", TutorialTrigger.HazardWarning, TutorialDone.Burrowed);
            s.Key = Bird; s.Target = TutorialTarget.HazardSpot; s.Gate = true;
            steps.Add(s);

            // Silverfish and the bird share the last wave, so this one waits for no place in the order.
            s = Lesson("squash", TutorialTrigger.EnemyFirstSeen, TutorialDone.EnemySquashed);
            s.Key = Silverfish; s.Target = TutorialTarget.Enemy; s.Gate = true; s.Floating = true;
            steps.Add(s);

            return steps;
        }

        private static List<TutorialStep> RoyalDecreeSteps(Func<string, TowerData> tower)
        {
            var steps = new List<TutorialStep>();

            TutorialStep s = Lesson("powerup", TutorialTrigger.PowerUpDropped, TutorialDone.PowerUpCollected);
            s.Target = TutorialTarget.PowerUpDrop; s.Gate = true; s.Floating = true;
            steps.Add(s);

            s = Lesson("pu-frenzy", TutorialTrigger.PowerUpHeld, TutorialDone.PowerUpUsed);
            s.Key = "SwarmFrenzy"; s.Target = TutorialTarget.PowerUpSlot; s.Gate = true; s.Floating = true;
            steps.Add(s);

            s = Lesson("pu-gift", TutorialTrigger.PowerUpHeld, TutorialDone.PowerUpUsed);
            s.Key = "RoyalGift"; s.Target = TutorialTarget.PowerUpSlot; s.Gate = true; s.Floating = true;
            steps.Add(s);

            // The Gallery Wright opens here: its puddles are down before the Centipede comes.
            s = Lesson("class-artificer", TutorialTrigger.WaveStarted, TutorialDone.TowerBuilt);
            s.Wave = 2; s.Target = TutorialTarget.ShopCard; s.Tower = tower(SapAnt); s.DoneKey = SapAnt; s.Gate = true;
            steps.Add(s);

            s = Lesson("mantis-spawn", TutorialTrigger.EnemyFirstSeen, TutorialDone.Timer);
            s.Key = MantisSpawn; s.Target = TutorialTarget.Enemy; s.Seconds = 4f; s.SkipAtWave = 3;
            steps.Add(s);

            s = Lesson("boss", TutorialTrigger.EnemyFirstSeen, TutorialDone.Timer);
            s.Key = Centipede; s.Target = TutorialTarget.Enemy; s.Seconds = 5f;
            steps.Add(s);

            return steps;
        }
    }
}
