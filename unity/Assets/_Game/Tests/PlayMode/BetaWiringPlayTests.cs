#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The joins between the Beta packages, in real scenes (Bootstrap, the UI scene, a level): a hazard's
    /// own warning reaches the rail's forecast and the Queen's speech line while the stand-in banner
    /// stays off; the drop roll reads the lessons; a win on a listed level offers the next one and the
    /// button opens it. Lessons are kept in memory, so no name card holds the clock and the save file's
    /// lessons are not touched.
    /// </summary>
    public class BetaWiringPlayTests
    {
        private const int FrameCap = 6000;

        private sealed class MemoryStore : ILessonStore
        {
            public readonly HashSet<string> Seen = new HashSet<string>();
            public bool SeenAll;

            public bool HasLesson(string key) => SeenAll || Seen.Contains(key);

            public bool HasCard(string key) => SeenAll || Seen.Contains(key);

            public void AddLesson(string key) => Seen.Add(key);

            public void AddCard(string key) => Seen.Add(key);
        }

        private byte[] _savedSave;
        private byte[] _savedSaveBackup;
        private MemoryStore _store;
        private readonly List<string> _answers = new List<string>();

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            SaveFile save = SaveStore.File;
            _savedSave = File.Exists(save.Path) ? File.ReadAllBytes(save.Path) : null;
            _savedSaveBackup = File.Exists(save.BackupPath) ? File.ReadAllBytes(save.BackupPath) : null;
            save.ResetToNew();
            _store = new MemoryStore { SeenAll = true };
            Lessons.Store = _store;
            _answers.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            RailHazardForecast.AnswerRequested -= _answers.Add;
            Time.timeScale = 1f;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("BetaWiringPlay_Clean");
            Lessons.Store = null;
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

        private static IEnumerator LoadLevel(string levelId)
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            SceneLoader.Current.LoadLevel(levelId);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null, FrameCap, "The level's run never started");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AHazardsWarning_ReachesTheRailAndTheQueen_AndTheBannerStaysOff()
        {
            yield return LoadLevel("L01_Meadow");

            Assert.IsNotNull(Object.FindAnyObjectByType<RailHazardForecast>(), "The UI scene has no hazard forecast.");
            Assert.IsFalse(HazardAnnouncer.ShowOwnBanner, "The rail shows warnings, so the map banner must be off.");
            Assert.IsNotNull(PowerUpTeaching.IsTaught, "Nobody feeds the drop roll's 'taught' rule.");

            RailHazardForecast.AnswerRequested += _answers.Add;
            Assert.IsFalse(RailFeed.HazardAnnounced);

            HazardAnnouncer.Warn(HazardKind.Bird, 3f, Vector3.zero);

            Assert.IsTrue(RailFeed.HazardAnnounced, "The warning did not reach the rail.");
            Assert.AreEqual(HazardStrings.Name(HazardKind.Bird), RailFeed.HazardName);
            Assert.AreEqual(Time.time + 3f, RailFeed.HazardStartsAt, 0.01f);
            Assert.AreEqual(1, _answers.Count, "The answer line was not raised once.");
            StringAssert.Contains(HazardStrings.Answer(HazardKind.Bird), _answers[0]);
            Assert.AreEqual(0, Object.FindObjectsByType<HazardWarningBanner>(FindObjectsSortMode.None).Length, "The stand-in banner still shows.");

            // The same hazard again straight away (a volley of stingers) is shown but not said twice.
            HazardAnnouncer.Warn(HazardKind.Bird, 3f, Vector3.zero);
            Assert.AreEqual(1, _answers.Count);

            // Rotten Honeydew announces itself when it is dropped.
            var drops = Object.FindAnyObjectByType<HoldTheHill.Features.HoneydewDrops.LevelHoneydewDrops>();
            Assert.IsNotNull(drops, "The Meadow has no Honeydew drops object.");
            drops.Drop(new Vector3(0f, -3f, 0f), rotten: true);
            Assert.AreEqual(HazardStrings.Name(HazardKind.RottenHoneydew), RailFeed.HazardName);
        }

        [UnityTest]
        public IEnumerator TheForecast_FollowsAScheduleSetAtRunTime()
        {
            yield return LoadLevel("L01_Meadow");

            HazardScheduler scheduler = Object.FindAnyObjectByType<HazardScheduler>();
            Assert.IsNotNull(scheduler);
            GameObject gust = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Features/Hazards/Prefabs/Hazard_WindGust.prefab");
            Assert.IsNotNull(gust);
            scheduler.SetSchedule(new[]
            {
                new LevelHazardSchedule.Entry { Wave = 1, Delay = 500f, Hazard = gust, Position = Vector2.zero },
            });

            TMPro.TMP_Text line = ForecastLine();
            Assert.IsNotNull(line, "The forecast block has no line.");
            yield return null;
            yield return null;
            StringAssert.Contains(HazardStrings.Name(HazardKind.WindGust), line.text, "The forecast does not show the run-time schedule.");

            scheduler.SetSchedule(new LevelHazardSchedule.Entry[0]);
            yield return null;
            yield return null;
            Assert.AreEqual(FrameStrings.HazardClear, line.text, "An empty run-time schedule should read as clear skies.");
        }

        private static TMPro.TMP_Text ForecastLine()
        {
            foreach (RectTransform rect in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rect.name == BootCampPlan.ForecastBlock)
                {
                    Transform line = rect.Find("Line");
                    return line != null ? line.GetComponent<TMPro.TMP_Text>() : null;
                }
            }

            return null;
        }

        [UnityTest]
        public IEnumerator AWinOnAListedLevel_OffersTheNextOne_AndTheButtonOpensIt()
        {
            yield return LoadLevel("B3_WeatherTheHill");

            ResultPanel panel = Object.FindAnyObjectByType<ResultPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(panel);
            Assert.IsNull(panel.NextLevelId, "Next Level shows before the run is over.");

            EndRun(RunOutcome.Won);
            yield return null;
            Assert.AreEqual("B4_RoyalDecree", panel.NextLevelId, "A win on B3 should offer B4.");

            Button("Next Level").onClick.Invoke();
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => SceneLoader.Current.OpenLevelId == "B4_RoyalDecree" && LevelRun.Current != null,
                FrameCap, "Next Level did not open Royal Decree");
            yield return null;

            // A loss offers no next level.
            EndRun(RunOutcome.Lost);
            yield return null;
            Assert.IsNull(panel.NextLevelId, "A lost run must not offer the next level.");
        }

        [UnityTest]
        public IEnumerator AWinOnTheLastLevel_OffersNoNextLevel()
        {
            yield return LoadLevel("L01_Meadow");
            ResultPanel panel = Object.FindAnyObjectByType<ResultPanel>(FindObjectsInactive.Include);
            EndRun(RunOutcome.Won);
            yield return null;
            Assert.IsNull(panel.NextLevelId);
        }

        [UnityTest]
        public IEnumerator BootCampLevels_ShareThePowerUpSettings_AndOnlyRoyalDecreeDrops()
        {
            yield return LoadLevel("B4_RoyalDecree");
            LevelPowerUps b4 = LevelRun.Current.PowerUps;
            Assert.AreEqual(0.25f, b4.DropChance, 1e-4f, "Royal Decree's drop chance.");
            Assert.AreEqual("PowerUpSettings", b4.Settings.name, "Boot Camp must read the one settings asset.");

            SceneLoader.Current.LoadLevel("L00_TutorialHill");
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => SceneLoader.Current.OpenLevelId == "L00_TutorialHill" && LevelRun.Current != null,
                FrameCap, "First Dig did not open");
            yield return null;
            Assert.AreEqual(0f, LevelRun.Current.PowerUps.DropChance, 1e-6f, "First Dig drops nothing.");
        }

        // The dev console's "Win level" / "Lose level" (internal to the game assembly).
        private static void EndRun(RunOutcome outcome)
        {
            typeof(LevelRun).GetMethod("EndRunForDev", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(LevelRun.Current, new object[] { outcome });
        }

        private static UnityEngine.UI.Button Button(string name)
        {
            foreach (UnityEngine.UI.Button button in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (button.name == name)
                {
                    return button;
                }
            }

            Assert.Fail($"No button named '{name}'.");
            return null;
        }
    }
}
#endif
