using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Battlefields: the shared battle scene's level id, the road and hazard hooks the loader calls,
    /// and the battlefield assets the builder wrote from the map art's JSON.
    /// </summary>
    public class BattlefieldTests
    {
        private const string SetPath = "Assets/_Game/Features/Levels/Data/BattlefieldSet.asset";

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
            BattlefieldChoice.Clear();
        }

        private static BattlefieldSet LoadSet()
        {
            var set = AssetDatabase.LoadAssetAtPath<BattlefieldSet>(SetPath);
            Assert.IsNotNull(set, $"{SetPath} is missing. Run Tools > Hold the Hill > Battlefields.");
            return set;
        }

        private EnemyPath MakePath(params Vector2[] children)
        {
            var go = new GameObject("Test Path");
            _made.Add(go);
            for (int i = 0; i < children.Length; i++)
            {
                var child = new GameObject($"Waypoint {i}");
                child.transform.SetParent(go.transform, false);
                child.transform.position = children[i];
            }

            return go.AddComponent<EnemyPath>();
        }

        // ---- Level id ---------------------------------------------------------------------------

        [Test]
        public void TheFieldLevel_IsFound_ButNotOnTheClassicList()
        {
            Assert.IsTrue(LevelCatalogue.TryFind(LevelCatalogue.FieldLevelId, out LevelInfo field));
            Assert.AreEqual("L10_Field", field.Id);
            Assert.IsFalse(field.ShowsControlsHelp);
            Assert.IsFalse(LevelCatalogue.IsBossLevel(LevelCatalogue.FieldLevelId));
            foreach (LevelInfo level in LevelCatalogue.All)
            {
                Assert.AreNotEqual(LevelCatalogue.FieldLevelId, level.Id, "The Map Room makes one pin per listed level.");
            }

            Assert.IsTrue(LevelScenes.TryGetLevelId(LevelScenes.Gameplay(LevelCatalogue.FieldLevelId), out string id));
            Assert.AreEqual(LevelCatalogue.FieldLevelId, id);
        }

        [Test]
        public void TheFieldScenes_AreOnTheBuildList()
        {
            var enabled = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled)
                {
                    enabled.Add(System.IO.Path.GetFileNameWithoutExtension(scene.path));
                }
            }

            CollectionAssert.Contains(enabled, LevelScenes.Terrain(LevelCatalogue.FieldLevelId));
            CollectionAssert.Contains(enabled, LevelScenes.Gameplay(LevelCatalogue.FieldLevelId));
        }

        // ---- EnemyPath.SetWaypoints -------------------------------------------------------------

        [Test]
        public void SetWaypoints_MovesAddsAndRemovesChildren()
        {
            EnemyPath path = MakePath(new Vector2(0, 0), new Vector2(1, 0), new Vector2(2, 0));
            Transform first = path.transform.GetChild(0);

            path.SetWaypoints(new[] { new Vector2(-9f, 2.5f), new Vector2(3f, 2.5f) });

            Assert.AreEqual(2, path.Waypoints.Count);
            Assert.AreEqual(new Vector3(-9f, 2.5f, 0f), path.Waypoints[0]);
            Assert.AreEqual(new Vector3(3f, 2.5f, 0f), path.Waypoints[1]);
            Assert.AreEqual(2, path.transform.childCount, "The spare waypoint object goes.");
            Assert.AreSame(first, path.transform.GetChild(0), "Waypoint 0 is kept: the spawner points at it.");
            Assert.AreEqual(new Vector3(-9f, 2.5f, 0f), first.position);

            path.SetWaypoints(new[] { new Vector2(0f, 0f), new Vector2(0f, 4f), new Vector2(5f, 4f), new Vector2(5f, 0f) });

            Assert.AreEqual(4, path.Waypoints.Count);
            Assert.AreEqual(4, path.transform.childCount);
            Assert.AreEqual(new Vector3(5f, 0f, 0f), path.transform.GetChild(3).position);
        }

        [Test]
        public void SetWaypoints_WithDrawRoad_LaysOneRoad_AndReplacesIt()
        {
            EnemyPath path = MakePath();
            path.SetWaypoints(new[] { new Vector2(0f, 0f), new Vector2(4f, 0f), new Vector2(4f, 3f) }, drawRoad: true);
            Transform road = path.transform.Find("Road");
            Assert.IsNotNull(road);
            Assert.AreEqual(2, road.childCount, "One piece per stretch.");

            path.SetWaypoints(new[] { new Vector2(0f, 0f), new Vector2(4f, 0f) }, drawRoad: true);
            int roads = 0;
            foreach (Transform child in path.transform)
            {
                roads += child.name == "Road" ? 1 : 0;
            }

            Assert.AreEqual(1, roads);
            Assert.AreEqual(1, path.transform.Find("Road").childCount);
            Assert.AreEqual(2, path.Waypoints.Count, "Road pieces are not waypoints.");

            path.SetWaypoints(new[] { new Vector2(0f, 0f), new Vector2(4f, 0f) });
            Assert.IsNull(path.transform.Find("Road"), "No plain road over map art.");
        }

        [Test]
        public void Blocks_FollowsTheNewRoad_AndTheNoBuildCells()
        {
            EnemyPath path = MakePath(new Vector2(-5f, 0.5f), new Vector2(5f, 0.5f));
            path.SetWaypoints(new[] { new Vector2(-5.5f, -2.5f), new Vector2(5.5f, -2.5f) });

            Assert.IsTrue(path.Blocks(new Vector3(0.5f, -2.5f), 1f), "A cell on the new road.");
            Assert.IsFalse(path.Blocks(new Vector3(0.5f, -1.5f), 1f), "The cell beside the road.");
            Assert.IsFalse(path.Blocks(new Vector3(0.5f, 0.5f), 1f), "The old road is gone.");

            path.SetNoBuildCells(new[] { new Vector2Int(3, 2), new Vector2Int(-4, -1) });
            Assert.IsTrue(path.Blocks(new Vector3(3.5f, 2.5f), 1f));
            Assert.IsTrue(path.Blocks(new Vector3(-3.5f, -0.5f), 1f), "Negative cells: lower-left corner (-4, -1).");
            Assert.IsFalse(path.Blocks(new Vector3(4.5f, 2.5f), 1f));

            path.SetNoBuildCells(null);
            Assert.IsFalse(path.Blocks(new Vector3(3.5f, 2.5f), 1f));
        }

        // ---- HazardScheduler.SetSchedule --------------------------------------------------------

        [Test]
        public void SetSchedule_ReplacesTheAsset_AndNullGoesBack()
        {
            var go = new GameObject("Test Hazards");
            _made.Add(go);
            var scheduler = go.AddComponent<HazardScheduler>();
            Assert.AreEqual(0, scheduler.ActiveEntries.Count, "No asset, no list: nothing.");

            var asset = ScriptableObject.CreateInstance<LevelHazardSchedule>();
            _made.Add(asset);
            asset.Entries.Add(new LevelHazardSchedule.Entry { Wave = 1 });
            asset.Entries.Add(new LevelHazardSchedule.Entry { Wave = 3 });
            var serialized = new SerializedObject(scheduler);
            serialized.FindProperty("_schedule").objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual(2, scheduler.ActiveEntries.Count);

            var mine = new List<LevelHazardSchedule.Entry> { new LevelHazardSchedule.Entry { Wave = 2, Delay = 4f, Position = new Vector2(1f, 2f) } };
            scheduler.SetSchedule(mine);
            mine.Clear();
            Assert.AreEqual(1, scheduler.ActiveEntries.Count, "The list is copied.");
            Assert.AreEqual(2, scheduler.ActiveEntries[0].Wave);
            Assert.AreEqual(new Vector2(1f, 2f), scheduler.ActiveEntries[0].Position);

            scheduler.SetSchedule(new List<LevelHazardSchedule.Entry>());
            Assert.AreEqual(0, scheduler.ActiveEntries.Count, "An empty list means no hazards, not the asset's.");

            scheduler.SetSchedule(null);
            Assert.AreEqual(2, scheduler.ActiveEntries.Count);
        }

        // ---- Hand-off ---------------------------------------------------------------------------

        [Test]
        public void Choice_KeepsFieldAndACopyOfTheHazards_UntilCleared()
        {
            var field = ScriptableObject.CreateInstance<BattlefieldData>();
            _made.Add(field);
            var hazards = new List<LevelHazardSchedule.Entry> { new LevelHazardSchedule.Entry { Wave = 2 } };

            BattlefieldChoice.Set(field, hazards);
            hazards.Clear();

            Assert.AreSame(field, BattlefieldChoice.Field);
            Assert.AreEqual(1, BattlefieldChoice.Hazards.Count);

            BattlefieldChoice.Set(field);
            Assert.IsNull(BattlefieldChoice.Hazards);

            BattlefieldChoice.Clear();
            Assert.IsNull(BattlefieldChoice.Field);
        }

        // ---- The assets -------------------------------------------------------------------------

        [Test]
        public void TheSet_HasTwoFieldsPerLand_AndTheMoon()
        {
            BattlefieldSet set = LoadSet();
            Assert.AreEqual(2, set.ForRegion("garden").Count);
            Assert.AreEqual(2, set.ForRegion("swamp").Count);
            Assert.AreEqual(2, set.ForRegion("dunes").Count);
            Assert.AreEqual(1, set.ForRegion("moon").Count);
            Assert.AreEqual(7, set.Fields.Count);

            var ids = new HashSet<string>();
            foreach (BattlefieldData field in set.Fields)
            {
                Assert.IsNotNull(field);
                Assert.IsTrue(ids.Add(field.Id), $"Duplicate battlefield id {field.Id}.");
                Assert.AreSame(field, set.Find(field.Id));
            }
        }

        [Test]
        public void Pick_GoesRoundTheRegionsFields_ByWedge()
        {
            BattlefieldSet set = LoadSet();
            Assert.AreEqual("Garden_A", set.Pick("garden", 1).Id);
            Assert.AreEqual("Garden_B", set.Pick("garden", 2).Id);
            Assert.AreEqual("Garden_A", set.Pick("garden", 3).Id);
            Assert.AreEqual("Garden_B", set.Pick("garden", 6).Id);
            Assert.AreEqual("Moon_A", set.Pick("moon", 4).Id);
            Assert.IsNull(set.Pick("nowhere", 1));
        }

        [Test]
        public void EveryField_HasAPictureAndARoadFromLeftToRight_InsideTheMap()
        {
            foreach (BattlefieldData field in LoadSet().Fields)
            {
                string id = field.Id;
                Assert.IsNotNull(field.MapArt, $"{id} has no picture.");
                Assert.AreEqual(field.WorldRect.width, field.MapArt.bounds.size.x, 0.001f, $"{id}: the picture is not as wide as its world rect.");
                Assert.AreEqual(field.WorldRect.height, field.MapArt.bounds.size.y, 0.001f, $"{id}: the picture is not as tall as its world rect.");
                Assert.AreEqual(TowerPlacer.MapCells, field.BuildArea, $"{id}: the Tower Placer builds on its own fixed cells.");
                Assert.GreaterOrEqual(field.Waypoints.Count, 2, id);
                Assert.Less(field.Spawn.x, -5f, $"{id}: enemies come in on the left.");
                Assert.Greater(field.Hill.x, 5f, $"{id}: the hill is on the right.");
                Assert.Greater(field.RoadLength, 20f, $"{id}: the road is too short to defend.");

                for (int i = 0; i < field.Waypoints.Count; i++)
                {
                    Vector2 point = field.Waypoints[i];
                    Assert.IsTrue(field.WorldRect.Contains(point), $"{id} waypoint {i} {point} is off the map.");
                    // Road centres sit on cell centres, so the 1-wide road covers whole cells.
                    Assert.AreEqual(0.5f, Mathf.Abs(point.y - Mathf.Floor(point.y)), 0.001f, $"{id} waypoint {i} is not on a row centre.");
                    if (i > 0)
                    {
                        Vector2 step = point - field.Waypoints[i - 1];
                        Assert.IsTrue(Mathf.Abs(step.x) < 0.001f || Mathf.Abs(step.y) < 0.001f, $"{id} stretch {i - 1} is diagonal.");
                        Assert.Greater(step.magnitude, 0.5f, $"{id} stretch {i - 1} has no length.");
                    }
                }
            }
        }

        [Test]
        public void EveryField_HazardSpotsAreOnTheRoad_AndNoBuildCellsAreOffIt()
        {
            foreach (BattlefieldData field in LoadSet().Fields)
            {
                EnemyPath path = MakePath();
                path.SetWaypoints(field.Waypoints);

                Assert.GreaterOrEqual(field.HazardSpots.Count, 2, $"{field.Id}: a Storm fight needs two hazard spots.");
                foreach (Vector2 spot in field.HazardSpots)
                {
                    Assert.Less(DistanceToRoad(field, spot), 0.01f, $"{field.Id}: hazard spot {spot} is not on the road.");
                }

                Assert.Greater(field.NoBuildCells.Count, 0, field.Id);
                foreach (Vector2Int cell in field.NoBuildCells)
                {
                    Assert.IsTrue(field.BuildArea.Contains(cell), $"{field.Id}: no-build cell {cell} is off the map.");
                    // The road's centre line never runs through one (the cells beside a road end, which
                    // sits on a cell edge, are half road and are listed: the hills stand there).
                    Assert.Greater(DistanceToRoad(field, new Vector2(cell.x + 0.5f, cell.y + 0.5f)), 0.49f,
                        $"{field.Id}: no-build cell {cell} is a road cell.");
                }

                // Plenty of room left to build: at least half the map.
                path.SetNoBuildCells(field.NoBuildCells);
                int free = 0;
                foreach (Vector2Int cell in field.BuildArea.allPositionsWithin)
                {
                    free += path.Blocks(new Vector3(cell.x + 0.5f, cell.y + 0.5f), 1f) ? 0 : 1;
                }

                Assert.Greater(free, 100, $"{field.Id}: only {free} of 200 cells can be built on.");
                Assert.Less(Vector2.Distance(field.EnemyHillCentre, field.Spawn), 1.01f, $"{field.Id}: the enemy hill's cells are not at the spawn.");
                Assert.Less(Vector2.Distance(field.HillCentre, field.Hill), 1.01f, $"{field.Id}: the hill's cells are not at the road's end.");
            }
        }

        private static float DistanceToRoad(BattlefieldData field, Vector2 point)
        {
            float closest = float.PositiveInfinity;
            for (int i = 0; i < field.Waypoints.Count - 1; i++)
            {
                Vector2 a = field.Waypoints[i];
                Vector2 ab = field.Waypoints[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude);
                closest = Mathf.Min(closest, Vector2.Distance(point, a + ab * t));
            }

            return closest;
        }
    }
}
