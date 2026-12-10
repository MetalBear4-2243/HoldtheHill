#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The kingdom rosters through the real scenes (12-09): a map fight sells the leading kingdom's towers
    /// and no others, in that kingdom's art and in roster order; with no kingdom chosen the level keeps its
    /// own list. The save is reset for each test and put back.
    /// </summary>
    public class KingdomRosterPlayTests
    {
        private const int FrameCap = 1200;
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";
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
            HoldTheHill.Features.PowerUps.PowerUpTeaching.FightAllows = null;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("KingdomRosterPlayTests_Clean");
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

        [UnityTest]
        public IEnumerator MapFight_LedByArmy_SellsExactlyItsRoster_InArmyArt()
        {
            yield return OpenNest();
            Lead("army");
            MapBattle.Load(SceneLoader.Current, LevelCatalogue.FieldLevelId, NormalFight());
            yield return WaitForRun();

            KingdomData army = Kingdoms().Find("army");
            TowerPlacer placer = LevelRun.Current.Placer;
            AssertSells(placer, army);
            yield return null;
            yield return null;
            AssertShopShows(army);

            // Every tower built wears Army's art of its roster class, at its Army name.
            for (int i = 0; i < army.TowerRoster.Count; i++)
            {
                Tower tower = placer.PlaceFree(i, FreeCell(placer));
                Assert.IsNotNull(tower, $"offer {i} could not be built");
                yield return null;
                KingdomTowerArt.Entry shown = tower.GetComponent<KingdomTowerSkin>().Shown;
                Assert.AreSame(army.TowerArt.FindClass(army.TowerRoster[i].ArtClass), shown, $"offer {i} wears another art");
                Assert.AreEqual(army.TowerRoster[i].DisplayName, shown.DisplayName);
            }
        }

        [UnityTest]
        public IEnumerator ClassicLevel_LedByCarpenter_SellsItsRoster()
        {
            yield return OpenNest();
            Lead("carpenter");
            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return WaitForRun();

            AssertSells(LevelRun.Current.Placer, Kingdoms().Find("carpenter"));
        }

        [UnityTest]
        public IEnumerator WithNoKingdomChosen_TheLevelKeepsItsOwnList_InThePlainSet()
        {
            yield return OpenNest();
            Assert.IsFalse(ColonyGrowth.HasChosen);
            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return WaitForRun();

            TowerPlacer placer = LevelRun.Current.Placer;
            Assert.AreEqual(8, placer.OfferList.Count, "The scene's own eight towers.");
            Tower tower = placer.PlaceFree(0, FreeCell(placer));
            yield return null;
            KingdomRoster kingdoms = Kingdoms();
            Assert.AreSame(kingdoms.PlainTowerArt.Find(placer.OfferList[0].Data), tower.GetComponent<KingdomTowerSkin>().Shown);
        }

        // ---- Helpers --------------------------------------------------------------------------

        internal static KingdomRoster Kingdoms()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.IsNotNull(roster);
            return roster;
        }

        /// <summary>Opens <paramref name="kingdomId"/> in the test save and makes it the chosen kingdom.</summary>
        internal static void Lead(string kingdomId)
        {
            SaveData data = SaveStore.Data;
            if (data.unlockedKingdoms == null)
            {
                data.unlockedKingdoms = new List<string>();
            }

            if (!data.unlockedKingdoms.Contains(kingdomId))
            {
                data.unlockedKingdoms.Add(kingdomId);
            }

            data.chosenKingdom = kingdomId;
            SaveStore.Save();
            Assert.IsTrue(ColonyGrowth.HasChosen, $"{kingdomId} could not be chosen");
            Assert.AreEqual(kingdomId, ColonyGrowth.Chosen);
        }

        internal static void AssertSells(TowerPlacer placer, KingdomData kingdom)
        {
            Assert.Greater(kingdom.TowerRoster.Count, 0, $"{kingdom.Id} has no roster");
            Assert.AreEqual(kingdom.TowerRoster.Count, placer.OfferList.Count, $"{kingdom.Id}: the level sells another number of towers");
            for (int i = 0; i < kingdom.TowerRoster.Count; i++)
            {
                Assert.AreSame(kingdom.TowerRoster[i].Data, placer.OfferList[i].Data, $"offer {i}");
                Assert.AreSame(kingdom.TowerRoster[i].Prefab, placer.OfferList[i].Prefab, $"offer {i}");
            }
        }

        // The shop's visible cards are the roster's towers, left to right in roster order.
        internal static void AssertShopShows(KingdomData kingdom)
        {
            var shown = new List<TowerCardUI>();
            foreach (TowerCardUI card in UnityEngine.Object.FindObjectsByType<TowerCardUI>(FindObjectsInactive.Exclude))
            {
                shown.Add(card);
            }

            shown.Sort((a, b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
            Assert.AreEqual(kingdom.TowerRoster.Count, shown.Count, "The shop shows another number of cards.");
            for (int i = 0; i < shown.Count; i++)
            {
                Assert.AreSame(kingdom.TowerRoster[i].Data, shown[i].towerData, $"card {i + 1}");
            }
        }

        internal static Vector2Int FreeCell(TowerPlacer placer)
        {
            RectInt area = placer.BuildArea;
            for (int y = area.yMin; y < area.yMax; y++)
            {
                for (int x = area.xMin; x < area.xMax; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (placer.IsFree(cell))
                    {
                        return cell;
                    }
                }
            }

            Assert.Fail("No free cell on the map.");
            return default;
        }

        internal static IEnumerator OpenNest()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);
        }

        internal static IEnumerator WaitForRun()
        {
            float deadline = Time.realtimeSinceStartup + 30f;
            while (!(LevelRun.Current != null && LevelRun.Current.Outcome == RunOutcome.Playing && !SceneLoader.Current.Busy))
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "the level did not start");
                yield return null;
            }

            yield return null;
            yield return null;
        }

        // Two waves of one basic enemy.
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
            return FightRequest.ForRegion(Target, region, false, 1, BuffTotals.None);
        }

        private static Wave OneEnemy(GameObject prefab)
        {
            var wave = new Wave { waveName = "Test wave" };
            wave.enemies.Add(new EnemySpawnEntry { enemyPrefab = prefab, delayBeforeNext = 0f });
            return wave;
        }
    }
}
#endif
