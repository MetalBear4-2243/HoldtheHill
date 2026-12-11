using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.Siege;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The siege played by script in the real battle scene, from its start to a win and to a loss,
    /// and the balance runs (three ways of playing against a near and a far hill; run by name, they
    /// print their numbers to the log). Waits go by game time, so a faster clock shortens them.
    /// Lessons are marked as seen, so no card holds the clock. The player's save is set aside.
    /// </summary>
    public class SiegePlayTests
    {
        private const int FrameCap = 1200;

        private sealed class EverythingSeen : ILessonStore
        {
            public bool HasLesson(string key) => true;
            public bool HasCard(string key) => true;
            public void AddLesson(string key) { }
            public void AddCard(string key) { }
        }

        private byte[] _savedSave;
        private byte[] _savedSaveBackup;
        private readonly List<string> _errors = new List<string>();

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            SaveFile save = SaveStore.File;
            _savedSave = File.Exists(save.Path) ? File.ReadAllBytes(save.Path) : null;
            _savedSaveBackup = File.Exists(save.BackupPath) ? File.ReadAllBytes(save.BackupPath) : null;
            save.ResetToNew();
            save.Save();

            Lessons.Store = new EverythingSeen();
            MapBattle.Clear();
            _errors.Clear();
            Application.logMessageReceived += NoteLog;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= NoteLog;
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            SiegeDirector.Forced = null;
            MapBattle.Clear();
            BattlefieldChoice.Clear();
            Lessons.Store = null;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("SiegePlayTests_Clean");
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

        private void NoteLog(string text, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors.Add(text);
            }
        }

        // ---- The rival's own towers -----------------------------------------------------------

        [UnityTest]
        public IEnumerator Siege_TheRivalDefends_WithItsOwnRoster_AntiAirFirst([Values("fire", "carpenter", "army")] string rival)
        {
            // The player leads another kingdom: the defence is still the besieged kingdom's.
            KingdomRosterPlayTests.Lead(rival == "army" ? "fire" : "army");
            yield return LoadSiege(new SiegeDirector.Request { KingdomId = rival, Step = 3, Seed = 11 });
            SiegeDirector siege = SiegeDirector.Active;
            KingdomData kingdom = KingdomRosterPlayTests.Kingdoms().Find(rival);

            Assert.GreaterOrEqual(siege.Defenders.Count, 4);
            var seen = new HashSet<TowerData>();
            foreach (Tower defender in siege.Defenders)
            {
                Assert.IsTrue(kingdom.TryFindRow(defender.ShopData, out _), $"{defender.ShopData.name} is not one of {rival}'s towers");
                seen.Add(defender.ShopData);
            }

            Assert.AreSame(kingdom.TowerRoster[1].Data, siege.Defenders[0].ShopData, "the defence opens with the roster's anti-air tower");
            Assert.AreSame(kingdom.TowerRoster[0].Data, siege.Defenders[1].ShopData, "then its starter");
            Assert.AreEqual(Mathf.Min(kingdom.TowerRoster.Count, siege.Defenders.Count), seen.Count, "every tower of the roster stands on the field");
        }

        // ---- Start to win ----------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Siege_FromItsStart_ToABrokenHill()
        {
            yield return LoadSiege(new SiegeDirector.Request { KingdomId = "carpenter", Step = 1, Seed = 11 });
            LevelRun run = LevelRun.Current;
            SiegeDirector siege = SiegeDirector.Active;
            var tuning = siege.Tuning;

            // The roles are reversed, and the frame says so.
            Assert.IsTrue(run.IsSiege);
            Assert.AreEqual(tuning.HillHealth(1, false), run.Queen.MaxHealth, 0.001, "the Queen object is the enemy hill");
            Assert.AreEqual(tuning.Brood, siege.BroodLeft);
            Assert.IsNotEmpty(siege.Defenders, "the hill has defenders");
            Assert.AreEqual(siege.Defenders.Count, TowerRegistry.All.Count, "every tower on the field is a defender");
            // Counted in towers and levels, not at shop prices (SG): the real shop data cannot add one.
            Assert.AreEqual(tuning.Defenders(1), siege.Defenders.Count, "the step's defender count");
            int startLevels = 0;
            foreach (Tower defender in siege.Defenders)
            {
                startLevels += defender.Level - 1;
            }

            Assert.AreEqual(tuning.StartLevels(1), startLevels, "the step's start levels");
            Assert.AreEqual("carpenter", KingdomTowerLook.DefenderOverrideId, "the defenders wear the besieged kingdom's art");
            Assert.IsFalse(run.Spawner.enabled, "no waves come in a siege");
            Assert.AreEqual(0, run.Spawner.TotalWaves);
            Assert.IsFalse(run.CanSendNextWave, "nothing to charge with yet");
            Assert.AreEqual(SiegeThreadView.ThreadState.Intact, siege.Thread.State);
            // Owner (12-08): every besieged hill carries the rival flag and is drawn darker.
            Assert.IsNotNull(siege.RivalFlag, "the besieged hill carries the rival flag");
            Assert.IsTrue(siege.RivalFlag.gameObject.activeInHierarchy);
            Assert.Less(siege.RivalFlag.transform.parent.GetComponent<SpriteRenderer>().color.r, 0.7f, "the besieged hill is drawn darker");

            SiegeHud hud = UnityEngine.Object.FindAnyObjectByType<SiegeHud>();
            Assert.IsNotNull(hud, "the UI scene has the siege HUD");
            Assert.IsTrue(hud.Showing);
            Assert.AreEqual(SiegeStrings.Banner, hud.BannerLine);
            TowerShopManager shop = UnityEngine.Object.FindAnyObjectByType<TowerShopManager>(FindObjectsInactive.Include);
            Assert.IsNotNull(shop);
            Assert.IsFalse(shop.gameObject.activeInHierarchy, "the tower shop is put away");
            NextWaveButton next = UnityEngine.Object.FindAnyObjectByType<NextWaveButton>(FindObjectsInactive.Include);
            Assert.IsFalse(next.gameObject.activeInHierarchy, "Charge takes Next Wave's place");
            StringAssert.Contains(SiegeStrings.Objective, RailFeed.Objective);

            // Mustering pays and takes brood; taking a card back refunds it.
            run.Wallet.Honeydew.Set(150);
            Assert.AreEqual(SiegeMuster.Verdict.Ready, siege.TryMuster(0));
            Assert.AreEqual(130, run.Wallet.Honeydew.Amount);
            Assert.AreEqual(tuning.Brood - 1, siege.BroodLeft);
            Assert.IsTrue(run.CanSendNextWave);
            Assert.IsTrue(siege.Unmuster(0));
            Assert.AreEqual(150, run.Wallet.Honeydew.Amount);
            Assert.AreEqual(tuning.Brood, siege.BroodLeft);

            // Building is off: the player's towers have no part in this.
            Assert.IsFalse(run.Placer.AcceptsInput);

            // The Honeydew drips in once the hill has woken.
            int before = run.Wallet.Honeydew.Amount;
            Time.timeScale = 4f;
            yield return WaitGameSeconds(tuning.WakeSeconds + 2f);
            Assert.Greater(run.Wallet.Honeydew.Amount, before, "Honeydew drips in");
            // Play-test round 3: the clock waits for the first charge (or the grace), so reading the cards costs no time.
            Assert.IsFalse(siege.ClockRuns, "the clock waits for the first charge");
            Assert.AreEqual(tuning.TimerSeconds, siege.SecondsLeft, 1e-3f, "no time has run");

            // A rich swarm: this test is about the flow, the balance runs are about the numbers.
            run.Wallet.Honeydew.Set(4000);
            var bot = new SiegeBot(SiegeBot.Strategy.TanksThenDamage);
            double hillBefore = run.Queen.CurrentHealth;
            bool sawAnts = false;
            float deadline = Time.time + tuning.TimerSeconds;
            float realDeadline = Time.realtimeSinceStartup + 120f;
            while (run.Outcome == RunOutcome.Playing && Time.time < deadline && Time.realtimeSinceStartup < realDeadline)
            {
                bot.Tick(run, siege);
                sawAnts |= siege.LivingAnts > 0;
                yield return null;
            }

            Assert.IsTrue(siege.ClockRuns, "the first charge started the clock");
            Assert.Less(siege.SecondsLeft, tuning.TimerSeconds, "the clock runs");

            Assert.IsTrue(sawAnts, "ants walked the road");
            Assert.Greater(bot.Charges, 0);
            Assert.AreEqual(RunOutcome.Won, run.Outcome, $"hill {run.Queen.CurrentHealth}/{run.Queen.MaxHealth}, {siege.SecondsLeft:0} s left, brood {siege.BroodLeft}");
            Assert.Less(run.Queen.CurrentHealth, hillBefore);
            Assert.IsTrue(run.Queen.IsGameOver, "the hill fell");
            Assert.AreNotEqual(SiegeThreadView.ThreadState.Intact, siege.Thread.State, "the thread is cut");
            Assert.AreEqual(SiegeStrings.WonTitle, hud.BannerLine);
            yield return null;
            ResultPanel result = UnityEngine.Object.FindAnyObjectByType<ResultPanel>();
            Assert.IsNotNull(result);

            // The snap plays under the result panel, on unscaled time, and ends on the loose stub.
            float snapDeadline = Time.realtimeSinceStartup + 5f;
            while (siege.Thread.State != SiegeThreadView.ThreadState.Cut && Time.realtimeSinceStartup < snapDeadline)
            {
                yield return null;
            }

            Assert.AreEqual(SiegeThreadView.ThreadState.Cut, siege.Thread.State);
            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        // ---- Start to loss ---------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Siege_WithTheBroodSpent_IsLost_AndLeavesTheFrameAsItWas()
        {
            // Two ants in the whole brood: they cannot break the hill.
            yield return LoadSiege(new SiegeDirector.Request { KingdomId = "fire", Step = 1, Seed = 3, BroodBonus = 2 - new SiegeTuning().Brood });
            LevelRun run = LevelRun.Current;
            SiegeDirector siege = SiegeDirector.Active;
            Assert.AreEqual(2, siege.BroodLeft);

            run.Wallet.Honeydew.Set(150);
            Assert.AreEqual(SiegeMuster.Verdict.Ready, siege.TryMuster(0));
            Assert.AreEqual(SiegeMuster.Verdict.Ready, siege.TryMuster(0));
            Assert.AreEqual(SiegeMuster.Verdict.NoBrood, siege.TryMuster(0), "the brood is spent");
            Assert.AreEqual(RunOutcome.Playing, run.Outcome, "the muster still holds two ants");
            run.StartNextWave();
            Assert.AreEqual(0, siege.Mustered);

            Time.timeScale = 4f;
            float deadline = Time.time + 90f;
            float realDeadline = Time.realtimeSinceStartup + 90f;
            while (run.Outcome == RunOutcome.Playing && Time.time < deadline && Time.realtimeSinceStartup < realDeadline)
            {
                yield return null;
            }

            Assert.AreEqual(RunOutcome.Lost, run.Outcome, "no brood, no ants, nothing mustered");
            Assert.IsFalse(run.Queen.IsGameOver, "the hill stands");
            Assert.Greater(siege.SecondsLeft, 0f, "it was the brood, not the clock");
            SiegeHud hud = UnityEngine.Object.FindAnyObjectByType<SiegeHud>();
            Assert.AreEqual(SiegeStrings.LostTitle, hud.BannerLine);
            Assert.AreEqual(SiegeThreadView.ThreadState.Intact, siege.Thread.State, "two workers do not fray the thread");

            // Leaving for a defence fight puts the frame back: shop on, siege pieces off, no override.
            Time.timeScale = 1f;
            SceneLoader.Current.LoadLevel("L01_Meadow");
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null && LevelRun.Current != run, FrameCap, "Meadow never started");
            yield return null;
            Assert.IsFalse(LevelRun.Current.IsSiege);
            Assert.IsFalse(hud.Showing);
            Assert.AreEqual(string.Empty, hud.BannerLine);
            TowerShopManager shop = UnityEngine.Object.FindAnyObjectByType<TowerShopManager>(FindObjectsInactive.Include);
            Assert.IsTrue(shop.gameObject.activeInHierarchy, "the tower shop is back");
            NextWaveButton next = UnityEngine.Object.FindAnyObjectByType<NextWaveButton>(FindObjectsInactive.Include);
            Assert.IsTrue(next.gameObject.activeInHierarchy, "Next Wave is back");
            Assert.AreEqual(string.Empty, KingdomTowerLook.DefenderOverrideId);
            Assert.IsNull(SiegeDirector.Active);
            Assert.IsTrue(LevelRun.Current.Placer.AcceptsInput, "building is on again");
            // The siege's weaker defenders (DefenderDamageFactor) do not follow the player into a defence fight.
            float towerDamage = Stats.Get(StatId.TowerDamage, 100f);
            Stats.Remove(SiegeDirector.StatSource);
            Assert.AreEqual(Stats.Get(StatId.TowerDamage, 100f), towerDamage, 1e-4f, "the siege's damage factor is gone");

            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        [UnityTest]
        public IEnumerator Siege_WhenTheClockRunsOut_IsLost()
        {
            yield return LoadSiege(new SiegeDirector.Request { KingdomId = "fire", Step = 1, Seed = 3 });
            LevelRun run = LevelRun.Current;
            SiegeDirector siege = SiegeDirector.Active;

            // Nothing is sent. Twenty times the clock: three minutes in about ten seconds.
            Time.timeScale = 20f;
            float deadline = Time.time + siege.Tuning.TimerSeconds + siege.Tuning.WakeSeconds + siege.Tuning.FirstChargeGraceSeconds + 10f;
            float realDeadline = Time.realtimeSinceStartup + 60f;
            while (run.Outcome == RunOutcome.Playing && Time.time < deadline && Time.realtimeSinceStartup < realDeadline)
            {
                yield return null;
            }

            Assert.AreEqual(RunOutcome.Lost, run.Outcome);
            Assert.LessOrEqual(siege.SecondsLeft, 0f);
            Assert.IsTrue(siege.ClockRuns, "with no charge the clock starts when the grace runs out");
            Assert.IsTrue(siege.LostToTime);
            Assert.AreEqual(siege.Tuning.Brood, siege.BroodLeft, "no ant was sent");
            int upgraded = 0;
            foreach (Tower tower in siege.Defenders)
            {
                upgraded += tower.Level - 1;
            }

            Assert.Greater(upgraded, 1, "the defenders dug in while the clock ran");
            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        // ---- Balance runs (run by name; they print "[SiegeBalance] ..." lines) -------------------

        // The 6 x 4 board (KC, 12-08; three kingdoms since 12-09): the kingdom tiles are 1 to 5 steps from a start,
        // so near is step 1 (Carpenter beside the Garden start) and far is step 5 (Fire from the Swamp start).
        // The far run keeps Army's defenders, as tested on 12-08; the middle run (step 3) moved from Sugar to Army.
        // It was step 1 (Leafcutter) and step 8 (Army) on the 8 x 6 board. Tables: reports\KC-five-kingdoms.md.
        [UnityTest, Explicit("Balance runs: slow, and they assert nothing. Run by name and read the log.")]
        public IEnumerator Balance_ThreeStrategies_NearAndFar(
            [Values(1, 5)] int step,
            [Values(SiegeBot.Strategy.SpamCheapest, SiegeBot.Strategy.Balanced, SiegeBot.Strategy.TanksThenDamage)] SiegeBot.Strategy strategy,
            [Values(11, 29)] int seed)
        {
            yield return Balance(new SiegeDirector.Request { KingdomId = step == 1 ? "carpenter" : "army", Step = step, Seed = seed }, strategy);
        }

        /// <summary>The middle of the board: a kingdom tile three steps out, where the fourth tower first stands.</summary>
        [UnityTest, Explicit("Balance runs: slow, and they assert nothing. Run by name and read the log.")]
        public IEnumerator Balance_ThreeStrategies_Middle(
            [Values(SiegeBot.Strategy.SpamCheapest, SiegeBot.Strategy.Balanced, SiegeBot.Strategy.TanksThenDamage)] SiegeBot.Strategy strategy,
            [Values(11, 29)] int seed)
        {
            yield return Balance(new SiegeDirector.Request { KingdomId = "army", Step = 3, Seed = seed }, strategy);
        }

        /// <summary>
        /// The campaign's last fight: the Moon Hill, planned at the Moon's floor step (FightTuning.MoonMinStep,
        /// 6) with all 3 threads cut, the only way in since the three-kingdom board (12-09): the hill and the
        /// Queen at full strength. Target: Balanced wins about half the seeds, narrowly. The 4 and 5 thread
        /// runs of the five-kingdom board went with their threads (tables: reports\KC-five-kingdoms.md).
        /// </summary>
        [UnityTest, Explicit("Balance runs: slow, and they assert nothing. Run by name and read the log.")]
        public IEnumerator Balance_MoonHill_ThreeStrategies(
            [Values(3)] int threads,
            [Values(SiegeBot.Strategy.SpamCheapest, SiegeBot.Strategy.Balanced, SiegeBot.Strategy.TanksThenDamage)] SiegeBot.Strategy strategy,
            [Values(11, 29, 47, 83)] int seed)
        {
            var campaign = new FightTuning();
            Debug.Log($"[SiegeBalance] moon threads={threads}");
            yield return Balance(new SiegeDirector.Request
            {
                KingdomId = "moon", Moon = true, Step = campaign.MoonStep(0), Seed = seed, HillStrength = 1f,
            }, strategy);
        }

        private static IEnumerator Balance(SiegeDirector.Request request, SiegeBot.Strategy strategy)
        {
            int step = request.Step;
            int seed = request.Seed;
            yield return LoadSiege(request);
            LevelRun run = LevelRun.Current;
            SiegeDirector siege = SiegeDirector.Active;
            run.Wallet.Honeydew.Set(150);

            int towers = siege.Defenders.Count;
            int levels = 0;
            foreach (Tower tower in siege.Defenders)
            {
                levels += tower.Level - 1;
            }

            // Fixed steps of a thirtieth of a second, as fast as the machine draws them.
            Time.captureDeltaTime = 1f / 30f;
            var bot = new SiegeBot(strategy);
            float realDeadline = Time.realtimeSinceStartup + 400f;
            while (run.Outcome == RunOutcome.Playing && Time.realtimeSinceStartup < realDeadline)
            {
                bot.Tick(run, siege);
                yield return null;
            }

            Time.captureDeltaTime = 0f;
            Debug.Log($"[SiegeBalance] step={step} seed={seed} strategy={strategy} outcome={run.Outcome} " +
                      $"secondsLeft={Mathf.Max(0f, siege.SecondsLeft):0} hill={run.Queen.CurrentHealth:0}/{run.Queen.MaxHealth:0} " +
                      $"broodLeft={siege.BroodLeft} antsSent={siege.Muster.AntsSent} charges={bot.Charges} " +
                      $"towers={towers} startUpgrades={levels}" + (request.Moon ? $" moon=True hillStrength={(request.HillStrength > 0f ? request.HillStrength : 1f):0.00}" : string.Empty));
        }

        // ---- The camp's gate (play-test round 2) ------------------------------------------------

        // In a siege the player's camp stands at the road's START. Hills are drawn with the gate on their left,
        // for the road's end, so the camp is mirrored: its gate faces the road in every look and on every field.
        [UnityTest]
        public IEnumerator Siege_TheCampsGate_FacesTheRoad([Values("", "fire", "carpenter", "army")] string own)
        {
            var art = UnityEditor.AssetDatabase.LoadAssetAtPath<HillArt>("Assets/_Game/Features/Levels/Data/HillArt.asset");
            var fields = UnityEditor.AssetDatabase.LoadAssetAtPath<BattlefieldSet>("Assets/_Game/Features/Levels/Data/BattlefieldSet.asset");
            Assert.IsNotNull(art);
            Assert.IsNotNull(fields);
            // Every field for one look; the other looks on two fields each (the look changes the picture, not the side).
            int count = own == "fire" ? fields.Fields.Count : 2;
            for (int i = 0; i < count; i++)
            {
                BattlefieldData field = fields.Fields[(i * 3) % fields.Fields.Count];
                if (!string.IsNullOrEmpty(own))
                {
                    KingdomRosterPlayTests.Lead(own);
                }

                BattlefieldChoice.Set(field);
                yield return LoadSiege(new SiegeDirector.Request { KingdomId = own == "carpenter" ? "army" : "carpenter", Step = 1, Seed = 11 });
                SiegeDirector siege = SiegeDirector.Active;
                string what = $"{field.Id}, {(own == "" ? "plain" : own)} look";
                SpriteRenderer camp = siege.Camp;
                Assert.IsNotNull(camp, what);
                Assert.AreSame(art.For(own).Idle[0], camp.sprite, what + ": the camp is the player's own hill");

                Vector2 at = camp.transform.position;
                Assert.AreEqual(field.Spawn.x, at.x, 0.01f, what + ": the camp is on the road's first point");
                Assert.AreEqual(field.Spawn.y, at.y, 0.01f, what + ": the camp is on the road's first point");
                Vector2 road = field.Waypoints[1] - field.Spawn;
                Assert.AreEqual(HillArt.GateNeedsMirror(road), camp.flipX, what + ": the camp's gate is on the road's side");
                Assert.IsTrue(camp.flipX, what + ": the road leaves the camp to the right, so the camp is mirrored");
                Assert.AreEqual(camp.sprite.rect.width / 2f, camp.sprite.pivot.x, 0.01f, what + ": mirrored about its middle, so the gate stays on the road line");

                // The besieged hill at the road's end keeps its drawn side: the road reaches it from the left.
                SpriteRenderer hill = siege.RivalFlag.transform.parent.GetComponent<SpriteRenderer>();
                Assert.IsFalse(hill.flipX, what + ": the besieged hill is not mirrored");
                BattlefieldChoice.Clear();
            }

            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        // ---- Helpers --------------------------------------------------------------------------

        private static IEnumerator LoadSiege(SiegeDirector.Request request)
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            SiegeDirector.Forced = request;
            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null && SiegeDirector.Active != null, FrameCap, "The siege never started");
            yield return null;
        }

        private static IEnumerator WaitGameSeconds(float seconds)
        {
            float until = Time.time + seconds;
            float realDeadline = Time.realtimeSinceStartup + seconds + 30f;
            while (Time.time < until && Time.realtimeSinceStartup < realDeadline)
            {
                yield return null;
            }
        }
    }
}
