using System.Collections.Generic;
using System.Linq;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    /// <summary>
    /// Checks the assets Build World Map writes, not code: the hand-made board, its regions and their waves.
    /// </summary>
    public class WorldMapContentTests
    {
        private const string DataFolder = "Assets/_Game/Features/WorldMap/Data";
        private const string EnemyFolder = "Assets/_Game/Features/Enemies/Prefabs";

        private static MapLayout LoadLayout()
        {
            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>($"{DataFolder}/Map_Handmade.asset");
            Assert.That(layout, Is.Not.Null, "Map_Handmade is missing: run Tools > Hold the Hill > World Map > Build World Map.");
            return layout;
        }

        private static RegionData LoadRegion(string name)
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionData>($"{DataFolder}/Region_{name}.asset");
            Assert.That(region, Is.Not.Null, $"Region_{name} is missing.");
            return region;
        }

        private static HexEntry TheMoon(MapLayout layout)
        {
            List<HexEntry> moons = layout.Hexes.Where(e => e.Kind == HexKind.Moon).ToList();
            Assert.That(moons, Has.Count.EqualTo(1), "The board has exactly one Moon hex.");
            return moons[0];
        }

        [Test]
        public void ThreeRegions_EachHasOneStartAndOneBoss()
        {
            MapLayout layout = LoadLayout();
            List<IGrouping<RegionData, HexEntry>> regions = layout.Hexes
                .Where(e => e.Kind != HexKind.Moon)
                .GroupBy(e => e.Region)
                .ToList();

            Assert.That(regions, Has.Count.EqualTo(3));
            foreach (IGrouping<RegionData, HexEntry> region in regions)
            {
                Assert.That(region.Key, Is.Not.Null, "Every hex except the Moon belongs to a region.");
                Assert.That(region.Count(e => e.Kind == HexKind.Start), Is.EqualTo(1), $"{region.Key.name} starts");
                Assert.That(region.Count(e => e.Kind == HexKind.Boss), Is.EqualTo(1), $"{region.Key.name} bosses");
            }
        }

        [Test]
        public void MoonIsOneHex_InACorner()
        {
            MapLayout layout = LoadLayout();
            HexEntry moon = TheMoon(layout);
            Assert.That(moon.Region, Is.Null);

            // A corner hex of a hex-row board has at most three neighbours on the board; an edge hex has four.
            int neighboursOnBoard = HexGrid.Neighbours(moon.Coord).Count(n => layout.Find(n) != null);
            Assert.That(neighboursOnBoard, Is.LessThanOrEqualTo(3), $"The Moon at {moon.Coord} is not in a corner.");
        }

        [Test]
        public void EveryStart_AtLeast5FromMoon()
        {
            MapLayout layout = LoadLayout();
            HexEntry moon = TheMoon(layout);
            foreach (HexEntry start in MapRules.StartHexes(layout))
            {
                Assert.That(HexGrid.Distance(start.Coord, moon.Coord), Is.GreaterThanOrEqualTo(5),
                    $"The {start.Region.name} start at {start.Coord}");
            }
        }

        [TestCase("Garden")]
        [TestCase("Swamp")]
        [TestCase("Dunes")]
        public void NormalWaves_ContainNoQueenMantis(string regionName)
        {
            RegionData region = LoadRegion(regionName);
            Assert.That(region.NormalWaves, Is.Not.Null);
            Assert.That(region.NormalWaves.waves, Is.Not.Empty);
            foreach (Wave wave in region.NormalWaves.waves)
            {
                foreach (EnemySpawnEntry entry in wave.enemies)
                {
                    Assert.That(entry.enemyPrefab, Is.Not.Null, $"{region.NormalWaves.name} {wave.waveName}");
                    Assert.That(entry.enemyPrefab.GetComponent<QueenMantisBoss>(), Is.Null,
                        $"{region.NormalWaves.name} {wave.waveName} has a Queen Mantis.");
                }
            }
        }

        [TestCase("Garden")]
        [TestCase("Swamp")]
        [TestCase("Dunes")]
        public void NormalWaves_KeepMeadowPacing_NoMoreTypesPerWaveThanTheSource(string regionName)
        {
            RegionData region = LoadRegion(regionName);
            var meadow = AssetDatabase.LoadAssetAtPath<MapWaveDataSO>("Assets/_Game/Features/Enemies/Data/L01_Meadow_Waves.asset");
            Assert.That(meadow, Is.Not.Null);
            Assert.That(region.NormalWaves.waves, Has.Count.EqualTo(meadow.waves.Count));

            for (int w = 0; w < meadow.waves.Count; w++)
            {
                int source = meadow.waves[w].enemies
                    .Where(e => e.enemyPrefab != null && e.enemyPrefab.GetComponent<QueenMantisBoss>() == null)
                    .Select(e => e.enemyPrefab).Distinct().Count();
                int copy = region.NormalWaves.waves[w].enemies.Select(e => e.enemyPrefab).Distinct().Count();
                Assert.That(copy, Is.LessThanOrEqualTo(source), $"{region.NormalWaves.name} {region.NormalWaves.waves[w].waveName}");
            }
        }

        [TestCase("Garden", "Enemy_QueenMantis", 1f)]
        [TestCase("Swamp", "Enemy_Centipede", 1f)]
        [TestCase("Dunes", "Enemy_RhinoBeetle", 3f)]
        public void BossWaves_EndWithTheBoss(string regionName, string bossPrefab, float bossHealthFactor)
        {
            RegionData region = LoadRegion(regionName);
            var boss = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{bossPrefab}.prefab");
            Assert.That(boss, Is.Not.Null);
            Assert.That(region.BossWaves, Is.Not.Null);
            Assert.That(region.BossWaves.waves, Has.Count.EqualTo(region.NormalWaves.waves.Count));

            Wave last = region.BossWaves.waves[region.BossWaves.waves.Count - 1];
            Assert.That(last.enemies[last.enemies.Count - 1].enemyPrefab, Is.SameAs(boss));
            Assert.That(region.BossHealthFactor, Is.EqualTo(bossHealthFactor));
        }
    }
}
