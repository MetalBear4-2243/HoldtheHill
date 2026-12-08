using System.Collections;
using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Hazards;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.Tutorial;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// A battlefield plays: the shared battle scene (L10_Field) is loaded through the game's own
    /// loader with each battlefield chosen, a few of the game's enemies walk the whole road from the
    /// enemy ant hill to the Queen, and a tower can be bought with a click on free ground but not on
    /// the road or a no-build cell. Sets the player's settings file aside, as Bootstrap loads and saves it.
    /// </summary>
    /// <remarks>
    /// The name is chosen for its place in the run, which goes by class name: straight after NestInputTests.
    /// Found 2026-12-08: when an InputTestFixture class runs, then a plain test class boots Home
    /// (NestAmbienceTests), then another InputTestFixture class runs, the nest's key and pad actions are dead
    /// in that last class (7 NestInputTests failed with this class named BattlefieldPlayTests, which ran
    /// first). Fixture classes that run back to back are fine. Keep every InputTestFixture class of this
    /// folder together in the order until that is understood.
    /// </remarks>
    public class NestInputThenBattlefieldTests : InputTestFixture
    {
        private const string SetPath = "Assets/_Game/Features/Levels/Data/BattlefieldSet.asset";
        private const float TestSpeed = 12f; // world units per second, so a 54-unit road takes under 5 s
        private const int EnemiesPerRun = 3;

        private static readonly string[] FieldIds =
        {
            "Garden_A", "Garden_B", "Swamp_A", "Swamp_B", "Dunes_A", "Dunes_B", "Moon_A",
        };

        private readonly List<Vector3> _arrivals = new List<Vector3>();

        public override void Setup()
        {
            base.Setup();
            NestSceneTestKit.BackUpSettings();
            BattlefieldChoice.Clear();
            _arrivals.Clear();
            BasicEnemy.OnAnyDestinationReached += RecordArrival;
            // An enemy's name card holds the clock until it is clicked; these tests are not about lessons.
            Lessons.Store = new SeenEveryLesson();
        }

        // The level's objects (the Tower Placer above all) hold enabled input actions. They are switched
        // off here, while this test's input state is still the live one: [TearDown] runs before
        // [UnityTearDown], and actions left enabled past it break the input of the tests that follow.
        public override void TearDown()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && LevelScenes.IsLevelScene(scene.name))
                {
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        root.SetActive(false);
                    }
                }
            }

            base.TearDown();
        }

        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            BasicEnemy.OnAnyDestinationReached -= RecordArrival;
            BattlefieldChoice.Clear();
            Lessons.Store = null;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("NestInputThenBattlefieldTests_Clean");
        }

        private sealed class SeenEveryLesson : ILessonStore
        {
            public bool HasLesson(string key) => true;

            public bool HasCard(string key) => true;

            public void AddLesson(string key)
            {
            }

            public void AddCard(string key)
            {
            }
        }

        private void RecordArrival(BasicEnemy enemy)
        {
            _arrivals.Add(enemy.transform.position);
        }

        [UnityTest]
        public IEnumerator Field_EnemiesWalkTheWholeRoad_AndTowersGoOnFreeGroundOnly([ValueSource(nameof(FieldIds))] string fieldId)
        {
            InputSystem.AddDevice<Keyboard>();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            BattlefieldData field = LoadSet().Find(fieldId);
            Assert.IsNotNull(field, $"No battlefield '{fieldId}' in the set.");

            BattlefieldChoice.Set(field);
            yield return BootAndLoadField();

            // ---- The scene became this battlefield.
            var loader = Object.FindAnyObjectByType<BattlefieldLoader>();
            Assert.IsNotNull(loader, "L10_Field_Gameplay has no BattlefieldLoader.");
            Assert.AreSame(field, loader.Current);
            LevelRun run = LevelRun.Current;
            Assert.IsNotNull(run, "No LevelRun started.");
            var path = Object.FindAnyObjectByType<EnemyPath>();
            Assert.AreEqual(field.Waypoints.Count, path.Waypoints.Count);
            for (int i = 0; i < field.Waypoints.Count; i++)
            {
                Assert.AreEqual(field.Waypoints[i], (Vector2)path.Waypoints[i], $"Waypoint {i}.");
            }

            Assert.Less(Vector2.Distance(run.Queen.transform.position, field.Hill), 0.001f, "The Queen stands at the road's end.");
            Assert.IsNotNull(loader.EnemyAntHill, "No enemy ant hill object.");
            Assert.Less(Vector2.Distance(loader.EnemyAntHill.transform.position, field.Spawn), 0.001f, "The enemy ant hill is at the road's start.");
            Assert.IsTrue(loader.EnemyAntHill.enabled && loader.EnemyAntHill.sprite != null, "The enemy ant hill shows nothing.");
            Assert.AreEqual(0, Object.FindAnyObjectByType<HazardScheduler>().ActiveEntries.Count, "No hazards were chosen.");
            Assert.AreEqual(1, CountMapPictures(field.MapArt), "Exactly one object shows the battlefield's picture.");

            // ---- A few of the game's enemies walk it.
            List<GameObject> prefabs = EnemyPrefabs(run.Spawner);
            Assert.Greater(prefabs.Count, 0, "The spawner has no enemy prefabs to borrow.");
            var enemies = new List<BasicEnemy>();
            var next = new List<int>();
            double healthBefore = run.Queen.CurrentHealth;
            for (int i = 0; i < EnemiesPerRun; i++)
            {
                GameObject made = run.Spawner.SpawnEnemy(prefabs[i % prefabs.Count]);
                BasicEnemy enemy = made.GetComponent<BasicEnemy>();
                Assert.Less(Vector2.Distance(made.transform.position, field.Spawn), 0.001f, "Enemies come out at the road's start.");
                enemy.MoveSpeed = TestSpeed;
                enemies.Add(enemy);
                next.Add(0);
            }

            float worstStray = 0f;
            float deadline = Time.time + field.RoadLength / TestSpeed * 3f + 10f;
            while (_arrivals.Count < enemies.Count && Time.time < deadline)
            {
                for (int i = 0; i < enemies.Count; i++)
                {
                    if (enemies[i] == null || !enemies[i].IsActive)
                    {
                        continue;
                    }

                    Vector2 at = enemies[i].transform.position;
                    worstStray = Mathf.Max(worstStray, DistanceToRoad(field, at));
                    // An enemy stops exactly on each corner for a frame, so every corner is seen.
                    if (next[i] < field.Waypoints.Count && Vector2.Distance(at, field.Waypoints[next[i]]) < 0.1f)
                    {
                        next[i]++;
                    }
                }

                yield return null;
            }

            Assert.AreEqual(enemies.Count, _arrivals.Count, $"Only {_arrivals.Count} of {enemies.Count} enemies reached the hill in time.");
            foreach (Vector3 arrival in _arrivals)
            {
                Assert.Less(Vector2.Distance(arrival, field.Hill), 0.1f, "An enemy 'arrived' somewhere that is not the hill.");
            }

            for (int i = 0; i < enemies.Count; i++)
            {
                Assert.GreaterOrEqual(next[i], field.Waypoints.Count - 1, $"Enemy {i} skipped corners: it passed {next[i]} of {field.Waypoints.Count}.");
            }

            Assert.Less(worstStray, 0.05f, "An enemy left the road.");
            Assert.Less(run.Queen.CurrentHealth, healthBefore, "The Queen took no damage from enemies that reached her.");
            Assert.Greater(run.Queen.CurrentHealth, 0.0, "Three enemies must not end the run.");
            Assert.AreEqual(RunOutcome.Playing, run.Outcome);

            // ---- Towers: a click on the road or a prop builds nothing; a click on free ground builds.
            TowerPlacer placer = run.Placer;
            placer.Wallet.Honeydew.Earn(5000);
            Vector2Int prop = field.NoBuildCells[0];
            Vector2Int free = FreeCellBeside(path, field, prop);
            Vector2 middle = (field.Waypoints[0] + field.Waypoints[1]) * 0.5f;
            var road = new Vector2Int(Mathf.FloorToInt(middle.x), Mathf.FloorToInt(middle.y));
            Assert.IsTrue(path.Blocks(Centre(road), placer.CellSize), "The road cell is not blocked.");
            Assert.IsTrue(path.Blocks(Centre(prop), placer.CellSize), "The prop cell is not blocked.");
            Assert.IsFalse(path.Blocks(Centre(free), placer.CellSize), "The free cell is blocked.");

            placer.Select(0);
            Assert.IsNotNull(placer.Selected, "The Tower Placer offers no tower to select.");

            yield return Click(mouse, road);
            Assert.AreEqual(0, placer.Towers.Count, "A tower was built on the road.");
            yield return Click(mouse, prop);
            Assert.AreEqual(0, placer.Towers.Count, "A tower was built on a no-build cell.");
            yield return Click(mouse, free);
            Assert.AreEqual(1, placer.Towers.Count, "No tower was built on free ground (so the two checks above prove nothing).");
            Assert.IsTrue(placer.Towers.ContainsKey(free), "The tower is not on the cell that was clicked.");
        }

        [UnityTest]
        public IEnumerator NoChoice_ShowsTheDefault_AndANewChoiceShowsOnTheNextLoad()
        {
            InputSystem.AddDevice<Keyboard>();
            yield return BootAndLoadField();
            var loader = Object.FindAnyObjectByType<BattlefieldLoader>();
            Assert.IsNotNull(loader.Current, "With nothing chosen the scene shows its default battlefield.");
            Assert.AreEqual("Garden_A", loader.Current.Id);
            BattlefieldData first = loader.Current;

            BattlefieldData other = loader.Set.Find("Dunes_B");
            var hazards = new List<LevelHazardSchedule.Entry> { new LevelHazardSchedule.Entry { Wave = 2, Delay = 4f, Position = other.HazardSpots[0] } };
            BattlefieldChoice.Set(other, hazards);
            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return NestSceneTestKit.WaitForIdle(600);
            yield return null;

            loader = Object.FindAnyObjectByType<BattlefieldLoader>();
            Assert.AreSame(other, loader.Current);
            Assert.AreNotSame(first, loader.Current);
            Assert.AreEqual(1, Object.FindAnyObjectByType<HazardScheduler>().ActiveEntries.Count, "The fight's hazards reach the scheduler.");
            Assert.AreEqual(1, CountMapPictures(other.MapArt));
            Assert.AreEqual(0, CountMapPictures(first.MapArt), "The first battlefield's picture is still on show.");

            // Restart keeps the battlefield.
            SceneLoader.Current.RestartLevel();
            yield return NestSceneTestKit.WaitForIdle(600);
            yield return null;
            Assert.AreSame(other, Object.FindAnyObjectByType<BattlefieldLoader>().Current);
        }

        // ---- Helpers ----------------------------------------------------------------------------

        private static BattlefieldSet LoadSet()
        {
#if UNITY_EDITOR
            var set = UnityEditor.AssetDatabase.LoadAssetAtPath<BattlefieldSet>(SetPath);
            Assert.IsNotNull(set, $"{SetPath} is missing. Run Tools > Hold the Hill > Battlefields.");
            return set;
#else
            Assert.Ignore("Needs the Editor's asset database.");
            return null;
#endif
        }

        private static IEnumerator BootAndLoadField()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, 600);
            yield return NestSceneTestKit.WaitForIdle(600);
            Assert.IsNotNull(SceneLoader.Current, "Bootstrap has no SceneLoader.");

            SceneLoader.Current.LoadLevel(LevelCatalogue.FieldLevelId);
            yield return NestSceneTestKit.WaitForIdle(600);
            Assert.AreEqual(LevelCatalogue.FieldLevelId, SceneLoader.Current.OpenLevelId, "The battle scene did not open.");
            // Two frames: every Start has run and the camera has fitted itself to the screen.
            yield return null;
            yield return null;
        }

        // Distinct prefabs from the scene's fallback waves, leaving out bosses (they would end the run).
        private static List<GameObject> EnemyPrefabs(EnemySpawner spawner)
        {
            var prefabs = new List<GameObject>();
            for (int w = 0; w < spawner.TotalWaves && prefabs.Count < EnemiesPerRun; w++)
            {
                foreach (EnemySpawnEntry entry in spawner.GetWave(w).enemies)
                {
                    GameObject prefab = entry != null ? entry.enemyPrefab : null;
                    if (prefab == null || prefabs.Contains(prefab) || prefab.name.Contains("Queen") || prefab.name.Contains("Centipede"))
                    {
                        continue;
                    }

                    prefabs.Add(prefab);
                    if (prefabs.Count == EnemiesPerRun)
                    {
                        break;
                    }
                }
            }

            return prefabs;
        }

        private static int CountMapPictures(Sprite picture)
        {
            int count = 0;
            foreach (SpriteRenderer renderer in Object.FindObjectsByType<SpriteRenderer>())
            {
                count += renderer.enabled && renderer.sprite == picture ? 1 : 0;
            }

            return count;
        }

        private static Vector2Int FreeCellBeside(EnemyPath path, BattlefieldData field, Vector2Int cell)
        {
            var steps = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.right, Vector2Int.left };
            foreach (Vector2Int step in steps)
            {
                Vector2Int beside = cell + step;
                if (field.BuildArea.Contains(beside) && !path.Blocks(Centre(beside), 1f))
                {
                    return beside;
                }
            }

            Assert.Fail($"{field.Id}: no free cell beside {cell}.");
            return cell;
        }

        private static Vector3 Centre(Vector2Int cell) => new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);

        private IEnumerator Click(Mouse mouse, Vector2Int cell)
        {
            Vector3 point = Camera.main.WorldToScreenPoint(Centre(cell));
            Set(mouse.position, new Vector2(point.x, point.y));
            yield return null;
            Press(mouse.leftButton);
            yield return null;
            Release(mouse.leftButton);
            yield return null;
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
