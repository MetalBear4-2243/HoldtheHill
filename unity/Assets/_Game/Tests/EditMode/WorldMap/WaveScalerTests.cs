using System.Collections.Generic;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    public class WaveScalerTests
    {
        GameObject _a, _b, _boss;

        [SetUp]
        public void SetUp()
        {
            _a = new GameObject("a");
            _b = new GameObject("b");
            _boss = new GameObject("boss");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
            Object.DestroyImmediate(_boss);
        }

        static Wave MakeWave(params GameObject[] prefabs)
        {
            var w = new Wave { waveName = "W" };
            foreach (var p in prefabs) w.enemies.Add(new EnemySpawnEntry { enemyPrefab = p, delayBeforeNext = 0.5f });
            return w;
        }

        [Test]
        public void Scale_Step0_SameCountsAsSource_AndIsACopy()
        {
            var source = new List<Wave> { MakeWave(_a, _b), MakeWave(_a) };
            var result = WaveScaler.Scale(source, 0, 1, false);
            Assert.AreEqual(2, result.Count);
            Assert.AreEqual(2, result[0].enemies.Count);
            Assert.AreEqual(1, result[1].enemies.Count);
            result[0].enemies[0].delayBeforeNext = 9f;
            result[0].enemies.Clear();
            Assert.AreEqual(2, source[0].enemies.Count);
            Assert.AreEqual(0.5f, source[0].enemies[0].delayBeforeNext);
            Assert.AreSame(_a, source[0].enemies[0].enemyPrefab);
        }

        [Test]
        public void Scale_Step2_Extra1_AddsTwoEnemiesPerWave()
        {
            var source = new List<Wave> { MakeWave(_a, _b), MakeWave(_a) };
            var result = WaveScaler.Scale(source, 2, 1, false);
            Assert.AreEqual(4, result[0].enemies.Count);
            Assert.AreEqual(3, result[1].enemies.Count);
            Assert.AreSame(_b, result[0].enemies[3].enemyPrefab);
            Assert.AreEqual(2, source[0].enemies.Count);
        }

        [Test]
        public void Scale_BossList_BossStaysLast()
        {
            var source = new List<Wave> { MakeWave(_a), MakeWave(_a, _b, _boss) };
            var result = WaveScaler.Scale(source, 2, 1, true);
            Assert.AreEqual(3, result[0].enemies.Count);
            var last = result[1].enemies;
            Assert.AreEqual(5, last.Count);
            Assert.AreSame(_boss, last[4].enemyPrefab);
            Assert.AreSame(_b, last[3].enemyPrefab);
            Assert.AreSame(_b, last[2].enemyPrefab);
        }

        [Test]
        public void HealthFactor_Step3_Tenth_Is1_3()
        {
            Assert.AreEqual(1.3f, WaveScaler.HealthFactor(3, 0.1f), 1e-5f);
        }
    }
}
