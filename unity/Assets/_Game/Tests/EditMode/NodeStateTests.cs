using System.Collections.Generic;
using System.Linq;
using HoldTheHill.Core.Save;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.SkillTree;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>The Amber Sky page's pure parts: node states, the card's value text and arrow-key moves.</summary>
    public class NodeStateTests
    {
        private readonly List<Object> _made = new List<Object>();
        private SkillNodeData _root, _child;

        [SetUp]
        public void SetUp()
        {
            _root = Node("root", 1);
            _child = Node("child", 3, _root);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) Object.DestroyImmediate(o);
            _made.Clear();
        }

        private SkillNodeData Node(string id, int cost, params SkillNodeData[] requires)
        {
            var n = ScriptableObject.CreateInstance<SkillNodeData>();
            _made.Add(n);
            n.Id = id;
            n.Cost = cost;
            n.Requires = requires.ToList();
            n.Effects = new List<StatModifierSpec>();
            return n;
        }

        private static SaveData Save(int amber, params string[] owned)
        {
            return new SaveData { amber = amber, ownedNodes = owned.ToList() };
        }

        // ---- NodeStates.NeededByText ----

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _made.Add(o);
            return o;
        }

        private SkillTreeCatalogue CatalogueWithFireCrown(SkillNodeData crownNode)
        {
            var trunk = Make<SkillTreeData>();
            trunk.Id = "trunk";
            trunk.DisplayName = "Trunk";
            trunk.Nodes = new List<SkillNodeData> { _root, _child };

            var fire = Make<SkillTreeData>();
            fire.Id = "fire";
            fire.DisplayName = "Fire";
            fire.Nodes = new List<SkillNodeData> { crownNode };

            var catalogue = Make<SkillTreeCatalogue>();
            catalogue.Trunk = trunk;
            catalogue.Crowns = new List<SkillTreeData> { fire };
            return catalogue;
        }

        [Test]
        public void NeededBy_HiddenCrownBlocker_NamesItsKingdom()
        {
            SkillNodeData searing = Node("fire.1", 2, _root);
            searing.DisplayName = "Searing Bite";
            SkillTreeCatalogue catalogue = CatalogueWithFireCrown(searing);

            Assert.AreEqual("Needed by Searing Bite (Fire crown)", NodeStates.NeededByText(catalogue, searing, "winter"));
            Assert.AreEqual("Needed by Searing Bite (Fire crown)", NodeStates.NeededByText(catalogue, searing, ""));
        }

        [Test]
        public void NeededBy_ShownCrownOrTrunkBlocker_IsPlain()
        {
            SkillNodeData searing = Node("fire.1", 2, _root);
            searing.DisplayName = "Searing Bite";
            _child.DisplayName = "Keen Antennae";
            SkillTreeCatalogue catalogue = CatalogueWithFireCrown(searing);

            Assert.AreEqual("Needed by Searing Bite", NodeStates.NeededByText(catalogue, searing, "fire"));
            Assert.AreEqual("Needed by Keen Antennae", NodeStates.NeededByText(catalogue, _child, "winter"));
            Assert.AreEqual("", NodeStates.NeededByText(catalogue, null, "fire"));
        }

        // ---- NodeStates.StateOf ----

        [Test]
        public void StateOf_Owned()
        {
            Assert.AreEqual(NodeState.Owned, NodeStates.StateOf(Save(0, "root"), _root));
            Assert.AreEqual(NodeState.Owned, NodeStates.StateOf(Save(50, "root", "child"), _child));
        }

        [Test]
        public void StateOf_LockedWhenRequirementMissing()
        {
            Assert.AreEqual(NodeState.Locked, NodeStates.StateOf(Save(50), _child));
        }

        [Test]
        public void StateOf_AvailableButNotAffordable()
        {
            Assert.AreEqual(NodeState.Available, NodeStates.StateOf(Save(2, "root"), _child));
            Assert.AreEqual(NodeState.Available, NodeStates.StateOf(Save(0), _root));
        }

        [Test]
        public void StateOf_Affordable()
        {
            Assert.AreEqual(NodeState.Affordable, NodeStates.StateOf(Save(3, "root"), _child));
            Assert.AreEqual(NodeState.Affordable, NodeStates.StateOf(Save(1), _root));
        }

        [Test]
        public void StateOf_NoSaveIsLocked()
        {
            Assert.AreEqual(NodeState.Locked, NodeStates.StateOf(null, _root));
        }

        // ---- SkillNodeCard.FormatDescription ----

        private SkillNodeData Described(string text, StatId stat, ModOp op, float value)
        {
            SkillNodeData n = Node("d", 1);
            n.Description = text;
            n.Effects.Add(new StatModifierSpec { Stat = stat, Op = op, Value = value });
            return n;
        }

        [Test]
        public void FormatDescription_FillsPercentAndAddValues()
        {
            Assert.AreEqual("Tower damage +5%",
                SkillNodeCard.FormatDescription(Described("Tower damage +{value}%", StatId.TowerDamage, ModOp.Percent, 5f)));
            Assert.AreEqual("Build cost -5%",
                SkillNodeCard.FormatDescription(Described("Build cost {value}%", StatId.TowerBuildCost, ModOp.Percent, -5f)));
            Assert.AreEqual("Fire rate +2.5%",
                SkillNodeCard.FormatDescription(Described("Fire rate +{value}%", StatId.TowerFireRate, ModOp.Percent, 2.5f)));
            Assert.AreEqual("Starting honeydew +25",
                SkillNodeCard.FormatDescription(Described("Starting honeydew +{value}", StatId.StartingHoneydew, ModOp.Add, 25f)));
            Assert.AreEqual("Sell refund +10 points",
                SkillNodeCard.FormatDescription(Described("Sell refund +{value}", StatId.SellRefund, ModOp.Add, 0.10f)));
        }

        [Test]
        public void FormatDescription_LeavesTextWithoutPlaceholder()
        {
            Assert.AreEqual("Sell refund +10 points",
                SkillNodeCard.FormatDescription(Described("Sell refund +10 points", StatId.SellRefund, ModOp.Add, 0.10f)));

            SkillNodeData perk = Node("perk", 6);
            perk.Description = "The first Ant of every run is free.";
            Assert.AreEqual("The first Ant of every run is free.", SkillNodeCard.FormatDescription(perk));
            perk.Description = "Your first {starter} in each fight is free.";
            Assert.AreEqual("Your first Chisel Bite in each fight is free.", SkillNodeCard.FormatDescription(perk, "Chisel Bite"));
            Assert.AreEqual("Your first Ant in each fight is free.", SkillNodeCard.FormatDescription(perk, null));
            Assert.AreEqual("", SkillNodeCard.FormatDescription(null));
        }

        // ---- SkillTreeNavigation.Pick ----

        [Test]
        public void Pick_PrefersTheClosestNodeInTheDirection()
        {
            var points = new List<Vector2> { Vector2.zero, new Vector2(0f, -100f), new Vector2(-60f, -80f), new Vector2(300f, -10f) };
            var all = new List<int> { 1, 2, 3 };

            Assert.AreEqual(1, SkillTreeNavigation.Pick(points, 0, all, Vector2.down, 0.35f));
            Assert.AreEqual(3, SkillTreeNavigation.Pick(points, 0, all, Vector2.right, 0.35f));
            Assert.AreEqual(2, SkillTreeNavigation.Pick(points, 0, all, Vector2.left, 0.35f));
            Assert.AreEqual(-1, SkillTreeNavigation.Pick(points, 0, all, Vector2.up, 0.35f));
        }
    }
}
