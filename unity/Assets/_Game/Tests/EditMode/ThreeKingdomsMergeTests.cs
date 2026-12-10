using System.Collections.Generic;
using HoldTheHill.Features.Almanac;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Siege;
using HoldTheHill.Features.SkillTree;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.UI;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// What only shows once the six-tower rosters meet the Boot Camp banking, the tile gate, the skill tree
    /// and the Almanac (INT3, 12-10): the order of the rosters is the order everything else counts in.
    /// </summary>
    public class ThreeKingdomsMergeTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";
        private const string LayoutPath = "Assets/_Game/Features/WorldMap/Data/Map_Handmade.asset";
        private const string AlmanacPath = "Assets/_Game/Features/Almanac/Data/AlmanacCatalogue.asset";
        private const string FoundingSwarmPath = "Assets/_Game/Features/SkillTree/Data/Trunk/ballistics.8.asset";

        private static readonly Dictionary<string, string[]> Order = new Dictionary<string, string[]>
        {
            { "fire", new[] { "Ember Guard", "Flare Stinger", "Ash Raider", "Kiln Brewer", "Hearth Drummer", "Magma Major" } },
            { "carpenter", new[] { "Chisel Bite", "Nail Lancer", "Oak Doorkeeper", "Gallery Wright", "Mallet Drummer", "Timber Major" } },
            { "army", new[] { "Bivouac", "Column Rifle", "Swarm Raider", "Sabre Soldier", "Gas Sapper", "Raid Bugler" } },
        };

        private static KingdomRoster Roster() => AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);

        [Test]
        public void EveryRoster_HoldsSix_InTheOrderTheKeysAndTheGateCount()
        {
            foreach (KeyValuePair<string, string[]> pair in Order)
            {
                KingdomData kingdom = Roster().Find(pair.Key);
                Assert.IsNotNull(kingdom, pair.Key);
                Assert.AreEqual(6, kingdom.TowerRoster.Count, pair.Key);
                for (int slot = 1; slot <= 6; slot++)
                {
                    Assert.AreEqual(pair.Value[slot - 1], WorldMapScreen.RosterTowerName(Roster(), pair.Key, slot), $"{pair.Key} slot {slot}");
                }
            }
        }

        [Test]
        public void Banking_OpensTowersOneAndTwo_ThenOnePerLessonWon_UpToAllSix()
        {
            var won = new bool[4];
            for (int wins = 0; wins <= 4; wins++)
            {
                Assert.AreEqual(2 + wins, TowerBanking.OpenCount(6, wins), $"{wins} wins");
                for (int slot = 0; slot < 6; slot++)
                {
                    // Lessons won in order: the first locked tower opens with the next lesson, the one after with the one after.
                    int lesson = TowerBanking.LessonToWin(slot, won);
                    Assert.AreEqual(slot < 2 + wins ? 0 : slot - 1, lesson, $"{wins} wins, roster tower {slot + 1}");
                }

                if (wins < 4)
                {
                    won[wins] = true;
                }
            }
        }

        [Test]
        public void TheGate_NamesTheRightTowerForEverySlot_AndTheRivalHillOpensTheSixth()
        {
            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>(LayoutPath);
            Assert.IsNotNull(layout);
            int land = 0;
            int hills = 0;
            foreach (HexEntry e in layout.Hexes)
            {
                if (!TowerGateRule.IsGateHex(e))
                {
                    continue;
                }

                Assert.AreEqual(1, e.Unlocks.Count, e.Coord.ToString());
                TowerUnlock unlock = e.Unlocks[0];
                if (e.IsKingdomTile)
                {
                    hills++;
                    Assert.AreEqual(6, unlock.SlotFrom);
                    Assert.AreEqual(6, unlock.SlotTo);
                }
                else
                {
                    land++;
                    Assert.AreEqual(1, unlock.SlotFrom);
                    Assert.AreEqual(5, unlock.SlotTo);
                }
            }

            Assert.AreEqual(5, land, "two tower lands and three bosses open slots 1 to 5");
            Assert.AreEqual(3, hills, "each rival hill can open slot 6");

            foreach (KeyValuePair<string, string[]> pair in Order)
            {
                for (int slot = 1; slot <= 6; slot++)
                {
                    string name = WorldMapScreen.RosterTowerName(Roster(), pair.Key, slot);
                    Assert.AreEqual("Unlocks level 3: " + pair.Value[slot - 1], CampaignStrings.Level3Line(slot, name));
                    StringAssert.EndsWith("Level 3 unlocked: " + pair.Value[slot - 1] + ".", CampaignStrings.NoticeWithLevel3("The land is yours.", slot, name));
                    Assert.AreEqual(slot == 6 ? CampaignStrings.GateHintSiege : CampaignStrings.GateHintLand, TowerGateRule.HintFor(layout, slot), $"slot {slot}");
                }
            }
        }

        [Test]
        public void TheFreeBuild_IsNamedForTheLeadingKingdomsFirstTower()
        {
            var node = AssetDatabase.LoadAssetAtPath<SkillNodeData>(FoundingSwarmPath);
            Assert.IsNotNull(node);
            Assert.AreEqual("Your first Ant in each fight is free.", SkillNodeCard.FormatDescription(node, null), "no kingdom leads");
            foreach (KeyValuePair<string, string[]> pair in Order)
            {
                KingdomData kingdom = Roster().Find(pair.Key);
                Assert.AreEqual(pair.Value[0], KingdomCatalogue.StarterTowerName(pair.Key), "the catalogue's name for roster tower 1");
                Assert.AreEqual($"Your first {pair.Value[0]} in each fight is free.",
                    SkillNodeCard.FormatDescription(node, KingdomCatalogue.StarterTowerName(pair.Key)));
                // The same tower the free token pays for in a fight.
                Assert.AreEqual(kingdom.TowerRoster[0].Data.Id, KingdomOffers.FreeBuildTower(kingdom.TowerRoster));
            }
        }

        [Test]
        public void TheAlmanac_HasEighteenTowers_EachUnderItsKingdomsName()
        {
            var almanac = AssetDatabase.LoadAssetAtPath<AlmanacCatalogue>(AlmanacPath);
            Assert.IsNotNull(almanac);
            var seen = new List<string>();
            foreach (AlmanacEntry entry in almanac.Entries)
            {
                if (entry == null || entry.Category != AlmanacCategory.Tower)
                {
                    continue;
                }

                seen.Add(entry.DisplayName);
                string owner = null;
                foreach (KeyValuePair<string, string[]> pair in Order)
                {
                    if (System.Array.IndexOf(pair.Value, entry.DisplayName) >= 0)
                    {
                        owner = pair.Key;
                    }
                }

                Assert.IsNotNull(owner, $"{entry.name} is shown as \"{entry.DisplayName}\", which no roster sells");
                string kingdomWord = char.ToUpperInvariant(owner[0]) + owner.Substring(1);
                StringAssert.EndsWith(kingdomWord + " kingdom only.", entry.Description, entry.name);
            }

            Assert.AreEqual(18, seen.Count);
            CollectionAssert.AllItemsAreUnique(seen);
        }

        [Test]
        public void BootCamp_TeasesSixTowers_TwoFromEachKingdom()
        {
            CollectionAssert.AreEqual(new[] { "Ant", "FlareStinger", "CrazyAnt", "FireAnt", "CarpenterAnt", "SapAnt" }, BootCampPlan.Teaser);
            var perKingdom = new Dictionary<string, int>();
            foreach (string id in BootCampPlan.Teaser)
            {
                foreach (KingdomData kingdom in Roster().Kingdoms)
                {
                    foreach (KingdomData.TowerRow row in kingdom.TowerRoster)
                    {
                        if (row.Data != null && row.Data.Id == id)
                        {
                            perKingdom.TryGetValue(kingdom.Id, out int n);
                            perKingdom[kingdom.Id] = n + 1;
                        }
                    }
                }
            }

            Assert.AreEqual(2, perKingdom["fire"]);
            Assert.AreEqual(2, perKingdom["carpenter"]);
            Assert.AreEqual(2, perKingdom["army"]);
            Assert.AreEqual(2, BootCampPlan.OpenIn(BootCampPlan.B1).Count);
            Assert.AreEqual(4, BootCampPlan.OpenIn(BootCampPlan.B2).Count);
            Assert.AreEqual(5, BootCampPlan.OpenIn(BootCampPlan.B3).Count);
            Assert.AreEqual(6, BootCampPlan.OpenIn(BootCampPlan.B4).Count);
        }

        [Test]
        public void TowersThatOnlyHelp_AreNotInADefence_AtTodaysDefenderCounts()
        {
            // The pattern reaches roster towers 5 and 6 (the drummers, the Gas Sapper, the Raid Bugler and the
            // Magma and Timber Majors) only from the sixth defender on; a hill has 3 to 5.
            var tuning = new SiegeTuning();
            var campaign = new FightTuning();
            int most = 0;
            for (int step = 0; step <= campaign.MoonMinStep + 2; step++)
            {
                most = Mathf.Max(most, tuning.Defenders(step));
            }

            int highest = 0;
            for (int i = 0; i < most; i++)
            {
                highest = Mathf.Max(highest, SiegeDefencePlan.Pattern[i % SiegeDefencePlan.Pattern.Length]);
            }

            Assert.LessOrEqual(most, 5, "a hill has more defenders than this test was written for: check the support towers in a siege");
            Assert.Less(highest, 4, "roster tower 5 or 6 stands in a defence now: check that it acts on siege ants");
            foreach (KingdomData kingdom in Roster().Kingdoms)
            {
                for (int i = 0; kingdom != null && i <= highest && i < kingdom.TowerRoster.Count; i++)
                {
                    Assert.IsNull(kingdom.TowerRoster[i].Prefab.GetComponent<ITowerSupport>(),
                        $"{kingdom.Id} roster tower {i + 1} only helps others and would stand in a defence");
                }
            }
        }
    }
}
