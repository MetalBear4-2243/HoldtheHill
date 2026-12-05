using System.Collections.Generic;
using System.Linq;
using HoldTheHill.Core.Save;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.SkillTree;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    public class SkillTreeRuleTests
    {
        private readonly List<Object> _made = new List<Object>();
        private SkillTreeCatalogue _catalogue;
        private SkillNodeData _root, _a, _b, _join, _fireNode, _winterNode;

        [SetUp]
        public void SetUp()
        {
            _root = Node("root", 1);
            _a = Node("a", 3, _root);
            _b = Node("b", 3, _root);
            _join = Node("join", 6, _a, _b); // needs a OR b
            _fireNode = Node("fireNode", 4);
            _winterNode = Node("winterNode", 4);
            _fireNode.Effects.Add(new StatModifierSpec { Stat = StatId.TowerDamage, Op = ModOp.Percent, Value = 10 });
            _winterNode.Effects.Add(new StatModifierSpec { Stat = StatId.TowerRange, Op = ModOp.Percent, Value = 10 });

            _catalogue = Make<SkillTreeCatalogue>();
            _catalogue.Trunk = Tree("trunk", _root, _a, _b, _join);
            _catalogue.Crowns = new List<SkillTreeData> { Tree("fire", _fireNode), Tree("winter", _winterNode) };
        }

        [TearDown]
        public void TearDown()
        {
            Stats.Remove(Stats.SourceTree);
            foreach (Object o in _made) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _made.Add(o);
            return o;
        }

        private SkillNodeData Node(string id, int cost, params SkillNodeData[] requires)
        {
            var n = Make<SkillNodeData>();
            n.Id = id;
            n.Cost = cost;
            n.Requires = requires.ToList();
            n.Effects = new List<StatModifierSpec>();
            return n;
        }

        private SkillTreeData Tree(string id, params SkillNodeData[] nodes)
        {
            var t = Make<SkillTreeData>();
            t.Id = id;
            t.Nodes = nodes.ToList();
            return t;
        }

        private static SaveData Save(int amber, params string[] owned)
        {
            return new SaveData { amber = amber, ownedNodes = owned.ToList() };
        }

        [Test]
        public void Buy_NoRequirements_TakesAmberAndAddsId()
        {
            SaveData data = Save(5);

            Assert.IsTrue(SkillTreeRule.Buy(data, _root));

            Assert.AreEqual(4, data.amber);
            CollectionAssert.Contains(data.ownedNodes, "root");
        }

        [Test]
        public void Buy_MissingRequirement_Refused()
        {
            SaveData data = Save(50);

            Assert.IsFalse(SkillTreeRule.Buy(data, _a));
            Assert.AreEqual(50, data.amber);
            Assert.IsEmpty(data.ownedNodes);
        }

        [Test]
        public void Buy_TooLittleAmber_Refused()
        {
            SaveData data = Save(2, "root");

            Assert.IsFalse(SkillTreeRule.Buy(data, _a));
            Assert.AreEqual(2, data.amber);
        }

        [Test]
        public void Buy_AlreadyOwned_Refused()
        {
            SaveData data = Save(10, "root");

            Assert.IsFalse(SkillTreeRule.Buy(data, _root));
            Assert.AreEqual(10, data.amber);
        }

        [Test]
        public void Buy_RequirementSatisfiedByAnyOne()
        {
            Assert.IsTrue(SkillTreeRule.CanBuy(Save(10, "root", "a"), _join));
            Assert.IsTrue(SkillTreeRule.CanBuy(Save(10, "root", "b"), _join));
            Assert.IsFalse(SkillTreeRule.CanBuy(Save(10, "root"), _join));
        }

        [Test]
        public void Refund_BlockedByDependentNode()
        {
            SaveData data = Save(0, "root", "a");

            Assert.IsFalse(SkillTreeRule.CanRefund(data, _catalogue, _root));
            Assert.IsFalse(SkillTreeRule.Refund(data, _catalogue, _root));
            Assert.AreEqual(2, data.ownedNodes.Count);
        }

        [Test]
        public void Refund_AllowedWhenDependentHasAnotherOwnedRequirement()
        {
            SaveData data = Save(0, "root", "a", "b", "join");

            Assert.IsTrue(SkillTreeRule.CanRefund(data, _catalogue, _a));
            Assert.IsTrue(SkillTreeRule.Refund(data, _catalogue, _a));
            Assert.AreEqual(3, data.amber);
            CollectionAssert.DoesNotContain(data.ownedNodes, "a");
            Assert.IsFalse(SkillTreeRule.CanRefund(data, _catalogue, _b), "join now depends only on b");
        }

        [Test]
        public void RefundBlocker_NamesTheOnlyOwnedDependent()
        {
            Assert.AreEqual(_a, SkillTreeRule.RefundBlocker(Save(0, "root", "a"), _catalogue, _root));
            Assert.IsNull(SkillTreeRule.RefundBlocker(Save(0, "root", "a", "b", "join"), _catalogue, _a));
            Assert.AreEqual(_join, SkillTreeRule.RefundBlocker(Save(0, "root", "b", "join"), _catalogue, _b));
            Assert.IsNull(SkillTreeRule.RefundBlocker(Save(0, "root"), _catalogue, _root));
        }

        [Test]
        public void Refund_NotOwned_Refused()
        {
            Assert.IsFalse(SkillTreeRule.CanRefund(Save(0), _catalogue, _a));
        }

        [Test]
        public void RefundAll_ReturnsTotalSpent()
        {
            SaveData data = Save(2, "root", "a", "join", "fireNode");

            int refunded = SkillTreeRule.RefundAll(data, _catalogue);

            Assert.AreEqual(1 + 3 + 6 + 4, refunded);
            Assert.AreEqual(16, data.amber);
            Assert.IsEmpty(data.ownedNodes);
        }

        [Test]
        public void ActiveNodes_SkipsUnknownIds()
        {
            SaveData data = Save(0, "root", "ghost", "a");

            string[] ids = SkillTreeRule.ActiveNodes(data, _catalogue, "fire").Select(n => n.Id).ToArray();

            CollectionAssert.AreEquivalent(new[] { "root", "a" }, ids);
        }

        [Test]
        public void ActiveNodes_UsesOnlyChosenKingdomCrown()
        {
            SaveData data = Save(0, "root", "fireNode", "winterNode");

            string[] fire = SkillTreeRule.ActiveNodes(data, _catalogue, "fire").Select(n => n.Id).ToArray();
            string[] winter = SkillTreeRule.ActiveNodes(data, _catalogue, "winter").Select(n => n.Id).ToArray();
            string[] none = SkillTreeRule.ActiveNodes(data, _catalogue, "").Select(n => n.Id).ToArray();

            CollectionAssert.AreEquivalent(new[] { "root", "fireNode" }, fire);
            CollectionAssert.AreEquivalent(new[] { "root", "winterNode" }, winter);
            CollectionAssert.AreEquivalent(new[] { "root" }, none);
        }

        [Test]
        public void ActivePerks_ListsPerksOfActiveNodes()
        {
            _fireNode.Perk = RunPerk.Wildfire;
            _winterNode.Perk = RunPerk.DeepFrost;
            SaveData data = Save(0, "fireNode", "winterNode");

            CollectionAssert.AreEqual(new[] { RunPerk.Wildfire }, SkillTreeRule.ActivePerks(data, _catalogue, "fire").ToArray());
        }

        [Test]
        public void ActiveKingdom_OnlyAChosenOpenKingdomsCrownApplies()
        {
            _fireNode.Perk = RunPerk.Wildfire;
            SaveData data = Save(0, "fireNode");

            data.chosenKingdom = "fire";
            data.unlockedKingdoms = new List<string>();
            Assert.AreEqual("", SkillTreeStats.ActiveKingdom(data), "chosen but no longer open: no crown");
            SkillTreeStats.Refresh(data, _catalogue, SkillTreeStats.ActiveKingdom(data));
            Assert.AreEqual(100f, Stats.Get(StatId.TowerDamage, 100f), 1e-3f);
            CollectionAssert.IsEmpty(RunPerks.Resolve(data, _catalogue, SkillTreeStats.ActiveKingdom(data)));

            data.unlockedKingdoms.Add("fire");
            Assert.AreEqual("fire", SkillTreeStats.ActiveKingdom(data));
            SkillTreeStats.Refresh(data, _catalogue, SkillTreeStats.ActiveKingdom(data));
            Assert.AreEqual(110f, Stats.Get(StatId.TowerDamage, 100f), 1e-3f);
            CollectionAssert.AreEquivalent(new[] { RunPerk.Wildfire }, RunPerks.Resolve(data, _catalogue, SkillTreeStats.ActiveKingdom(data)));

            data.chosenKingdom = null;
            Assert.AreEqual("", SkillTreeStats.ActiveKingdom(data));
            Assert.AreEqual("", SkillTreeStats.ActiveKingdom(null));
        }

        [Test]
        public void DuplicateOwnedId_CountsOnce()
        {
            _a.Perk = RunPerk.FoundingSwarm;
            _a.Effects.Add(new StatModifierSpec { Stat = StatId.TowerDamage, Op = ModOp.Percent, Value = 10 });
            SaveData data = Save(0, "root", "a", "a");

            Assert.AreEqual(2, SkillTreeRule.ActiveNodes(data, _catalogue, "").Count());
            Assert.AreEqual(1, SkillTreeRule.ActivePerks(data, _catalogue, "").Count());
            SkillTreeStats.Refresh(data, _catalogue, "");
            Assert.AreEqual(110f, Stats.Get(StatId.TowerDamage, 100f), 1e-3f, "the bonus applies once");

            Assert.AreEqual(1 + 3, SkillTreeRule.RefundAll(data, _catalogue));
            Assert.AreEqual(4, data.amber);
        }

        [Test]
        public void Refresh_WritesActiveEffects_AndNoCatalogueClearsThem()
        {
            SaveData data = Save(0, "fireNode", "winterNode");

            SkillTreeStats.Refresh(data, _catalogue, "fire");
            Assert.AreEqual(110f, Stats.Get(StatId.TowerDamage, 100f), 1e-3f);
            Assert.AreEqual(100f, Stats.Get(StatId.TowerRange, 100f), 1e-3f);

            SkillTreeStats.Refresh(data, null, "fire");
            Assert.AreEqual(100f, Stats.Get(StatId.TowerDamage, 100f), 1e-3f);
        }
    }
}
