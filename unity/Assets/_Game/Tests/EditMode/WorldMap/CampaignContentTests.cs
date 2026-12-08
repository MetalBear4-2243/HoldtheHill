using System.Collections.Generic;
using System.Linq;
using HoldTheHill.Core;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    /// <summary>
    /// Checks the campaign the builder wrote (the real board, regions and bonuses), and that every
    /// fight the generator can make from them plays: every enemy, boss and hazard name is a prefab.
    /// </summary>
    public class CampaignContentTests
    {
        private const string DataFolder = "Assets/_Game/Features/WorldMap/Data";
        private const string EnemyFolder = "Assets/_Game/Features/Enemies/Prefabs";

        private static MapLayout Layout()
        {
            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>($"{DataFolder}/Map_Handmade.asset");
            Assert.That(layout, Is.Not.Null, "Map_Handmade is missing: run Tools > Hold the Hill > World Map > Build World Map.");
            return layout;
        }

        // Odd-r offset (column, row) to axial, as the builder does it.
        private static HexCoord At(int col, int row) => new HexCoord(col - (row - (row & 1)) / 2, row);

        // DESIGN 3.5: where each kingdom's tile is (column, row).
        private static readonly (string kingdom, int col, int row)[] KingdomTiles =
        {
            ("goo", 2, 0), ("turtle", 5, 0), ("odorous", 1, 1), ("redwood", 4, 1), ("crazy", 5, 1), ("grease", 0, 2),
            ("sugar", 3, 2), ("pharaoh", 6, 2), ("field", 1, 3), ("bighead", 5, 3), ("leafcutter", 1, 4),
            ("acrobat", 3, 4), ("trapjaw", 5, 4), ("army", 7, 4), ("argentine", 2, 5), ("bull", 4, 5),
        };

        [Test]
        public void SixteenKingdomTiles_SitWhereTheDesignPutsThem()
        {
            MapLayout layout = Layout();

            Assert.AreEqual(16, layout.KingdomTileCount);
            foreach (var tile in KingdomTiles)
            {
                HexEntry e = layout.Find(At(tile.col, tile.row));
                Assert.That(e, Is.Not.Null, tile.kingdom);
                Assert.AreEqual(tile.kingdom, e.KingdomId, $"column {tile.col}, row {tile.row}");
                Assert.AreEqual(HexKind.Normal, e.Kind, tile.kingdom);
                Assert.IsTrue(KingdomCatalogue.TryFind(e.KingdomId, out _), tile.kingdom);
                Assert.IsTrue(MapLayout.HasSiege(e), tile.kingdom);
            }

            List<string> ids = layout.Hexes.Where(e => e.IsKingdomTile).Select(e => e.KingdomId).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count(), "one tile per kingdom");
            CollectionAssert.IsEmpty(ids.Intersect(KingdomCatalogue.StarterIds()), "a starter kingdom needs no tile");
        }

        [Test]
        public void EveryHex_ShowsItsPrize_GroundAndEmblem()
        {
            foreach (HexEntry e in Layout().Hexes)
            {
                Assert.That(e.Ground, Is.Not.Null, $"{e.Kind} hex at {e.Coord} has no ground art.");
                Assert.That(e.Emblem, Is.Not.Null, $"{e.Kind} hex at {e.Coord} has no reward emblem.");
            }
        }

        [Test]
        public void KingdomTiles_AndBonusKinds_EachHaveTheirOwnEmblem()
        {
            MapLayout layout = Layout();
            List<Sprite> kingdoms = layout.Hexes.Where(e => e.IsKingdomTile).Select(e => e.Emblem).ToList();
            Assert.AreEqual(16, kingdoms.Distinct().Count(), "every kingdom tile has its own emblem");
            Assert.AreEqual(16, layout.Hexes.Where(e => e.IsKingdomTile).Select(e => e.Ground).Distinct().Count(), "and its own land");

            var byKind = new Dictionary<HexBuffKind, Sprite>();
            foreach (HexEntry e in layout.Hexes.Where(h => h.Buff != null && h.Kind == HexKind.Normal))
            {
                if (byKind.TryGetValue(e.Buff.Kind, out Sprite seen)) Assert.AreSame(seen, e.Emblem, $"{e.Buff.Kind} at {e.Coord}");
                else byKind[e.Buff.Kind] = e.Emblem;
            }

            Assert.AreEqual(byKind.Count, byKind.Values.Distinct().Count(), "every bonus kind has its own emblem");
        }

        private static readonly (string asset, HexBuffKind kind, int amount)[] NewBuffs =
        {
            ("Buff_Builder", HexBuffKind.BuildCostPercent, 5),
            ("Buff_Honeypot", HexBuffKind.WaveReward, 5),
            ("Buff_Brood", HexBuffKind.SiegeBrood, 10),
            ("Buff_Amber", HexBuffKind.AmberCache, 10),
            ("Buff_Parcel", HexBuffKind.StartPowerUp, 1),
        };

        [Test]
        public void TheFiveNewBonuses_HaveTheDesignsAmounts()
        {
            foreach (var spec in NewBuffs)
            {
                var buff = AssetDatabase.LoadAssetAtPath<HexBuffData>($"{DataFolder}/{spec.asset}.asset");
                Assert.That(buff, Is.Not.Null, spec.asset);
                Assert.AreEqual(spec.kind, buff.Kind, spec.asset);
                Assert.AreEqual(spec.amount, buff.Amount, spec.asset);
                Assert.That(buff.DisplayText, Is.Not.Empty, spec.asset);
                Assert.That(buff.Icon, Is.Not.Null, spec.asset);
            }
        }

        [Test]
        public void Layout_KnowsItsBattlefields_TheMoonsRegion_AndTheDesignsNumbers()
        {
            MapLayout layout = Layout();

            Assert.That(layout.Fields, Is.Not.Null);
            Assert.That(layout.MoonRegion, Is.Not.Null);
            Assert.AreEqual("moon", layout.MoonRegion.Id);
            Assert.AreEqual(150, layout.Tuning.StartingHoneydew);
            Assert.AreEqual(6, layout.Tuning.ThreadsToReachMoon);
            Assert.AreEqual(25, layout.Tuning.EndingAmber);
            Assert.AreEqual(0.1f, layout.Tuning.FarHealthPerStep, 1e-5f, "far fights: +10% health per step (BAL2)");
            Assert.AreEqual(0, layout.Tuning.FarFromStep);
            CollectionAssert.AreEqual(new[] { 3, 3, 4, 4, 5, 5 }, layout.Tuning.Waves);
            foreach (string region in new[] { "garden", "swamp", "dunes", "moon" })
            {
                Assert.That(layout.Fields.ForRegion(region), Is.Not.Empty, $"{region} has no battlefield");
            }
        }

        [TestCase("Garden", "Enemy_StagBeetle", "Enemy_WolfSpider", "Hazard_WindGust", "Hazard_BirdShadow")]
        [TestCase("Swamp", "Enemy_MarshToad", "Enemy_Centipede", "Hazard_SapDrip", "Hazard_PesticideHuman")]
        [TestCase("Dunes", "Enemy_Antlion", "Enemy_RhinoBeetle", "Hazard_DiatomaceousEarth", "Hazard_Sunbeam")]
        [TestCase("Moon", "Enemy_MoonQueen", "Enemy_QueenMantis", "Hazard_Eclipse", "Hazard_PesticideHuman")]
        public void Region_HasItsBossChampionAndHazards(string name, string boss, string champion, string first, string second)
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionData>($"{DataFolder}/Region_{name}.asset");
            Assert.That(region, Is.Not.Null);

            Assert.AreEqual(boss, region.Boss != null ? region.Boss.name : null);
            Assert.AreEqual(champion, region.Champion != null ? region.Champion.name : null);
            Assert.AreEqual(first, region.FirstHazard != null ? region.FirstHazard.name : null);
            Assert.AreEqual(second, region.SecondHazard != null ? region.SecondHazard.name : null);
            Assert.AreEqual(LevelCatalogue.FieldLevelId, region.LevelId);
            Assert.That(region.Roster, Is.Not.Empty);
            foreach (RosterEntry entry in region.Roster)
            {
                Assert.That(entry.Prefab, Is.Not.Null, $"{name}: {entry.DisplayName}");
                Assert.That(entry.DisplayName, Is.Not.Empty);
                Assert.That(entry.Cost, Is.GreaterThan(0f));
            }
        }

        // Names the player reads on the map: the enemy's own name, never "Basic" alone and never a "Brute".
        [TestCase("Garden")]
        [TestCase("Swamp")]
        [TestCase("Dunes")]
        [TestCase("Moon")]
        public void Region_NamesItsEnemiesProperly(string name)
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionData>($"{DataFolder}/Region_{name}.asset");
            Assert.That(region, Is.Not.Null);
            Assert.That(region.ChampionName, Does.Not.Contain("Brute"));
            Assert.That(region.EnemiesText, Does.Not.Contain("Brute"));
            foreach (RosterEntry entry in region.Roster)
            {
                Assert.AreNotEqual("Basic", entry.DisplayName, name);
                Assert.That(entry.DisplayName, Does.Not.Contain("Brute"), name);
            }
        }

        // The side panel draws a fight's enemies and hazards: every one a region can send has a picture.
        [Test]
        public void Layout_HasAPictureForEveryEnemyAndHazardOfEveryRegion()
        {
            MapLayout layout = Layout();
            foreach (string name in new[] { "Garden", "Swamp", "Dunes", "Moon" })
            {
                var region = AssetDatabase.LoadAssetAtPath<RegionData>($"{DataFolder}/Region_{name}.asset");
                foreach (RosterEntry entry in region.Roster)
                {
                    Assert.That(layout.IconFor(entry.Prefab.name), Is.Not.Null, $"{name}: {entry.Prefab.name}");
                }

                Assert.That(layout.IconFor(region.Champion.name), Is.Not.Null, $"{name}: champion");
                Assert.That(layout.IconFor(region.Boss.name), Is.Not.Null, $"{name}: boss");
                Assert.That(layout.IconFor(region.FirstHazard.name), Is.Not.Null, $"{name}: {region.FirstHazard.name}");
                Assert.That(layout.IconFor(region.SecondHazard.name), Is.Not.Null, $"{name}: {region.SecondHazard.name}");
            }
        }

        [Test]
        public void TheMoon_FightsTheQueenMantisInWedgeThree_AndTheMoonQueenInWedgeSix()
        {
            MapLayout layout = Layout();
            HexEntry moon = layout.MoonHex();
            var state = new CampaignState { Version = CampaignState.CurrentVersion };
            state.ChooseStart(At(0, 5));

            FightPlan third = CampaignSession.PlanFor(layout, state, moon, 3);
            FightPlan sixth = CampaignSession.PlanFor(layout, state, moon, 6);

            Assert.AreEqual("Enemy_QueenMantis", third.Champion);
            Assert.AreEqual("Enemy_MoonQueen", sixth.Champion);
            Assert.IsTrue(sixth.ChampionIsBoss);
        }

        [Test]
        public void EveryEnemyAndBossInTheGame_FightsSomewhereOnTheMap()
        {
            MapLayout layout = Layout();
            var used = new HashSet<string>();
            foreach (RegionData region in layout.Hexes.Select(layout.RegionOf).Distinct())
            {
                foreach (RosterEntry entry in region.Roster) used.Add(entry.Prefab.name);
                used.Add(region.Boss.name);
                used.Add(region.Champion.name);
                if (region.MidChampion != null) used.Add(region.MidChampion.name);
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { EnemyFolder }))
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                if (!name.StartsWith("Enemy_") || name == "Enemy_Base") continue;
                if (name == "Enemy_Spiderling") continue; // only ever hatched by the Wolf Spider
                CollectionAssert.Contains(used, name, $"{name} is in no region's roster");
            }
        }

        // Every fight the map can start: 48 hexes, six wedges (seven with a siege), from each of the three starts.
        [Test]
        public void EveryFightOfEveryHex_PlaysWithRealPrefabs_FromEveryStart()
        {
            MapLayout layout = Layout();
            int fights = 0;
            foreach (HexEntry start in MapRules.StartHexes(layout))
            {
                var state = new CampaignState { Version = CampaignState.CurrentVersion };
                state.ChooseStart(start.Coord);

                foreach (HexEntry e in layout.Hexes)
                {
                    RegionData region = layout.RegionOf(e);
                    int last = MapLayout.HasSiege(e) ? FightTuning.SiegeFight : FightTuning.WedgesPerHex;
                    float budgetBefore = 0f;
                    for (int fight = 1; fight <= last; fight++)
                    {
                        bool bootCamp = e.Coord == start.Coord && CampaignRules.BootCampLevelFor(fight) != null;
                        if (bootCamp) continue;

                        string where = $"{e.Kind} hex {e.Coord}, fight {fight}, start {start.Coord}";
                        FightPlan plan = CampaignSession.PlanFor(layout, state, e, fight);
                        Assert.That(plan, Is.Not.Null, where);
                        fights++;

                        List<Wave> waves = FightPlanBinder.ToWaves(plan, region);
                        Assert.AreEqual(plan.Waves.Count, waves.Count, where);
                        for (int w = 0; w < waves.Count; w++)
                        {
                            Assert.That(waves[w].enemies, Is.Not.Empty, $"{where}, wave {w + 1} is empty");
                            Assert.AreEqual(plan.Waves[w].EnemyCount, waves[w].enemies.Count, $"{where}, wave {w + 1}: a name had no prefab");
                            Assert.That(waves[w].enemies.All(x => x.enemyPrefab != null), $"{where}, wave {w + 1}");
                        }

                        BattlefieldData field = layout.Fields.Pick(region.Id, plan.FieldIndex + 1);
                        Assert.That(field, Is.Not.Null, $"{where}: no battlefield");
                        List<LevelHazardSchedule.Entry> hazards = FightPlanBinder.ToHazards(plan, region, field);
                        Assert.AreEqual(plan.Hazards.Count, hazards.Count, where);
                        Assert.That(hazards.All(h => h.Hazard != null), where);

                        bool startHex = e.Coord == start.Coord;
                        if (fight == FightTuning.WedgesPerHex && !startHex)
                        {
                            GameObject final = waves[waves.Count - 1].enemies.Last().enemyPrefab;
                            bool bossHex = e.Kind == HexKind.Boss || e.Kind == HexKind.Moon;
                            Assert.AreSame(bossHex ? region.Boss : region.Champion, final, $"{where}: the last enemy");
                        }

                        if (fight <= FightTuning.WedgesPerHex && !startHex)
                        {
                            Assert.That(plan.TotalBudget, Is.GreaterThan(budgetBefore), $"{where}: budgets rise wedge by wedge");
                            budgetBefore = plan.TotalBudget;
                        }
                    }
                }
            }

            Assert.That(fights, Is.GreaterThan(48 * 6));
        }

        [Test]
        public void FartherHexes_AreHarder_ForTheSameWedge()
        {
            MapLayout layout = Layout();
            HexEntry start = layout.Find(At(0, 5));
            var state = new CampaignState { Version = CampaignState.CurrentVersion };
            state.ChooseStart(start.Coord);

            List<HexEntry> garden = layout.Hexes.Where(e => e.Region == start.Region && e.Kind == HexKind.Normal)
                .OrderBy(e => MapRules.StepOf(state, e.Coord)).ToList();
            for (int i = 1; i < garden.Count; i++)
            {
                int near = MapRules.StepOf(state, garden[i - 1].Coord);
                int far = MapRules.StepOf(state, garden[i].Coord);
                if (near == far) continue;
                for (int wedge = 1; wedge <= 6; wedge++)
                {
                    FightPlan a = CampaignSession.PlanFor(layout, state, garden[i - 1], wedge);
                    FightPlan b = CampaignSession.PlanFor(layout, state, garden[i], wedge);
                    Assert.That(b.TotalBudget, Is.GreaterThan(a.TotalBudget), $"step {far} over step {near}, wedge {wedge}");
                    Assert.That(b.HealthFactor, Is.GreaterThan(a.HealthFactor), $"step {far} over step {near}, wedge {wedge}");
                }
            }
        }

        [Test]
        public void TheStartHex_PlaysBootCampFirst_ThenTwoGentleGeneratedFights()
        {
            MapLayout layout = Layout();
            HexEntry start = layout.Find(At(0, 5));
            var state = new CampaignState { Version = CampaignState.CurrentVersion };
            state.ChooseStart(start.Coord);

            FightPlan fifth = CampaignSession.PlanFor(layout, state, start, 5);
            FightPlan sixth = CampaignSession.PlanFor(layout, state, start, 6);

            Assert.AreEqual(1, fifth.DifficultyWedge);
            Assert.AreEqual(2, sixth.DifficultyWedge);
            Assert.IsNull(sixth.Champion, "no champion on the home hill");
            Assert.AreEqual(1f, fifth.HealthFactor);

            List<FightRow> rows = WorldMapScreen.RowsFor(layout, state, start, HexStatus.Attackable);
            Assert.AreEqual(6, rows.Count);
            StringAssert.Contains("First Dig", rows[0].Title);
            StringAssert.Contains("Royal Decree", rows[3].Title);
            StringAssert.Contains("Scouts", rows[4].Title);
            Assert.AreEqual(FightRowState.Next, rows[0].State);
            Assert.AreEqual(FightRowState.Locked, rows[1].State);
        }

        [Test]
        public void SidePanelRows_NameTheFightTypeTheEnemiesAndTheHazards_AndTheSiege()
        {
            MapLayout layout = Layout();
            var state = new CampaignState { Version = CampaignState.CurrentVersion };
            state.ChooseStart(At(0, 5));
            state.RecordSiege(At(0, 5));
            state.Claim(At(0, 5));
            HexEntry field = layout.Find(At(1, 4)); // the Leafcutters' tile, next to the Garden start
            state.RecordWedge(field.Coord, 3);
            state.MarkTried(field.Coord);

            List<FightRow> rows = WorldMapScreen.RowsFor(layout, state, field, HexStatus.Contested);

            Assert.AreEqual(7, rows.Count, "six wedges and the siege");
            string[] types = { "Scouts", "Raid", "Swarm", "Storm", "Elite", "Champion", "Siege" };
            for (int i = 0; i < 7; i++) StringAssert.Contains(types[i], rows[i].Title);
            Assert.AreEqual(FightRowState.Won, rows[2].State);
            Assert.AreEqual(FightRowState.Tried, rows[3].State, "the next fight was lost once");
            Assert.AreEqual(FightRowState.Locked, rows[4].State);
            StringAssert.Contains("Wind Gust", rows[3].Detail);
            StringAssert.Contains("Bird", rows[3].Detail);
            StringAssert.Contains("(champion)", rows[5].Detail);
            StringAssert.DoesNotContain("Wind Gust", rows[0].Detail);
            Assert.That(rows.Take(6).All(r => r.Detail.Length > 0));
        }
    }
}
