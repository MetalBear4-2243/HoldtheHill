using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HoldTheHill.Core.Save;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.SkillTree;
using HoldTheHill.Features.Towers;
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

            foreach (string id in new[] { "ballistics.1", "control.1", "economy.1", "fire.1", "carpenter.1", "army.1" })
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
                foreach (string crown in new[] { "fire", "carpenter", "army" })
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
            foreach (string id in new[] { "fire", "carpenter", "army" })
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
            // Rule changed 2026-12-10 (owner, three kingdoms): the Army crown took the Winter crown's place.
            Assert.AreEqual(RunPerk.MarchingOrders, _catalogue.FindNode("army.5").Perk);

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
            Assert.IsNull(_catalogue.CrownFor("winter"));
            Assert.IsNull(_catalogue.CrownFor("sugar"));
        }

        [Test]
        public void ScopedEffectsUseTowerAssetNames()
        {
            Assert.AreEqual("FireAnt", _catalogue.FindNode("fire.1").Effects[0].TowerId);
            Assert.AreEqual("CarpenterAnt", _catalogue.FindNode("carpenter.3").Effects[0].TowerId);
            Assert.AreEqual("MatabeleAnt", _catalogue.FindNode("army.4").Effects[0].TowerId);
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

                // The page draws the art at 2x (96 px drops): 132 px between centres leaves room for the
                // lines between them, and even positions keep every art pixel a whole 2x2 block.
                for (int i = 0; i < nodes.Count; i++)
                {
                    Assert.AreEqual(0f, nodes[i].SkyPosition.x % 2f, $"{nodes[i].Id} x is not even");
                    Assert.AreEqual(0f, nodes[i].SkyPosition.y % 2f, $"{nodes[i].Id} y is not even");
                    for (int j = i + 1; j < nodes.Count; j++)
                    {
                        float distance = Vector2.Distance(nodes[i].SkyPosition, nodes[j].SkyPosition);
                        Assert.GreaterOrEqual(distance, 132f, $"{nodes[i].Id} and {nodes[j].Id} are too close");
                    }
                }

                // No line from a node to its requirement runs longer than 360 px.
                foreach (SkillNodeData node in nodes)
                {
                    foreach (SkillNodeData requirement in node.Requires)
                    {
                        float length = Vector2.Distance(node.SkyPosition, requirement.SkyPosition);
                        Assert.LessOrEqual(length, 360f, $"the line from {node.Id} to {requirement.Id} is too long");
                    }
                }
            }
        }

        [Test]
        public void NoTwoTreeLinesCross()
        {
            // Each crown with the trunk, as only one crown shows. Lines that share a node meet there; any
            // other two must not touch.
            foreach (SkillTreeData crown in _catalogue.Crowns)
            {
                var lines = new List<(SkillNodeData From, SkillNodeData To)>();
                foreach (SkillNodeData node in _catalogue.Trunk.Nodes.Concat(crown.Nodes))
                {
                    foreach (SkillNodeData requirement in node.Requires)
                    {
                        lines.Add((node, requirement));
                    }
                }

                Assert.AreEqual(24 + 5, lines.Count, crown.Id);
                for (int i = 0; i < lines.Count; i++)
                {
                    for (int j = i + 1; j < lines.Count; j++)
                    {
                        var a = lines[i];
                        var b = lines[j];
                        if (a.From == b.From || a.From == b.To || a.To == b.From || a.To == b.To)
                        {
                            continue;
                        }

                        Assert.IsFalse(SegmentsTouch(a.From.SkyPosition, a.To.SkyPosition, b.From.SkyPosition, b.To.SkyPosition),
                            $"the line {a.From.Id}-{a.To.Id} crosses {b.From.Id}-{b.To.Id}");
                    }
                }
            }
        }

        // True when segments pq and rs meet anywhere, ends and collinear overlaps included.
        private static bool SegmentsTouch(Vector2 p, Vector2 q, Vector2 r, Vector2 s)
        {
            double d1 = Cross(r, s, p);
            double d2 = Cross(r, s, q);
            double d3 = Cross(p, q, r);
            double d4 = Cross(p, q, s);
            if (((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) && ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0)))
            {
                return true;
            }

            return (d1 == 0 && OnSegment(r, s, p)) || (d2 == 0 && OnSegment(r, s, q))
                   || (d3 == 0 && OnSegment(p, q, r)) || (d4 == 0 && OnSegment(p, q, s));
        }

        // The z of (b - a) x (c - a): which side of ab the point c is on.
        private static double Cross(Vector2 a, Vector2 b, Vector2 c)
        {
            return ((double)b.x - a.x) * ((double)c.y - a.y) - ((double)b.y - a.y) * ((double)c.x - a.x);
        }

        // c is collinear with ab; is it between them?
        private static bool OnSegment(Vector2 a, Vector2 b, Vector2 c)
        {
            return Mathf.Min(a.x, b.x) <= c.x && c.x <= Mathf.Max(a.x, b.x) && Mathf.Min(a.y, b.y) <= c.y && c.y <= Mathf.Max(a.y, b.y);
        }

        [Test]
        public void EveryNodeHasAnIcon()
        {
            foreach (SkillTreeData tree in AllTrees())
            {
                foreach (SkillNodeData node in tree.Nodes)
                {
                    Assert.IsNotNull(node.Icon, $"{node.Id} has no Icon; rerun Build Tree Data");
                    StringAssert.EndsWith("/Icons/" + node.Id + ".png", AssetDatabase.GetAssetPath(node.Icon), node.Id);
                }
            }
        }

        // Which component reads each stat in the game. A stat whose reader sits on no shipped prefab or
        // scene changes nothing (the slow nodes once read through SlowAura, which no prefab carries).
        private static readonly Dictionary<StatId, Type> Consumers = new Dictionary<StatId, Type>
        {
            { StatId.TowerDamage, typeof(Tower) },
            { StatId.TowerRange, typeof(Tower) },
            { StatId.TowerFireRate, typeof(Tower) },       // Tower divides its cooldown by TowerTempo.FireRateFactor
            { StatId.TowerUpgradeCost, typeof(Tower) },
            { StatId.FlameCone, typeof(Tower) },
            { StatId.TowerBuildCost, typeof(TowerPlacer) },
            { StatId.SellRefund, typeof(TowerPlacer) },
            { StatId.SlowStrength, typeof(SapPuddle) },
            { StatId.SlowDuration, typeof(SapPuddle) },
            { StatId.PoisonDamage, typeof(PoisonOnHits) },
            { StatId.PoisonDuration, typeof(PoisonOnHits) },
            { StatId.MineDamage, typeof(MineLayer) },
            { StatId.MineBlastRadius, typeof(Mine) },
            { StatId.Bounty, typeof(Bounty) },
            { StatId.WaveReward, typeof(WaveReward) },
            { StatId.StartingHoneydew, typeof(HoneydewWallet) },
            { StatId.QueenMaxHealth, typeof(Queen) },
        };

        [Test]
        public void EveryNodeStatHasALiveConsumer()
        {
            HashSet<StatId> used = new HashSet<StatId>(AllNodes()
                .Where(n => n.Effects != null)
                .SelectMany(n => n.Effects)
                .Select(e => e.Stat));
            Assert.IsNotEmpty(used);

            string[] prefabPaths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Game/Features" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();
            string[] scenePaths = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Game/Scenes" })
                .Select(AssetDatabase.GUIDToAssetPath).ToArray();

            var failures = new List<string>();
            foreach (StatId stat in used)
            {
                if (!Consumers.TryGetValue(stat, out Type consumer))
                {
                    failures.Add($"{stat}: no consumer listed in this test");
                    continue;
                }

                if (!OnAnyPrefab(consumer, prefabPaths) && !InAnyScene(consumer, scenePaths))
                {
                    failures.Add($"{stat}: no shipped prefab or scene carries {consumer.Name}");
                }
            }

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        private static bool OnAnyPrefab(Type component, string[] prefabPaths)
        {
            foreach (string path in prefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null && prefab.GetComponentsInChildren(component, true).Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // Scenes are checked as text for the script's guid, so none needs opening.
        private static bool InAnyScene(Type component, string[] scenePaths)
        {
            string guid = ScriptGuid(component);
            if (string.IsNullOrEmpty(guid))
            {
                return false;
            }

            string needle = "guid: " + guid;
            return scenePaths.Any(path => File.ReadAllText(path).Contains(needle));
        }

        private static string ScriptGuid(Type component)
        {
            foreach (string guid in AssetDatabase.FindAssets(component.Name + " t:MonoScript"))
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                if (script != null && script.GetClass() == component)
                {
                    return guid;
                }
            }

            return null;
        }

        [Test]
        public void DuplicateOwnedBallistics1_RefundsOnce_AndIsActiveOnce()
        {
            var data = new SaveData { ownedNodes = new List<string> { "ballistics.1", "ballistics.1" } };
            int cost = _catalogue.FindNode("ballistics.1").Cost;

            Assert.AreEqual(1, SkillTreeRule.ActiveNodes(data, _catalogue, "").Count());
            Assert.AreEqual(cost, SkillTreeRule.RefundAll(data, _catalogue));
            Assert.AreEqual(cost, data.amber);
        }

        [Test]
        public void FireRateEffectsAreGlobalAndNonNegative()
        {
            // TowerTempo.FireRateFactor reads with no tower id and never goes below 1, so a scoped or
            // negative fire rate effect would be dropped without a word (see StatId.TowerFireRate).
            foreach (SkillNodeData node in AllNodes())
            {
                if (node.Effects == null)
                {
                    continue;
                }

                foreach (StatModifierSpec spec in node.Effects.Where(e => e.Stat == StatId.TowerFireRate))
                {
                    Assert.IsTrue(string.IsNullOrEmpty(spec.TowerId), $"{node.Id}: fire rate cannot be per tower");
                    Assert.GreaterOrEqual(spec.Value, 0f, $"{node.Id}: fire rate cannot go below normal");
                }
            }
        }

        [Test]
        public void BootstrapSceneHasSkillTreeBootstrapWithCatalogue()
        {
            bool wasLoaded = SceneManager.GetSceneByPath(BootstrapScenePath).isLoaded;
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
                // A scene the user already had open stays open.
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
