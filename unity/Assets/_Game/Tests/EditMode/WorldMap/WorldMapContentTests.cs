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
        // Rule changed 2026-12-08 (owner, five kingdoms): on the 6 x 4 board the owner chose, the Dunes start is
        // 3 steps from the Moon (the Swamp's is 5, the Garden's 6). The old rule was "every start is at least 5
        // steps from the Moon", so that the Moon's fights were far fights. That is now kept by the plan, not by
        // the distance: the Moon is fought at step 6 or more from every start (FightTuning.MoonMinStep), and it
        // stays shut until three threads are cut.
        public void EveryStart_FightsTheMoonAsAFarHex_AndIsAtLeast3StepsFromIt()
        {
            MapLayout layout = LoadLayout();
            HexEntry moon = TheMoon(layout);
            foreach (HexEntry start in MapRules.StartHexes(layout))
            {
                int steps = HexGrid.Distance(start.Coord, moon.Coord);
                Assert.That(steps, Is.GreaterThanOrEqualTo(3), $"The {start.Region.name} start at {start.Coord}");
                Assert.That(layout.Tuning.MoonStep(steps), Is.GreaterThanOrEqualTo(5),
                    $"The {start.Region.name} start at {start.Coord}: the Moon's fights are far fights");
                foreach (HexCoord beside in HexGrid.Neighbours(start.Coord))
                {
                    Assert.AreNotEqual(moon.Coord, beside, "no start touches the Moon");
                }
            }

            Assert.That(layout.Tuning.ThreadsToReachMoon, Is.GreaterThanOrEqualTo(3));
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

        // ---- Hex buffs ----

        private static readonly (string asset, HexBuffKind kind, int amount, string text)[] BuffSpecs =
        {
            ("Buff_Honeydew", HexBuffKind.StartingHoneydew, 25, "+25 Honeydew at start"),
            ("Buff_Damage", HexBuffKind.TowerDamagePercent, 3, "+3% tower damage"),
            ("Buff_Speed", HexBuffKind.AttackSpeedPercent, 3, "+3% attack speed"),
            ("Buff_Queen", HexBuffKind.QueenHealth, 10, "+10 Queen health"),
            ("Buff_Honeydew_Boss", HexBuffKind.StartingHoneydew, 50, "+50 Honeydew at start"),
            ("Buff_Damage_Boss", HexBuffKind.TowerDamagePercent, 6, "+6% tower damage"),
            ("Buff_Speed_Boss", HexBuffKind.AttackSpeedPercent, 6, "+6% attack speed"),
            ("Buff_Queen_Boss", HexBuffKind.QueenHealth, 20, "+20 Queen health"),
        };

        [Test]
        public void BuffAssets_HaveTheFixedAmountsTextsAndIcons()
        {
            foreach (var spec in BuffSpecs)
            {
                var buff = AssetDatabase.LoadAssetAtPath<HexBuffData>($"{DataFolder}/{spec.asset}.asset");
                Assert.That(buff, Is.Not.Null, $"{spec.asset} is missing.");
                Assert.That(buff.Kind, Is.EqualTo(spec.kind), spec.asset);
                Assert.That(buff.Amount, Is.EqualTo(spec.amount), spec.asset);
                Assert.That(buff.DisplayText, Is.EqualTo(spec.text), spec.asset);
                Assert.That(buff.Icon, Is.Not.Null, $"{spec.asset} has no icon.");
            }
        }

        [Test]
        public void EveryNormalAndBossHex_HasABuffOrAKingdom_StartAndMoonHaveNone()
        {
            // Six-fights campaign: a normal hex gives a bonus or frees a kingdom, never both and never neither.
            foreach (HexEntry e in LoadLayout().Hexes)
            {
                if (e.Kind == HexKind.Start || e.Kind == HexKind.Moon)
                {
                    Assert.That(e.Buff, Is.Null, $"{e.Kind} hex at {e.Coord} carries a buff.");
                    Assert.That(e.IsKingdomTile, Is.False, $"{e.Kind} hex at {e.Coord} is a kingdom tile.");
                }
                else if (e.Kind == HexKind.Boss)
                {
                    Assert.That(e.Buff, Is.Not.Null, $"Boss hex at {e.Coord} has no buff.");
                    Assert.That(e.IsKingdomTile, Is.False, $"Boss hex at {e.Coord} is a kingdom tile.");
                }
                else
                {
                    // Rule changed 2026-12-10 (owner, the tile gate): a tower hex's one prize is level 3 for a tower.
                    bool towerHex = e.Buff == null && !e.IsKingdomTile && TowerGateRule.IsGateHex(e);
                    int prizes = (e.Buff != null ? 1 : 0) + (e.IsKingdomTile ? 1 : 0) + (towerHex ? 1 : 0);
                    Assert.AreEqual(1, prizes, $"Normal hex at {e.Coord}: one prize, a bonus, a kingdom or a tower's level 3.");
                }
            }
        }

        [Test]
        public void BossHexes_UseDoubledAssets()
        {
            var expected = new Dictionary<string, HexBuffKind>
            {
                { "Garden", HexBuffKind.StartingHoneydew },
                { "Swamp", HexBuffKind.TowerDamagePercent },
                { "Dunes", HexBuffKind.AttackSpeedPercent },
            };
            foreach (HexEntry boss in LoadLayout().Hexes.Where(e => e.Kind == HexKind.Boss))
            {
                Assert.That(boss.Buff, Is.Not.Null);
                Assert.That(boss.Buff.name, Does.EndWith("_Boss"), $"{boss.Region.DisplayName} boss");
                Assert.That(boss.Buff.Kind, Is.EqualTo(expected[boss.Region.DisplayName]), $"{boss.Region.DisplayName} boss");
                var normal = AssetDatabase.LoadAssetAtPath<HexBuffData>(
                    $"{DataFolder}/{boss.Buff.name.Substring(0, boss.Buff.name.Length - "_Boss".Length)}.asset");
                Assert.That(normal, Is.Not.Null);
                Assert.That(boss.Buff.Amount, Is.EqualTo(normal.Amount * 2), boss.Buff.name);
            }
        }

        [Test]
        public void AllNineKinds_AppearOnTheMap()
        {
            // Six-fights campaign: the four first kinds and the five new ones (DESIGN 3.5).
            var kinds = LoadLayout().Hexes.Where(e => e.Buff != null && e.Kind == HexKind.Normal).Select(e => e.Buff.Kind).Distinct().ToList();
            Assert.That(kinds, Is.EquivalentTo(new[]
            {
                HexBuffKind.StartingHoneydew, HexBuffKind.TowerDamagePercent, HexBuffKind.AttackSpeedPercent, HexBuffKind.QueenHealth,
                HexBuffKind.BuildCostPercent, HexBuffKind.WaveReward, HexBuffKind.SiegeBrood, HexBuffKind.AmberCache, HexBuffKind.StartPowerUp,
            }));
        }

        [Test]
        public void MostNeighbours_HaveDifferentBuffKinds()
        {
            MapLayout layout = LoadLayout();
            int pairs = 0;
            int differ = 0;
            foreach (HexEntry e in layout.Hexes.Where(h => h.Buff != null))
            {
                foreach (HexCoord n in HexGrid.Neighbours(e.Coord))
                {
                    HexEntry other = layout.Find(n);
                    if (other == null || other.Buff == null) continue;
                    pairs++;
                    if (other.Buff.Kind != e.Buff.Kind) differ++;
                }
            }
            Assert.That(pairs, Is.GreaterThan(0));
            Assert.That(differ / (float)pairs, Is.GreaterThanOrEqualTo(0.8f), $"{differ} of {pairs} neighbour pairs differ.");
        }
    }
}
