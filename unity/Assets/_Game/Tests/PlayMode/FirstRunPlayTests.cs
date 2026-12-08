using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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
using UnityEngine.UI;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// A new player's first steps, played by script from a fresh save: the nest opens on the Map Room
    /// highlighted, the Map Room opens on First Dig, Defend starts it; after the win the result panel offers
    /// "Choose your kingdom", which goes home straight to the throne's kingdom page; after the choice the
    /// campaign's start hex already counts First Dig, so its first fight is Know Your Ants.
    /// The player's real save and settings are set aside and put back. Lessons are marked as seen, so no
    /// name card holds the clock; fights are won with the dev console's win hook; waits go by real time.
    /// </summary>
    public class FirstRunPlayTests
    {
        private const int FrameCap = 1200;
        private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private static HexCoord At(int col, int row) => new HexCoord(col - (row - (row & 1)) / 2, row);

        private static readonly HexCoord Start = At(0, 5);   // the Garden start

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
            save.Data.campaignImported = true;
            save.Data.campaignJson = "";
            save.Save();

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
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("FirstRunPlayTests_Clean");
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
        public IEnumerator NewPlayer_FirstDig_ThenTheThrone_ThenTheStartHexGoesOnWithLessonTwo()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            // ---- Step 1: the nest, First Dig due, the Map Room highlighted ----
            Assert.IsTrue(FirstRun.FirstDigDue);
            Assert.IsFalse(FirstRun.KingdomChoiceDue);
            NestHome home = UnityEngine.Object.FindAnyObjectByType<NestHome>();
            Assert.IsNotNull(home);
            Assert.AreEqual(NestRoom.MapRoom, home.Highlighted, "a new player is pointed at the Map Room");

            MapRoom mapRoom = UnityEngine.Object.FindAnyObjectByType<MapRoom>(FindObjectsInactive.Include);
            yield return Until(() => home.TakesInput, 10f, "the nest never took input");
            home.Enter(NestRoom.MapRoom);
            yield return Until(() => mapRoom.GetComponent<NestRoomScreen>().Screen.IsTop && !home.IsGliding, 10f, "the Map Room did not open");
            Assert.AreEqual(FirstRun.FirstLevelId, mapRoom.SelectedLevelId, "the Map Room opens on First Dig");

            // ---- First Dig, won: the result panel's next step is the kingdom ----
            LevelRun before = LevelRun.Current;
            mapRoom.DefendButton.Clicked.Invoke();
            yield return WaitForFight(before, "First Dig");
            Assert.AreEqual(FirstRun.FirstLevelId, SceneLoader.Current.OpenLevelId);
            Assert.IsFalse(MapBattle.Active);
            yield return Win(LevelRun.Current);
            ResultPanel result = Result();
            Assert.IsTrue(result.KingdomChoiceShown, "after First Dig the result panel offers the kingdom");
            Assert.AreEqual(UiStrings.ChooseKingdom, ButtonLabel(result, "_next"));
            Assert.IsNull(result.NextLevelId, "the next lesson waits for the kingdom");
            Press(result, "_next");

            // ---- Step 2: home opens on the throne's kingdom page ----
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            Assert.IsTrue(FirstRun.KingdomChoiceDue);
            QueensChamber chamber = UnityEngine.Object.FindAnyObjectByType<QueensChamber>(FindObjectsInactive.Include);
            yield return Until(() => chamber.PageOpen, 10f, "the kingdom page did not open after First Dig");

            KingdomSelectPage page = UnityEngine.Object.FindAnyObjectByType<KingdomSelectPage>(FindObjectsInactive.Include);
            var roster = (KingdomRoster)typeof(KingdomSelectPage).GetField("_roster", Hidden).GetValue(page);
            string starter = SaveStore.Data.unlockedKingdoms[0];
            typeof(KingdomSelectPage).GetMethod("Select", Hidden).Invoke(page, new object[] { roster.Find(starter) });
            var choose = (Button)typeof(KingdomSelectPage).GetField("_choose", Hidden).GetValue(page);
            choose.onClick.Invoke();
            Assert.AreEqual(starter, ColonyGrowth.Chosen);
            yield return Until(() => !chamber.PageOpen, 5f, "the kingdom page stayed open after the choice");
            Assert.IsFalse(FirstRun.KingdomChoiceDue);

            // ---- Step 3: the campaign's start hex already counts First Dig ----
            SceneLoader.Current.OpenWorldMap();
            yield return Until(() => Map() != null && Map().State != null && !SceneLoader.Current.Busy, 20f, "the world map did not open");
            yield return null;
            WorldMapScreen map = Map();
            Assert.AreEqual(WorldMapScreen.Mode.ChoosingStart, map.CurrentMode);
            Assert.IsTrue(map.Select(Start));
            before = LevelRun.Current;
            map.PressAction();

            // First Dig already won: the start is chosen and the map waits with the next fight ready.
            yield return null;
            Assert.AreEqual(WorldMapScreen.Mode.TutorialPending, map.CurrentMode, "the start hex is not won yet");
            Assert.AreEqual(1, map.State.WinsOn(Start), "First Dig counts as the start hex's first fight");
            Assert.IsTrue(map.Panel.ActionEnabled, "the next fight is ready");
            map.PressAction();
            yield return WaitForFight(before, "the start hex's first fight");
            Assert.AreEqual(2, MapBattle.Wedge, "First Dig counts as the start hex's first fight");
            Assert.AreEqual(CampaignRules.BootCampLevels[1], SceneLoader.Current.OpenLevelId, "then Know Your Ants");
            yield return Win(LevelRun.Current);
            result = Result();
            Assert.IsFalse(result.KingdomChoiceShown);
            Assert.IsTrue(result.NextFightShown, "the start hex goes on with the next lesson");
            Press(result, "_backToMap");

            yield return Until(() => Map() != null && Map().State != null && !SceneLoader.Current.Busy, 20f, "back to the map");
            yield return null;
            Assert.AreEqual(2, Map().State.WinsOn(Start));
            Assert.AreEqual(Start, Map().Selected.Coord, "the map comes back on the hex just fought");

            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        private static WorldMapScreen Map() => UnityEngine.Object.FindAnyObjectByType<WorldMapScreen>();

        private static ResultPanel Result() => UnityEngine.Object.FindAnyObjectByType<ResultPanel>();

        private static IEnumerator WaitForFight(LevelRun before, string what)
        {
            yield return Until(() => LevelRun.Current != null && LevelRun.Current != before
                                     && LevelRun.Current.Outcome == RunOutcome.Playing && !SceneLoader.Current.Busy,
                30f, what + " did not start");
            yield return null;
            yield return null;
        }

        private static IEnumerator Win(LevelRun run)
        {
            MethodInfo end = typeof(LevelRun).GetMethod("EndRunForDev", Hidden);
            Assert.IsNotNull(end, "LevelRun.EndRunForDev is gone");
            end.Invoke(run, new object[] { RunOutcome.Won });
            yield return Until(() => Result() != null && ButtonShown(Result(), "_home"), 5f, "the result panel did not show");
        }

        private static Button ButtonOf(ResultPanel panel, string field)
        {
            FieldInfo info = typeof(ResultPanel).GetField(field, Hidden);
            Assert.IsNotNull(info, $"ResultPanel.{field} is gone");
            return (Button)info.GetValue(panel);
        }

        private static bool ButtonShown(ResultPanel panel, string field)
        {
            Button button = ButtonOf(panel, field);
            return button != null && button.gameObject.activeInHierarchy;
        }

        private static string ButtonLabel(ResultPanel panel, string field) =>
            ButtonOf(panel, field).GetComponentInChildren<TMPro.TMP_Text>(true).text;

        private static void Press(ResultPanel panel, string field)
        {
            Button button = ButtonOf(panel, field);
            Assert.IsTrue(button.gameObject.activeInHierarchy && button.interactable, $"{field} cannot be pressed");
            button.onClick.Invoke();
        }

        private static IEnumerator Until(Func<bool> done, float seconds, string what)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(done(), $"{what} (waited {seconds} s).");
        }
    }
}
