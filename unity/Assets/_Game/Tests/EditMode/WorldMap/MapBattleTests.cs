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
            MapBattle.Begin(new HexCoord(1, 0), _region, false, 2, BuffTotals.None);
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
            MapBattle.Begin(new HexCoord(2, 0), _region, true, 1, BuffTotals.None);
            Assert.IsTrue(MapBattle.IsBoss);
            Assert.AreEqual(3f, MapBattle.BossHealthFactor);
        }

        [Test]
        public void Clear_ResetsHasPending()
        {
            MapBattle.Begin(new HexCoord(1, 0), _region, true, 1, BuffTotals.None);
            MapBattle.Clear();
            Assert.IsFalse(MapBattle.HasPending);
            Assert.IsFalse(MapBattle.IsBoss);
            Assert.IsNull(MapBattle.RegionId);
            Assert.AreEqual(1f, MapBattle.BossHealthFactor);
        }

        [Test]
        public void Rearm_AfterConsume_ConsumesAgainWithSameWaves()
        {
            MapBattle.Begin(new HexCoord(1, 0), _region, false, 2, BuffTotals.None);
            Assert.IsTrue(MapBattle.TryConsume(out var first, out float firstFactor));
            Assert.IsTrue(MapBattle.Active);

            MapBattle.Rearm();

            Assert.IsTrue(MapBattle.TryConsume(out var second, out float secondFactor));
            Assert.AreSame(first, second);
            Assert.AreEqual(firstFactor, secondFactor);
            Assert.IsFalse(MapBattle.TryConsume(out _, out _));
        }

        [Test]
        public void Rearm_WithoutBattle_ConsumesNothing()
        {
            MapBattle.Rearm();
            Assert.IsFalse(MapBattle.TryConsume(out _, out _));
            Assert.IsFalse(MapBattle.Active);
        }

        [Test]
        public void OnRestart_ReArmsAndOnLeave_Clears()
        {
            MapBattle.Begin(new HexCoord(1, 0), _region, false, 0, BuffTotals.None);
            MapBattle.TryConsume(out _, out _);

            MapBattle.OnRestart();
            Assert.IsTrue(MapBattle.HasPending);

            MapBattle.OnLeave();
            Assert.IsFalse(MapBattle.Active);
            Assert.IsFalse(MapBattle.HasPending);
        }

        [Test]
        public void OnRestart_KeepsBuffs()
        {
            var buffs = new BuffTotals { Honeydew = 25, DamagePercent = 6 };
            MapBattle.Begin(new HexCoord(1, 0), _region, false, 0, buffs);
            Assert.IsTrue(MapBattle.TryConsume(out _, out _));

            MapBattle.OnRestart();

            Assert.AreEqual(25, MapBattle.Buffs.Honeydew);
            Assert.AreEqual(6, MapBattle.Buffs.DamagePercent);
            Assert.IsTrue(MapBattle.TryConsume(out _, out _));
        }

        [Test]
        public void BeginTutorial_IsActive_HasNoPendingWaves_AndNoBuffs()
        {
            MapBattle.BeginTutorial(new HexCoord(0, 0));
            Assert.IsTrue(MapBattle.Active);
            Assert.IsFalse(MapBattle.HasPending);
            Assert.IsTrue(MapBattle.IsTutorial);
            Assert.IsTrue(MapBattle.Buffs.IsEmpty);
            Assert.IsFalse(MapBattle.TryConsume(out _, out _));
            MapBattle.Rearm();
            Assert.IsFalse(MapBattle.TryConsume(out _, out _));
        }

        [Test]
        public void Begin_CarriesBuffs_AndClearResetsThem()
        {
            var buffs = new BuffTotals { Honeydew = 25, DamagePercent = 6, SpeedPercent = 4, QueenHealth = 10 };
            MapBattle.Begin(new HexCoord(1, 0), _region, false, 0, buffs);
            Assert.IsFalse(MapBattle.IsTutorial);
            Assert.AreEqual(25, MapBattle.Buffs.Honeydew);
            Assert.AreEqual(6, MapBattle.Buffs.DamagePercent);
            Assert.AreEqual(10, MapBattle.Buffs.QueenHealth);

            MapBattle.Clear();
            Assert.IsTrue(MapBattle.Buffs.IsEmpty);
            Assert.IsFalse(MapBattle.Active);
        }
    }
}
