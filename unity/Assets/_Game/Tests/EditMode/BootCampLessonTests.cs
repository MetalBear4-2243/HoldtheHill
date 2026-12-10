using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Boot Camp's lessons, played straight from <see cref="BootCampPlan"/>: each level's order and
    /// gates, the stuck-upgrade case, "hold only the first time ever", the 4 s read timer, and the
    /// text table behind them.
    /// </summary>
    public class BootCampLessonTests
    {
        private readonly List<Object> _made = new List<Object>();
        private HashSet<string> _seen;
        private HashSet<string> _flags;

        [SetUp]
        public void SetUp()
        {
            _seen = new HashSet<string>();
            _flags = new HashSet<string>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        private TowerData Tower(string assetName)
        {
            var data = ScriptableObject.CreateInstance<TowerData>();
            data.name = assetName;
            data.honeydewCost = 100;
            _made.Add(data);
            return data;
        }

        // A sequence that remembers finished lessons the way the runner does.
        private TutorialSequence Play(string levelId)
        {
            var sequence = new TutorialSequence(BootCampPlan.Steps(levelId, Tower), gatesOn: true, _seen.Contains);
            sequence.StepEnded += step => _seen.Add(step.LessonId);
            return sequence;
        }

        private TutorialCounters Counters(int honeydew = 300)
        {
            return new TutorialCounters { Flags = _flags, Honeydew = honeydew, CanChangeOrder = true };
        }

        private static string Id(TutorialSequence sequence) => sequence.Current != null ? sequence.Current.Id : null;

        // ---- The plan as a whole --------------------------------------------------------------

        [Test]
        public void FourLevels_InOrder_WithTheDesignNumbers()
        {
            Assert.AreEqual(4, BootCampPlan.Levels.Count);
            CollectionAssert.AreEqual(new[] { "First Dig", "Know Your Ants", "Weather the Hill", "Royal Decree" },
                new[] { BootCampPlan.Levels[0].Title, BootCampPlan.Levels[1].Title, BootCampPlan.Levels[2].Title, BootCampPlan.Levels[3].Title });
            CollectionAssert.AreEqual(new[] { 200, 300, 300, 300 },
                new[] { BootCampPlan.Levels[0].StartHoneydew, BootCampPlan.Levels[1].StartHoneydew, BootCampPlan.Levels[2].StartHoneydew, BootCampPlan.Levels[3].StartHoneydew });
            Assert.AreEqual("L00_TutorialHill", BootCampPlan.Levels[0].Id, "First Dig keeps its id so old saves still count it as won.");
            Assert.AreEqual(0.25f, BootCampPlan.Levels[3].DropChance, "Royal Decree is where power-ups drop.");
            Assert.AreEqual(0f, BootCampPlan.Levels[0].DropChance + BootCampPlan.Levels[1].DropChance + BootCampPlan.Levels[2].DropChance);
        }

        [Test]
        public void FirstWave_OfFirstDig_IsThreeBasics()
        {
            // Her verdict: wave 1 was too strong for one Ant before upgrading was taught.
            BootCampPlan.Level b1 = BootCampPlan.Find(BootCampPlan.B1);
            Assert.AreEqual(1, b1.Waves[0].Length);
            Assert.AreEqual(BootCampPlan.Basic, b1.Waves[0][0].Prefab);
            Assert.AreEqual(3, b1.EnemiesIn(1));
            Assert.AreEqual(0, b1.Hazards.Length);
        }

        [Test]
        // Rule changed 2026-12-09 (owner, the Boot Camp teaser): six teaser towers, two per kingdom, in place of
        // the old eight. A lesson sells the ones it teaches with; the rest show locked and say where they are taught.
        public void TheSixTeaserTowers_OpenAsTheyAreTaught()
        {
            CollectionAssert.AreEqual(
                new[] { BootCampPlan.Ant, BootCampPlan.FlareStinger, BootCampPlan.CrazyAnt, BootCampPlan.FireAnt, BootCampPlan.CarpenterAnt, BootCampPlan.SapAnt },
                BootCampPlan.Teaser);
            CollectionAssert.AreEqual(new[] { BootCampPlan.Ant, BootCampPlan.FlareStinger }, BootCampPlan.OpenIn(BootCampPlan.B1),
                "First Dig sells the Bivouac and the Flare Stinger.");
            CollectionAssert.AreEqual(
                new[] { BootCampPlan.Ant, BootCampPlan.FlareStinger, BootCampPlan.CrazyAnt, BootCampPlan.FireAnt },
                BootCampPlan.OpenIn(BootCampPlan.B2), "Know Your Ants adds poison and the cone.");
            Assert.AreEqual(5, BootCampPlan.OpenIn(BootCampPlan.B3).Count);
            CollectionAssert.Contains(BootCampPlan.OpenIn(BootCampPlan.B3), BootCampPlan.CarpenterAnt, "Weather the Hill adds mines.");
            CollectionAssert.AreEqual(BootCampPlan.Teaser, BootCampPlan.OpenIn(BootCampPlan.B4), "Royal Decree teaches the last tower.");

            BootCampPlan.Lock[] b2 = BootCampPlan.Find(BootCampPlan.B2).Locked;
            Assert.AreEqual(2, b2.Length);
            Assert.AreEqual(BootCampPlan.CarpenterAnt, b2[0].Tower);
            Assert.AreEqual("Weather the Hill", b2[0].TaughtIn);
            Assert.AreEqual(BootCampPlan.SapAnt, b2[1].Tower);
            Assert.AreEqual("Royal Decree", b2[1].TaughtIn);

            foreach (BootCampPlan.Level level in BootCampPlan.Levels)
            {
                foreach (BootCampPlan.Lock locked in level.Locked)
                {
                    CollectionAssert.Contains(BootCampPlan.Teaser, locked.Tower, level.Short + " locks only teaser towers");
                }
            }
        }

        [Test]
        public void EveryLessonThatAsksForATower_AsksForOneThatIsOpenInIt()
        {
            foreach (BootCampPlan.Level level in BootCampPlan.Levels)
            {
                List<string> open = BootCampPlan.OpenIn(level.Id);
                foreach (TutorialStep step in BootCampPlan.Steps(level.Id, Tower))
                {
                    if (step.Tower != null)
                    {
                        CollectionAssert.Contains(open, step.Tower.name, $"{level.Short} '{step.Id}' points at a tower the lesson does not sell");
                    }

                    if (!string.IsNullOrEmpty(step.DoneKey) && step.Done == TutorialDone.TowerBuilt)
                    {
                        foreach (string asked in step.DoneKey.Split('|'))
                        {
                            CollectionAssert.Contains(open, asked, $"{level.Short} '{step.Id}' waits for a tower the lesson does not sell");
                        }
                    }
                }
            }
        }

        [Test]
        public void AWin_OpensTheNextLessonsTowers_AndTheResultLineNamesThem()
        {
            CollectionAssert.AreEqual(new[] { BootCampPlan.CrazyAnt, BootCampPlan.FireAnt }, BootCampPlan.OpenedByWinning(BootCampPlan.B1));
            CollectionAssert.AreEqual(new[] { BootCampPlan.CarpenterAnt }, BootCampPlan.OpenedByWinning(BootCampPlan.B2));
            CollectionAssert.AreEqual(new[] { BootCampPlan.SapAnt }, BootCampPlan.OpenedByWinning(BootCampPlan.B3));
            Assert.IsEmpty(BootCampPlan.OpenedByWinning(BootCampPlan.B4), "all six are open by the last lesson");
            Assert.IsEmpty(BootCampPlan.OpenedByWinning("L01_Meadow"));

            string Name(string id) => id == BootCampPlan.CrazyAnt ? "Swarm Raider" : id == BootCampPlan.FireAnt ? "Kiln Brewer"
                : id == BootCampPlan.CarpenterAnt ? "Timber Major" : id == BootCampPlan.SapAnt ? "Gallery Wright" : null;
            Assert.AreEqual("New towers: Swarm Raider and Kiln Brewer. One more tower for your kingdom.",
                BootCampPlan.WinLine(BootCampPlan.B1, Name, banksATower: true));
            Assert.AreEqual("New tower: Timber Major. One more tower for your kingdom.", BootCampPlan.WinLine(BootCampPlan.B2, Name, true));
            Assert.AreEqual("New tower: Gallery Wright.", BootCampPlan.WinLine(BootCampPlan.B3, Name, banksATower: false),
                "a lesson won before banks nothing more");
            Assert.AreEqual("One more tower for your kingdom.", BootCampPlan.WinLine(BootCampPlan.B4, Name, true));
            Assert.AreEqual("", BootCampPlan.WinLine(BootCampPlan.B4, Name, false));
            Assert.AreEqual("", BootCampPlan.WinLine("L01_Meadow", Name, true), "only Boot Camp banks towers");
            Assert.AreEqual("New tower: CarpenterAnt.", BootCampPlan.WinLine(BootCampPlan.B2, null, false), "with no names known the ids");
        }

        [Test]
        public void EveryStep_HasALessonInTheTextTable_AndALine()
        {
            var taught = new HashSet<string>();
            foreach (BootCampPlan.Level level in BootCampPlan.Levels)
            {
                List<TutorialStep> steps = BootCampPlan.Steps(level.Id, Tower);
                Assert.Greater(steps.Count, 0, level.Title);
                foreach (TutorialStep step in steps)
                {
                    Assert.IsTrue(LessonStrings.TryGet(step.LessonId, out _), $"{level.Short} step '{step.Id}' has no text.");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(step.Line), $"{level.Short} step '{step.Id}' has no line.");
                    Assert.LessOrEqual(step.Line.Length, LessonStrings.MaxLineLength, step.Line);
                    Assert.IsFalse(step.Line.Contains("{0}"), $"{level.Short} step '{step.Id}' still has an empty slot.");
                    Assert.IsTrue(taught.Add(step.LessonId), $"'{step.LessonId}' is taught twice.");
                }
            }
        }

        [Test]
        public void TheCoreMechanics_AreAllTaughtSomewhere()
        {
            var taught = new HashSet<string>();
            foreach (BootCampPlan.Level level in BootCampPlan.Levels)
            {
                foreach (TutorialStep step in BootCampPlan.Steps(level.Id, Tower))
                {
                    taught.Add(step.LessonId);
                }
            }

            foreach (string key in new[]
                     {
                         "place", "upgrade", "sell", "target-order", "speed", "next-wave", "burrow", "unburrow",
                         "haz-dust", "haz-bird", "flyers", "squash", "powerup", "pu-frenzy", "pu-gift", "boss",
                         // Rule changed 2026-12-09 (owner): the Trap-Jaw and the Matabele are not teaser towers, so no lesson teaches them.
                         "class-sniper", "class-assassin", "class-alchemist", "class-artificer", "class-knight",
                     })
            {
                Assert.IsTrue(taught.Contains(key), $"No Boot Camp level teaches '{key}'.");
            }
        }

        [Test]
        public void EveryGatedStep_EndsOnAnAction_ThatCanBeWaivedOrDone()
        {
            // A gate on a plain timer would freeze the game for nothing; a gate must wait for the player.
            foreach (BootCampPlan.Level level in BootCampPlan.Levels)
            {
                foreach (TutorialStep step in BootCampPlan.Steps(level.Id, Tower))
                {
                    if (step.Gate)
                    {
                        Assert.AreNotEqual(TutorialDone.Timer, step.Done, $"{level.Short} '{step.Id}'");
                    }

                    if (step.Done == TutorialDone.TowerBuilt && step.Trigger != TutorialTrigger.PlacementStarted
                        && step.Trigger != TutorialTrigger.Immediately)
                    {
                        Assert.IsFalse(string.IsNullOrEmpty(step.DoneKey), $"{level.Short} '{step.Id}' must name its tower.");
                    }
                }
            }
        }

        // ---- B1, First Dig --------------------------------------------------------------------

        [Test]
        public void FirstDig_RunsItsLessonsInOrder_HoldingOnlyAtTheGates()
        {
            TutorialSequence sequence = Play(BootCampPlan.B1);
            TutorialCounters c = Counters(200);
            c.UpgradeBlocked = false;
            float t = 0f;

            sequence.Tick(c, t);
            Assert.AreEqual("place", Id(sequence));
            Assert.IsTrue(sequence.Holding);

            c.PlacementsStarted = 1;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("place-square", Id(sequence));
            Assert.IsTrue(sequence.Holding);

            c.TowersBuilt = 1;
            c.TowersStanding = 1;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("upgrade", Id(sequence), "upgrading is taught before the first wave");
            Assert.IsTrue(sequence.Holding);
            Assert.AreEqual(0, c.WavesStarted);

            c.Upgrades = 1;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("second-ant", Id(sequence));
            Assert.IsFalse(sequence.Holding, "a suggestion never holds");

            sequence.Tick(c, t += 12f);
            Assert.AreEqual("next-wave", Id(sequence));
            Assert.IsTrue(sequence.Holding);

            c.WavesStarted = 1;
            sequence.Tick(c, t += 1f);
            Assert.IsNull(sequence.Current, "nothing until the first kill");

            c.Kills = 1;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("honeydew", Id(sequence));
            Assert.IsFalse(sequence.Holding);
            sequence.Tick(c, t += 3f);

            c.WavesCleared = 1;
            sequence.Tick(c, t += 0.1f);
            Assert.AreEqual("queen-bar", Id(sequence), "shown at the latest when wave 1 is cleared");
            sequence.Tick(c, t += 3.5f);
            Assert.AreEqual("wave-pay", Id(sequence));
            StringAssert.Contains("50", sequence.Current.Line);
            sequence.Tick(c, t += 4f);
            Assert.AreEqual("tracker", Id(sequence));
            sequence.Tick(c, t += 4f);

            c.WavesStarted = 2;
            sequence.Tick(c, t += 0.1f);
            Assert.AreEqual("scarabs", Id(sequence));
            sequence.Tick(c, t += 4f);

            c.WavesCleared = 2;
            sequence.Tick(c, t += 0.1f);
            Assert.AreEqual("sell", Id(sequence));
            Assert.IsFalse(sequence.Holding);
            sequence.Tick(c, t += 8f);

            c.WavesStarted = 3;
            sequence.Tick(c, t += 0.1f);
            Assert.AreEqual("speed", Id(sequence));
            c.SpeedToggles = 1;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("class-sniper", Id(sequence), "the player holds enough Honeydew for a Flare Stinger");
            sequence.Tick(c, t += 5f);

            Assert.IsTrue(sequence.Finished);
            Assert.AreEqual(13, _seen.Count);
        }

        [Test]
        public void UpgradeLesson_DoesNotGetStuck_WhenTheTowerIsAlreadyUpgraded()
        {
            // Her verdict: the upgrade lesson froze the level when the Ant was upgraded before it showed.
            TutorialSequence sequence = Play(BootCampPlan.B1);
            TutorialCounters c = Counters(200);
            sequence.Tick(c, 0f);
            c.PlacementsStarted = 1;
            sequence.Tick(c, 1f);

            c.TowersBuilt = 1;
            c.Upgrades = 1;
            sequence.Tick(c, 2f);
            Assert.AreEqual("upgrade", Id(sequence));
            sequence.Tick(c, 2.1f);
            Assert.IsFalse(sequence.Holding, "already done: nothing is held");
            Assert.IsTrue(sequence.Reading);

            sequence.Tick(c, 2.1f + TutorialSequence.ReadSeconds - 0.2f);
            Assert.AreEqual("upgrade", Id(sequence), "the tip stays up to be read");
            sequence.Tick(c, 2.2f + TutorialSequence.ReadSeconds);
            Assert.AreEqual("second-ant", Id(sequence));
        }

        [Test]
        public void UpgradeLesson_DoesNotGetStuck_WhenNoUpgradeCanBePaidFor()
        {
            TutorialSequence sequence = Play(BootCampPlan.B1);
            TutorialCounters c = Counters(0);
            sequence.Tick(c, 0f);
            c.PlacementsStarted = 1;
            sequence.Tick(c, 1f);
            c.TowersBuilt = 1;
            c.UpgradeBlocked = true;
            sequence.Tick(c, 2f);
            sequence.Tick(c, 2.1f);

            Assert.AreEqual("upgrade", Id(sequence));
            Assert.IsFalse(sequence.Holding);
            Assert.Greater(sequence.ReadLeft, 0.9f, "the ring starts full");
            sequence.Tick(c, 4.1f);
            Assert.AreEqual(0.5f, sequence.ReadLeft, 0.05f, "and drains over the 4 s");
        }

        [Test]
        public void ALessonSeenBefore_NeverHolds_AndStaysFourSeconds()
        {
            // Her verdict: a lesson pauses only the first time it ever appears.
            Assert.AreEqual(4f, TutorialSequence.ReadSeconds);
            foreach (string key in SaveMigrations.FirstDigLessons)
            {
                _seen.Add(key);
            }

            _seen.Add("tracker");
            TutorialSequence sequence = Play(BootCampPlan.B1);
            TutorialCounters c = Counters(200);
            float t = 0f;

            sequence.Tick(c, t);
            Assert.AreEqual("place", Id(sequence));
            Assert.IsFalse(sequence.Holding, "seen before: the game runs on");
            Assert.IsTrue(sequence.Reading);
            Assert.AreEqual(1f, sequence.ReadLeft, 0.01f);

            sequence.Tick(c, t += 3.9f);
            Assert.AreEqual("place", Id(sequence));
            sequence.Tick(c, t += 0.2f);
            Assert.IsNull(sequence.Current, "place-square waits for a placement and does not hold either");
            Assert.IsFalse(sequence.Holding);

            c.PlacementsStarted = 1;
            c.TowersBuilt = 1;
            c.WavesStarted = 3;
            c.WavesCleared = 2;
            c.Kills = 5;
            for (int i = 0; i < 80 && !sequence.Finished; i++)
            {
                sequence.Tick(c, t += 1f);
                Assert.IsFalse(sequence.Holding, $"'{Id(sequence)}' held the game on a replay");
            }

            Assert.IsTrue(sequence.Finished);
        }

        [Test]
        public void AFirstTimeGate_Holds_ThenTheSameLessonReadsOnTheNextRun()
        {
            TutorialSequence first = Play(BootCampPlan.B1);
            TutorialCounters c = Counters(200);
            first.Tick(c, 0f);
            Assert.IsTrue(first.Holding);
            c.PlacementsStarted = 1;
            first.Tick(c, 1f);
            Assert.IsTrue(_seen.Contains("place"), "a finished lesson is remembered");

            TutorialSequence second = Play(BootCampPlan.B1);
            second.Tick(Counters(200), 0f);
            Assert.AreEqual("place", Id(second));
            Assert.IsFalse(second.Holding);
        }

        // ---- B2, Know Your Ants ---------------------------------------------------------------

        [Test]
        // Rule changed 2026-12-09 (owner): this lesson is shields and poison, swarms and the cone; mines moved to
        // Weather the Hill and puddles to Royal Decree, where their towers open.
        public void KnowYourAnts_TeachesPoisonAndTheCone_AndTheTargetOrder()
        {
            TutorialSequence sequence = Play(BootCampPlan.B2);
            TutorialCounters c = Counters(300);
            float t = 0f;

            sequence.Tick(c, t);
            Assert.AreEqual("roles", Id(sequence));
            Assert.IsFalse(sequence.Holding);
            sequence.Tick(c, t += 4f);

            Assert.AreEqual("class-assassin", Id(sequence), "the answer is built before the Rhinos walk");
            Assert.IsTrue(sequence.Holding);
            c.TowersBuilt = 1;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("class-assassin", Id(sequence), "any other tower does not count");
            _flags.Add("built:" + BootCampPlan.CrazyAnt);
            sequence.Tick(c, t += 1f);
            Assert.IsNull(sequence.Current);

            c.WavesStarted = 1;
            c.WavesCleared = 1;
            sequence.Tick(c, t += 1f);
            Assert.IsNull(sequence.Current, "wave 1 is the player's own");

            c.WavesStarted = 2;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("class-alchemist", Id(sequence));
            Assert.IsTrue(sequence.Holding);
            _flags.Add("built:" + BootCampPlan.FireAnt);
            sequence.Tick(c, t += 1f);

            c.WavesCleared = 2;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("target-order", Id(sequence));
            Assert.IsTrue(sequence.Holding);
            c.OrderChanges = 1;
            sequence.Tick(c, t += 1f);
            Assert.IsTrue(sequence.Finished, "waves 3 and 4 are the player's own");
        }

        [Test]
        public void AClassLesson_LetsGo_WhenTheTowerIsTooDear()
        {
            TutorialSequence sequence = Play(BootCampPlan.B2);
            TutorialCounters c = Counters(40);
            sequence.Tick(c, 0f);
            sequence.Tick(c, 4f);
            Assert.AreEqual("class-assassin", Id(sequence));
            sequence.Tick(c, 4.1f);
            Assert.IsFalse(sequence.Holding, "40 Honeydew can't buy a 100 Honeydew tower: don't freeze on it");
            Assert.IsTrue(sequence.Reading);
        }

        [Test]
        public void TargetOrderLesson_LetsGo_WhenNoTowerAims()
        {
            TutorialSequence sequence = Play(BootCampPlan.B2);
            TutorialCounters c = Counters(300);
            c.CanChangeOrder = false;
            sequence.Tick(c, 0f);
            sequence.Tick(c, 4f);
            _flags.Add("built:" + BootCampPlan.CrazyAnt);
            sequence.Tick(c, 5f);
            c.WavesStarted = 2;
            c.WavesCleared = 2;
            _flags.Add("built:" + BootCampPlan.FireAnt);
            sequence.Tick(c, 6f);
            sequence.Tick(c, 6.1f);
            sequence.Tick(c, 6.2f + TutorialSequence.ReadSeconds);
            sequence.Tick(c, 6.3f + TutorialSequence.ReadSeconds);

            Assert.AreEqual("target-order", Id(sequence));
            sequence.Tick(c, 6.4f + TutorialSequence.ReadSeconds);
            Assert.IsFalse(sequence.Holding);
        }

        // ---- B3, Weather the Hill -------------------------------------------------------------

        [Test]
        public void WeatherTheHill_TeachesEachHazard_AsItComes()
        {
            TutorialSequence sequence = Play(BootCampPlan.B3);
            TutorialCounters c = Counters(300);
            c.TowersStanding = 2;
            float t = 0f;

            sequence.Tick(c, t);
            Assert.AreEqual("class-knight", Id(sequence), "the Timber Major's mines go down before the first bug walks");
            Assert.IsTrue(sequence.Holding);
            _flags.Add("built:" + BootCampPlan.CarpenterAnt);
            sequence.Tick(c, t += 1f);
            Assert.IsNull(sequence.Current, "then nothing until the dust falls");

            c.WavesStarted = 1;
            _flags.Add("hazard:" + BootCampPlan.Dust);
            c.CardOpen = true;
            sequence.Tick(c, t += 1f);
            Assert.IsNull(sequence.Current, "the name card has the screen to itself");
            c.CardOpen = false;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("haz-dust", Id(sequence));
            Assert.IsFalse(sequence.Holding, "the card already paused once; the line does not pause again");
            sequence.Tick(c, t += 5f);

            c.WavesCleared = 1;
            sequence.Tick(c, t += 0.1f);
            Assert.AreEqual("forecast", Id(sequence));
            sequence.Tick(c, t += 5f);

            c.WavesStarted = 2;
            _flags.Add("hazard:" + BootCampPlan.Pesticide);
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("burrow", Id(sequence));
            Assert.IsTrue(sequence.Holding);
            c.Burrows = 1;
            c.TowersBurrowed = 2;
            sequence.Tick(c, t += 1f);
            Assert.IsNull(sequence.Current);

            _flags.Add("hazard-ended:" + BootCampPlan.Pesticide);
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("unburrow", Id(sequence));
            Assert.IsFalse(sequence.Holding);
            c.Unburrows = 1;
            c.TowersBurrowed = 0;
            sequence.Tick(c, t += 1f);

            c.WavesCleared = 2;
            c.WavesStarted = 3;
            _flags.Add("enemy:" + BootCampPlan.Wasp);
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("flyers", Id(sequence));
            Assert.IsTrue(sequence.Holding);
            _flags.Add("built:" + BootCampPlan.FlareStinger);
            sequence.Tick(c, t += 1f);

            c.WavesStarted = 4;
            _flags.Add("enemy:" + BootCampPlan.Silverfish);
            c.SilverfishAlive = 1;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("squash", Id(sequence), "the squash lesson waits for no place in the order");
            Assert.IsTrue(sequence.Holding);
            c.Squashes = 1;
            c.SilverfishAlive = 0;
            sequence.Tick(c, t += 1f);

            _flags.Add("hazard:" + BootCampPlan.Bird);
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("haz-bird", Id(sequence));
            sequence.Tick(c, t += 0.1f);
            Assert.IsFalse(sequence.Holding, "burrowing was done in this run already, so the bird's line only reads");
            sequence.Tick(c, t += TutorialSequence.ReadSeconds + 0.1f);
            Assert.IsTrue(sequence.Finished);
        }

        [Test]
        public void BurrowLesson_LetsGo_WithNoTowerToBurrow()
        {
            TutorialSequence sequence = Play(BootCampPlan.B3);
            TutorialCounters c = Counters(300);
            c.WavesStarted = 2;
            c.WavesCleared = 1;
            // The mines lesson opens B3 and holds the run until its tower stands (12-10): it is built here.
            _flags.Add("built:" + BootCampPlan.CarpenterAnt);
            _flags.Add("hazard:" + BootCampPlan.Pesticide);
            float t = 0f;
            for (int i = 0; i < 30 && Id(sequence) != "burrow"; i++)
            {
                sequence.Tick(c, t += 1f);
            }

            Assert.AreEqual("burrow", Id(sequence), "the lessons before it were dropped when wave 2 started");
            sequence.Tick(c, t += 0.1f);
            Assert.IsFalse(sequence.Holding);
            Assert.IsTrue(sequence.Reading);
        }

        [Test]
        public void ALessonWhoseMomentPassed_DoesNotBlockTheOnesBehindIt()
        {
            TutorialSequence sequence = Play(BootCampPlan.B3);
            TutorialCounters c = Counters(300);
            c.TowersStanding = 1;

            // The dust never came (the schedule changed, say) and wave 3 is under way.
            c.WavesStarted = 3;
            c.WavesCleared = 2;
            _flags.Add("built:" + BootCampPlan.CarpenterAnt);   // the mines lesson that opens B3 is done (12-10)
            _flags.Add("enemy:" + BootCampPlan.Wasp);
            float t = 0f;
            for (int i = 0; i < 20 && Id(sequence) != "flyers"; i++)
            {
                sequence.Tick(c, t += 1f);
            }

            Assert.AreEqual("flyers", Id(sequence));
        }

        // ---- B4, Royal Decree -----------------------------------------------------------------

        [Test]
        public void RoyalDecree_TeachesTheDrop_EachPowerUp_ThePuddlesAndTheBoss()
        {
            TutorialSequence sequence = Play(BootCampPlan.B4);
            TutorialCounters c = Counters(300);
            float t = 0f;

            sequence.Tick(c, t);
            Assert.IsNull(sequence.Current);

            c.WavesStarted = 1;
            c.PowerUpsDropped = 1;
            c.DropsOnMap = 1;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("powerup", Id(sequence));
            Assert.IsTrue(sequence.Holding);

            c.PowerUpsCollected = 1;
            c.DropsOnMap = 0;
            c.SlotFull = true;
            _flags.Add("held:SwarmFrenzy");
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("pu-frenzy", Id(sequence));
            Assert.IsTrue(sequence.Holding);
            c.PowerUpsUsed = 1;
            c.SlotFull = false;
            sequence.Tick(c, t += 1f);
            Assert.IsNull(sequence.Current);

            c.SlotFull = true;
            _flags.Add("held:RoyalGift");
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("pu-gift", Id(sequence));
            sequence.Tick(c, t += 0.1f);
            Assert.IsFalse(sequence.Holding, "a power-up was used in this run already, so the gift's line only reads");
            sequence.Tick(c, t += TutorialSequence.ReadSeconds + 0.1f);

            c.WavesCleared = 1;
            c.WavesStarted = 2;
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("class-artificer", Id(sequence), "the Gallery Wright opens here, before the Centipede");
            Assert.IsTrue(sequence.Holding);
            _flags.Add("built:" + BootCampPlan.SapAnt);
            sequence.Tick(c, t += 1f);

            _flags.Add("enemy:" + BootCampPlan.MantisSpawn);
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("mantis-spawn", Id(sequence));
            sequence.Tick(c, t += 4f);

            c.WavesStarted = 3;
            _flags.Add("enemy:" + BootCampPlan.Centipede);
            sequence.Tick(c, t += 1f);
            Assert.AreEqual("boss", Id(sequence));
            Assert.IsFalse(sequence.Holding);
            sequence.Tick(c, t += 5f);
            Assert.IsTrue(sequence.Finished);
        }

        [Test]
        public void GiftLesson_LetsGo_WhenEveryTowerIsAtTheTop()
        {
            TutorialSequence sequence = Play(BootCampPlan.B4);
            TutorialCounters c = Counters(300);
            c.SlotFull = true;
            c.AllTowersAtTop = true;
            _flags.Add("held:RoyalGift");
            sequence.Tick(c, 0f);
            Assert.AreEqual("pu-gift", Id(sequence));
            sequence.Tick(c, 0.1f);
            Assert.IsFalse(sequence.Holding, "a gift with nothing to upgrade must not freeze the level");
        }

        [Test]
        public void DropLesson_LetsGo_WhenTheDropIsGone()
        {
            TutorialSequence sequence = Play(BootCampPlan.B4);
            TutorialCounters c = Counters(300);
            c.PowerUpsDropped = 1;
            c.DropsOnMap = 1;
            sequence.Tick(c, 0f);
            Assert.IsTrue(sequence.Holding);

            c.DropsOnMap = 0;
            sequence.Tick(c, 1f);
            Assert.IsFalse(sequence.Holding);
            Assert.IsTrue(sequence.Reading);
        }
    }
}
