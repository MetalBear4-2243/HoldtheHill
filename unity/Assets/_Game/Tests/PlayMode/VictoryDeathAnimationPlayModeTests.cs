#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Verifies that a run does not transition to <see cref="RunOutcome.Won"/> (and freeze time)
    /// while the final enemy's <see cref="EnemyDeathEffect"/> is still playing, and still wins
    /// immediately when the final enemy has no death animation.
    /// </summary>
    public class VictoryDeathAnimationPlayModeTests
    {
        private const string BasicEnemyPrefab = "Assets/_Game/Features/Enemies/Prefabs/Enemy_Basic.prefab";
        private const string RollyPollyPrefab = "Assets/_Game/Features/Enemies/Prefabs/Enemy_RollyPolly.prefab";

        private Scene _scene;
        private readonly List<Object> _createdAssets = new List<Object>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _scene = SceneManager.CreateScene("VictoryDeathAnimationPlayModeTests");
            SceneManager.SetActiveScene(_scene);
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return SceneManager.UnloadSceneAsync(_scene);

            for (int i = 0; i < _createdAssets.Count; i++)
            {
                if (_createdAssets[i] != null)
                {
                    Object.Destroy(_createdAssets[i]);
                }
            }
            _createdAssets.Clear();
        }

        [UnityTest]
        public IEnumerator Victory_WaitsForLastEnemyDeathAnimation()
        {
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasicEnemyPrefab);
            Assert.That(enemyPrefab, Is.Not.Null, "Enemy_Basic.prefab is missing.");

            LevelRun run = CreateSingleWaveRun(enemyPrefab, out EnemySpawner spawner);
            yield return null;

            run.StartNextWave();
            yield return null;

            Assert.That(spawner.CurrentState, Is.EqualTo(EnemySpawner.SpawnerState.Completed));
            Assert.That(EnemyRegistry.All.Count, Is.EqualTo(1));

            BasicEnemy enemy = EnemyRegistry.All[0];
            enemy.TakeDamage(enemy.MaxHealth + 100.0);

            Assert.That(EnemyDeathEffect.ActiveCount, Is.GreaterThan(0), "Killing the enemy should spawn its death effect.");

            yield return null;

            Assert.That(EnemyRegistry.All.Count, Is.EqualTo(0));
            Assert.That(EnemyDeathEffect.ActiveCount, Is.GreaterThan(0));
            Assert.That(run.Outcome, Is.EqualTo(RunOutcome.Playing), "Victory must wait while the death animation plays.");
            Assert.That(Time.timeScale, Is.GreaterThan(0f), "Time scale must stay active so the death animation can advance.");

            float deadline = Time.realtimeSinceStartup + 5f;
            while (EnemyDeathEffect.ActiveCount > 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(EnemyDeathEffect.ActiveCount, Is.EqualTo(0), "Death animation should finish within 5 seconds.");

            yield return null;

            Assert.That(run.Outcome, Is.EqualTo(RunOutcome.Won));
            Assert.That(run.Clock.Paused, Is.True);
        }

        [UnityTest]
        public IEnumerator Victory_DoesNotStallWhenLastEnemyHasNoDeathAnimation()
        {
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RollyPollyPrefab);
            Assert.That(enemyPrefab, Is.Not.Null, "Enemy_RollyPolly.prefab is missing.");

            LevelRun run = CreateSingleWaveRun(enemyPrefab, out EnemySpawner spawner);
            yield return null;

            run.StartNextWave();
            yield return null;

            Assert.That(spawner.CurrentState, Is.EqualTo(EnemySpawner.SpawnerState.Completed));
            Assert.That(EnemyRegistry.All.Count, Is.EqualTo(1));

            BasicEnemy enemy = EnemyRegistry.All[0];
            enemy.TakeDamage(enemy.MaxHealth + 100.0);

            yield return null;
            yield return null;

            Assert.That(EnemyDeathEffect.ActiveCount, Is.EqualTo(0));
            Assert.That(run.Outcome, Is.EqualTo(RunOutcome.Won));
            Assert.That(run.Clock.Paused, Is.True);
        }

        private LevelRun CreateSingleWaveRun(GameObject enemyPrefab, out EnemySpawner spawner)
        {
            var waveData = ScriptableObject.CreateInstance<MapWaveDataSO>();
            waveData.mapId = "TestMap";
            waveData.waves = new List<Wave>
            {
                new Wave
                {
                    waveName = "Wave 1",
                    enemies = new List<EnemySpawnEntry>
                    {
                        new EnemySpawnEntry
                        {
                            enemyPrefab = enemyPrefab,
                            delayBeforeNext = 0f,
                        },
                    },
                },
            };
            _createdAssets.Add(waveData);

            var root = new GameObject("TestLevelRun");
            root.SetActive(false);

            Queen queen = root.AddComponent<Queen>();
            spawner = root.AddComponent<EnemySpawner>();
            LevelRun run = root.AddComponent<LevelRun>();

            var spawnerSo = new SerializedObject(spawner);
            spawnerSo.FindProperty("activeMapConfigOverride").objectReferenceValue = waveData;
            spawnerSo.FindProperty("autoStartFirstWave").boolValue = false;
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();

            var runSo = new SerializedObject(run);
            runSo.FindProperty("_queen").objectReferenceValue = queen;
            runSo.FindProperty("_spawner").objectReferenceValue = spawner;
            runSo.ApplyModifiedPropertiesWithoutUndo();

            root.SetActive(true);
            return run;
        }
    }
}
#endif
