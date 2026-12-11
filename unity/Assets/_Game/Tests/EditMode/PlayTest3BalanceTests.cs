using System.IO;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Tutorial;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Play-test round 3 (2026-12-11, owner: "the siege mode needs to be easier and all of the other waves need to
    /// be harder / have more enemies"). These hold the numbers of that pass, so a change to one is made on purpose:
    /// the classic levels' bug counts, the wave assets against the Boot Camp plan, the smaller pay per kill, and
    /// the battle scene's copy of the siege numbers. The map's own numbers are held in CampaignContentTests and the
    /// hills in SiegeRulesTests.
    /// </summary>
    public class PlayTest3BalanceTests
    {
        private const string WaveFolder = "Assets/_Game/Features/Enemies/Data/";
        private const string EnemyFolder = "Assets/_Game/Features/Enemies/Prefabs/";
        private const string BattleScene = "Assets/_Game/Scenes/Levels/L10_Field/L10_Field_Gameplay.unity";

        // Before: First Dig 3/11/16, Know Your Ants 7/16/8/17, Weather the Hill 6/8/11/15, Royal Decree 10/12/9,
        // Meadow 5/13/7/8/7/12/12/14/23/36.
        [TestCase("L00_TutorialHill", new[] { 3, 13, 19 })]
        [TestCase("B2_KnowYourAnts", new[] { 9, 22, 11, 25 })]
        [TestCase("B3_WeatherTheHill", new[] { 7, 11, 14, 21 })]
        [TestCase("B4_RoyalDecree", new[] { 13, 17, 13 })]
        [TestCase("L01_Meadow", new[] { 6, 17, 9, 11, 9, 16, 18, 20, 34, 53 })]
        public void ClassicLevel_SendsItsRaisedWaves(string level, int[] counts)
        {
            var data = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>(WaveFolder + level + "_Waves.asset");
            Assert.IsNotNull(data, level);
            Assert.AreEqual(counts.Length, data.waves.Count, level + ": waves");
            for (int w = 0; w < counts.Length; w++)
            {
                Assert.AreEqual(counts[w], data.waves[w].enemies.Count, $"{level} wave {w + 1}");
                foreach (EnemySpawnEntry entry in data.waves[w].enemies)
                {
                    Assert.IsNotNull(entry.enemyPrefab, $"{level} wave {w + 1} has an entry with no bug");
                }
            }
        }

        [Test]
        public void FirstDig_IsRaisedLeast()
        {
            // The first lesson stays gentle: 30 bugs to 35 (+17%), and its first wave is untouched.
            BootCampPlan.Level first = BootCampPlan.Levels[0];
            int total = 0;
            for (int w = 1; w <= first.Waves.Length; w++)
            {
                total += first.EnemiesIn(w);
            }

            Assert.AreEqual(35, total);
            Assert.AreEqual(3, first.EnemiesIn(1));
            Assert.AreEqual(2.6f, first.Waves[0][0].Delay, 1e-5f, "wave 1: one bug at a time");
        }

        // The builders are frozen, so the assets are edited by hand: they must still say what the plan says.
        [Test]
        public void BootCampWaveAssets_CarryThePlansNumbers()
        {
            foreach (BootCampPlan.Level level in BootCampPlan.Levels)
            {
                var data = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>(WaveFolder + level.Id + "_Waves.asset");
                Assert.IsNotNull(data, level.Id);
                Assert.AreEqual(level.Waves.Length, data.waves.Count, level.Id + ": waves");
                for (int w = 0; w < level.Waves.Length; w++)
                {
                    int at = 0;
                    foreach (BootCampPlan.Group group in level.Waves[w])
                    {
                        for (int i = 0; i < group.Count; i++, at++)
                        {
                            Assert.Less(at, data.waves[w].enemies.Count, $"{level.Id} wave {w + 1} is short");
                            EnemySpawnEntry entry = data.waves[w].enemies[at];
                            Assert.AreEqual(group.Prefab, entry.enemyPrefab != null ? entry.enemyPrefab.name : null, $"{level.Id} wave {w + 1}, bug {at + 1}");
                            Assert.AreEqual(group.Delay, entry.delayBeforeNext, 1e-4f, $"{level.Id} wave {w + 1}, bug {at + 1}: gap");
                        }
                    }

                    Assert.AreEqual(at, data.waves[w].enemies.Count, $"{level.Id} wave {w + 1} is long");
                }
            }
        }

        // More bugs must not mean much more Honeydew: the common bugs pay about a fifth less.
        // Before: 5, 6, 8, 8, 12. The cheapest (Scarab, Mantis Spawn: 2) and the bosses are unchanged.
        [TestCase("Enemy_Basic", 4)]
        [TestCase("Enemy_Silverfish", 5)]
        [TestCase("Enemy_Wasp", 6)]
        [TestCase("Enemy_RollyPolly", 6)]
        [TestCase("Enemy_RhinoBeetle", 10)]
        [TestCase("Enemy_Scarab", 2)]
        [TestCase("Enemy_MantisSpawn", 2)]
        public void ACommonBug_PaysItsTrimmedBounty(string prefab, int honeydew)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyFolder + prefab + ".prefab");
            Assert.IsNotNull(asset, prefab);
            var bounty = asset.GetComponent<Bounty>();
            Assert.IsNotNull(bounty, prefab + " has no Bounty");
            Assert.AreEqual(honeydew, new SerializedObject(bounty).FindProperty("_honeydew").intValue);
        }

        // The battle scene keeps its own copy of the siege numbers; it must match the code's.
        [Test]
        public void TheBattleScene_CarriesTheSiegeNumbersOfTheCode()
        {
            var tuning = new HoldTheHill.Features.Siege.SiegeTuning();
            string scene = File.ReadAllText(BattleScene);
            StringAssert.Contains($"HillHealthBase: {tuning.HillHealthBase}", scene);
            StringAssert.Contains($"HillHealthPerStep: {tuning.HillHealthPerStep}", scene);
            StringAssert.Contains("MoonHillFactor: " + tuning.MoonHillFactor.ToString(System.Globalization.CultureInfo.InvariantCulture), scene);
            StringAssert.Contains("FirstChargeGraceSeconds: " + tuning.FirstChargeGraceSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture), scene);
            StringAssert.Contains("TimerSeconds: " + tuning.TimerSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture), scene);
        }
    }
}
