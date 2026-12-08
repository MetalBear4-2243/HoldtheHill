#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HoldTheHill.Features.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Alpha playtest #51, "the last centipede survives and the wave never ends": a wave with the
    /// Centipede boss must clear once all seven of its parts are gone, however they go, and never
    /// before. In Play mode, where the registry and the spawner's counts are both live.
    /// </summary>
    public class CentipedeClearPlayModeTests
    {
        private readonly BetaEnemiesTestKit _kit = new BetaEnemiesTestKit();
        private EnemySpawner _spawner;
        private readonly List<int> _cleared = new List<int>();
        private int _died;
        private int _reachedEnd;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return _kit.SetUp("CentipedeClearPlayModeTests", 4f);
            _cleared.Clear();
            _died = 0;
            _reachedEnd = 0;
            BasicEnemy.OnAnyDied += CountDeath;
            BasicEnemy.OnAnyDestinationReached += CountArrival;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            BasicEnemy.OnAnyDied -= CountDeath;
            BasicEnemy.OnAnyDestinationReached -= CountArrival;
            yield return _kit.TearDown();
        }

        private void CountDeath(BasicEnemy enemy) => _died++;

        private void CountArrival(BasicEnemy enemy) => _reachedEnd++;

        // A spawner with one wave of the named prefabs, all spawned at once at the start of the road.
        private IEnumerator StartWave(params string[] prefabs)
        {
            var wave = new Wave { waveName = "Test wave" };
            foreach (string prefab in prefabs)
            {
                wave.enemies.Add(new EnemySpawnEntry
                {
                    enemyPrefab = BetaEnemiesTestKit.LoadPrefab(BetaEnemiesTestKit.EnemyFolder + prefab + ".prefab"),
                    delayBeforeNext = 0f,
                });
            }

            var go = new GameObject("Enemy Spawner");
            go.SetActive(false);
            _spawner = go.AddComponent<EnemySpawner>();
            var configs = new List<MapWaveData> { new MapWaveData { mapId = "Map_01", waves = new List<Wave> { wave } } };
            typeof(EnemySpawner).GetField("inlineMapConfigs", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_spawner, configs);
            go.SetActive(true);
            _spawner.onWaveCleared.AddListener(_cleared.Add);
            yield return null;

            _spawner.StartNextWave();
            yield return null;
        }

        [UnityTest]
        public IEnumerator WaveClears_OnceAllSevenCentipedePartsAreKilled()
        {
            yield return StartWave("Enemy_Centipede");
            Assert.AreEqual(1, EnemyRegistry.All.Count);
            CentipedeEnemy head = EnemyRegistry.All[0] as CentipedeEnemy;
            Assert.That(head, Is.Not.Null);
            Assert.AreEqual(150.0, head.MaxHealth, 0.0001);

            // The head, then one of its halves: five parts are still to come or alive.
            head.TakeDamage(100000.0);
            yield return null;
            Assert.AreEqual(2, EnemyRegistry.All.Count);
            Assert.AreEqual(0, _cleared.Count, "Cleared with both halves alive.");
            EnemyRegistry.All[0].TakeDamage(100000.0);
            yield return null;
            Assert.AreEqual(3, EnemyRegistry.All.Count);
            Assert.AreEqual(0, _cleared.Count, "Cleared with three parts alive.");

            // Down to the very last part.
            while (EnemyRegistry.All.Count > 1)
            {
                EnemyRegistry.All[0].TakeDamage(100000.0);
                yield return null;
            }
            Assert.AreEqual(6, _died);
            Assert.AreEqual(0, _cleared.Count, "Cleared with the last part alive.");
            yield return BetaEnemiesTestKit.WaitSeconds(0.5f);
            Assert.AreEqual(0, _cleared.Count, "Cleared with the last part alive.");

            EnemyRegistry.All[0].TakeDamage(100000.0);
            yield return null;

            Assert.AreEqual(7, _died, "A Centipede is seven parts.");
            Assert.AreEqual(0, EnemyRegistry.All.Count);
            Assert.AreEqual(new[] { 1 }, _cleared.ToArray(), "The wave must clear once, when the seventh part dies.");
            Assert.AreEqual(0, _spawner.LivingEnemyCount);
        }

        [UnityTest]
        public IEnumerator WaveClears_WhenTheLastPartsWalkIntoTheHill()
        {
            yield return StartWave("Enemy_Centipede");
            CentipedeEnemy head = EnemyRegistry.All[0] as CentipedeEnemy;

            // Right before the end of the road: its halves have no road left to spread along.
            head.transform.position = new Vector3(BetaEnemiesTestKit.RoadLength - 0.6f, 0f, 0f);
            head.CurrentWaypointIndex = 1;
            yield return null;
            head.TakeDamage(100000.0);
            yield return null;
            Assert.AreEqual(2, EnemyRegistry.All.Count, "Both halves must be on the road, not at the hill already.");
            EnemyRegistry.All[0].TakeDamage(100000.0);
            yield return null;

            // Nobody shoots any more: the three parts left walk in.
            yield return BetaEnemiesTestKit.WaitUntil(() => _cleared.Count > 0, 10f);

            Assert.AreEqual(0, EnemyRegistry.All.Count, "A part was left on the road.");
            Assert.AreEqual(2, _died);
            Assert.AreEqual(3, _reachedEnd, "The half and the two quarters left walk in.");
            Assert.AreEqual(new[] { 1 }, _cleared.ToArray(), "The wave must clear when the last part reaches the hill.");
        }

        [UnityTest]
        public IEnumerator WaveWaits_ForAnEnemyTheSpawnerDidNotSpawn()
        {
            yield return StartWave("Enemy_Basic");
            BasicEnemy summoned = _kit.Spawn<BasicEnemy>("Enemy_Basic", 3f);
            yield return null;
            Assert.AreEqual(2, EnemyRegistry.All.Count);

            foreach (BasicEnemy enemy in new List<BasicEnemy>(EnemyRegistry.All))
            {
                if (enemy != summoned)
                {
                    enemy.TakeDamage(100000.0);
                }
            }
            yield return BetaEnemiesTestKit.WaitSeconds(0.5f);
            Assert.AreEqual(0, _cleared.Count, "Cleared while a registered enemy was still alive.");

            summoned.TakeDamage(100000.0);
            yield return null;
            Assert.AreEqual(new[] { 1 }, _cleared.ToArray());
        }
    }
}
#endif
