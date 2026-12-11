using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Home;
using HoldTheHill.Features.Kingdoms;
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
    /// A save from the five-kingdom build that leads Winter or Sugar, loaded by this three-kingdom build
    /// (FX4, 12-10): the game opens on the nest with no kingdom leading, the throne asks again, the kingdom
    /// page, Amber Sky, the world map and a fight all open, nothing logs an error, and the old choice and the
    /// owned crown nodes stay in the file. The save lives in the run's temp folder (<see cref="PlayModeSaveFolder"/>).
    /// </summary>
    public class RetiredKingdomSavePlayTests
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
            Lessons.Store = new EverythingSeen();
            MapBattle.Clear();
            MapBattleResult.ClearNotice();
            _errors.Clear();
            Application.logMessageReceived += NoteLog;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= NoteLog;
            Time.timeScale = 1f;
            MapBattle.Clear();
            MapBattleResult.ClearNotice();
            Lessons.Store = null;
            CampaignResume.MarkNest();
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("RetiredKingdomSavePlayTests_Clean");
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

        private void NoteLog(string text, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _errors.Add(text);
        }

        [UnityTest]
        public IEnumerator ASaveLeadingAKingdomThatLeft_OpensOnTheNest_AndTheThroneAsksAgain([Values("winter", "sugar")] string leader)
        {
            // The fixture: Boot Camp won, the old kingdom leading, two of its crown nodes owned. Written to the
            // file and read back, so the game meets it the way it meets a save from disk.
            SaveFile save = SaveStore.File;
            save.ResetToNew();
            foreach (string lesson in TowerBanking.Lessons)
            {
                save.Data.RecordWin(lesson, 1f);
            }

            save.Data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter", "sugar" };
            save.Data.chosenKingdom = leader;
            save.Data.ownedNodes = new List<string> { leader + ".1", leader + ".2" };
            save.Data.campaignImported = true;
            save.Data.campaignJson = "";
            save.Save();
            save.Load();
            Assert.AreEqual(leader, SaveStore.Data.chosenKingdom, "the fixture did not load");

            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            // ---- The nest: no kingdom leads, no kit is worn, the throne is due ----
            Assert.IsFalse(ColonyGrowth.HasChosen, "a kingdom that is not in the game leads nothing");
            Assert.IsTrue(FirstRun.KingdomChoiceDue, "the throne asks again");
            Assert.IsTrue(ColonyGrowth.IsUnlocked("army"), "Army, a starter now, opened on load");
            Assert.AreEqual(3, ColonyGrowth.OpenCount, "Fire, Carpenter and Army; the old kingdom is not counted");
            NestHome home = UnityEngine.Object.FindAnyObjectByType<NestHome>();
            Assert.IsNotNull(home);
            yield return Until(() => home.TakesInput, 10f, "the nest never took input");

            // ---- The throne: the kingdom page opens on a kingdom that is in the game ----
            home.Enter(NestRoom.QueensChamber);
            QueensChamber chamber = UnityEngine.Object.FindAnyObjectByType<QueensChamber>(FindObjectsInactive.Include);
            yield return Until(() => chamber.GetComponent<NestRoomScreen>().Screen.IsTop && !home.IsGliding, 10f, "the Queen's Chamber did not open");
            chamber.OpenKingdoms();
            yield return Until(() => chamber.PageOpen, 10f, "the kingdom page did not open");
            yield return null;
            yield return null;

            // ---- Amber Sky with the old crown nodes owned ----
            chamber.OpenSkillTree();
            yield return null;
            yield return null;
            Assert.IsTrue(chamber.PageOpen, "Amber Sky did not open");

            // ---- A classic fight with no kingdom leading: the plain towers are on offer ----
            LevelRun before = LevelRun.Current;
            SceneLoader.Current.LoadLevel("L01_Meadow");
            yield return Until(() => LevelRun.Current != null && LevelRun.Current != before
                                     && LevelRun.Current.Outcome == RunOutcome.Playing && !SceneLoader.Current.Busy,
                30f, "the Meadow did not start");
            yield return null;
            Assert.Greater(LevelRun.Current.Placer.OfferList.Count, 0, "the fight sells towers");

            // ---- The world map ----
            SceneLoader.Current.OpenWorldMap();
            yield return Until(() => UnityEngine.Object.FindAnyObjectByType<WorldMapScreen>() != null
                                     && UnityEngine.Object.FindAnyObjectByType<WorldMapScreen>().State != null && !SceneLoader.Current.Busy,
                30f, "the world map did not open");
            yield return null;

            // ---- Choosing again works, and nothing of the old save was thrown away ----
            Assert.IsFalse(ColonyGrowth.Choose(leader), "the old kingdom cannot be chosen");
            Assert.AreEqual(leader, SaveStore.Data.chosenKingdom, "the file still says what it said until a new choice");
            CollectionAssert.AreEqual(new[] { leader + ".1", leader + ".2" }, SaveStore.Data.ownedNodes, "the owned crown nodes stay in the file");
            Assert.IsTrue(ColonyGrowth.Choose("army"));
            Assert.IsTrue(ColonyGrowth.HasChosen);
            Assert.IsFalse(FirstRun.KingdomChoiceDue);
            yield return null;

            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        private static IEnumerator Until(Func<bool> done, float seconds, string what)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(done(), $"{what} (waited {seconds} s).");
        }
    }
}
