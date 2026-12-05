using System.Collections.Generic;
using System.Linq;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.SkillTree;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Tests
{
    /// <summary>Checks the generated skill tree content: the catalogue asset and the Bootstrap wiring.</summary>
    public class SkillTreeDataTests
    {
        private const string CataloguePath = "Assets/_Game/Features/SkillTree/Data/SkillTreeCatalogue.asset";
        private const string BootstrapScenePath = "Assets/_Game/Scenes/Bootstrap.unity";

        private SkillTreeCatalogue _catalogue;

        [SetUp]
        public void SetUp()
        {
            _catalogue = AssetDatabase.LoadAssetAtPath<SkillTreeCatalogue>(CataloguePath);
            Assert.IsNotNull(_catalogue, "Run Tools/Hold the Hill/Skill Tree/Build Tree Data first.");
        }

        private IEnumerable<SkillTreeData> AllTrees()
        {
            yield return _catalogue.Trunk;
            foreach (SkillTreeData crown in _catalogue.Crowns)
            {
                yield return crown;
            }
        }

        private IEnumerable<SkillNodeData> AllNodes()
        {
            return AllTrees().SelectMany(t => t.Nodes);
        }

        [Test]
        public void AllIdsUnique()
        {
            List<string> ids = AllNodes().Select(n => n.Id).ToList();
            Assert.AreEqual(25 + 15, ids.Count);
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.DoesNotContain(ids, null);
            CollectionAssert.DoesNotContain(ids, "");
        }

        [Test]
        public void RequiresStayInSameTree()
        {
            SkillNodeData root = _catalogue.FindNode("trunk.root");
            Assert.IsNotNull(root);
            foreach (SkillTreeData tree in AllTrees())
            {
                foreach (SkillNodeData node in tree.Nodes)
                {
                    foreach (SkillNodeData required in node.Requires)
                    {
                        Assert.IsNotNull(required, node.Id);
                        bool inSame = tree.Nodes.Contains(required);
                        bool isRoot = required == root;
                        Assert.IsTrue(inSame || isRoot, $"{node.Id} requires {required.Id} from another tree");
                    }
                }
            }

            foreach (string id in new[] { "ballistics.1", "control.1", "economy.1", "fire.1", "carpenter.1", "winter.1" })
            {
                CollectionAssert.AreEqual(new[] { root }, _catalogue.FindNode(id).Requires, id);
            }

            for (int n = 2; n <= 8; n++)
            {
                foreach (string branch in new[] { "ballistics", "control", "economy" })
                {
                    CollectionAssert.AreEqual(new[] { _catalogue.FindNode($"{branch}.{n - 1}") }, _catalogue.FindNode($"{branch}.{n}").Requires);
                }
            }

            for (int n = 2; n <= 5; n++)
            {
                foreach (string crown in new[] { "fire", "carpenter", "winter" })
                {
                    CollectionAssert.AreEqual(new[] { _catalogue.FindNode($"{crown}.{n - 1}") }, _catalogue.FindNode($"{crown}.{n}").Requires);
                }
            }
        }

        [Test]
        public void TrunkCostIs88()
        {
            Assert.AreEqual(88, _catalogue.Trunk.Nodes.Sum(n => n.Cost));
            Assert.AreEqual(25, _catalogue.Trunk.Nodes.Count);
        }

        [Test]
        public void EachStarterHasACrownOf5()
        {
            foreach (string id in new[] { "fire", "carpenter", "winter" })
            {
                SkillTreeData crown = _catalogue.CrownFor(id);
                Assert.IsNotNull(crown, id);
                Assert.AreEqual(5, crown.Nodes.Count, id);
                Assert.AreEqual(18, crown.Nodes.Sum(n => n.Cost), id);
            }
        }

        [Test]
        public void CapstonePerksPresent()
        {
            Assert.AreEqual(RunPerk.FoundingSwarm, _catalogue.FindNode("ballistics.8").Perk);
            Assert.AreEqual(RunPerk.SecondChance, _catalogue.FindNode("control.8").Perk);
            Assert.AreEqual(RunPerk.Wildfire, _catalogue.FindNode("fire.5").Perk);
            Assert.AreEqual(RunPerk.ChainReaction, _catalogue.FindNode("carpenter.5").Perk);
            Assert.AreEqual(RunPerk.DeepFrost, _catalogue.FindNode("winter.5").Perk);

            SkillNodeData royal = _catalogue.FindNode("economy.8");
            Assert.AreEqual(RunPerk.None, royal.Perk);
            Assert.AreEqual(1, royal.Effects.Count);
            Assert.AreEqual(StatId.QueenMaxHealth, royal.Effects[0].Stat);
            Assert.AreEqual(ModOp.Percent, royal.Effects[0].Op);
            Assert.AreEqual(20f, royal.Effects[0].Value);
        }

        [Test]
        public void NoCrownForNonStarters()
        {
            Assert.IsNull(_catalogue.CrownFor("goo"));
        }

        [Test]
        public void ScopedEffectsUseTowerAssetNames()
        {
            Assert.AreEqual("FireAnt", _catalogue.FindNode("fire.1").Effects[0].TowerId);
            Assert.AreEqual("CarpenterAnt", _catalogue.FindNode("carpenter.3").Effects[0].TowerId);
            Assert.AreEqual("SapAnt", _catalogue.FindNode("winter.3").Effects[0].TowerId);
        }

        [Test]
        public void SkyPositionsInsideReferenceAndSpaced()
        {
            // Only one crown shows at a time (the chosen kingdom's), so the three crowns share one cluster
            // spot. Each crown is checked together with the trunk instead of against the other crowns.
            foreach (SkillTreeData crown in _catalogue.Crowns)
            {
                List<SkillNodeData> nodes = _catalogue.Trunk.Nodes.Concat(crown.Nodes).ToList();
                foreach (SkillNodeData node in nodes)
                {
                    Assert.GreaterOrEqual(node.SkyPosition.x, 0f, node.Id);
                    Assert.LessOrEqual(node.SkyPosition.x, 1920f, node.Id);
                    Assert.GreaterOrEqual(node.SkyPosition.y, 0f, node.Id);
                    Assert.LessOrEqual(node.SkyPosition.y, 1080f, node.Id);
                }

                for (int i = 0; i < nodes.Count; i++)
                {
                    for (int j = i + 1; j < nodes.Count; j++)
                    {
                        float distance = Vector2.Distance(nodes[i].SkyPosition, nodes[j].SkyPosition);
                        Assert.GreaterOrEqual(distance, 60f, $"{nodes[i].Id} and {nodes[j].Id} are too close");
                    }
                }
            }
        }

        [Test]
        public void BootstrapSceneHasSkillTreeBootstrapWithCatalogue()
        {
            Scene scene = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Additive);
            try
            {
                SkillTreeBootstrap[] found = scene.GetRootGameObjects()
                    .SelectMany(go => go.GetComponentsInChildren<SkillTreeBootstrap>(true))
                    .ToArray();
                Assert.AreEqual(1, found.Length);

                var so = new SerializedObject(found[0]);
                Assert.IsNotNull(so.FindProperty("_catalogue").objectReferenceValue);
                Assert.AreEqual(_catalogue, so.FindProperty("_catalogue").objectReferenceValue);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
