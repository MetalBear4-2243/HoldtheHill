using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Boot Camp B1 and B2 played from start to win by script: the lessons must fire in order, hold the
    /// run only where they should, end when their action is done, and be remembered in the save.
    /// The player's real save and settings are set aside and put back. Waits go by real time, since a
    /// held run stops game time and batch frames are tiny.
    /// </summary>
    public class BootCampPlayTests
    {
        private const int FrameCap = 1200;
        private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private byte[] _savedSave;
        private byte[] _savedSaveBackup;
        private readonly List<string> _shown = new List<string>();
        private readonly List<string> _cards = new List<string>();
        private readonly List<string> _errors = new List<string>();
        private bool _booted;
        private int _cardFrames;
        private float _quietSince = -1f;

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            SaveFile save = SaveStore.File;
            _savedSave = File.Exists(save.Path) ? File.ReadAllBytes(save.Path) : null;
            _savedSaveBackup = File.Exists(save.BackupPath) ? File.ReadAllBytes(save.BackupPath) : null;
            save.ResetToNew();
            _shown.Clear();
            _cards.Clear();
            _errors.Clear();
            _booted = false;
            TutorialRunner.Changed += Note;
            Application.logMessageReceived += NoteLog;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            TutorialRunner.Changed -= Note;
            Application.logMessageReceived -= NoteLog;
            Time.timeScale = 1f;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("BootCampPlayTests_Clean");
            SaveFile save = SaveStore.File;
            PutBack(save.Path, _savedSave);
            PutBack(save.BackupPath, _savedSaveBackup);
            save.Load();
        }

        private static void PutBack(string path, byte[] bytes)
        {
            if (bytes != null)
            {
                File.WriteAllBytes(path, bytes);
            }
            else if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private void Note(TutorialRunner runner)
        {
            TutorialStep step = runner != null ? runner.CurrentStep : null;
            if (step != null && (_shown.Count == 0 || _shown[_shown.Count - 1] != step.Id))
            {
                _shown.Add(step.Id);
            }
        }

        private void NoteLog(string text, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors.Add(text);
            }
        }

        // ---- B1 -------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator FirstDig_PlaysFromStartToWin_WithItsLessonsInOrder()
        {
            yield return OpenLevel(BootCampPlan.B1);
            LevelRun run = LevelRun.Current;
            TutorialRunner runner = TutorialRunner.Current;
            TowerPlacer placer = run.Placer;

            // Rule changed 2026-12-09 (owner): six teaser towers, two per kingdom; First Dig sells the first two.
            Assert.AreEqual(6, Offers(placer).Count, "the shop bar has the six teaser towers");
            Assert.AreEqual(4, runner.Script.Locked.Count);
            Assert.IsFalse(runner.IsLocked(Offer(placer, BootCampPlan.FlareStinger).Data, out _));
            Assert.IsTrue(HoldTheHill.Features.Kingdoms.KingdomTowerLook.TeaserOn, "teaser towers wear their own kingdom's art in Boot Camp");
            Assert.IsTrue(runner.IsLocked(Offer(placer, BootCampPlan.CrazyAnt).Data, out string taughtIn));
            Assert.AreEqual("Know Your Ants", taughtIn);
            Assert.IsFalse(runner.IsLocked(Offer(placer, BootCampPlan.Ant).Data, out _));
            Assert.AreEqual(200, run.Wallet.Honeydew.Amount);

            yield return Until(() => Showing("place"), 5f, "the first lesson never showed");
            Assert.IsTrue(runner.Holding, "the first time, the first lesson holds the game");
            Assert.IsTrue(run.Clock.Held);

            // A locked tower cannot be taken in hand, by card or by number key.
            placer.Select(Offer(placer, BootCampPlan.CrazyAnt).Data);
            yield return null;
            yield return null;
            Assert.IsFalse(placer.Selected.HasValue, "a locked tower was put in hand");
            Assert.IsTrue(Showing("place"), "trying a locked tower is not the lesson's action");

            placer.Select(Offer(placer, BootCampPlan.Ant).Data);
            yield return Until(() => Showing("place-square"), 5f, "picking the Ant did not end the first lesson");
            Assert.IsTrue(run.Clock.Held);

            Tower first = Build(run, BootCampPlan.Ant, BootCampPlan.FirstBuildCell);
            placer.Select(-1);
            yield return Until(() => Showing("upgrade"), 5f, "building did not bring the upgrade lesson");
            Assert.IsTrue(runner.Holding);
            Assert.AreEqual(0, runner.Counters.WavesStarted, "upgrading is taught before the first wave");

            placer.SelectTower(first);
            run.UpgradeSelectedTower();
            yield return Until(() => Showing("second-ant"), 5f, "the upgrade did not end its lesson");
            Assert.AreEqual(2, first.Level);
            Assert.IsFalse(run.Clock.Held, "a suggestion does not hold the game");

            Build(run, BootCampPlan.Ant, BootCampPlan.FirstBuildCell + new Vector2(-2f, 0f), free: true);
            yield return Until(() => Showing("next-wave"), 5f, "the second Ant did not bring the send-wave lesson");
            Assert.IsTrue(run.Clock.Held);

            run.StartNextWave();
            yield return Until(() => runner.Counters.WavesStarted == 1 && !run.Clock.Held, 5f, "sending the wave did not let the game go");

            bool sold = false;
            bool sped = false;
            yield return Until(() =>
            {
                KillEverything();
                CloseCards();
                TutorialStep step = runner.CurrentStep;
                if (step != null && step.Id == "sell" && !sold)
                {
                    sold = true;
                    placer.SelectTower(runner.NewestTower);
                    run.SellSelectedTower();
                }
                else if (step != null && step.Id == "speed" && !sped)
                {
                    sped = true;
                    run.ToggleSpeed();
                }
                else if (QuietFor(step == null && run.CanSendNextWave, 0.5f))
                {
                    run.StartNextWave();
                }

                return run.Outcome != RunOutcome.Playing;
            }, 150f, "First Dig never ended");

            Assert.AreEqual(RunOutcome.Won, run.Outcome);
            Assert.IsFalse(run.Clock.Held, "nothing is held once the run is over");

            var expected = new List<string>
            {
                "place", "place-square", "upgrade", "second-ant", "next-wave", "honeydew", "queen-bar", "wave-pay",
                "tracker", "scarabs", "sell", "speed",
            };
            CollectionAssert.AreEqual(expected, _shown.GetRange(0, Mathf.Min(expected.Count, _shown.Count)),
                "lessons shown: " + string.Join(", ", _shown));
            CollectionAssert.Contains(_cards, "Scarab", "the Scarab's name card never opened");
            CollectionAssert.DoesNotContain(_cards, "Basic Beetle");

            foreach (string lesson in expected)
            {
                CollectionAssert.Contains(SaveStore.Data.seenLessons, lesson, "a finished lesson is kept in the save");
            }

            CollectionAssert.Contains(SaveStore.Data.seenCards, "enemy-scarab");

            // The second time through, the same lessons read for a few seconds and hold nothing.
            _shown.Clear();
            yield return OpenLevel(BootCampPlan.B1);
            run = LevelRun.Current;
            runner = TutorialRunner.Current;
            yield return Until(() => Showing("place"), 5f, "the first lesson never showed on the replay");
            yield return null;
            Assert.IsFalse(runner.Holding, "a lesson seen before held the game");
            Assert.IsFalse(run.Clock.Held);
            Assert.Greater(runner.ReadLeft, 0f, "a seen lesson counts down on its ring");
            float started = Time.realtimeSinceStartup;
            yield return Until(() => !Showing("place"), 8f, "a seen lesson never left");
            Assert.That(Time.realtimeSinceStartup - started, Is.InRange(3f, 5.5f), "a seen lesson stays about 4 s");

            Assert.IsEmpty(_errors, "Errors were logged: " + string.Join(" | ", _errors));
        }

        // ---- B2 -------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator KnowYourAnts_PlaysFromStartToWin_WithItsLessonsInOrder()
        {
            yield return OpenLevel(BootCampPlan.B2);
            LevelRun run = LevelRun.Current;
            TutorialRunner runner = TutorialRunner.Current;
            TowerPlacer placer = run.Placer;

            Assert.AreEqual(6, Offers(placer).Count);
            Assert.AreEqual(300, run.Wallet.Honeydew.Amount);
            Assert.AreEqual(4, run.Spawner.TotalWaves);
            Assert.IsTrue(runner.IsLocked(Offer(placer, BootCampPlan.SapAnt).Data, out string taughtIn));
            Assert.AreEqual("Royal Decree", taughtIn);
            Assert.IsTrue(runner.IsLocked(Offer(placer, BootCampPlan.CarpenterAnt).Data, out taughtIn));
            Assert.AreEqual("Weather the Hill", taughtIn);
            Assert.IsFalse(runner.IsLocked(Offer(placer, BootCampPlan.FireAnt).Data, out _));
            Assert.IsFalse(runner.IsLocked(Offer(placer, BootCampPlan.CrazyAnt).Data, out _));

            yield return Until(() => Showing("roles"), 5f, "the roles line never showed");
            Assert.IsFalse(run.Clock.Held);
            yield return Until(() => Showing("class-assassin"), 8f, "the Crazy Ant lesson never showed");
            Assert.IsTrue(run.Clock.Held, "the first time, the Crazy Ant lesson holds the game");

            Build(run, BootCampPlan.Ant, BootCampPlan.FirstBuildCell + new Vector2(-2f, 0f));
            yield return null;
            yield return null;
            Assert.IsTrue(Showing("class-assassin"), "another tower does not end the Crazy Ant lesson");

            Build(run, BootCampPlan.CrazyAnt, BootCampPlan.FirstBuildCell);
            yield return Until(() => !Showing("class-assassin") && !run.Clock.Held, 5f, "the Crazy Ant did not end its lesson");

            var built = new HashSet<string>();
            bool ordered = false;
            yield return Until(() =>
            {
                KillEverything();
                CloseCards();
                TutorialStep step = runner.CurrentStep;
                string id = step != null ? step.Id : null;
                if (id == "class-alchemist" && built.Add(id))
                {
                    Assert.IsTrue(run.Clock.Held, "the Fire Ant lesson holds the first time");
                    Build(run, BootCampPlan.FireAnt, BootCampPlan.FirstBuildCell + new Vector2(2f, 0f), free: true);
                }
                else if (id == "target-order" && !ordered)
                {
                    ordered = true;
                    Assert.IsNotNull(runner.AimingTower, "no tower that aims");
                    runner.AimingTower.Priority = TargetingPriority.Last;
                }
                else if (QuietFor(id == null && run.CanSendNextWave, 0.5f))
                {
                    run.StartNextWave();
                }

                return run.Outcome != RunOutcome.Playing;
            }, 200f, "Know Your Ants never ended");

            Assert.AreEqual(RunOutcome.Won, run.Outcome);
            CollectionAssert.AreEqual(
                new[] { "roles", "class-assassin", "class-alchemist", "target-order" },
                _shown, "lessons shown: " + string.Join(", ", _shown));
            CollectionAssert.Contains(_cards, "Rhino Beetle");
            CollectionAssert.Contains(_cards, "Rolly Polly");
            foreach (string lesson in new[] { "roles", "class-assassin", "class-alchemist", "target-order" })
            {
                CollectionAssert.Contains(SaveStore.Data.seenLessons, lesson);
            }

            Assert.IsEmpty(_errors, "Errors were logged: " + string.Join(" | ", _errors));
        }

        // ---- Helpers --------------------------------------------------------------------------

        private IEnumerator OpenLevel(string levelId)
        {
            // Always from a clean boot: Bootstrap also loads itself beside the test's own scene, and a level
            // asked for while that first boot is still running takes the test's scene (and the test) away.
            if (!_booted)
            {
                _booted = true;
                yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
                yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
                yield return NestSceneTestKit.WaitForIdle(FrameCap);
            }

            LevelRun before = LevelRun.Current;
            SceneLoader.Current.LoadLevel(levelId);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return Until(() => LevelRun.Current != null && LevelRun.Current != before && TutorialRunner.Current != null
                                     && TutorialRunner.Current.Run == LevelRun.Current,
                20f, levelId + " never started its run and tutorial");
            Assert.AreEqual(levelId, SceneLoader.Current.OpenLevelId);
        }

        private static bool Showing(string id)
        {
            TutorialRunner runner = TutorialRunner.Current;
            return runner != null && runner.CurrentStep != null && runner.CurrentStep.Id == id;
        }

        // Real time: a held run stops game time, and a batch frame is far shorter than a played one.
        private static IEnumerator Until(Func<bool> done, float seconds, string what)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            TutorialRunner runner = TutorialRunner.Current;
            string step = runner != null && runner.CurrentStep != null ? runner.CurrentStep.Id : "none";
            Assert.IsTrue(done(), $"{what} (waited {seconds} s; lesson on screen: {step}).");
        }

        // A card is left open for a few frames (so the run has been held under it), then closed the way a click does.
        private void CloseCards()
        {
            if (!Lessons.CardOpen)
            {
                _cardFrames = 0;
                return;
            }

            if (++_cardFrames < 3)
            {
                return;
            }

            _cards.Add(Lessons.CurrentCard.Text.Title);
            Assert.IsTrue(LevelRun.Current.Clock.Held, "a name card holds the run while it is open");
            Lessons.CloseCard();
            _cardFrames = 0;
        }

        // True once the condition has held for a while without a break: the wave is sent between lessons, not across one.
        private bool QuietFor(bool condition, float seconds)
        {
            if (!condition)
            {
                _quietSince = -1f;
                return false;
            }

            if (_quietSince < 0f)
            {
                _quietSince = Time.realtimeSinceStartup;
            }

            if (Time.realtimeSinceStartup - _quietSince < seconds)
            {
                return false;
            }

            _quietSince = -1f;
            return true;
        }

        // The towers are not what is tested here: every enemy on the road dies at once.
        private static void KillEverything()
        {
            IReadOnlyList<BasicEnemy> all = EnemyRegistry.All;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (all[i] != null)
                {
                    all[i].TakeDamage(1000000.0);
                }
            }
        }

        private static List<TowerPlacer.Offer> Offers(TowerPlacer placer)
        {
            FieldInfo field = typeof(TowerPlacer).GetField("_offers", Hidden);
            var list = new List<TowerPlacer.Offer>();
            foreach (TowerPlacer.Offer offer in (IEnumerable<TowerPlacer.Offer>)field.GetValue(placer))
            {
                list.Add(offer);
            }

            return list;
        }

        private static TowerPlacer.Offer Offer(TowerPlacer placer, string towerAssetName)
        {
            foreach (TowerPlacer.Offer offer in Offers(placer))
            {
                if (offer.Data != null && offer.Data.name == towerAssetName)
                {
                    return offer;
                }
            }

            Assert.Fail($"The placer does not offer {towerAssetName}.");
            return default;
        }

        // Builds through the placer's own placing step (the click is not what is tested), paying like a click does.
        private static Tower Build(LevelRun run, string towerAssetName, Vector2 world, bool free = false)
        {
            TowerPlacer placer = run.Placer;
            TowerPlacer.Offer offer = Offer(placer, towerAssetName);
            int cost = placer.CostNow(offer.Data);
            if (free)
            {
                run.Wallet.Honeydew.Earn(cost);
            }

            Assert.IsTrue(run.Wallet.Honeydew.TrySpend(cost), $"not enough Honeydew for {towerAssetName} ({cost})");
            var cell = (Vector2Int)typeof(TowerPlacer).GetMethod("WorldToCell", Hidden).Invoke(placer, new object[] { (Vector3)world });
            Assert.IsFalse(placer.Towers.ContainsKey(cell), $"cell {cell} already has a tower");
            typeof(TowerPlacer).GetMethod("PlaceTower", Hidden).Invoke(placer, new object[] { offer, cell, cost });
            return placer.Towers[cell];
        }
    }
}
