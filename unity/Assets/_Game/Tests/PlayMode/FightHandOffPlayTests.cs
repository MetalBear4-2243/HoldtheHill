#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Siege;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// A campaign fight is one <see cref="FightRequest"/> that rides on the scene load
    /// (<see cref="MapBattle.Load"/>, <c>SceneLoader.LoadLevel(levelId, fight)</c>). Through the real
    /// scenes: the level gets it, a restart from the pause menu or the loss panel replays the same
    /// one, going Home drops it, and a level started any other way has none.
    /// The save is reset for the test and put back.
    /// </summary>
    public class FightHandOffPlayTests
    {
        private const int FrameCap = 1200;
        private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly HexCoord Target = new HexCoord(1, 0);

        private sealed class EverythingSeen : ILessonStore
        {
            public bool HasLesson(string key) => true;
            public bool HasCard(string key) => true;
            public void AddLesson(string key) { }
            public void AddCard(string key) { }
        }

        private byte[] _savedSave;
        private byte[] _savedSaveBackup;
        private readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            SaveFile save = SaveStore.File;
            _savedSave = File.Exists(save.Path) ? File.ReadAllBytes(save.Path) : null;
            _savedSaveBackup = File.Exists(save.BackupPath) ? File.ReadAllBytes(save.BackupPath) : null;
            save.ResetToNew();
            save.Data.campaignImported = true;
            save.Data.campaignJson = "";
            save.Save();

            Lessons.Store = new EverythingSeen();
            MapBattle.Clear();
            MapBattleResult.ClearNotice();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            MapBattle.Clear();
            MapBattleResult.ClearNotice();
            Lessons.Store = null;
            // The power-up gate is still its own static: a path that skips MapBattle.OnLeave leaves it set.
            HoldTheHill.Features.PowerUps.PowerUpTeaching.FightAllows = null;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("FightHandOffPlayTests_Clean");
            foreach (UnityEngine.Object made in _made)
            {
                if (made != null) UnityEngine.Object.Destroy(made);
            }
            _made.Clear();

            SaveFile save = SaveStore.File;
            PutBack(save.Path, _savedSave);
            PutBack(save.BackupPath, _savedSaveBackup);
            save.Load();
        }

        private static void PutBack(string path, byte[] bytes)
        {
            if (bytes != null) File.WriteAllBytes(path, bytes);
            else if (File.Exists(path)) File.Delete(path);
        }

        // ---- A normal map fight ---------------------------------------------------------------

        [UnityTest]
        public IEnumerator MapFight_RidesOnTheSceneLoad_AndTheLevelPlaysIt()
        {
            yield return OpenNest();
            FightRequest fight = NormalFight();
            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, fight);
            Assert.AreSame(fight, SceneLoader.Current.LevelHandOff, "The fight is on the loader, not in a static.");
            yield return WaitForRun(null);

            AssertPlaying(fight);
        }

        [UnityTest]
        public IEnumerator Restart_FromThePauseMenu_ReplaysTheSameFight()
        {
            yield return OpenNest();
            FightRequest fight = NormalFight();
            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, fight);
            yield return WaitForRun(null);
            LevelRun first = LevelRun.Current;
            Assert.IsTrue(MapBattle.TakeFirstWin(), "The first win of this fight.");

            Press(UnityEngine.Object.FindAnyObjectByType<PauseMenu>(), "_restart");
            yield return WaitForRun(first);

            AssertPlaying(fight);
            Assert.IsFalse(MapBattle.TakeFirstWin(), "A restart is the same fight: its first win was taken.");
        }

        [UnityTest]
        public IEnumerator Restart_FromTheLossPanel_ReplaysTheSameFight()
        {
            yield return OpenNest();
            FightRequest fight = NormalFight();
            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, fight);
            yield return WaitForRun(null);
            LevelRun first = LevelRun.Current;

            End(first, RunOutcome.Lost);
            yield return Until(() => Result() != null && Shown(Result(), "_restart"), 5f, "the loss panel did not show");
            Assert.IsTrue(MapBattle.Active, "The lost fight is still readable under the panel.");
            Press(Result(), "_restart");
            yield return WaitForRun(first);

            AssertPlaying(fight);
        }

        [UnityTest]
        public IEnumerator Restart_ThatCallsNothingOnMapBattle_StillReplaysTheFight()
        {
            // A new restart path that forgets MapBattle.OnRestart: with the old statics the reloaded
            // level found no waves and played the scene's own.
            yield return OpenNest();
            FightRequest fight = NormalFight();
            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, fight);
            yield return WaitForRun(null);
            LevelRun first = LevelRun.Current;

            SceneLoader.Current.RestartLevel();
            yield return WaitForRun(first);

            AssertPlaying(fight);
        }

        [UnityTest]
        public IEnumerator GoingHome_MidFight_DropsTheFight()
        {
            yield return OpenNest();
            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, NormalFight());
            yield return WaitForRun(null);

            Press(UnityEngine.Object.FindAnyObjectByType<PauseMenu>(), "_home");
            Assert.IsFalse(MapBattle.Active, "Home ends the fight at once.");
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            Assert.IsNull(MapBattle.Fight);
            Assert.IsNull(SceneLoader.Current.LevelHandOff);
            Assert.IsFalse(MapBattle.HasPending);
        }

        [UnityTest]
        public IEnumerator LeavingByAPathThatCallsNothingOnMapBattle_StillDropsTheFight()
        {
            // The loader itself forgets the fight: an exit path cannot leave a stale one behind.
            yield return OpenNest();
            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, NormalFight());
            yield return WaitForRun(null);

            SceneLoader.Current.GoHome();
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            Assert.IsFalse(MapBattle.Active);

            // And a level started from the nest after it has no fight: its own waves, plain health.
            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return WaitForRun(null);
            AssertNoFight();
        }

        [UnityTest]
        public IEnumerator LevelStartedFromTheNest_HasNoFight_EvenStraightAfterAMapFight()
        {
            yield return OpenNest();
            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return WaitForRun(null);
            AssertNoFight();
            LevelRun nestRun = LevelRun.Current;

            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, NormalFight());
            yield return WaitForRun(nestRun);
            LevelRun fightRun = LevelRun.Current;
            Assert.IsTrue(MapBattle.Active);

            // Straight to another level with no stop at Home and no call to MapBattle.
            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return WaitForRun(fightRun);
            AssertNoFight();

            // A restart of a level with no fight still has none.
            LevelRun plain = LevelRun.Current;
            SceneLoader.Current.RestartLevel();
            yield return WaitForRun(plain);
            AssertNoFight();
        }

        // ---- A siege --------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Siege_RidesOnTheSceneLoad_AndARestartIsTheSameSiege()
        {
            yield return OpenNest();
            FightRequest siege = SiegeFight();
            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, siege);
            yield return WaitForRun(null);
            yield return Until(() => SiegeDirector.Active != null, 5f, "the siege did not start");

            LevelRun first = LevelRun.Current;
            AssertSiege(siege);
            int defenders = SiegeDirector.Active.Defenders.Count;

            Press(UnityEngine.Object.FindAnyObjectByType<PauseMenu>(), "_restart");
            yield return WaitForRun(first);
            yield return Until(() => SiegeDirector.Active != null, 5f, "the siege did not start again");

            AssertSiege(siege);
            Assert.AreEqual(defenders, SiegeDirector.Active.Defenders.Count, "The same seed gives the same defence.");

            Press(UnityEngine.Object.FindAnyObjectByType<PauseMenu>(), "_home");
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            Assert.IsFalse(MapBattle.Active);
            Assert.IsFalse(MapBattle.IsSiege);
        }

        // ---- Helpers --------------------------------------------------------------------------

        private static IEnumerator OpenNest()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
        }

        // Two waves of one basic enemy, ten steps out: every enemy at 2x health.
        private FightRequest NormalFight()
        {
            GameObject basic = BetaEnemiesTestKit.LoadPrefab(BetaEnemiesTestKit.EnemyFolder + "Enemy_Basic.prefab");
            var waves = ScriptableObject.CreateInstance<MapWaveDataSO>();
            waves.waves = new List<Wave> { OneEnemy(basic), OneEnemy(basic) };
            var region = ScriptableObject.CreateInstance<RegionData>();
            region.Id = "test";
            region.NormalWaves = waves;
            region.BossWaves = waves;
            region.HealthPerStep = 0.1f;
            region.ExtraEnemiesPerStep = 0;
            region.BossHealthFactor = 3f;
            _made.Add(waves);
            _made.Add(region);
            return FightRequest.ForRegion(Target, region, false, 10, BuffTotals.None);
        }

        private static Wave OneEnemy(GameObject prefab)
        {
            var wave = new Wave { waveName = "Test wave" };
            wave.enemies.Add(new EnemySpawnEntry { enemyPrefab = prefab, delayBeforeNext = 0f });
            return wave;
        }

        private static FightRequest SiegeFight()
        {
            var context = new FightContext
            {
                Target = Target, Fight = FightTuning.SiegeFight, HasSiege = true, KingdomId = "leafcutter", RegionId = "test",
            };
            var plan = new FightPlan { IsSiege = true, Step = 1, Seed = 12345 };
            return CampaignSession.SiegeRequest(context, plan, BuffTotals.None, "");
        }

        private static void AssertPlaying(FightRequest fight)
        {
            LevelRun run = LevelRun.Current;
            Assert.AreSame(fight, MapBattle.Fight, "The same fight object, not a copy.");
            Assert.AreSame(fight, SceneLoader.Current.LevelHandOff);
            Assert.IsTrue(MapBattle.Active);
            Assert.IsFalse(MapBattle.HasPending, "The level's spawner took the waves.");
            Assert.AreEqual(fight.Waves.Count, run.Spawner.TotalWaves, "The spawner plays the fight's waves.");
            Assert.AreEqual(2f, run.Spawner.MapHealthFactor, 1e-5f);
            Assert.AreEqual(Target, MapBattle.Target);
            Assert.IsFalse(run.IsSiege);
        }

        private static void AssertNoFight()
        {
            LevelRun run = LevelRun.Current;
            Assert.IsNull(MapBattle.Fight, "A level started without a fight has none.");
            Assert.IsNull(SceneLoader.Current.LevelHandOff);
            Assert.IsFalse(MapBattle.Active);
            Assert.IsFalse(MapBattle.HasPending);
            Assert.AreEqual(1f, run.Spawner.MapHealthFactor, 1e-5f, "Plain health: no map fight was taken.");
            Assert.IsFalse(run.IsSiege);
            Assert.IsNull(SiegeDirector.Active);
        }

        private static void AssertSiege(FightRequest siege)
        {
            LevelRun run = LevelRun.Current;
            Assert.AreSame(siege, MapBattle.Fight);
            Assert.IsTrue(MapBattle.IsSiege);
            Assert.IsTrue(run.IsSiege);
            Assert.AreEqual("leafcutter", SiegeDirector.Active.Fight.KingdomId);
            Assert.AreEqual(1, SiegeDirector.Active.Fight.Step);
            Assert.AreEqual(12345, SiegeDirector.Active.Fight.Seed);
            Assert.AreEqual(0, run.Spawner.TotalWaves, "No waves in a siege.");
            Assert.IsFalse(MapBattle.HasPending, "The siege took the empty hand-off.");
        }

        private static ResultPanel Result() => UnityEngine.Object.FindAnyObjectByType<ResultPanel>();

        private static IEnumerator WaitForRun(LevelRun before)
        {
            yield return Until(() => LevelRun.Current != null && LevelRun.Current != before
                                     && LevelRun.Current.Outcome == RunOutcome.Playing && !SceneLoader.Current.Busy,
                30f, "the level did not start");
            yield return null;
            yield return null;
        }

        private static void End(LevelRun run, RunOutcome outcome)
        {
            MethodInfo end = typeof(LevelRun).GetMethod("EndRunForDev", Hidden);
            Assert.IsNotNull(end, "LevelRun.EndRunForDev is gone");
            end.Invoke(run, new object[] { outcome });
            Assert.AreEqual(outcome, run.Outcome);
        }

        private static Button ButtonOf(Component panel, string field)
        {
            Assert.IsNotNull(panel, "The panel is not in the scene.");
            FieldInfo info = panel.GetType().GetField(field, Hidden);
            Assert.IsNotNull(info, $"{panel.GetType().Name}.{field} is gone");
            return (Button)info.GetValue(panel);
        }

        private static bool Shown(Component panel, string field)
        {
            Button button = ButtonOf(panel, field);
            return button != null && button.gameObject.activeInHierarchy;
        }

        // The button's own handler, as a click runs it (the pause menu need not be open for that).
        private static void Press(Component panel, string field)
        {
            Button button = ButtonOf(panel, field);
            Assert.IsNotNull(button, $"{field} is not wired");
            button.onClick.Invoke();
        }

        private static IEnumerator Until(Func<bool> done, float seconds, string what)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsTrue(done(), $"{what} (waited {seconds} s).");
        }
    }
}
#endif
