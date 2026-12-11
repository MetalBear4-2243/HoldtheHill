#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// <see cref="EnemySpawner"/> tests that need Play mode. <see cref="RegisteredEnemy"/> joins the
    /// <see cref="EnemyRegistry"/> in OnEnable, which Unity does not call on a plain component in Edit mode: as an
    /// EditMode test (EnemySpawnerTests) the enemy spawned outside the spawner never registered, and the wave
    /// cleared one kill early.
    /// </summary>
    public class EnemySpawnerPlayModeTests
    {
        private readonly List<GameObject> _spawnedObjects = new List<GameObject>();
        private GameObject _enemyPrefab;
        private EnemySpawner _spawner;
        private MapWaveDataSO _waveData;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // The template sits under an inactive root, so it stays out of the registry the way a prefab asset does;
            // its copies are made at the scene root, active, and register like a prefab's instances.
            var templates = new GameObject("EnemySpawnerPlayModeTests templates");
            templates.SetActive(false);
            _spawnedObjects.Add(templates);
            _enemyPrefab = new GameObject("TestEnemyPrefab");
            _enemyPrefab.transform.SetParent(templates.transform, false);
            _enemyPrefab.AddComponent<BasicEnemy>();
            _enemyPrefab.AddComponent<RegisteredEnemy>();

            _waveData = ScriptableObject.CreateInstance<MapWaveDataSO>();
            _waveData.mapId = "TestRegisteredMap";
            _waveData.waves = new List<Wave>
            {
                new Wave
                {
                    waveName = "Wave 1",
                    enemies = new List<EnemySpawnEntry>
                    {
                        new EnemySpawnEntry { enemyPrefab = _enemyPrefab, delayBeforeNext = 0f }
                    }
                }
            };

            // The waves are set before the spawner wakes, so its Start finds them.
            var spawnerObject = new GameObject("TestEnemySpawner");
            spawnerObject.SetActive(false);
            _spawnedObjects.Add(spawnerObject);
            _spawner = spawnerObject.AddComponent<EnemySpawner>();
            var spawnerSo = new UnityEditor.SerializedObject(_spawner);
            spawnerSo.FindProperty("activeMapConfigOverride").objectReferenceValue = _waveData;
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();
            spawnerObject.SetActive(true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (GameObject obj in _spawnedObjects)
            {
                if (obj != null)
                {
                    Object.Destroy(obj);
                }
            }
            _spawnedObjects.Clear();
            if (_waveData != null)
            {
                Object.Destroy(_waveData);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaveCleared_WaitsForExternalRegisteredEnemies()
        {
            Assert.That(EnemyRegistry.All.Count, Is.EqualTo(0), "An enemy from an earlier test is still registered.");

            var spawnedEnemies = new List<BasicEnemy>();
            _spawner.onEnemySpawned.AddListener(go =>
            {
                _spawnedObjects.Add(go);
                BasicEnemy enemy = go.GetComponent<BasicEnemy>();
                enemy.SetMaxHealth(20.0, resetCurrentHealth: true);
                spawnedEnemies.Add(enemy);
            });

            int clearedCount = 0;
            _spawner.onWaveCleared.AddListener(_ => clearedCount++);

            _spawner.SetActiveMap("TestRegisteredMap");
            _spawner.StartNextWave();
            Assert.That(spawnedEnemies.Count, Is.EqualTo(1));
            Assert.That(EnemyRegistry.Contains(spawnedEnemies[0]), Is.True, "The spawned enemy should be registered.");

            // Simulate an escort/husk spawned directly outside EnemySpawner.
            GameObject externalObj = Object.Instantiate(_enemyPrefab);
            _spawnedObjects.Add(externalObj);
            BasicEnemy externalEnemy = externalObj.GetComponent<BasicEnemy>();
            externalEnemy.SetMaxHealth(20.0, resetCurrentHealth: true);
            Assert.That(EnemyRegistry.Contains(externalEnemy), Is.True, "The external enemy should be registered.");

            // Killing only the spawned enemy leaves the external registered enemy alive: it is in the
            // one count (it was 0 here while the spawner kept three tallies), so the wave is not cleared yet.
            spawnedEnemies[0].TakeDamage(50.0);
            Assert.That(_spawner.LivingEnemyCount, Is.EqualTo(1));
            Assert.That(clearedCount, Is.EqualTo(0));

            // Killing the external registered enemy clears the wave.
            externalEnemy.TakeDamage(50.0);
            Assert.That(clearedCount, Is.EqualTo(1));
            yield return null;
        }
    }
}
#endif
