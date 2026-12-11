#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.PowerUps;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// One real level (Meadow, loaded through Bootstrap): every power-up is dropped, collected and
    /// used, and every hazard prefab, old and new, is spawned and left to run its course. Any error
    /// in the log fails the test. Waits are on the game clock, not on frames: batch frames are tiny.
    /// Editor only: prefabs are loaded through the AssetDatabase.
    /// </summary>
    public class BetaPowerUpsHazardsSmokeTests
    {
        private const string LevelId = "L01_Meadow";
        private const int FrameCap = 6000;
        private const string TowerPrefab = "Assets/_Game/Features/Towers/Prefabs/Tower_Ant.prefab";
        private const string EnemyPrefab = "Assets/_Game/Features/Enemies/Prefabs/Enemy_Basic.prefab";
        private const string HazardFolder = "Assets/_Game/Features/Hazards/Prefabs/";

        private static readonly string[] HazardPrefabs =
        {
            "Hazard_DiatomaceousEarth", "Hazard_PesticideHuman", "Hazard_BirdShadow", "Hazard_WaspStinger",
            "Hazard_WindGust", "Hazard_SapDrip", "Hazard_Sunbeam", "Hazard_Eclipse", "Hazard_SandPit",
        };

        private readonly List<HazardNotice> _warnings = new List<HazardNotice>();
        private readonly List<HazardNotice> _started = new List<HazardNotice>();
        private byte[] _savedSave;
        private byte[] _savedSaveBackup;

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            SaveFile save = SaveStore.File;
            _savedSave = File.Exists(save.Path) ? File.ReadAllBytes(save.Path) : null;
            _savedSaveBackup = File.Exists(save.BackupPath) ? File.ReadAllBytes(save.BackupPath) : null;
            save.ResetToNew();
            _warnings.Clear();
            _started.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            HazardAnnouncer.HazardWarning -= _warnings.Add;
            HazardAnnouncer.HazardStarted -= _started.Add;
            Time.timeScale = 1f;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("BetaPowerUpsHazardsSmoke_Clean");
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

        [UnityTest]
        public IEnumerator EveryPowerUpAndEveryHazard_RunsInALevel_WithoutErrors()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            SceneLoader.Current.LoadLevel(LevelId);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
            yield return NestSceneTestKit.WaitFor(() => LevelRun.Current != null, FrameCap, "The level's run never started");
            yield return null;

            LevelRun run = LevelRun.Current;
            LevelPowerUps powerUps = run.PowerUps;
            Assert.IsNotNull(powerUps, "The level has no power-ups object.");
            Queen queen = Object.FindAnyObjectByType<Queen>();
            Assert.IsNotNull(queen, "The level has no Queen.");

            // A tower and two bugs of our own, away from the road's start, so nothing depends on a wave.
            Tower tower = Spawn<Tower>(TowerPrefab, new Vector3(3f, 0f, 0f));
            BasicEnemy bugA = Spawn<BasicEnemy>(EnemyPrefab, new Vector3(-3f, 2f, 0f));
            BasicEnemy bugB = Spawn<BasicEnemy>(EnemyPrefab, new Vector3(-4f, 2f, 0f));
            yield return null;
            Assert.IsTrue(EnemyRegistry.Contains(bugA), "The test's bug is not in the registry.");

            // ---- power-ups: drop, collect, use, one by one ----
            var used = new List<PowerUpKind>();
            powerUps.Used += used.Add;
            var spot = new Vector3(0f, -4f, 0f);

            // Swarm Frenzy
            yield return DropAndCollect(powerUps, PowerUpKind.SwarmFrenzy, spot);
            run.UsePowerUp();
            Assert.IsTrue(powerUps.FrenzyActive, "Swarm Frenzy did not start.");
            Assert.Greater(TowerTempo.FrenzyFactor, 1f);

            // Royal Gift: the slot starts and stops the tower pick (a real gift needs a placed tower).
            yield return DropAndCollect(powerUps, PowerUpKind.RoyalGift, spot);
            run.UsePowerUp();
            Assert.IsTrue(powerUps.PickingGiftTarget, "Royal Gift did not ask for a tower.");
            run.UsePowerUp();
            Assert.IsFalse(powerUps.PickingGiftTarget);
            Assert.AreEqual(PowerUpKind.RoyalGift, powerUps.Slot.Take());

            // Royal Jelly
            queen.TakeDamage(30.0);
            double hurt = queen.CurrentHealth;
            yield return DropAndCollect(powerUps, PowerUpKind.RoyalJelly, spot);
            run.UsePowerUp();
            Assert.AreEqual(hurt + powerUps.Settings.JellyHeal, queen.CurrentHealth, 1e-6, "Royal Jelly did not heal the Queen.");

            // Sticky Flood
            yield return DropAndCollect(powerUps, PowerUpKind.StickyFlood, spot);
            run.UsePowerUp();
            Assert.AreEqual(powerUps.Settings.FloodSlow, bugA.SpeedMultiplier, 1e-4f, "Sticky Flood did not slow the bug.");
            Assert.AreEqual(powerUps.Settings.FloodSlow, bugB.SpeedMultiplier, 1e-4f);

            // Acid Rain
            double healthBefore = bugA.CurrentHealth;
            yield return DropAndCollect(powerUps, PowerUpKind.AcidRain, spot);
            run.UsePowerUp();
            Assert.IsTrue(bugA == null || bugA.IsDead || bugA.CurrentHealth < healthBefore, "Acid Rain did not hurt the bug.");

            // Hard Shell
            yield return DropAndCollect(powerUps, PowerUpKind.HardShell, spot);
            run.UsePowerUp();
            Assert.IsTrue(powerUps.ShellActive, "Hard Shell did not start.");
            tower.Stun(3f);
            tower.Miss(3f);
            Assert.IsFalse(tower.IsStunned, "A shelled tower was stunned.");
            Assert.IsFalse(tower.IsMissing, "A shelled tower was made to miss.");

            powerUps.Used -= used.Add;
            CollectionAssert.AreEqual(
                new[] { PowerUpKind.SwarmFrenzy, PowerUpKind.RoyalJelly, PowerUpKind.StickyFlood, PowerUpKind.AcidRain, PowerUpKind.HardShell },
                used, "Each used power-up reports itself once.");
            Assert.Greater(Object.FindObjectsByType<PowerUpFx>().Length, 0, "No use effect was shown.");

            // The shell ends by the clock; the hazards below must land on a bare colony.
            Tower.HazardImmuneUntil = 0f;

            // ---- hazards: every prefab, on the tower, left to run out ----
            HazardAnnouncer.HazardWarning += _warnings.Add;
            HazardAnnouncer.HazardStarted += _started.Add;
            var live = new List<GameObject>();
            for (int i = 0; i < HazardPrefabs.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HazardFolder + HazardPrefabs[i] + ".prefab");
                Assert.IsNotNull(prefab, HazardPrefabs[i] + ".prefab is missing.");
                // The bird strikes two cells away, so the tower stands to meet the others.
                Vector3 where = HazardPrefabs[i] == "Hazard_BirdShadow" ? new Vector3(-2f, -3f, 0f) : tower.transform.position;
                live.Add(Object.Instantiate(prefab, where, Quaternion.identity));
            }

            yield return null;
            yield return null;
            Assert.AreEqual(HazardPrefabs.Length, _warnings.Count, "Every hazard names itself when its warning starts.");
            for (int i = 0; i < _warnings.Count; i++)
            {
                Assert.IsNotEmpty(_warnings[i].Name);
                Assert.IsNotEmpty(_warnings[i].Answer);
                Assert.IsNotEmpty(_warnings[i].IconKey);
            }
            // With the HUD loaded, the rail's forecast shows the warning and the stand-in banner stays off.
            if (HazardAnnouncer.ShowOwnBanner)
            {
                Assert.Greater(HazardWarningBanner.LiveCount, 0, "No warning banner is up.");
            }
            else
            {
                Assert.IsTrue(HoldTheHill.Features.UI.RailFeed.HazardAnnounced, "The rail's forecast shows no warning.");
                Assert.AreEqual(0, HazardWarningBanner.LiveCount, "The stand-in banner is up beside the rail's forecast.");
            }
            StringAssert.Contains("burrow", BannerTextFor(HazardKind.Pesticide), "The pesticide warning does not say to burrow.");

            // Faster, so the longest hazard (the dust: 13.5 s) is over in a few real seconds.
            Time.timeScale = 8f;
            float eclipseAt = Time.time + 4f;
            yield return new WaitUntil(() => Time.time >= eclipseAt);
            Assert.AreEqual(4f * 0.75f, HoldTheHill.Core.Stats.Stats.Get(HoldTheHill.Core.Stats.StatId.TowerRange, 4f), 1e-3f,
                "The eclipse did not shorten reach.");
            Assert.IsTrue(tower.IsMissing || tower.IsStunned, "No hazard touched the tower.");
            Assert.IsNotNull(Object.FindAnyObjectByType<SapPuddle>(), "The Sap Drip left no puddle.");

            float deadline = Time.time + 30f;
            yield return new WaitUntil(() => AllGone(live) || Time.time >= deadline);
            Time.timeScale = 1f;
            Assert.IsTrue(AllGone(live), "A hazard never finished.");
            Assert.AreEqual(HazardPrefabs.Length, _started.Count, "Every hazard reports the moment it lands.");
            Assert.AreEqual(4f, HoldTheHill.Core.Stats.Stats.Get(HoldTheHill.Core.Stats.StatId.TowerRange, 4f), 1e-3f,
                "Reach did not come back after the eclipse.");
        }

        private IEnumerator DropAndCollect(LevelPowerUps powerUps, PowerUpKind kind, Vector3 spot)
        {
            PowerUpPickup pickup = powerUps.Drop(kind, spot);
            Assert.IsNotNull(pickup);
            StringAssert.Contains(PowerUpStrings.Name(kind), pickup.TagText, "The drop does not wear its name.");
            StringAssert.Contains(PowerUpStrings.ClickToCollect, pickup.TagText, "The drop does not say it can be clicked.");
            yield return null;
            Assert.IsTrue(powerUps.ClickAt(spot), "A click on the drop was not taken.");
            Assert.AreEqual(kind, powerUps.Slot.Held, "The drop did not reach the slot.");
            yield return null;
        }

        private static string BannerTextFor(HazardKind kind)
        {
            return HazardWarningBanner.TextFor(HazardStrings.Name(kind), HazardStrings.Answer(kind), 2);
        }

        private static bool AllGone(List<GameObject> objects)
        {
            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] != null)
                {
                    return false;
                }
            }

            return true;
        }

        private static T Spawn<T>(string path, Vector3 where) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path + " is missing.");
            T made = Object.Instantiate(prefab, where, Quaternion.identity).GetComponent<T>();
            Assert.IsNotNull(made, path + " has no " + typeof(T).Name);
            return made;
        }
    }
}
#endif
