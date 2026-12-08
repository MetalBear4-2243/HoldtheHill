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
    /// highlighted, the Map Room opens on First Dig, Defend starts it; after each Boot Camp win the result
    /// panel's Next Level goes on to the next lesson (B2, B3, B4); after B4 it offers "Choose your kingdom"
    /// (the kingdoms open after B4 since 2026-12-08), which goes home straight to the throne's kingdom page;
    /// after the choice the campaign's start hex already counts the four lessons, so its next fight is the
    /// fifth. Also: the Moon's siege won shows the campaign's ending, and a restart with a campaign going
    /// opens on the map.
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

        private static readonly string[] LaterLessons = { "B2_KnowYourAnts", "B3_WeatherTheHill", "B4_RoyalDecree" };

        private byte[] _savedSave;
        private byte[] _savedSaveBackup;
        private string _savedLastScreen;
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
            _savedLastScreen = PlayerPrefs.HasKey(CampaignResume.PrefsKey) ? PlayerPrefs.GetString(CampaignResume.PrefsKey) : null;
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
            CampaignResume.EnabledInEditor = false;
            if (_savedLastScreen != null) PlayerPrefs.SetString(CampaignResume.PrefsKey, _savedLastScreen);
            else PlayerPrefs.DeleteKey(CampaignResume.PrefsKey);
            PlayerPrefs.Save();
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
        public IEnumerator NewPlayer_BootCampToB4_ThenTheThrone_ThenTheStartHexGoesOnWithFightFive()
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

            // ---- First Dig, won: Next Level goes on to B2, the kingdoms stay shut ----
            LevelRun before = LevelRun.Current;
            mapRoom.DefendButton.Clicked.Invoke();
            yield return WaitForFight(before, "First Dig");
            Assert.AreEqual(FirstRun.FirstLevelId, SceneLoader.Current.OpenLevelId);
            Assert.IsFalse(MapBattle.Active);
            yield return Win(LevelRun.Current);
            ResultPanel result = Result();

            // ---- B2, B3, B4 through Next Level; only B4 offers the kingdom ----
            foreach (string lesson in LaterLessons)
            {
                Assert.IsFalse(result.KingdomChoiceShown, $"the kingdom waits for B4 (before {lesson})");
                Assert.IsFalse(ColonyGrowth.KingdomsOpen, $"the kingdoms are shut before {lesson}");
                Assert.AreEqual(lesson, result.NextLevelId, "Next Level goes on through Boot Camp");
                before = LevelRun.Current;
                Press(result, "_next");
                yield return WaitForFight(before, lesson);
                Assert.AreEqual(lesson, SceneLoader.Current.OpenLevelId);
                yield return Win(LevelRun.Current);
                result = Result();
            }

            Assert.IsTrue(ColonyGrowth.KingdomsOpen, "B4 opens the kingdoms");
            Assert.IsTrue(result.KingdomChoiceShown, "after B4 the result panel offers the kingdom");
            Assert.AreEqual(UiStrings.ChooseKingdom, ButtonLabel(result, "_next"));
            Assert.IsNull(result.NextLevelId, "the next level waits for the kingdom");
            Press(result, "_next");

            // ---- Step 2: home opens on the throne's kingdom page ----
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            Assert.IsTrue(FirstRun.KingdomChoiceDue);
            QueensChamber chamber = UnityEngine.Object.FindAnyObjectByType<QueensChamber>(FindObjectsInactive.Include);
            yield return Until(() => chamber.PageOpen, 10f, "the kingdom page did not open after B4");

            KingdomSelectPage page = UnityEngine.Object.FindAnyObjectByType<KingdomSelectPage>(FindObjectsInactive.Include);
            var roster = (KingdomRoster)typeof(KingdomSelectPage).GetField("_roster", Hidden).GetValue(page);
            string starter = SaveStore.Data.unlockedKingdoms[0];
            typeof(KingdomSelectPage).GetMethod("Select", Hidden).Invoke(page, new object[] { roster.Find(starter) });
            var choose = (Button)typeof(KingdomSelectPage).GetField("_choose", Hidden).GetValue(page);
            choose.onClick.Invoke();
            Assert.AreEqual(starter, ColonyGrowth.Chosen);
            yield return Until(() => !chamber.PageOpen, 5f, "the kingdom page stayed open after the choice");
            Assert.IsFalse(FirstRun.KingdomChoiceDue);

            // ---- Step 3: the campaign's start hex already counts the four lessons ----
            SceneLoader.Current.OpenWorldMap();
            yield return WaitForMap();
            WorldMapScreen map = Map();
            Assert.AreEqual(WorldMapScreen.Mode.ChoosingStart, map.CurrentMode);
            Assert.IsTrue(map.Select(Start));
            before = LevelRun.Current;
            map.PressAction();

            yield return null;
            Assert.AreEqual(WorldMapScreen.Mode.TutorialPending, map.CurrentMode, "the start hex is not won yet");
            Assert.AreEqual(4, map.State.WinsOn(Start), "Boot Camp B1-B4 count as the start hex's first four fights");
            Assert.IsTrue(map.Panel.ActionEnabled, "the next fight is ready");
            map.PressAction();
            yield return WaitForFight(before, "the start hex's fifth fight");
            Assert.AreEqual(5, MapBattle.Wedge);
            yield return Win(LevelRun.Current);
            result = Result();
            Assert.IsFalse(result.KingdomChoiceShown);
            Assert.IsTrue(result.NextFightShown, "the start hex goes on with its sixth fight");
            Press(result, "_backToMap");

            yield return WaitForMap();
            Assert.AreEqual(5, Map().State.WinsOn(Start));
            Assert.AreEqual(Start, Map().Selected.Coord, "the map comes back on the hex just fought");

            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        [UnityTest]
        public IEnumerator MoonSiege_Won_ShowsTheEnding_WithKeepPlayingFocused()
        {
            HexCoord moon = MoonOneFightFromTheEnd();
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            SceneLoader.Current.OpenWorldMap();
            yield return WaitForMap();
            WorldMapScreen map = Map();
            Assert.AreEqual(HexStatus.Contested, map.StatusAt(moon), "the Moon is open with its six fights won");
            Assert.IsTrue(map.Select(moon));
            Assert.IsTrue(map.Panel.ActionEnabled, "the Moon's siege is ready");
            LevelRun before = LevelRun.Current;
            map.PressAction();
            yield return WaitForFight(before, "the Moon's siege");
            Assert.IsTrue(LevelRun.Current.IsSiege, "the Moon's seventh fight is a siege");

            yield return Win(LevelRun.Current);
            Press(Result(), "_backToMap");
            yield return WaitForMap();
            map = Map();
            Assert.IsTrue(map.State.Owns(moon), "the siege claims the Moon");
            Assert.IsTrue(map.EndingShown, "the campaign's ending shows on the map");
            Assert.AreEqual(WorldMapScreen.Mode.Complete, map.CurrentMode);

            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        [UnityTest]
        public IEnumerator Restart_WithACampaignGoing_LandsOnTheMap()
        {
            // A campaign under way: Boot Camp done, a kingdom chosen, the start hex chosen with four fights won.
            foreach (string id in CampaignRules.BootCampLevels) SaveStore.Data.RecordWin(id, 1f);
            ColonyGrowth.Refresh();
            SaveStore.Data.chosenKingdom = SaveStore.Data.unlockedKingdoms[0];
            var going = new CampaignState { Version = CampaignState.CurrentVersion, LayoutId = "handmade-v1" };
            going.ChooseStart(Start);
            for (int w = 1; w <= CampaignRules.BootCampLevels.Length; w++) going.RecordWedge(Start, w);
            Assert.IsTrue(CampaignSave.SaveCurrent(going), "the test campaign was not saved");
            CampaignResume.MarkMap();
            CampaignResume.EnabledInEditor = true;
            CampaignResume.ForgetLaunchForTests();

            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return Until(() => Map() != null && Map().State != null && !SceneLoader.Current.Busy, 30f,
                "a restart with a campaign going did not land on the map");
            Assert.IsTrue(CampaignResume.LastWasMap);

            // Home from the map stays home: the resume is once per launch.
            SceneLoader.Current.GoHome();
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            Assert.IsNull(Map(), "going home from the map must stay home");
            Assert.IsFalse(CampaignResume.LastWasMap, "the nest marks itself");

            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        [UnityTest]
        public IEnumerator WorldMap_Keyboard_ArrowsWalkTheStarts_FightHasTheFocus_EscGoesHome()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            SceneLoader.Current.OpenWorldMap();
            yield return WaitForMap();
            WorldMapScreen map = Map();
            Assert.AreEqual(WorldMapScreen.Mode.ChoosingStart, map.CurrentMode);

            // Nothing selected: an arrow picks a start hex; more arrows only ever land on start hexes.
            Assert.IsTrue(map.MoveSelection(1, 0), "an arrow picks a hex when none is selected");
            HexCoord first = map.Selected.Coord;
            Assert.AreEqual(HexKind.Start, map.Selected.Kind);
            bool moved = false;
            foreach (Vector2Int d in new[] { Vector2Int.right, Vector2Int.down, Vector2Int.up, Vector2Int.left })
            {
                if (map.MoveSelection(d.x, d.y) && map.Selected.Coord != first)
                {
                    moved = true;
                    break;
                }
            }

            Assert.IsTrue(moved, "the arrows reach another start hex");
            Assert.AreEqual(HexKind.Start, map.Selected.Kind, "while choosing, arrows skip hexes that cannot be picked");
            if (map.Panel.ActionEnabled)
            {
                Assert.AreSame(map.Panel.ActionButton.gameObject, UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject,
                    "the panel's action has the keyboard focus, so Enter opens the selected hex");
            }

            map.BackOut();
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            Assert.IsNull(Map(), "Esc on the map goes home");

            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        // A campaign one fight from the end: Boot Camp done and a kingdom chosen, the start owned, a hex
        // beside the Moon owned, enough threads cut, and the Moon's six fights won (the Moon Queen beaten),
        // so only its siege is left. Returns the Moon.
        private static HexCoord MoonOneFightFromTheEnd()
        {
            SaveData data = SaveStore.Data;
            foreach (string id in CampaignRules.BootCampLevels) data.RecordWin(id, 1f);
            ColonyGrowth.Refresh();
            data.chosenKingdom = data.unlockedKingdoms[0];

            HexCoord moon = At(7, 0);
            var state = new CampaignState { Version = CampaignState.CurrentVersion, LayoutId = "handmade-v1" };
            state.ChooseStart(Start);
            for (int w = 1; w <= FightTuning.WedgesPerHex; w++) state.RecordWedge(Start, w);
            state.Claim(Start);
            state.Claim(HexGrid.Neighbours(moon)[0]);
            List<string> kingdoms = KingdomCatalogue.AllIds();
            for (int i = 0; i < 16 && i < kingdoms.Count; i++) state.Sever(kingdoms[i]);
            for (int w = 1; w <= FightTuning.WedgesPerHex; w++) state.RecordWedge(moon, w);
            state.MoonQueenBeaten = true;   // wedge 6 of the Moon beats her (CampaignRules.ApplyWin); the siege claims it
            Assert.IsTrue(CampaignSave.SaveCurrent(state), "the test campaign was not saved");
            return moon;
        }

        private static IEnumerator WaitForMap()
        {
            yield return Until(() => Map() != null && Map().State != null && !SceneLoader.Current.Busy, 20f, "the world map did not open");
            yield return null;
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
