using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Each Boot Camp lesson won by a plain bot with only the teaser towers open in it (owner, 12-09): it buys a
    /// fixed list of towers, each where its range covers the most road, as Honeydew allows, upgrades with what is left, and sends the
    /// waves. It never burrows, squashes or uses a gift, so a real player has more than it does. Then the
    /// banking: a kingdom's roster in a classic level after 0, 2 and 4 lessons won.
    /// The save is the PlayMode fixture's temp folder.
    /// </summary>
    public class BootCampWinTests
    {
        private const int FrameCap = 1200;
        private const float BotTimeScale = 4f;
        private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private sealed class EverythingSeen : ILessonStore
        {
            public bool HasLesson(string key) => true;
            public bool HasCard(string key) => true;
            public void AddLesson(string key) { }
            public void AddCard(string key) { }
        }

        private ILessonStore _store;
        private readonly List<string> _errors = new List<string>();
        private bool _booted;
        private float _quietSince = -1f;

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            SaveStore.File.ResetToNew();
            _store = Lessons.Store;
            Lessons.Store = new EverythingSeen();
            _errors.Clear();
            _booted = false;
            Application.logMessageReceived += NoteLog;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= NoteLog;
            Lessons.Store = _store;
            Time.timeScale = 1f;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("BootCampWinTests_Clean");
            SaveStore.File.ResetToNew();
        }

        private void NoteLog(string text, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors.Add(text);
            }
        }

        private static readonly string[] B1Order = { BootCampPlan.Ant, BootCampPlan.Ant, BootCampPlan.FlareStinger, BootCampPlan.Ant, BootCampPlan.FlareStinger };

        private static readonly string[] B2Order =
        {
            BootCampPlan.CrazyAnt, BootCampPlan.Ant, BootCampPlan.FireAnt, BootCampPlan.Ant, BootCampPlan.FlareStinger, BootCampPlan.CrazyAnt, BootCampPlan.FireAnt,
        };

        private static readonly string[] B3Order =
        {
            BootCampPlan.CarpenterAnt, BootCampPlan.FlareStinger, BootCampPlan.Ant, BootCampPlan.Ant, BootCampPlan.FlareStinger, BootCampPlan.FireAnt, BootCampPlan.CrazyAnt,
        };

        private static readonly string[] B4Order =
        {
            BootCampPlan.Ant, BootCampPlan.Ant, BootCampPlan.SapAnt, BootCampPlan.FireAnt, BootCampPlan.FlareStinger, BootCampPlan.CrazyAnt, BootCampPlan.CarpenterAnt, BootCampPlan.FlareStinger,
        };

        [UnityTest]
        public IEnumerator FirstDig_IsWon_WithTheBivouacAndTheFlareStinger()
        {
            yield return Win(BootCampPlan.B1, B1Order);
        }

        [UnityTest]
        public IEnumerator KnowYourAnts_IsWon_WithItsFourTowers()
        {
            yield return Win(BootCampPlan.B2, B2Order);
        }

        [UnityTest]
        public IEnumerator WeatherTheHill_IsWon_WithItsFiveTowers()
        {
            yield return Win(BootCampPlan.B3, B3Order);
        }

        [UnityTest]
        public IEnumerator RoyalDecree_IsWon_WithAllSix()
        {
            yield return Win(BootCampPlan.B4, B4Order);
        }

        private IEnumerator Win(string levelId, string[] order)
        {
            List<string> open = BootCampPlan.OpenIn(levelId);
            foreach (string tower in order)
            {
                CollectionAssert.Contains(open, tower, "the bot buys only towers the lesson sells");
            }

            yield return OpenLevel(levelId);
            LevelRun run = LevelRun.Current;
            TowerPlacer placer = run.Placer;
            TutorialRunner runner = TutorialRunner.Current;

            Assert.AreEqual(BootCampPlan.Teaser.Count, placer.OfferList.Count, "the six teaser cards");
            var sold = new List<string>();
            foreach (TowerPlacer.Offer offer in placer.OfferList)
            {
                sold.Add(offer.Data.Id);
            }

            CollectionAssert.AreEqual(BootCampPlan.Teaser, sold, "the lesson sells the six teaser towers and no other, in card order");
            foreach (TowerPlacer.Offer offer in placer.OfferList)
            {
                Assert.AreEqual(!open.Contains(offer.Data.Id), runner.IsLocked(offer.Data, out _), offer.Data.Id + " locked");
            }

            Assert.IsTrue(KingdomTowerLook.TeaserOn);
            StringAssert.Contains(BootCampPlan.KingdomTowerLine, KingdomOffers.BootCampWinLine, "a first win banks a tower");

            int next = 0;
            int upgrades = 0;
            int startHoneydew = run.Wallet.Honeydew.Amount;
            int lastHoneydew = startHoneydew;
            int earned = 0;
            Action<int> note = amount =>
            {
                earned += Math.Max(0, amount - lastHoneydew);
                lastHoneydew = amount;
            };
            run.Wallet.Honeydew.Changed += note;
            float deadline = Time.realtimeSinceStartup + 420f;
            while (run.Outcome == RunOutcome.Playing && Time.realtimeSinceStartup < deadline)
            {
                if (Lessons.CardOpen)
                {
                    Lessons.CloseCard();
                }

                if (run.Clock.TimeScale > 0f)
                {
                    Time.timeScale = BotTimeScale;
                }

                int honeydew = run.Wallet.Honeydew.Amount;
                if (next < order.Length)
                {
                    TowerPlacer.Offer offer = Offer(placer, order[next]);
                    if (placer.CostNow(offer.Data) <= honeydew && TryBuild(run, offer))
                    {
                        next++;
                    }
                }
                else
                {
                    upgrades += TryUpgrade(run) ? 1 : 0;
                }

                if (QuietFor(run.CanSendNextWave, 0.3f))
                {
                    run.StartNextWave();
                }

                yield return null;
            }

            Time.timeScale = 1f;
            run.Wallet.Honeydew.Changed -= note;
            Debug.Log($"[BootCampWin] {levelId}: {run.Outcome}, built {next} of {order.Length}, {upgrades} upgrades, "
                      + $"towers standing {placer.Towers.Count}, Honeydew left {run.Wallet.Honeydew.Amount}, wave {run.Spawner.CurrentWaveNumber}/{run.Spawner.TotalWaves}, "
                      + $"queen {run.Queen.CurrentHealth:0}/{run.Queen.MaxHealth:0}, start {startHoneydew}, earned {earned}");
            Assert.AreEqual(RunOutcome.Won, run.Outcome, $"{levelId} was not won with the towers open in it (built {next}, upgrades {upgrades})");
            LevelRecord record = SaveStore.Data.FindLevel(levelId);
            Assert.IsTrue(record != null && record.completed, "the win is in the save, where the banking reads it");
            Assert.IsEmpty(_errors, "Errors were logged: " + string.Join(" | ", _errors));
        }

        // ---- Banking ---------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator AKingdomSellsTwoTowers_PlusOnePerLessonWon_AndLocksTheRest()
        {
            SaveStore.Data.chosenKingdom = "fire";
            if (!SaveStore.Data.unlockedKingdoms.Contains("fire"))
            {
                SaveStore.Data.unlockedKingdoms.Add("fire");
            }

            SaveStore.Save();
            int[] winsAt = { 0, 2, 4 };
            for (int round = 0; round < winsAt.Length; round++)
            {
                for (int i = 0; i < winsAt[round]; i++)
                {
                    SaveStore.Data.RecordWin(TowerBanking.Lessons[i], 1f);
                }

                SaveStore.Save();
                yield return OpenLevel("L01_Meadow", tutorial: false);
                TowerPlacer placer = LevelRun.Current.Placer;
                IReadOnlyList<TowerPlacer.Offer> offers = placer.OfferList;
                Assert.That(offers.Count, Is.GreaterThanOrEqualTo(4), "the leading kingdom's whole roster is on the bar");
                int open = TowerBanking.OpenCount(offers.Count, winsAt[round]);
                for (int i = 0; i < offers.Count; i++)
                {
                    bool locked = TowerGate.IsTowerLocked(offers[i].Data.Id, out string line);
                    Assert.AreEqual(i >= open, locked, $"{winsAt[round]} wins, roster tower {i + 1}");
                    if (locked)
                    {
                        int lesson = winsAt[round] + (i - open) + 1;
                        Assert.AreEqual($"Win Boot Camp lesson {lesson} to unlock", line);
                    }
                }

                if (open < offers.Count)
                {
                    // A locked tower cannot be taken in hand, by card or by number key.
                    placer.Select(offers[open].Data);
                    yield return null;
                    yield return null;
                    Assert.IsFalse(placer.Selected.HasValue, "a locked tower was put in hand");
                }

                Assert.IsTrue(TowerGate.NoLevelLocked, "a classic level gates no upgrade level");
                Assert.IsFalse(KingdomTowerLook.TeaserOn);
                Assert.AreEqual("", KingdomOffers.BootCampWinLine);
            }

            Assert.IsEmpty(_errors, "Errors were logged: " + string.Join(" | ", _errors));
        }

        // ---- The Army capstone -----------------------------------------------------------------

        [UnityTest]
        public IEnumerator MarchingOrders_MakesEveryFifthTowerFree()
        {
            yield return OpenLevel("L01_Meadow", tutorial: false);
            LevelRun run = LevelRun.Current;
            TowerPlacer placer = run.Placer;
            var perks = new GameObject("Perks").AddComponent<HoldTheHill.Features.SkillTree.RunPerks>();
            TowerPlacer.Offer offer = placer.OfferList[0];
            try
            {
                perks.Activate(new[] { HoldTheHill.Features.SkillTree.RunPerk.MarchingOrders }, placer, null);
                run.Wallet.Honeydew.Set(5000);
                for (int built = 1; built <= 11; built++)
                {
                    bool free = built % 5 == 0;
                    int before = run.Wallet.Honeydew.Amount;
                    Assert.AreEqual(free, placer.CostNow(offer.Data) == 0, $"tower {built}: free");
                    Assert.IsTrue(TryBuild(run, offer), $"tower {built} was not built");
                    Assert.AreEqual(free, run.Wallet.Honeydew.Amount == before, $"tower {built}: paid");
                    Assert.AreEqual(built, perks.TowersBuilt);
                }

                perks.Deactivate();
                Assert.IsFalse(placer.NextBuildFree);
                Assert.That(placer.CostNow(offer.Data), Is.GreaterThan(0));
            }
            finally
            {
                perks.Deactivate();
                UnityEngine.Object.Destroy(perks.gameObject);
            }
        }

        // ---- Helpers ---------------------------------------------------------------------------

        private IEnumerator OpenLevel(string levelId, bool tutorial = true)
        {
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
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline
                   && !(LevelRun.Current != null && LevelRun.Current != before
                        && (!tutorial || (TutorialRunner.Current != null && TutorialRunner.Current.Run == LevelRun.Current))))
            {
                yield return null;
            }

            Assert.IsTrue(LevelRun.Current != null && LevelRun.Current != before, levelId + " never started its run");
            Assert.AreEqual(levelId, SceneLoader.Current.OpenLevelId);
            yield return null;
            yield return null;
        }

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

        private static TowerPlacer.Offer Offer(TowerPlacer placer, string towerAssetName)
        {
            foreach (TowerPlacer.Offer offer in placer.OfferList)
            {
                if (offer.Data != null && offer.Data.name == towerAssetName)
                {
                    return offer;
                }
            }

            Assert.Fail($"The placer does not offer {towerAssetName}.");
            return default;
        }

        // Buys the offer on the free cell whose range covers the most road, paying like a click does.
        private static bool TryBuild(LevelRun run, TowerPlacer.Offer offer)
        {
            TowerPlacer placer = run.Placer;
            float range = Mathf.Max(1.5f, offer.Prefab.BaseRange);
            Vector2Int best = default;
            int bestCount = -1;
            foreach (Vector2Int cell in placer.BuildArea.allPositionsWithin)
            {
                if (!placer.IsFree(cell))
                {
                    continue;
                }

                int count = 0;
                foreach (Vector2Int road in placer.BuildArea.allPositionsWithin)
                {
                    if (!placer.IsFree(road) && !placer.Towers.ContainsKey(road)
                        && (placer.CellCenter(road) - placer.CellCenter(cell)).sqrMagnitude <= range * range)
                    {
                        count++;
                    }
                }

                if (count > bestCount)
                {
                    bestCount = count;
                    best = cell;
                }
            }

            int cost = placer.CostNow(offer.Data);
            if (bestCount < 0 || !run.Wallet.Honeydew.TrySpend(cost))
            {
                return false;
            }

            typeof(TowerPlacer).GetMethod("PlaceTower", Hidden).Invoke(placer, new object[] { offer, best, cost });
            placer.SelectTower(null);
            return true;
        }

        // Upgrades the lowest tower the wallet can pay for, through the run like the U key.
        private static bool TryUpgrade(LevelRun run)
        {
            TowerPlacer placer = run.Placer;
            Tower pick = null;
            foreach (KeyValuePair<Vector2Int, Tower> pair in placer.Towers)
            {
                Tower tower = pair.Value;
                if (tower != null && tower.Level < tower.MaxLevel && tower.NextUpgradeCost <= run.Wallet.Honeydew.Amount
                    && (pick == null || tower.Level < pick.Level))
                {
                    pick = tower;
                }
            }

            if (pick == null)
            {
                return false;
            }

            int before = pick.Level;
            placer.SelectTower(pick);
            run.UpgradeSelectedTower();
            placer.SelectTower(null);
            return pick.Level > before;
        }
    }
}
