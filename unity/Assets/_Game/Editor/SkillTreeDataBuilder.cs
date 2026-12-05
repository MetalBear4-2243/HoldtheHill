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
    /// Writes the skill tree content (trunk, Fire, Carpenter and Winter crowns) as ScriptableObject assets,
    /// the catalogue asset, and adds a SkillTreeBootstrap holding the catalogue to Bootstrap.unity.
    /// Safe to run repeatedly: existing assets are updated in place so their GUIDs stay stable, and the
    /// Bootstrap object is found before it is created. Rerun it after any Alpha builder rerun of Bootstrap.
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
        private static readonly Vector2 RootSky = new Vector2(960f, 140f);
        private static readonly Vector2 CrownCentre = new Vector2(300f, 260f);
        private const float CrownRadius = 110f;

        private static readonly Color BallisticsColour = new Color(0.90f, 0.35f, 0.15f);
        private static readonly Color ControlColour = new Color(0.95f, 0.72f, 0.15f);
        private static readonly Color EconomyColour = new Color(0.98f, 0.85f, 0.55f);
        private static readonly Color TrunkColour = new Color(0.95f, 0.65f, 0.15f);
        private static readonly Color FireColour = new Color(1.00f, 0.40f, 0.10f);
        private static readonly Color CarpenterColour = new Color(0.65f, 0.45f, 0.25f);
        private static readonly Color WinterColour = new Color(0.55f, 0.80f, 1.00f);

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
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolder(TrunkFolder);
            foreach (string crown in new[] { "fire", "carpenter", "winter" })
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
                WriteCrown("winter", "Winter", WinterColour, Winter(), root),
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
                Stat("Drilled Strikes", 3, "Tower fire rate +{value}%", StatId.TowerFireRate, ModOp.Percent, 5f),
                Stat("Hardened Jaws", 3, "Tower damage +{value}%", StatId.TowerDamage, ModOp.Percent, 5f),
                Stat("Long Sight", 4, "Tower range +{value}%", StatId.TowerRange, ModOp.Percent, 5f),
                Stat("Battle Rhythm", 4, "Tower fire rate +{value}%", StatId.TowerFireRate, ModOp.Percent, 5f),
                Stat("Veteran Bite", 5, "Tower damage +{value}%", StatId.TowerDamage, ModOp.Percent, 10f),
                Capstone("Founding Swarm", 6, "Start each run with one free Ant tower placement: the next Ant tower costs 0.", RunPerk.FoundingSwarm),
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
                Capstone("Second Chance", 6, "Once per run, when the hill would fall, it holds at 25% health instead.", RunPerk.SecondChance),
            };
        }

        private static NodeDef[] Economy()
        {
            return new[]
            {
                Stat("Full Larder", 2, "Starting honeydew +{value}", StatId.StartingHoneydew, ModOp.Add, 25f),
                Stat("Rich Pickings", 2, "Honeydew bounty +{value}%", StatId.Bounty, ModOp.Percent, 5f),
                Stat("Thrifty Builders", 3, "Build cost {value}%", StatId.TowerBuildCost, ModOp.Percent, -5f),
                Stat("Good Harvest", 3, "Wave reward +{value}%", StatId.WaveReward, ModOp.Percent, 10f),
                // SellRefund is a 0..1 fraction, so +10 points is Add 0.10; the text names the points itself.
                Stat("Salvage Crew", 4, "Sell refund +10 points", StatId.SellRefund, ModOp.Add, 0.10f),
                Stat("Cheap Tools", 4, "Upgrade cost {value}%", StatId.TowerUpgradeCost, ModOp.Percent, -5f),
                Stat("Deep Stores", 5, "Starting honeydew +{value}", StatId.StartingHoneydew, ModOp.Add, 50f),
                Stat("Royal Guard", 6, "Queen max health +{value}%", StatId.QueenMaxHealth, ModOp.Percent, 20f),
            };
        }

        private static NodeDef[] Fire()
        {
            return new[]
            {
                Stat("Searing Bite", 3, "Fire Ant damage +{value}%", StatId.TowerDamage, ModOp.Percent, 10f, "FireAnt"),
                Stat("Wider Flame", 3, "Fire Ant flame cone +{value}%", StatId.FlameCone, ModOp.Percent, 10f, "FireAnt"),
                Stat("Kindled Rhythm", 3, "All towers' fire rate +{value}%", StatId.TowerFireRate, ModOp.Percent, 3f),
                Stat("Far Embers", 4, "Fire Ant range +{value}%", StatId.TowerRange, ModOp.Percent, 10f, "FireAnt"),
                Capstone("Wildfire", 5, "Every tower's hits have a 15% chance to set a 3 second burn, 4 damage per second.", RunPerk.Wildfire),
            };
        }

        private static NodeDef[] Carpenter()
        {
            return new[]
            {
                Stat("Heavy Charges", 3, "Mine damage +{value}%", StatId.MineDamage, ModOp.Percent, 10f),
                // The spec's mine lifetime stat does not exist; mines gain blast radius instead.
                Stat("Blast Powder", 3, "Mine blast radius +{value}%", StatId.MineBlastRadius, ModOp.Percent, 15f),
                Stat("Bulk Lumber", 3, "Carpenter Ant build cost {value}%", StatId.TowerBuildCost, ModOp.Percent, -10f, "CarpenterAnt"),
                Stat("Sawyer's Eye", 4, "Carpenter Ant range +{value}%", StatId.TowerRange, ModOp.Percent, 10f, "CarpenterAnt"),
                Capstone("Chain Reaction", 5, "A mine that goes off sets off any other mine within 1 cell, after a 0.15 second delay.", RunPerk.ChainReaction),
            };
        }

        private static NodeDef[] Winter()
        {
            return new[]
            {
                Stat("Biting Cold", 3, "Slow strength +{value}%", StatId.SlowStrength, ModOp.Percent, 10f),
                Stat("Lingering Frost", 3, "Slow duration +{value}%", StatId.SlowDuration, ModOp.Percent, 10f),
                Stat("Sap Reach", 3, "Sap Ant range +{value}%", StatId.TowerRange, ModOp.Percent, 10f, "SapAnt"),
                Stat("Cold Fangs", 4, "Tower damage +{value}%", StatId.TowerDamage, ModOp.Percent, 3f),
                Capstone("Deep Frost", 5, "Every hit adds one chill stack (2% slow, up to 5). At 5 stacks the enemy freezes for 1 second, then the stacks clear. Bosses are immune to the freeze but not the slow.", RunPerk.DeepFrost),
            };
        }

        // ---------- sky positions ----------

        // Ballistics: a lightning zigzag striking down-left from the root.
        private static Vector2 BallisticsPosition(int n)
        {
            var along = new Vector2(-0.6f, 0.8f);
            var across = new Vector2(0.8f, 0.6f);
            float side = n % 2 == 1 ? 40f : -40f;
            return RootSky + along * (90f * n) + across * side;
        }

        // Control: a snake wave running straight down.
        private static Vector2 ControlPosition(int n)
        {
            float x = 80f * Mathf.Round(Mathf.Sin(n * Mathf.PI / 2f));
            return new Vector2(RootSky.x + x, RootSky.y + 100f * n);
        }

        // Economy: a honeycomb hexagon down-right, then the centre cell, then the capstone below.
        private static Vector2 EconomyPosition(int n)
        {
            var centre = new Vector2(1380f, 520f);
            if (n <= 6)
            {
                float angle = (-150f + 60f * (n - 1)) * Mathf.Deg2Rad;
                return centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 120f;
            }

            return n == 7 ? centre : centre + new Vector2(0f, 260f);
        }

        private static Vector2 CrownPosition(int n)
        {
            float angle = (-90f + 72f * (n - 1)) * Mathf.Deg2Rad;
            return CrownCentre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * CrownRadius;
        }

        // ---------- asset writing ----------

        private static List<SkillNodeData> WriteChain(string folder, string prefix, NodeDef[] defs, SkillNodeData root, System.Func<int, Vector2> position)
        {
            var nodes = new List<SkillNodeData>();
            SkillNodeData previous = root;
            for (int i = 0; i < defs.Length; i++)
            {
                int n = i + 1;
                SkillNodeData node = WriteNode(folder, prefix + "." + n, defs[i], new List<SkillNodeData> { previous }, Round(position(n)));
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

        private static Vector2 Round(Vector2 v)
        {
            return new Vector2(Mathf.Round(v.x), Mathf.Round(v.y));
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
