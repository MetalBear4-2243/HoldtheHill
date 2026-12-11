using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.SkillTree;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Writes the skill tree content (trunk, Fire, Carpenter and Army crowns) as ScriptableObject assets,
    /// the catalogue asset, and adds a SkillTreeBootstrap holding the catalogue to Bootstrap.unity.
    /// Safe to run repeatedly: existing assets are updated in place so their GUIDs stay stable, and the
    /// Bootstrap object is found before it is created. Rerun it after any Alpha builder rerun of Bootstrap.
    /// Each node's Icon is the full-colour <c>Features/SkillTree/Art/Icons/&lt;id&gt;.png</c>.
    /// </summary>
    internal static class SkillTreeDataBuilder
    {
        private const string DataFolder = "Assets/_Game/Features/SkillTree/Data";
        private const string TrunkFolder = DataFolder + "/Trunk";
        private const string CrownsFolder = DataFolder + "/Crowns";
        private const string CataloguePath = DataFolder + "/SkillTreeCatalogue.asset";
        private const string BootstrapScenePath = "Assets/_Game/Scenes/Bootstrap.unity";
        private const string BootstrapObjectName = "SkillTreeBootstrap";

        private const string RootId = "trunk.root";

        // Everything is positioned in a 1920 x 1080 reference space.
        private static readonly Vector2 RootSky = new Vector2(960f, 192f);

        private static readonly Color BallisticsColour = new Color(0.90f, 0.35f, 0.15f);
        private static readonly Color ControlColour = new Color(0.95f, 0.72f, 0.15f);
        private static readonly Color EconomyColour = new Color(0.98f, 0.85f, 0.55f);
        private static readonly Color TrunkColour = new Color(0.95f, 0.65f, 0.15f);
        private static readonly Color FireColour = new Color(1.00f, 0.40f, 0.10f);
        private static readonly Color CarpenterColour = new Color(0.65f, 0.45f, 0.25f);
        private static readonly Color ArmyColour = new Color(0.62f, 0.74f, 0.22f);

        private struct NodeDef
        {
            public string Name;
            public int Cost;
            public string Description;
            public RunPerk Perk;
            public StatModifierSpec[] Effects;
        }

        [MenuItem("Tools/Hold the Hill/Skill Tree/Build Tree Data")]
        public static void Build()
        {
            if (!BuilderFreeze.Allow(nameof(SkillTreeDataBuilder)))
            {
                return;
            }

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolder(TrunkFolder);
            foreach (string crown in new[] { "fire", "carpenter", "army" })
            {
                EnsureFolder(CrownsFolder + "/" + crown);
            }

            // Trunk: the root plus three chains.
            SkillNodeData root = WriteNode(TrunkFolder, RootId, new NodeDef
            {
                Name = "Queen Root",
                Cost = 1,
                Description = "Honeydew bounty +{value}%. Opens all three branches.",
                Effects = new[] { Spec(StatId.Bounty, ModOp.Percent, 5f) },
            }, new List<SkillNodeData>(), RootSky);

            var trunkNodes = new List<SkillNodeData> { root };
            trunkNodes.AddRange(WriteChain(TrunkFolder, "ballistics", Ballistics(), root, BallisticsPosition));
            trunkNodes.AddRange(WriteChain(TrunkFolder, "control", Control(), root, ControlPosition));
            trunkNodes.AddRange(WriteChain(TrunkFolder, "economy", Economy(), root, EconomyPosition));
            SkillTreeData trunk = WriteTree(TrunkFolder + "/Tree_Trunk.asset", "trunk", "Trunk", TrunkColour, trunkNodes);

            // Crowns: node 1 requires the root, then a chain.
            var crowns = new List<SkillTreeData>
            {
                WriteCrown("fire", "Fire", FireColour, Fire(), root),
                WriteCrown("carpenter", "Carpenter", CarpenterColour, Carpenter(), root),
                WriteCrown("army", "Army", ArmyColour, Army(), root),
            };

            SkillTreeCatalogue catalogue = LoadOrCreate<SkillTreeCatalogue>(CataloguePath);
            catalogue.Trunk = trunk;
            catalogue.Crowns = crowns;
            EditorUtility.SetDirty(catalogue);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            WireBootstrap();
            Debug.Log("Skill tree data built: 25 trunk nodes, 3 crowns of 5, catalogue wired into Bootstrap.");
        }

        // ---------- content ----------

        private static StatModifierSpec Spec(StatId stat, ModOp op, float value, string towerId = null)
        {
            return new StatModifierSpec { Stat = stat, Op = op, Value = value, TowerId = towerId ?? string.Empty };
        }

        private static NodeDef Stat(string name, int cost, string description, StatId stat, ModOp op, float value, string towerId = null)
        {
            return new NodeDef
            {
                Name = name,
                Cost = cost,
                Description = description,
                Effects = new[] { Spec(stat, op, value, towerId) },
            };
        }

        private static NodeDef Capstone(string name, int cost, string description, RunPerk perk)
        {
            return new NodeDef { Name = name, Cost = cost, Description = description, Perk = perk, Effects = new StatModifierSpec[0] };
        }

        private static NodeDef[] Ballistics()
        {
            return new[]
            {
                Stat("Sharp Mandibles", 2, "Tower damage +{value}%", StatId.TowerDamage, ModOp.Percent, 5f),
                Stat("Keen Antennae", 2, "Tower range +{value}%", StatId.TowerRange, ModOp.Percent, 5f),
                Stat("Drilled Strikes", 3, "Tower attack speed +{value}%", StatId.TowerFireRate, ModOp.Percent, 5f),
                Stat("Hardened Jaws", 3, "Tower damage +{value}%", StatId.TowerDamage, ModOp.Percent, 5f),
                Stat("Long Sight", 4, "Tower range +{value}%", StatId.TowerRange, ModOp.Percent, 5f),
                Stat("Battle Rhythm", 4, "Tower attack speed +{value}%", StatId.TowerFireRate, ModOp.Percent, 5f),
                Stat("Veteran Bite", 5, "Tower damage +{value}%", StatId.TowerDamage, ModOp.Percent, 10f),
                Capstone("Founding Swarm", 6, "Your first {starter} in each fight is free.", RunPerk.FoundingSwarm),
            };
        }

        private static NodeDef[] Control()
        {
            return new[]
            {
                Stat("Sticky Sap", 2, "Slow strength +{value}%", StatId.SlowStrength, ModOp.Percent, 10f),
                Stat("Lingering Venom", 2, "Poison duration +{value}%", StatId.PoisonDuration, ModOp.Percent, 15f),
                Stat("Deeper Traps", 3, "Mine damage +{value}%", StatId.MineDamage, ModOp.Percent, 10f),
                Stat("Thick Sap", 3, "Slow duration +{value}%", StatId.SlowDuration, ModOp.Percent, 15f),
                Stat("Potent Venom", 4, "Poison damage +{value}%", StatId.PoisonDamage, ModOp.Percent, 10f),
                // The spec's mine lifetime stat does not exist; mines gain blast radius instead.
                Stat("Wide Blast", 4, "Mine blast radius +{value}%", StatId.MineBlastRadius, ModOp.Percent, 20f),
                Stat("Wide Flame", 5, "Flame cone +{value}%", StatId.FlameCone, ModOp.Percent, 15f),
                Capstone("Second Chance", 6, "Once per fight, when the Queen would fall, she holds at 25% health instead.", RunPerk.SecondChance),
            };
        }

        private static NodeDef[] Economy()
        {
            return new[]
            {
                Stat("Full Larder", 2, "Starting Honeydew +{value}", StatId.StartingHoneydew, ModOp.Add, 25f),
                Stat("Rich Pickings", 2, "Honeydew bounty +{value}%", StatId.Bounty, ModOp.Percent, 5f),
                Stat("Thrifty Builders", 3, "Build cost {value}%", StatId.TowerBuildCost, ModOp.Percent, -5f),
                Stat("Good Harvest", 3, "Wave reward +{value}%", StatId.WaveReward, ModOp.Percent, 10f),
                // SellRefund is a 0..1 fraction, so +10 points is Add 0.10 (75% to 85%); the text names the result itself.
                Stat("Salvage Crew", 4, "Selling pays back 85%, not 75%", StatId.SellRefund, ModOp.Add, 0.10f),
                Stat("Cheap Tools", 4, "Upgrade cost {value}%", StatId.TowerUpgradeCost, ModOp.Percent, -5f),
                Stat("Deep Stores", 5, "Starting Honeydew +{value}", StatId.StartingHoneydew, ModOp.Add, 50f),
                Stat("Royal Guard", 6, "Queen max health +{value}%", StatId.QueenMaxHealth, ModOp.Percent, 20f),
            };
        }

        private static NodeDef[] Fire()
        {
            return new[]
            {
                Stat("Searing Bite", 3, "Kiln Brewer damage +{value}%", StatId.TowerDamage, ModOp.Percent, 10f, "FireAnt"),
                Stat("Wider Flame", 3, "Kiln Brewer flame cone +{value}%", StatId.FlameCone, ModOp.Percent, 10f, "FireAnt"),
                Stat("Kindled Rhythm", 3, "Tower attack speed +{value}%", StatId.TowerFireRate, ModOp.Percent, 3f),
                Stat("Far Embers", 4, "Kiln Brewer range +{value}%", StatId.TowerRange, ModOp.Percent, 10f, "FireAnt"),
                Capstone("Wildfire", 5, "Each hit has a 15% chance to burn the bug: 4 damage a second for 3 s.", RunPerk.Wildfire),
            };
        }

        private static NodeDef[] Carpenter()
        {
            return new[]
            {
                Stat("Heavy Charges", 3, "Mine damage +{value}%", StatId.MineDamage, ModOp.Percent, 10f),
                // The spec's mine lifetime stat does not exist; mines gain blast radius instead.
                Stat("Blast Powder", 3, "Mine blast radius +{value}%", StatId.MineBlastRadius, ModOp.Percent, 15f),
                Stat("Bulk Lumber", 3, "Timber Major build cost {value}%", StatId.TowerBuildCost, ModOp.Percent, -10f, "CarpenterAnt"),
                Stat("Sawyer's Eye", 4, "Timber Major range +{value}%", StatId.TowerRange, ModOp.Percent, 10f, "CarpenterAnt"),
                Capstone("Chain Reaction", 5, "A mine that goes off sets off every mine within 1 cell.", RunPerk.ChainReaction),
            };
        }

        // The Army crown took the Winter crown's place on 2026-12-10 (three kingdoms; design TD, section D).
        private static NodeDef[] Army()
        {
            return new[]
            {
                Stat("Forced March", 3, "Bivouac build cost {value}%", StatId.TowerBuildCost, ModOp.Percent, -10f, "Ant"),
                Stat("Venom Ration", 3, "Poison damage +{value}%", StatId.PoisonDamage, ModOp.Percent, 10f),
                Stat("Lingering Venom", 3, "Poison lasts +{value}% longer", StatId.PoisonDuration, ModOp.Percent, 15f),
                Stat("War Drum", 4, "Raid Bugler rally +{value}%", StatId.TowerDamage, ModOp.Percent, 10f, "MatabeleAnt"),
                Capstone("Marching Orders", 5, "Every fifth tower you build in a fight is free.", RunPerk.MarchingOrders),
            };
        }

        // ---------- sky positions ----------
        // The page shows the art at 2x: 48 px drops drawn at 96, the root gem at 192, over the 2x sky.
        // Every position is even, so each art pixel lands on a whole 2x2 block. The layout keeps 132 px
        // or more between node centres, no line longer than 360 px, clear of the top bar (84 px) and of
        // the side card (x 1540-1900, y 260-900), and no two lines cross. Checked by SkillTreeDataTests.

        // Ballistics: a lightning bolt striking down-left from the root, under the crown, in steep and
        // flat strokes.
        private static readonly Vector2[] BallisticsSky =
        {
            new Vector2(830f, 320f), new Vector2(800f, 452f), new Vector2(694f, 540f), new Vector2(612f, 648f),
            new Vector2(480f, 676f), new Vector2(418f, 796f), new Vector2(286f, 824f), new Vector2(226f, 944f),
        };

        // Control: a snake running straight down from the root, swinging 108 px right and back.
        private static readonly Vector2[] ControlSky =
        {
            new Vector2(960f, 372f), new Vector2(1068f, 452f), new Vector2(960f, 532f), new Vector2(1068f, 612f),
            new Vector2(960f, 692f), new Vector2(1068f, 772f), new Vector2(960f, 852f), new Vector2(1068f, 932f),
        };

        // Economy: a honeycomb cell just right of the root (radius 140 round 1316, 330), walked clockwise
        // from its lower-left corner, so the one side the chain leaves open faces down-left. Then its
        // centre, then the Royal Guard capstone out through that open side, below the cell: no line
        // crosses another (a capstone through any other side would cut a honeycomb edge).
        private static readonly Vector2[] EconomySky =
        {
            new Vector2(1194f, 400f), new Vector2(1194f, 260f), new Vector2(1316f, 190f), new Vector2(1438f, 260f),
            new Vector2(1438f, 400f), new Vector2(1316f, 470f), new Vector2(1316f, 330f), new Vector2(1200f, 560f),
        };

        // Crowns (one patch, only the chosen one shows): a pentagon of radius 130 round (560, 280), left of
        // the root. Node 1 is the upper-right corner, nearest the root; the chain runs clockwise and ends
        // at the top point, the capstone. The crest sits in the middle, the name under it.
        private static readonly Vector2[] CrownSky =
        {
            new Vector2(684f, 240f), new Vector2(636f, 386f), new Vector2(484f, 386f), new Vector2(436f, 240f),
            new Vector2(560f, 150f),
        };

        private static Vector2 BallisticsPosition(int n)
        {
            return BallisticsSky[n - 1];
        }

        private static Vector2 ControlPosition(int n)
        {
            return ControlSky[n - 1];
        }

        private static Vector2 EconomyPosition(int n)
        {
            return EconomySky[n - 1];
        }

        private static Vector2 CrownPosition(int n)
        {
            return CrownSky[n - 1];
        }

        // ---------- asset writing ----------

        private static List<SkillNodeData> WriteChain(string folder, string prefix, NodeDef[] defs, SkillNodeData root, System.Func<int, Vector2> position)
        {
            var nodes = new List<SkillNodeData>();
            SkillNodeData previous = root;
            for (int i = 0; i < defs.Length; i++)
            {
                int n = i + 1;
                SkillNodeData node = WriteNode(folder, prefix + "." + n, defs[i], new List<SkillNodeData> { previous }, position(n));
                nodes.Add(node);
                previous = node;
            }

            return nodes;
        }

        private static SkillTreeData WriteCrown(string id, string displayName, Color colour, NodeDef[] defs, SkillNodeData root)
        {
            string folder = CrownsFolder + "/" + id;
            List<SkillNodeData> nodes = WriteChain(folder, id, defs, root, CrownPosition);
            return WriteTree(folder + "/Crown_" + id + ".asset", id, displayName, colour, nodes);
        }

        private static SkillNodeData WriteNode(string folder, string id, NodeDef def, List<SkillNodeData> requires, Vector2 sky)
        {
            SkillNodeData node = LoadOrCreate<SkillNodeData>(folder + "/" + id + ".asset");
            node.Id = id;
            node.DisplayName = def.Name;
            node.Description = def.Description;
            node.Cost = def.Cost;
            node.Requires = requires;
            node.Effects = new List<StatModifierSpec>(def.Effects);
            node.Perk = def.Perk;
            node.SkyPosition = sky;
            node.Icon = SkillTreeArt.LoadSprite(SkillTreeArt.IconPath(id));
            if (node.Icon == null)
            {
                Debug.LogWarning($"No icon for {id} at {SkillTreeArt.IconPath(id)}; the node shows its cost instead.");
            }

            EditorUtility.SetDirty(node);
            return node;
        }

        private static SkillTreeData WriteTree(string path, string id, string displayName, Color colour, List<SkillNodeData> nodes)
        {
            SkillTreeData tree = LoadOrCreate<SkillTreeData>(path);
            tree.Id = id;
            tree.DisplayName = displayName;
            tree.BranchColour = colour;
            tree.Nodes = nodes;
            EditorUtility.SetDirty(tree);
            return tree;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(assetFolder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(assetFolder));
        }

        // ---------- bootstrap ----------

        private static void WireBootstrap()
        {
            Scene bootstrap = EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);

            // OpenScene unloads loose ScriptableObjects, so the catalogue is loaded only now.
            var catalogue = AssetDatabase.LoadAssetAtPath<SkillTreeCatalogue>(CataloguePath);

            SkillTreeBootstrap component = AlphaRunFrameBuilder.FindInScene<SkillTreeBootstrap>(bootstrap);
            if (component == null)
            {
                var go = new GameObject(BootstrapObjectName);
                SceneManager.MoveGameObjectToScene(go, bootstrap);
                component = go.AddComponent<SkillTreeBootstrap>();
                Debug.Log($"Created '{BootstrapObjectName}' in {bootstrap.name}.");
            }

            var so = new SerializedObject(component);
            so.FindProperty("_catalogue").objectReferenceValue = catalogue;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(bootstrap);
            EditorSceneManager.SaveScene(bootstrap);
        }
    }
}
