using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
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
    /// A fresh campaign played by script through the real flow: choose a start on the map, win the
    /// start hex's six fights (Boot Camp's four, then two generated ones) with the result panel's
    /// "Next fight", claim the hex, see its neighbours open, then take a kingdom tile (six wedges and
    /// the real siege, played by script until the enemy hill falls) and see that kingdom unlock. Defence
    /// fights are won with the dev console's win hook.
    /// The player's real save and settings are set aside and put back. Lessons are marked as seen, so
    /// no name card holds the clock; waits go by real time.
    /// </summary>
    public class CampaignPlayTests
    {
        private const int FrameCap = 1200;
        private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        // Odd-r offset (column, row) to axial, as the builder does it.
        private static HexCoord At(int col, int row) => new HexCoord(col - (row - (row & 1)) / 2, row);

        // The 6 x 4 five-kingdom board (owner, 2026-12-08; it was the 8 x 6 board with the Carpenters beside
        // the Garden start). The tile beside the Garden start is now a starter's: Carpenter.
        private static readonly HexCoord Home = At(0, 3);          // the Garden start
        private static readonly HexCoord Carpenter = At(1, 2);     // a kingdom tile beside it (a starter kingdom's)
        private static readonly HexCoord Neighbour = At(0, 2);     // a bonus hex beside it
        private static readonly HexCoord FarAway = At(4, 1);
        private static readonly HexCoord DunesStart = At(5, 3);
        private static readonly HexCoord DunesDamage = At(4, 3);   // a bonus hex between the Dunes start and the Fire tile
        private static readonly HexCoord Fire = At(3, 3);          // the Dunes' rival hill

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

            // A fresh campaign: the old campaign.json beside the save must not be copied in.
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
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("CampaignPlayTests_Clean");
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

        [UnityTest]
        public IEnumerator FreshCampaign_WinTheStartHex_ThenCutAStarterKingdomsThread()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            // ---- The map, before anything is chosen ----
            yield return OpenMap();
            WorldMapScreen map = Map();
            Assert.AreEqual(WorldMapScreen.Mode.ChoosingStart, map.CurrentMode);
            Assert.IsFalse(map.Select(Carpenter), "only a start can be picked while choosing");
            Assert.IsTrue(map.Select(Home));
            Assert.AreEqual(WorldMapStrings.StartHere, map.Panel.ActionText);
            Assert.IsTrue(map.Panel.ActionEnabled);

            // ---- The start hex: six fights, the first four are Boot Camp ----
            LevelRun before = LevelRun.Current;
            map.PressAction();
            string[] bootCamp = CampaignRules.BootCampLevels;
            for (int fight = 1; fight <= FightTuning.WedgesPerHex; fight++)
            {
                yield return WaitForFight(before, $"start hex fight {fight}");
                LevelRun run = LevelRun.Current;
                Assert.IsTrue(MapBattle.Active, $"fight {fight}");
                Assert.AreEqual(fight, MapBattle.Wedge);
                if (fight <= bootCamp.Length)
                {
                    Assert.AreEqual(bootCamp[fight - 1], SceneLoader.Current.OpenLevelId, $"fight {fight} is a Boot Camp lesson");
                    Assert.IsTrue(MapBattle.IsTutorial);
                }
                else
                {
                    Assert.AreEqual(LevelCatalogue.FieldLevelId, SceneLoader.Current.OpenLevelId, $"fight {fight} is a generated fight");
                    Assert.IsFalse(MapBattle.IsTutorial);
                    Assert.IsNotNull(BattlefieldChoice.Field, "a battlefield was chosen");
                    Assert.AreEqual(150, run.Wallet.Honeydew.Amount, "a map fight starts with 150 Honeydew");
                }

                yield return Win(run);
                CampaignState saved = CampaignSave.LoadCurrent();
                Assert.AreEqual(fight, saved.WinsOn(Home), $"after fight {fight}");
                Assert.AreEqual(fight == FightTuning.WedgesPerHex, saved.Owns(Home), $"after fight {fight}");

                ResultPanel result = Result();
                if (fight == bootCamp.Length)
                {
                    // Audit 12-11: Boot Camp is won with no kingdom chosen, so the next fight (past Boot Camp)
                    // waits for the throne; "Next fight" would sell no kingdom's towers.
                    Assert.IsFalse(result.NextFightShown, "no map fight past Boot Camp without a kingdom");
                    Assert.IsTrue(result.KingdomChoiceShown, "the throne is offered in its place");
                    Assert.IsTrue(ColonyGrowth.Choose("fire"), "Boot Camp opened Fire");
                    Press(result, "_backToMap");
                    yield return WaitForMap();
                    WorldMapScreen back = Map();
                    Assert.IsTrue(back.Select(Home));
                    before = run;
                    back.PressAction();
                }
                else if (fight < FightTuning.WedgesPerHex)
                {
                    Assert.IsTrue(result.NextFightShown, $"\"Next fight\" after fight {fight}");
                    Assert.AreEqual(CampaignStrings.NextFight, ButtonLabel(result, "_next"));
                    Assert.IsTrue(ButtonShown(result, "_backToMap"), "\"Back to map\" is always there");
                    before = run;
                    Press(result, "_next");
                }
                else
                {
                    Assert.IsFalse(result.NextFightShown, "the hex is claimed: nothing next");
                    Press(result, "_backToMap");
                }
            }

            // ---- Back on the map: the hex is ours and its neighbours open ----
            yield return WaitForMap();
            map = Map();
            Assert.AreEqual(WorldMapScreen.Mode.Campaign, map.CurrentMode);
            Assert.AreEqual(HexStatus.Owned, map.StatusAt(Home));
            Assert.AreEqual(HexStatus.Attackable, map.StatusAt(Neighbour));
            Assert.AreEqual(HexStatus.Attackable, map.StatusAt(Carpenter));
            Assert.AreEqual(HexStatus.Unreachable, map.StatusAt(FarAway));
            Assert.AreEqual(Home, map.Selected.Coord, "the hex just fought stays selected");
            CollectionAssert.AreEquivalent(new[] { "fire", "carpenter", "army" }, SaveStore.Data.unlockedKingdoms, "Boot Camp opened the three starters");

            // ---- A kingdom tile: six wedges, then the siege, cuts its thread and opens nothing new ----
            Assert.IsTrue(map.Select(Carpenter));
            StringAssert.Contains("Cuts the Carpenter Ants' thread", PanelText(map), "a kingdom tile promises a cut thread, not a freed kingdom");
            StringAssert.DoesNotContain("Frees", PanelText(map));
            Assert.AreEqual(CampaignStrings.Fight, map.Panel.ActionText);
            Assert.IsTrue(map.Panel.ActionEnabled);
            before = LevelRun.Current;
            map.PressAction();
            for (int fight = 1; fight <= FightTuning.SiegeFight; fight++)
            {
                yield return WaitForFight(before, $"kingdom tile fight {fight}");
                LevelRun run = LevelRun.Current;
                Assert.AreEqual(fight, MapBattle.Wedge);
                Assert.AreEqual(Carpenter, MapBattle.Target);
                Assert.AreEqual(fight == FightTuning.SiegeFight, MapBattle.IsSiege);
                Assert.AreEqual("carpenter", MapBattle.KingdomId);
                Assert.AreEqual(LevelCatalogue.FieldLevelId, SceneLoader.Current.OpenLevelId);

                if (fight == FightTuning.SiegeFight)
                {
                    // The seventh fight is the real siege: the roles are reversed and the hill must be broken.
                    yield return BreakTheHill(run, "carpenter", 1);
                }
                else
                {
                    Assert.IsFalse(run.IsSiege, $"fight {fight} is a defence fight");
                    yield return Win(run);
                }

                CampaignState saved = CampaignSave.LoadCurrent();
                ResultPanel result = Result();
                if (fight < FightTuning.SiegeFight)
                {
                    Assert.AreEqual(fight, saved.WinsOn(Carpenter));
                    Assert.IsFalse(saved.Owns(Carpenter), $"six wins do not claim a kingdom tile (fight {fight})");
                    Assert.AreEqual(0, saved.ThreadsCut);
                    Assert.IsTrue(result.NextFightShown);
                    Assert.AreEqual(fight == FightTuning.WedgesPerHex ? CampaignStrings.ToSiege : CampaignStrings.NextFight,
                        ButtonLabel(result, "_next"));
                    before = run;
                    Press(result, "_next");
                }
                else
                {
                    Assert.IsTrue(saved.Owns(Carpenter));
                    Assert.IsTrue(saved.SiegeWonOn(Carpenter));
                    CollectionAssert.Contains(saved.SeveredLinks, "carpenter");
                    CollectionAssert.AreEquivalent(new[] { "fire", "carpenter", "army" }, SaveStore.Data.unlockedKingdoms, "a siege opens no kingdom");
                    Assert.IsFalse(result.NextFightShown);
                    Press(result, "_backToMap");
                }
            }

            yield return WaitForMap();
            map = Map();
            Assert.AreEqual(HexStatus.Owned, map.StatusAt(Carpenter));
            Assert.AreEqual(1, map.State.ThreadsCut);
            Assert.AreEqual(Carpenter, map.Selected.Coord);
            StringAssert.Contains("The Carpenter Ants' thread is cut", PanelText(map));
            StringAssert.DoesNotContain("are free", PanelText(map), "nobody new was freed");
            Assert.AreEqual(CampaignStrings.Claimed, map.Panel.ActionText);
            Assert.IsFalse(map.Panel.ActionEnabled);
            Assert.IsFalse(MapBattle.Active, "leaving for the map ends the hand-off");

            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        // Rule changed 2026-12-09 (owner, three kingdoms): no siege frees a kingdom. A rival hill two steps
        // from the Dunes start (Fire, attacked by Army Ants) has its thread cut and nothing else opens; it was
        // "a locked kingdom's tile (Army) is freed by its siege". The six wedges are already won in the save;
        // only the siege is played.
        [UnityTest]
        public IEnumerator ARivalHillsSiege_CutsItsThread_AndOpensNoKingdom()
        {
            foreach (string id in CampaignRules.BootCampLevels) SaveStore.Data.RecordWin(id, 1f);
            ColonyGrowth.Refresh();
            SaveStore.Data.chosenKingdom = "army";
            SaveStore.Data.newKingdoms.Clear();
            var opened = new List<string>(SaveStore.Data.unlockedKingdoms);
            CollectionAssert.AreEquivalent(new[] { "fire", "carpenter", "army" }, opened);
            SaveStore.Save();

            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            var state = new CampaignState { Version = CampaignState.CurrentVersion, LayoutId = "handmade-v3" };
            state.ChooseStart(DunesStart);
            foreach (HexCoord owned in new[] { DunesStart, DunesDamage })
            {
                state.RecordWedge(owned, FightTuning.WedgesPerHex);
                state.Claim(owned);
            }

            state.RecordWedge(Fire, FightTuning.WedgesPerHex);
            Assert.IsTrue(CampaignSave.SaveCurrent(state), "the test campaign was not saved");
            yield return OpenMap();

            WorldMapScreen map = Map();
            Assert.AreEqual(HexStatus.Contested, map.StatusAt(Fire));
            Assert.IsTrue(map.Select(Fire));
            StringAssert.Contains("Cuts the Fire Ants' thread", PanelText(map));
            StringAssert.DoesNotContain("Frees", PanelText(map));
            Assert.IsTrue(map.Panel.ActionEnabled);
            LevelRun before = LevelRun.Current;
            map.PressAction();
            yield return WaitForFight(before, "the Fire tile's siege");
            Assert.IsTrue(MapBattle.IsSiege);
            yield return BreakTheHill(LevelRun.Current, "fire", 2);

            CampaignState saved = CampaignSave.LoadCurrent();
            Assert.IsTrue(saved.Owns(Fire));
            CollectionAssert.Contains(saved.SeveredLinks, "fire");
            CollectionAssert.AreEqual(opened, SaveStore.Data.unlockedKingdoms, "the siege opens no kingdom");
            CollectionAssert.IsEmpty(SaveStore.Data.newKingdoms, "and raises no New tag");
            Press(Result(), "_backToMap");

            yield return WaitForMap();
            map = Map();
            Assert.AreEqual(1, map.State.ThreadsCut);
            StringAssert.Contains("The Fire Ants' thread is cut", PanelText(map));
            StringAssert.DoesNotContain("are free", PanelText(map));
            Assert.IsEmpty(_errors, "errors were logged: " + string.Join(" | ", _errors));
        }

        // ---- Helpers --------------------------------------------------------------------------

        // Every line of text the side panel shows now.
        private static string PanelText(WorldMapScreen map)
        {
            var text = new System.Text.StringBuilder();
            foreach (TMPro.TMP_Text line in map.Panel.GetComponentsInChildren<TMPro.TMP_Text>(false))
            {
                text.AppendLine(line.text);
            }

            return text.ToString();
        }

        private static WorldMapScreen Map() => UnityEngine.Object.FindAnyObjectByType<WorldMapScreen>();

        private static ResultPanel Result() => UnityEngine.Object.FindAnyObjectByType<ResultPanel>();

        private static IEnumerator OpenMap()
        {
            SceneLoader.Current.OpenWorldMap();
            yield return WaitForMap();
        }

        private static IEnumerator WaitForMap()
        {
            yield return Until(() => Map() != null && Map().State != null && !SceneLoader.Current.Busy, 20f, "the world map did not open");
            yield return null;
        }

        private static IEnumerator WaitForFight(LevelRun before, string what)
        {
            yield return Until(() => LevelRun.Current != null && LevelRun.Current != before
                                     && LevelRun.Current.Outcome == RunOutcome.Playing && !SceneLoader.Current.Busy,
                30f, what + " did not start");
            yield return null;
            yield return null;
        }

        // The dev console's "Win level": ends the run as won, as if it had played out.
        private static IEnumerator Win(LevelRun run)
        {
            MethodInfo end = typeof(LevelRun).GetMethod("EndRunForDev", Hidden);
            Assert.IsNotNull(end, "LevelRun.EndRunForDev is gone");
            end.Invoke(run, new object[] { RunOutcome.Won });
            Assert.AreEqual(RunOutcome.Won, run.Outcome);
            yield return Until(() => Result() != null && ButtonShown(Result(), "_backToMap"), 5f, "the result panel did not show");
        }

        // Plays the siege for real: ants are mustered and charged until the enemy hill falls. The swarm
        // is given plenty of Honeydew: this test is about the campaign's flow, not the siege's balance.
        private static IEnumerator BreakTheHill(LevelRun run, string kingdomId, int step, int honeydew = 150)
        {
            SiegeDirector siege = SiegeDirector.Active;
            Assert.IsNotNull(siege, "fight 7 has a siege director");
            Assert.IsTrue(run.IsSiege);
            Assert.AreEqual(kingdomId, siege.Fight.KingdomId);
            Assert.AreEqual(step, siege.Fight.Step, "the tile's distance from the start hex");
            Assert.AreEqual(honeydew, run.Wallet.Honeydew.Amount, "a siege starts with 150 Honeydew, plus the owned hexes' bonus");
            Assert.AreEqual(siege.Tuning.Brood, siege.BroodLeft);
            Assert.AreEqual(0, run.Spawner.TotalWaves, "no waves in a siege");
            Assert.IsNotEmpty(siege.Defenders);

            run.Wallet.Honeydew.Set(4000);
            var bot = new SiegeBot(SiegeBot.Strategy.TanksThenDamage);
            Time.timeScale = 4f;
            float deadline = Time.time + siege.Tuning.TimerSeconds;
            float realDeadline = Time.realtimeSinceStartup + 120f;
            while (run.Outcome == RunOutcome.Playing && Time.time < deadline && Time.realtimeSinceStartup < realDeadline)
            {
                bot.Tick(run, siege);
                yield return null;
            }

            Assert.AreEqual(RunOutcome.Won, run.Outcome,
                $"the siege was not won: hill {run.Queen.CurrentHealth}/{run.Queen.MaxHealth}, {siege.SecondsLeft:0} s left, brood {siege.BroodLeft}");
            Assert.IsTrue(run.Queen.IsGameOver, "the enemy hill fell");
            yield return Until(() => Result() != null && ButtonShown(Result(), "_backToMap"), 5f, "the result panel did not show");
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

        private static string ButtonLabel(ResultPanel panel, string field)
        {
            return ButtonOf(panel, field).GetComponentInChildren<TMPro.TMP_Text>(true).text;
        }

        private static void Press(ResultPanel panel, string field)
        {
            Button button = ButtonOf(panel, field);
            Assert.IsTrue(button.gameObject.activeInHierarchy && button.interactable, $"{field} cannot be pressed");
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
