using System.Collections.Generic;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    public class MapBattleTests
    {
        RegionData _region;
        MapWaveDataSO _normal, _boss;

        [SetUp]
        public void SetUp()
        {
            MapBattle.Clear();
            _normal = ScriptableObject.CreateInstance<MapWaveDataSO>();
            _normal.waves = new List<Wave> { new Wave { enemies = { new EnemySpawnEntry() } } };
            _boss = ScriptableObject.CreateInstance<MapWaveDataSO>();
            _boss.waves = new List<Wave> { new Wave { enemies = { new EnemySpawnEntry() } } };
            _region = ScriptableObject.CreateInstance<RegionData>();
            _region.Id = "meadow";
            _region.NormalWaves = _normal;
            _region.BossWaves = _boss;
            _region.HealthPerStep = 0.1f;
            _region.ExtraEnemiesPerStep = 1;
            _region.BossHealthFactor = 3f;
        }

        [TearDown]
        public void TearDown()
        {
            MapBattle.Clear();
            Object.DestroyImmediate(_region);
            Object.DestroyImmediate(_normal);
            Object.DestroyImmediate(_boss);
        }

        [Test]
        public void TryConsume_SecondCall_ReturnsFalse()
        {
            MapBattle.Begin(new HexCoord(1, 0), _region, false, 2);
            Assert.IsTrue(MapBattle.HasPending);
            Assert.IsTrue(MapBattle.TryConsume(out var waves, out float factor));
            Assert.AreEqual(3, waves[0].enemies.Count);
            Assert.AreEqual(1.2f, factor, 1e-5f);
            Assert.IsFalse(MapBattle.TryConsume(out _, out _));
            Assert.IsFalse(MapBattle.HasPending);
            Assert.AreEqual("meadow", MapBattle.RegionId);
            Assert.AreEqual(new HexCoord(1, 0), MapBattle.Target);
            Assert.IsFalse(MapBattle.IsBoss);
        }

        [Test]
        public void Begin_Boss_RecordsBossFactor()
        {
            MapBattle.Begin(new HexCoord(2, 0), _region, true, 1);
            Assert.IsTrue(MapBattle.IsBoss);
            Assert.AreEqual(3f, MapBattle.BossHealthFactor);
        }

        [Test]
        public void Clear_ResetsHasPending()
        {
            MapBattle.Begin(new HexCoord(1, 0), _region, true, 1);
            MapBattle.Clear();
            Assert.IsFalse(MapBattle.HasPending);
            Assert.IsFalse(MapBattle.IsBoss);
            Assert.IsNull(MapBattle.RegionId);
            Assert.AreEqual(1f, MapBattle.BossHealthFactor);
        }
    }
}
