#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HoldTheHill.Features.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// A bare scene with a straight road for the Beta enemy tests: no level, no HUD, no towers unless
    /// the test adds one. Batch-mode frames are tiny, so every wait is on the game clock with a
    /// real-time limit. Editor only: prefabs are loaded through the AssetDatabase.
    /// </summary>
    internal sealed class BetaEnemiesTestKit
    {
        public const string EnemyFolder = "Assets/_Game/Features/Enemies/Prefabs/";
        public const float RoadLength = 30f;

        private readonly List<BasicEnemy> _buffer = new List<BasicEnemy>();
        private Scene _scene;
        private float _oldTimeScale;

        public EnemyPath Path { get; private set; }

        public IEnumerator SetUp(string sceneName, float timeScale)
        {
            _scene = SceneManager.CreateScene(sceneName);
            SceneManager.SetActiveScene(_scene);
            _oldTimeScale = Time.timeScale;
            Time.timeScale = timeScale;

            // Inactive while it is put together, so EnemyPath.Awake finds its waypoints.
            var road = new GameObject("Enemy Path");
            road.SetActive(false);
            AddWaypoint(road.transform, 0f);
            AddWaypoint(road.transform, RoadLength);
            Path = road.AddComponent<EnemyPath>();
            // No drawn road: only the waypoints matter here.
            typeof(EnemyPath).GetField("_drawRoad", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Path, false);
            road.SetActive(true);
            yield return null;
        }

        public IEnumerator TearDown()
        {
            Time.timeScale = _oldTimeScale;
            yield return SceneManager.UnloadSceneAsync(_scene);
        }

        private static void AddWaypoint(Transform road, float x)
        {
            var point = new GameObject("Waypoint");
            point.transform.SetParent(road, false);
            point.transform.position = new Vector3(x, 0f, 0f);
        }

        public static GameObject LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path + " is missing.");
            return prefab;
        }

        /// <summary>Puts a copy of an enemy prefab on the road at <paramref name="x"/>, walking on to its end.</summary>
        public T Spawn<T>(string prefabName, float x) where T : Component
        {
            GameObject prefab = LoadPrefab(EnemyFolder + prefabName + ".prefab");
            GameObject made = Object.Instantiate(prefab, new Vector3(x, 0f, 0f), Quaternion.identity);
            T found = made.GetComponent<T>();
            Assert.That(found, Is.Not.Null, $"{prefabName} has no {typeof(T).Name}.");
            // Before its Start, which would otherwise send it back to the first waypoint.
            made.GetComponent<BasicEnemy>().SetPath(Path.Waypoints, 1, teleportToStart: false);
            return found;
        }

        /// <summary>Waits until <paramref name="done"/> is true, at most <paramref name="gameSeconds"/> on the game clock.</summary>
        public static IEnumerator WaitUntil(System.Func<bool> done, float gameSeconds)
        {
            float until = Time.time + gameSeconds;
            float giveUp = Time.realtimeSinceStartup + 60f;
            while (!done() && Time.time < until && Time.realtimeSinceStartup < giveUp)
            {
                yield return null;
            }
        }

        public static IEnumerator WaitSeconds(float gameSeconds)
        {
            return WaitUntil(() => false, gameSeconds);
        }

        /// <summary>
        /// Hits every registered enemy until none is left, the ones that split off or were summoned
        /// on the way too. Capped hits, shields and charges only mean more hits.
        /// </summary>
        public IEnumerator KillEverything()
        {
            float giveUp = Time.realtimeSinceStartup + 20f;
            while (EnemyRegistry.All.Count > 0 && Time.realtimeSinceStartup < giveUp)
            {
                _buffer.Clear();
                _buffer.AddRange(EnemyRegistry.All);
                for (int i = 0; i < _buffer.Count; i++)
                {
                    BasicEnemy enemy = _buffer[i];
                    for (int hit = 0; hit < 5000 && enemy != null && enemy.IsActive; hit++)
                    {
                        enemy.TakeDamage(100000.0);
                    }
                }
                yield return null;
            }
        }
    }
}
#endif
