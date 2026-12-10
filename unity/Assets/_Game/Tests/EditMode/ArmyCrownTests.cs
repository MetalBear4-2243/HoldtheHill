using System.Linq;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.SkillTree;
using NUnit.Framework;
using UnityEditor;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The Army crown in the Amber Sky (design TD, section D): five nodes, costs 3/3/3/4/5. It took the Winter
    /// crown's place; nothing is left under a Winter id.
    /// </summary>
    public class ArmyCrownTests
    {
        private SkillTreeCatalogue _catalogue;

        [OneTimeSetUp]
        public void Load()
        {
            _catalogue = AssetDatabase.LoadAssetAtPath<SkillTreeCatalogue>(SkillTreeCatalogue.EditorAssetPath);
            Assert.IsNotNull(_catalogue);
        }

        private SkillNodeData Node(int n)
        {
            SkillNodeData node = _catalogue.FindNode("army." + n);
            Assert.IsNotNull(node, "army." + n);
            return node;
        }

        private static void AssertEffect(SkillNodeData node, StatId stat, float value, string towerId)
        {
            Assert.AreEqual(1, node.Effects.Count, node.Id);
            Assert.AreEqual(stat, node.Effects[0].Stat, node.Id);
            Assert.AreEqual(ModOp.Percent, node.Effects[0].Op, node.Id);
            Assert.AreEqual(value, node.Effects[0].Value, node.Id);
            Assert.AreEqual(towerId ?? "", node.Effects[0].TowerId ?? "", node.Id);
            Assert.AreEqual(RunPerk.None, node.Perk, node.Id);
        }

        [Test]
        public void TheArmyCrown_HasFiveNodes_Costing_3_3_3_4_5()
        {
            SkillTreeData crown = _catalogue.CrownFor("army");
            Assert.IsNotNull(crown, "the Army crown");
            Assert.AreEqual("Army", crown.DisplayName);
            CollectionAssert.AreEqual(new[] { "army.1", "army.2", "army.3", "army.4", "army.5" }, crown.Nodes.Select(n => n.Id).ToArray());
            CollectionAssert.AreEqual(new[] { 3, 3, 3, 4, 5 }, crown.Nodes.Select(n => n.Cost).ToArray());
            CollectionAssert.AreEqual(
                new[] { "Forced March", "Venom Ration", "Lingering Venom", "War Drum", "Marching Orders" },
                crown.Nodes.Select(n => n.DisplayName).ToArray());
        }

        [Test]
        public void ForcedMarch_TakesTenPercentOffRosterTowerOne()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>("Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset");
            Assert.IsNotNull(roster);
            KingdomData army = roster.Find("army");
            Assert.IsNotNull(army);
            Assert.That(army.TowerRoster.Count, Is.GreaterThan(0));
            AssertEffect(Node(1), StatId.TowerBuildCost, -10f, army.TowerRoster[0].Data.Id);
        }

        [Test]
        public void VenomRation_AndLingeringVenom_StrengthenPoison()
        {
            AssertEffect(Node(2), StatId.PoisonDamage, 10f, null);
            AssertEffect(Node(3), StatId.PoisonDuration, 15f, null);
        }

        [Test]
        public void WarDrum_StrengthensTheRaidBuglersRally()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>("Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset");
            KingdomData.TowerRow bugler = roster.Find("army").TowerRoster.First(row => row.DisplayName == "Raid Bugler");
            AssertEffect(Node(4), StatId.TowerDamage, 10f, bugler.Data.Id);
        }

        [Test]
        public void MarchingOrders_IsTheCapstonePerk()
        {
            SkillNodeData capstone = Node(5);
            Assert.AreEqual(RunPerk.MarchingOrders, capstone.Perk);
            Assert.IsEmpty(capstone.Effects);
            StringAssert.Contains("fifth", capstone.Description.ToLowerInvariant());
        }

        [Test]
        public void EveryArmyNode_HasAnIcon_ADescription_AndItsChain()
        {
            SkillNodeData root = _catalogue.FindNode("trunk.root");
            for (int n = 1; n <= 5; n++)
            {
                SkillNodeData node = Node(n);
                Assert.IsNotNull(node.Icon, node.Id + " icon");
                Assert.That(node.Description, Is.Not.Null.And.Not.Empty, node.Id);
                CollectionAssert.AreEqual(new[] { n == 1 ? root : Node(n - 1) }, node.Requires, node.Id);
                Assert.AreEqual("army." + n, node.name, "the asset is named by its id");
            }
        }

        [Test]
        public void NothingIsLeftUnderAWinterName()
        {
            Assert.IsNull(_catalogue.CrownFor("winter"));
            for (int n = 1; n <= 5; n++)
            {
                Assert.IsNull(_catalogue.FindNode("winter." + n));
            }

            Assert.IsFalse(AssetDatabase.IsValidFolder("Assets/_Game/Features/SkillTree/Data/Crowns/winter"));
            string[] guids = AssetDatabase.FindAssets("winter", new[] { "Assets/_Game/Features/SkillTree" });
            Assert.IsEmpty(guids.Select(AssetDatabase.GUIDToAssetPath).ToArray(), "skill tree assets with Winter in the name");
        }

        // ---- Marching Orders ----

        [TestCase(0, false)]
        [TestCase(3, false)]
        [TestCase(4, true, Description = "four built: the fifth is free")]
        [TestCase(5, false)]
        [TestCase(8, false)]
        [TestCase(9, true)]
        [TestCase(14, true)]
        public void MarchingOrders_EveryFifthBuildIsFree(int built, bool free)
        {
            Assert.AreEqual(free, MarchingOrders.NextIsFree(built));
        }

        [Test]
        public void MarchingOrders_NeverFreeBeforeTheFirstBuild_OrOnBadCounts()
        {
            Assert.IsFalse(MarchingOrders.NextIsFree(-1));
            Assert.AreEqual(5, MarchingOrders.Every);
        }
    }
}
