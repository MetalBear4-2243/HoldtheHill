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

        // Rule changed 2026-12-09 (owner, three kingdoms): the board is still 6 x 4 = 24 hexes, with one rival
        // hill for each of the three kingdoms, one per region (it was five tiles; Winter's hex and Army's old hex
        // are tower hexes now, and Army took Sugar's hex). Where each kingdom's tile is (column, row).
        private static readonly (string kingdom, int col, int row)[] KingdomTiles =
        {
            ("army", 2, 1), ("carpenter", 1, 2), ("fire", 3, 3),
        };

        // The two tower hexes: plain six-fight hexes whose prize is level 3 for a roster tower (the tile gate, 12-10).
        private static readonly (int col, int row)[] TowerHexes = { (2, 0), (4, 1) };

        // The Garden start, and the Carpenters' tile beside it.
        private static readonly HexCoord GardenStart = At(0, 3);
        private static readonly HexCoord CarpenterTile = At(1, 2);

        // KC (12-08): the Moon's fight is planned at a fixed far step from every start, so its panel line never
        // gives a distance from home (it read "3 steps from home" from the Dunes for a step-6 fight).
        [Test]
        public void RegionLine_GivesStepsFromHome_ButNeverForTheMoon()
        {
            Assert.AreEqual("Garden", CampaignStrings.RegionLine("Garden", 0, false));
            Assert.AreEqual("Garden, 1 step from home", CampaignStrings.RegionLine("Garden", 1, false));
            Assert.AreEqual("Dunes, 4 steps from home", CampaignStrings.RegionLine("Dunes", 4, false));
            Assert.AreEqual("Moon, always a far fight", CampaignStrings.RegionLine("Moon", 3, true));
            StringAssert.DoesNotContain("from home", CampaignStrings.RegionLine("Moon", 6, true));
        }

        [Test]
        public void TheBoard_IsSixByFour_WithThreeStartsThreeBossesTheMoonThreeKingdomsAndFourteenBonuses()
        {
            MapLayout layout = Layout();

            Assert.AreEqual("handmade-v3", layout.LayoutId, "a new board: old campaigns start again");
            Assert.AreEqual(24, layout.Hexes.Count);
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 6; col++)
                {
                    Assert.That(layout.Find(At(col, row)), Is.Not.Null, $"column {col}, row {row}");
                }
            }

            Assert.AreEqual(3, layout.Hexes.Count(e => e.Kind == HexKind.Start));
            Assert.AreEqual(3, layout.Hexes.Count(e => e.Kind == HexKind.Boss));
            Assert.AreEqual(1, layout.Hexes.Count(e => e.Kind == HexKind.Moon));
            Assert.AreEqual(3, layout.Hexes.Count(e => e.IsKingdomTile));
            // Rule changed 2026-12-10 (owner, the tile gate): the two tower hexes give level 3 for a tower, not a bonus.
            Assert.AreEqual(12, layout.Hexes.Count(e => e.Kind == HexKind.Normal && !e.IsKingdomTile && e.Buff != null),
                "the 12 bonus hexes");
            Assert.AreEqual(At(5, 0), layout.MoonHex().Coord);
            Assert.AreEqual(9, layout.Hexes.Where(e => e.Kind == HexKind.Normal && e.Buff != null).Select(e => e.Buff.Kind).Distinct().Count(),
                "every bonus kind is on the board");
        }

        [Test]
        // Rule changed 2026-12-09 (owner, three kingdoms): the Moon opens only when all 3 threads are cut. No
        // thread is optional, so she and her hill are never weakened (it was "3 of 5, 15% off per extra thread").
        public void TheMoonOpensOnlyWhenAllThreeThreadsAreCut_AndIsNeverWeakened()
        {
            MapLayout layout = Layout();

            Assert.AreEqual(3, layout.Tuning.ThreadsToReachMoon);
            Assert.AreEqual(layout.Tuning.ThreadsToReachMoon, layout.KingdomTileCount, "every rival hill must fall: no thread is optional");

            HexEntry moon = layout.MoonHex();
            foreach (HexEntry start in MapRules.StartHexes(layout))
            {
                var state = new CampaignState { Version = CampaignState.CurrentVersion };
                state.ChooseStart(start.Coord);
                foreach (HexCoord n in HexGrid.Neighbours(moon.Coord)) state.Claim(n);
                string[] ids = layout.Hexes.Where(e => e.IsKingdomTile).Select(e => e.KingdomId).ToArray();
                for (int cut = 0; cut < ids.Length; cut++)
                {
                    Assert.AreEqual(HexStatus.Locked, MapRules.StatusOf(layout, state, moon.Coord), $"{cut} threads cut: the Moon is closed");
                    state.Sever(ids[cut]);
                }

                Assert.AreEqual(HexStatus.Attackable, MapRules.StatusOf(layout, state, moon.Coord), "all three cut and next to owned land: open");
            }
        }

        [Test]
        public void TheMoonsLockedLine_CountsThreadsInGoodEnglish()
        {
            Assert.AreEqual("3 threads hold the Moon Queen. Cut them all to reach her.", CampaignStrings.MoonHeld(3, 3));
            Assert.AreEqual("2 threads hold the Moon Queen. Cut them all to reach her.", CampaignStrings.MoonHeld(2, 2));
            Assert.AreEqual("1 thread holds the Moon Queen. Cut it to reach her.", CampaignStrings.MoonHeld(1, 1));
            Assert.AreEqual("4 threads hold the Moon Queen. Cut 2 more to reach her.", CampaignStrings.MoonHeld(4, 2));
        }

        [Test]
        // Rule changed 2026-12-10 (owner, the tile gate): the placeholder bonuses are gone; each tower hex opens
        // level 3 for one roster tower and carries the tower pad as its emblem.
        public void TheTwoTowerHexes_ArePlainSixFightHexes_ThatOpenLevelThree_WithTheirOwnEmblem()
        {
            MapLayout layout = Layout();
            var emblems = new HashSet<Sprite>();
            foreach (var hex in TowerHexes)
            {
                HexEntry e = layout.Find(At(hex.col, hex.row));
                Assert.That(e, Is.Not.Null);
                Assert.AreEqual(HexKind.Normal, e.Kind);
                Assert.IsFalse(e.IsKingdomTile, $"column {hex.col}, row {hex.row}: no rival hill here any more");
                Assert.IsFalse(MapLayout.HasSiege(e), "six fights, no siege");
                Assert.That(e.Buff, Is.Null, "no bonus: the prize is the tower's level 3");
                Assert.IsTrue(TowerGateRule.IsGateHex(e));
                Assert.That(e.Emblem, Is.Not.Null);
                Assert.That(e.Rim, Is.Null, "a rim is for kingdom land");
                Assert.That(e.Ground, Is.Not.Null);
                emblems.Add(e.Emblem);
            }

            Assert.AreEqual(1, emblems.Count, "both tower hexes share one emblem");
            Sprite towerEmblem = emblems.First();
            foreach (HexEntry e in layout.Hexes.Where(h => !TowerHexes.Contains((ColOf(h.Coord), h.Coord.R))))
            {
                Assert.AreNotSame(towerEmblem, e.Emblem, e.Coord + ": the tower emblem is the tower hexes' own");
            }
        }

        private static int ColOf(HexCoord c) => c.Q + (c.R - (c.R & 1)) / 2;

        [Test]
        public void TheLevelThreeLines_NameTheTower_OrSayATower()
        {
            Assert.AreEqual("Unlocks level 3: Bivouac", CampaignStrings.Level3Line(1, "Bivouac"));
            Assert.AreEqual("Unlocks level 3 for a tower", CampaignStrings.Level3Line(5, ""), "a roster shorter than the slot");
            Assert.AreEqual("", CampaignStrings.Level3Line(0, "Bivouac"), "nothing left to open");
            Assert.AreEqual("The land is yours. Level 3 unlocked: Swarm Raider.",
                CampaignStrings.NoticeWithLevel3("The land is yours.", 3, "Swarm Raider"));
            Assert.AreEqual("Level 3 unlocked for a tower.", CampaignStrings.NoticeWithLevel3("", 6, null));
            Assert.AreEqual("The land is yours.", CampaignStrings.NoticeWithLevel3("The land is yours.", 0, "Bivouac"));
            Assert.AreEqual("", CampaignStrings.UnlocksLine(new[] { new TowerUnlock { Level = 3, SlotFrom = 1, SlotTo = 5 } }),
                "a slot unlock has its own line");
            Assert.AreEqual(3, MapBattleResult.NewlyOpen(new[] { 1, 2 }, new[] { 1, 2, 3 }));
            Assert.AreEqual(6, MapBattleResult.NewlyOpen(new[] { 1 }, new[] { 1, 6 }));
            Assert.AreEqual(0, MapBattleResult.NewlyOpen(new[] { 1 }, new[] { 1 }));
        }

        [Test]
        public void TheScreenNamesTheLeadingKingdomsTower_ForASlot()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>("Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset");
            Assert.That(roster, Is.Not.Null);
            foreach (KingdomData kingdom in roster.Kingdoms.Where(k => k != null && k.TowerRoster.Count > 0))
            {
                for (int slot = 1; slot <= kingdom.TowerRoster.Count; slot++)
                {
                    Assert.AreEqual(kingdom.TowerRoster[slot - 1].DisplayName, WorldMapScreen.RosterTowerName(roster, kingdom.Id, slot));
                }

                Assert.AreEqual("", WorldMapScreen.RosterTowerName(roster, kingdom.Id, kingdom.TowerRoster.Count + 1));
                Assert.AreEqual("", WorldMapScreen.RosterTowerName(roster, kingdom.Id, 0));
            }

            Assert.AreEqual("", WorldMapScreen.RosterTowerName(roster, null, 1), "no kingdom leads");
            Assert.AreEqual("", WorldMapScreen.RosterTowerName(null, "fire", 1));
        }

        [Test]
        public void UnlocksLine_IsEmptyForNoUnlocks_AndNamesTowersAndLevels()
        {
            Assert.AreEqual("", CampaignStrings.UnlocksLine(null));
            Assert.AreEqual("", CampaignStrings.UnlocksLine(new List<TowerUnlock>()));
            Assert.AreEqual("Unlocks Trap Jaw Ant", CampaignStrings.UnlocksLine(new List<TowerUnlock> { new TowerUnlock { TowerId = "TrapJawAnt" } }));
            Assert.AreEqual("Unlocks level 3 for Ant, Sap Ant", CampaignStrings.UnlocksLine(new List<TowerUnlock>
            {
                new TowerUnlock { TowerId = "Ant", Level = 3 }, new TowerUnlock { TowerId = "SapAnt", Level = 3 },
            }));
            Assert.AreEqual("Unlocks Matabele Ant; level 3 for Ant", CampaignStrings.UnlocksLine(new List<TowerUnlock>
            {
                new TowerUnlock { TowerId = "Ant", Level = 3 }, new TowerUnlock { TowerId = "MatabeleAnt", Level = 1 },
            }));
            Assert.AreEqual("Unlocks Cinder Snap", CampaignStrings.UnlocksLine(
                new List<TowerUnlock> { new TowerUnlock { TowerId = "TrapJawAnt" } }, id => id == "TrapJawAnt" ? "Cinder Snap" : null),
                "the caller can give the chosen kingdom's own tower name");

            Assert.AreEqual("Gives +5% attack speed", CampaignStrings.RewardWithUnlocks("Gives +5% attack speed", ""));
            Assert.AreEqual("Gives +5% attack speed\nUnlocks Sap Ant", CampaignStrings.RewardWithUnlocks("Gives +5% attack speed", "Unlocks Sap Ant"));
            Assert.AreEqual("Unlocks Sap Ant", CampaignStrings.RewardWithUnlocks("", "Unlocks Sap Ant"));
        }

        [Test]
        public void TheMoon_IsPlannedAtItsFloorStep_FromEveryStart_AndItsHillWeakensWithThreads()
        {
            MapLayout layout = Layout();
            HexEntry moon = layout.MoonHex();
            Assert.AreEqual(6, layout.Tuning.MoonMinStep);

            foreach (HexEntry start in MapRules.StartHexes(layout))
            {
                var state = new CampaignState { Version = CampaignState.CurrentVersion };
                state.ChooseStart(start.Coord);
                int real = MapRules.StepOf(state, moon.Coord);
                Assert.That(real, Is.InRange(3, 6), $"start {start.Coord}");

                FightPlan sixth = CampaignSession.PlanFor(layout, state, moon, 6);
                FightPlan siege = CampaignSession.PlanFor(layout, state, moon, FightTuning.SiegeFight);
                Assert.AreEqual(6, sixth.Step, $"start {start.Coord}: the Moon is never an easy step");
                Assert.AreEqual(6, siege.Step);
                // KC (12-08): the Moon's fights take no late growth; they were already in the design's band.
                Assert.That(sixth.HealthFactor, Is.EqualTo((1f + 0.08f * 6 + 0.04f * 5) * 1.6f).Within(1e-3f), "the Moon's bugs: step 6, wedge 6, no late growth");
                Assert.AreEqual(1f, siege.HillStrength);

                // All three threads cut (the only way in): the hill and the Queen are at the tested full strength.
                foreach (string id in new[] { "fire", "carpenter", "army" }) state.Sever(id);
                FightPlan open = CampaignSession.PlanFor(layout, state, moon, FightTuning.SiegeFight);
                Assert.AreEqual(1f, open.HillStrength, 1e-4f, "three threads: none past the three that open her");
                FightPlan queen = CampaignSession.PlanFor(layout, state, moon, 6);
                Assert.AreEqual(sixth.ChampionOverFightHealth, queen.ChampionOverFightHealth, 1e-3f);
            }
        }

        [Test]
        public void KingdomSieges_GetHarderEveryThreeSteps_AcrossTheBoardsStepRange()
        {
            MapLayout layout = Layout();
            var siege = new HoldTheHill.Features.Siege.SiegeTuning();
            int farthest = 0;
            foreach (HexEntry start in MapRules.StartHexes(layout))
            {
                var state = new CampaignState { Version = CampaignState.CurrentVersion };
                state.ChooseStart(start.Coord);
                foreach (HexEntry e in layout.Hexes)
                {
                    farthest = Mathf.Max(farthest, MapRules.StepOf(state, e.Coord));
                    if (!e.IsKingdomTile) continue;
                    int step = CampaignSession.PlanFor(layout, state, e, FightTuning.SiegeFight).Step;
                    Assert.That(step, Is.InRange(1, 5), $"{e.KingdomId} from {start.Coord}");
                    Assert.AreEqual(step < 3 ? 3 : 4, siege.Defenders(step), $"{e.KingdomId} at step {step}");
                    Assert.AreEqual(step < 3 ? 2 : 3, siege.StartLevels(step), $"{e.KingdomId} at step {step}");
                }
            }

            Assert.AreEqual(7, farthest, "the board ends at step 7");
            Assert.AreEqual(5, siege.Defenders(layout.Tuning.MoonMinStep), "the Moon Hill has the fifth tower");
            Assert.AreEqual(4, siege.StartLevels(layout.Tuning.MoonMinStep));
        }

        [Test]
        public void ThreeKingdomTiles_SitWhereTheBoardPutsThem_OnePerKingdom_OnePerRegion()
        {
            MapLayout layout = Layout();

            Assert.AreEqual(3, layout.KingdomTileCount);
            Assert.AreEqual(3, layout.Hexes.Where(e => e.IsKingdomTile).Select(e => e.Region).Distinct().Count(), "one rival hill in each region");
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
            CollectionAssert.AreEquivalent(KingdomCatalogue.AllIds(), ids, "every kingdom of the catalogue has exactly one tile, the starters too");
        }

        [Test]
        public void AKingdomTile_WearsThatKingdomsOwnLandAndEmblem()
        {
            foreach (HexEntry e in Layout().Hexes.Where(h => h.IsKingdomTile))
            {
                Assert.AreEqual("hex_kingdom_" + e.KingdomId, e.Ground.name, e.KingdomId);
                Assert.AreEqual("emblem_kingdom_" + e.KingdomId, e.Emblem.name, e.KingdomId);
            }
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
            Assert.AreEqual(3, kingdoms.Distinct().Count(), "every kingdom tile has its own emblem");
            Assert.AreEqual(3, layout.Hexes.Where(e => e.IsKingdomTile).Select(e => e.Ground).Distinct().Count(), "and its own land");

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
            Assert.AreEqual(3, layout.Tuning.ThreadsToReachMoon, "all 3 threads (owner, 2026-12-09; it was 3 of 5, and 6 of 16)");
            Assert.AreEqual(25, layout.Tuning.EndingAmber);
            Assert.AreEqual(0.1f, layout.Tuning.FarHealthPerStep, 1e-5f, "far fights: +10% health per step (BAL2)");
            Assert.AreEqual(0, layout.Tuning.FarFromStep);
            // KC (12-08, owner): late growth, so the board's last hexes are about as hard as the old far ones.
            Assert.AreEqual(2, layout.Tuning.LateFromStep);
            Assert.AreEqual(0.10f, layout.Tuning.LateBudgetPerStep, 1e-5f);
            Assert.AreEqual(0.06f, layout.Tuning.LateHealthPerStep, 1e-5f);
            Assert.That(layout.Tuning.StepBudgetFactor(7), Is.EqualTo(2.55f).Within(0.001f));
            Assert.That(layout.Tuning.StepBudgetFactor(2), Is.EqualTo(1.30f).Within(0.001f), "near fights did not move");
            CollectionAssert.AreEqual(new[] { 3, 3, 4, 4, 5, 5 }, layout.Tuning.Waves);
            // Play-test round 3 (12-11, owner: "more enemies"): a bigger budget that grows faster wave by wave, and
            // closer bugs. The first two fights of a hex rise least (factors 0.85 and 1, were 1 and 1.2).
            Assert.AreEqual(7f, layout.Tuning.BaseBudget, 1e-5f, "was 6");
            Assert.AreEqual(0.6f, layout.Tuning.BudgetPerWave, 1e-5f, "was 0.4");
            Assert.That(layout.Tuning.BudgetFactor, Is.EqualTo(new[] { 0.85f, 1f, 1.45f, 1.7f, 2f, 2.4f }).Within(1e-5f));
            Assert.AreEqual(10, layout.Tuning.GroupMax, "was 8");
            Assert.AreEqual(0.65f, layout.Tuning.GapInGroup, 1e-5f, "was 0.9");
            Assert.AreEqual(0.33f, layout.Tuning.GapInCheapGroup, 1e-5f, "was 0.45");
            Assert.AreEqual(1.8f, layout.Tuning.GapBetweenGroups, 1e-5f, "was 2.5");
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
            state.ChooseStart(GardenStart);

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

        // Every fight the map can start: 24 hexes, six wedges (seven with a siege), from each of the three starts.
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

            // 3 starts x (23 hexes x 6 + 2 on the start hex + 3 kingdom sieges + the Moon's) = 3 x 144.
            Assert.AreEqual(3 * 144, fights);
        }

        [Test]
        public void FartherHexes_AreHarder_ForTheSameWedge()
        {
            MapLayout layout = Layout();
            HexEntry start = layout.Find(GardenStart);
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
            HexEntry start = layout.Find(GardenStart);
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
            state.ChooseStart(GardenStart);
            state.RecordSiege(GardenStart);
            state.Claim(GardenStart);
            HexEntry field = layout.Find(CarpenterTile); // the Carpenters' tile, next to the Garden start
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
