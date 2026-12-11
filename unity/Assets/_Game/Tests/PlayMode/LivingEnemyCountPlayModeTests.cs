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
    /// The spawner keeps one tally of living enemies. <see cref="EnemySpawner.LivingEnemyCount"/>,
    /// <see cref="EnemySpawner.WaitingForClear"/> and the wave-clear event all read it, so they cannot
    /// disagree. In Play mode, with the real prefabs, where the registry is live.
    /// </summary>
    public class LivingEnemyCountPlayModeTests
    {
        private readonly BetaEnemiesTestKit _kit = new BetaEnemiesTestKit();
        private EnemySpawner _spawner;
        private readonly List<int> _cleared = new List<int>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return _kit.SetUp("LivingEnemyCountPlayModeTests", 4f);
            _cleared.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return _kit.TearDown();
        }

        // A spawner with one wave of the named prefabs, all sent at once. It holds the next wave until
        // the map is clear (the component's default), so WaitingForClear follows the count.
        private IEnumerator StartWave(params string[] prefabs)
        {
            var first = new Wave { waveName = "Test wave" };
            foreach (string prefab in prefabs)
            {
                first.enemies.Add(new EnemySpawnEntry
                {
                    enemyPrefab = BetaEnemiesTestKit.LoadPrefab(BetaEnemiesTestKit.EnemyFolder + prefab + ".prefab"),
                    delayBeforeNext = 0f,
                });
            }

            var second = new Wave { waveName = "Second wave" };
            second.enemies.Add(new EnemySpawnEntry
            {
                enemyPrefab = BetaEnemiesTestKit.LoadPrefab(BetaEnemiesTestKit.EnemyFolder + "Enemy_Basic.prefab"),
                delayBeforeNext = 0f,
            });

            var go = new GameObject("Enemy Spawner");
            go.SetActive(false);
            _spawner = go.AddComponent<EnemySpawner>();
            var configs = new List<MapWaveData> { new MapWaveData { mapId = "Map_01", waves = new List<Wave> { first, second } } };
            typeof(EnemySpawner).GetField("inlineMapConfigs", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_spawner, configs);
            go.SetActive(true);
            _spawner.onWaveCleared.AddListener(_cleared.Add);
            yield return null;

            _spawner.StartNextWave();
            yield return null;
        }

        // The three readers of "is anything alive?" say the same thing.
        private void AssertOneAnswer(string when)
        {
            Assert.AreEqual(EnemyRegistry.All.Count, _spawner.LivingEnemyCount, "The count and the registry differ " + when + ".");
            Assert.AreEqual(_spawner.LivingEnemyCount > 0, _spawner.WaitingForClear, "WaitingForClear and the count differ " + when + ".");
            Assert.AreEqual(_spawner.LivingEnemyCount > 0 ? 0 : 1, _cleared.Count, "The wave-clear event and the count differ " + when + ".");
        }

        [UnityTest]
        public IEnumerator Count_FollowsSpawn_Death_AndReachingTheQueen()
        {
            yield return StartWave("Enemy_Basic", "Enemy_Basic");
            Assert.AreEqual(2, _spawner.LivingEnemyCount);
            AssertOneAnswer("after the spawn");

            EnemyRegistry.All[0].TakeDamage(100000.0);
            Assert.AreEqual(1, _spawner.LivingEnemyCount, "A kill counts at once, before the body is destroyed.");
            yield return null;
            AssertOneAnswer("after one death");

            EnemyRegistry.All[0].ReachDestination();
            Assert.AreEqual(0, _spawner.LivingEnemyCount, "An enemy at the Queen is out of the count at once.");
            yield return null;
            AssertOneAnswer("after the last one reached the Queen");
            Assert.AreEqual(new[] { 1 }, _cleared.ToArray());
        }

        [UnityTest]
        public IEnumerator Count_FollowsEveryCentipedeSplit()
        {
            yield return StartWave("Enemy_Centipede");
            AssertOneAnswer("with the head alive");

            int deaths = 0;
            while (EnemyRegistry.All.Count > 0 && deaths < 20)
            {
                EnemyRegistry.All[0].TakeDamage(100000.0);
                deaths++;
                yield return null;
                AssertOneAnswer("after death " + deaths);
            }

            Assert.AreEqual(7, deaths, "A Centipede is seven parts.");
            Assert.AreEqual(0, _spawner.LivingEnemyCount);
        }

        [UnityTest]
        public IEnumerator WaitingForClear_HoldsTheNextWave_WhileAnEnemyTheSpawnerDidNotSpawnLives()
        {
            // The stale read the outside review suspected: with three tallies the count said 0 here and
            // WaitingForClear let the next wave go, while the wave-clear check still saw the husk.
            yield return StartWave("Enemy_Basic");
            BasicEnemy husk = _kit.Spawn<BasicEnemy>("Enemy_Basic", 3f);
            yield return null;
            Assert.AreEqual(2, _spawner.LivingEnemyCount, "The enemy made outside the spawner is counted.");

            foreach (BasicEnemy enemy in new List<BasicEnemy>(EnemyRegistry.All))
            {
                if (enemy != husk) enemy.TakeDamage(100000.0);
            }
            yield return null;

            Assert.AreEqual(1, _spawner.LivingEnemyCount);
            Assert.IsTrue(_spawner.WaitingForClear, "The next wave must wait for the husk.");
            Assert.AreEqual(0, _cleared.Count);
            LogAssert.Expect(LogType.Warning, "[EnemySpawner] Cannot start next wave: 1 enemies still alive.");
            _spawner.StartNextWave();
            Assert.AreEqual(1, _spawner.CurrentWaveIndex, "StartNextWave was refused: still on the second wave's turn.");
            Assert.AreEqual(EnemySpawner.SpawnerState.WaitingForNextWave, _spawner.CurrentState);

            husk.TakeDamage(100000.0);
            yield return null;
            AssertOneAnswer("after the husk died");
            Assert.IsFalse(_spawner.WaitingForClear);
        }

        [UnityTest]
        public IEnumerator Count_FollowsAnEnemySwitchedOffAndOnAgain_AsAPoolWould()
        {
            yield return StartWave("Enemy_Basic");
            BasicEnemy enemy = EnemyRegistry.All[0];

            enemy.gameObject.SetActive(false);
            Assert.AreEqual(0, _spawner.LivingEnemyCount, "A switched-off enemy is not alive on the map.");
            Assert.IsFalse(_spawner.WaitingForClear);
            Assert.AreEqual(0, _cleared.Count, "Switching an enemy off is not a kill: the wave is not cleared by it.");

            enemy.gameObject.SetActive(true);
            Assert.AreEqual(1, _spawner.LivingEnemyCount, "Reused, it counts again, once.");
            Assert.IsTrue(_spawner.WaitingForClear);

            enemy.TakeDamage(100000.0);
            yield return null;
            AssertOneAnswer("after the reused enemy died");
        }

        [UnityTest]
        public IEnumerator Count_DropsAnEnemyDestroyedWithoutDying()
        {
            yield return StartWave("Enemy_Basic", "Enemy_Basic");
            Object.Destroy(EnemyRegistry.All[0].gameObject);
            yield return null;

            Assert.AreEqual(1, _spawner.LivingEnemyCount);
            Assert.AreEqual(1, EnemyRegistry.All.Count);
            Assert.IsTrue(_spawner.WaitingForClear);

            Object.Destroy(EnemyRegistry.All[0].gameObject);
            yield return null;
            Assert.AreEqual(0, _spawner.LivingEnemyCount);
            Assert.IsFalse(_spawner.WaitingForClear, "Nothing is alive: nothing may hold the next wave.");
        }

        [UnityTest]
        public IEnumerator Count_StartsAtZero_AfterTheSceneIsLoadedAgain()
        {
            yield return StartWave("Enemy_Basic", "Enemy_Centipede");
            _kit.Spawn<BasicEnemy>("Enemy_Basic", 3f);
            yield return null;
            Assert.AreEqual(3, _spawner.LivingEnemyCount);

            // A restart: the level goes with its enemies alive, and comes back.
            yield return _kit.TearDown();
            Assert.AreEqual(0, _cleared.Count, "Unloading a level must not clear its wave (it would pay the wave reward).");
            Assert.AreEqual(0, EnemyRegistry.All.Count);
            yield return _kit.SetUp("LivingEnemyCountPlayModeTests again", 4f);
            _cleared.Clear();

            yield return StartWave("Enemy_Basic");
            Assert.AreEqual(1, _spawner.LivingEnemyCount, "Only the new run's enemy.");
            EnemyRegistry.All[0].TakeDamage(100000.0);
            yield return null;
            AssertOneAnswer("after the restart");
        }
    }
}
#endif
