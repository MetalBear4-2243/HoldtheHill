#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Progression;
using HoldTheHill.Features.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// A measurement, not a test (run it by name; it asserts nothing about balance): how much amber a
    /// minute does replaying First Dig pay, against playing on through Boot Camp and the Meadow?
    /// Every level is played at its fastest: each wave is sent the moment the game allows and every
    /// enemy dies as it appears, so the time is the level's own wave schedule. Both sides get the
    /// same help, so the comparison is fair; a real player is slower on both.
    /// Writes a table to the file named by the HTH_AMBER_REPORT environment variable (or the temp folder).
    /// </summary>
    public class AmberFarmMeasureTests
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
        private readonly StringBuilder _report = new StringBuilder();

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            SaveFile save = SaveStore.File;
            _savedSave = File.Exists(save.Path) ? File.ReadAllBytes(save.Path) : null;
            _savedSaveBackup = File.Exists(save.BackupPath) ? File.ReadAllBytes(save.BackupPath) : null;
            save.ResetToNew();
            Lessons.Store = new EverythingSeen(); // lessons read as seen: they show for a few seconds and hold nothing
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Lessons.Store = null;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("AmberFarmMeasureTests_Clean");
            SaveFile save = SaveStore.File;
            if (_savedSave != null) File.WriteAllBytes(save.Path, _savedSave); else if (File.Exists(save.Path)) File.Delete(save.Path);
            if (_savedSaveBackup != null) File.WriteAllBytes(save.BackupPath, _savedSaveBackup); else if (File.Exists(save.BackupPath)) File.Delete(save.BackupPath);
            save.Load();
        }

        [UnityTest, Explicit("A measurement; run by name.")]
        [Timeout(900000)]
        public IEnumerator Measure_AmberPerMinute_ReplayingFirstDig_AgainstPlayingOn()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            _report.AppendLine("run,level,outcome,waves_cleared,amber_paid,game_seconds,player_seconds_fast,amber_per_minute_fast,amber_per_minute_normal");

            // Playing on: each level once, its first win.
            foreach (LevelInfo level in LevelCatalogue.All)
            {
                yield return Play("first win", level.Id, restartMidRun: false);
            }

            // Farming: First Dig again and again.
            for (int i = 0; i < 3; i++)
            {
                yield return Play("replay " + (i + 1), LevelCatalogue.All[0].Id, restartMidRun: false);
            }

            // A restart from the pause menu before the run ends: does it pay?
            yield return Play("restart mid-run", LevelCatalogue.All[0].Id, restartMidRun: true);

            string path = Environment.GetEnvironmentVariable("HTH_AMBER_REPORT");
            if (string.IsNullOrEmpty(path)) path = Path.Combine(Application.temporaryCachePath, "amber-farm.csv");
            File.WriteAllText(path, _report.ToString());
            Debug.Log("Amber measurement written to " + path + "\n" + _report);
        }

        private IEnumerator Play(string label, string levelId, bool restartMidRun)
        {
            LevelRun before = LevelRun.Current;
            SceneLoader.Current.LoadLevel(levelId);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null && LevelRun.Current != before, FrameCap, levelId + " never started");
            LevelRun run = LevelRun.Current;
            if (!run.Clock.Fast) run.ToggleSpeed();

            int amberBefore = SaveStore.Data.amber;
            int cleared = 0;
            run.Spawner.onWaveCleared.AddListener(_ => cleared++);
            float gameStart = Time.time;
            float giveUp = Time.realtimeSinceStartup + 300f;

            while (run.Outcome == RunOutcome.Playing && Time.realtimeSinceStartup < giveUp)
            {
                IReadOnlyList<BasicEnemy> all = EnemyRegistry.All;
                for (int i = all.Count - 1; i >= 0; i--)
                {
                    if (all[i] != null) all[i].TakeDamage(1000000.0);
                }

                if (Lessons.CardOpen) Lessons.CloseCard();
                if (run.CanSendNextWave) run.StartNextWave();

                if (restartMidRun && cleared >= 2)
                {
                    // Two waves cleared, then Restart: the run never finishes.
                    break;
                }

                yield return null;
            }

            float gameSeconds = Time.time - gameStart;
            if (restartMidRun)
            {
                LevelRun old = run;
                run.RestartLevel();
                yield return NestSceneTestKit.WaitForIdle(FrameCap);
                yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null && LevelRun.Current != old, FrameCap, "the restart never came");
            }

            int paid = SaveStore.Data.amber - amberBefore;
            float fastSeconds = gameSeconds / run.Clock.FastScale;
            _report.AppendLine(string.Join(",",
                label, levelId, restartMidRun ? "Restarted" : run.Outcome.ToString(),
                cleared.ToString(CultureInfo.InvariantCulture), paid.ToString(CultureInfo.InvariantCulture),
                gameSeconds.ToString("0.0", CultureInfo.InvariantCulture), fastSeconds.ToString("0.0", CultureInfo.InvariantCulture),
                PerMinute(paid, fastSeconds), PerMinute(paid, gameSeconds)));
        }

        private static string PerMinute(int amber, float seconds)
        {
            return seconds > 0f ? (amber * 60f / seconds).ToString("0.00", CultureInfo.InvariantCulture) : "0";
        }
    }
}
#endif
