using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    /// <summary>
    /// The fight hand-off is one immutable <see cref="FightRequest"/>; <see cref="MapBattle"/> only
    /// reads the one in play and keeps no fight values of its own.
    /// </summary>
    public class FightRequestTests
    {
        private RegionData _region;
        private MapWaveDataSO _waves;

        [SetUp]
        public void SetUp()
        {
            MapBattle.Clear();
            _waves = ScriptableObject.CreateInstance<MapWaveDataSO>();
            _waves.waves = new List<Wave> { new Wave { waveName = "One" } };
            _region = ScriptableObject.CreateInstance<RegionData>();
            _region.Id = "meadow";
            _region.NormalWaves = _waves;
            _region.BossWaves = _waves;
            _region.HealthPerStep = 0.1f;
            _region.BossHealthFactor = 3f;
        }

        [TearDown]
        public void TearDown()
        {
            MapBattle.Clear();
            Object.DestroyImmediate(_region);
            Object.DestroyImmediate(_waves);
        }

        [Test]
        public void FightRequest_CannotBeChangedOnceMade()
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (PropertyInfo property in typeof(FightRequest).GetProperties(all))
            {
                MethodInfo setter = property.GetSetMethod(true);
                Assert.IsTrue(setter == null || setter.IsPrivate, property.Name + " can be set from outside.");
            }

            foreach (FieldInfo field in typeof(FightRequest).GetFields(all))
            {
                Assert.IsTrue(field.IsPrivate, field.Name + " is a field others can write.");
            }

            Assert.IsEmpty(typeof(FightRequest).GetConstructors(BindingFlags.Instance | BindingFlags.Public),
                "A fight is made by ForRegion, ForPlan or ForTutorial only.");
        }

        [Test]
        public void MapBattle_KeepsNoFightValuesOfItsOwn()
        {
            // Four statics: the loose fight (tests and tools), which fight's waves were taken and at
            // which load, and which fight's first win was paid. Everything else is read from the fight.
            string[] statics = typeof(MapBattle)
                .GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Select(f => f.Name)
                .Where(n => !n.Contains("<")) // compiler-made
                .OrderBy(n => n)
                .ToArray();
            CollectionAssert.AreEqual(new[] { "s_firstWinOf", "s_loose", "s_taken", "s_takenAtLoad" }, statics);
        }

        [Test]
        public void MapBattle_ReadsTheFightInPlay_UntilItIsCleared()
        {
            Assert.IsNull(MapBattle.Fight);
            FightRequest fight = FightRequest.ForRegion(new HexCoord(2, 0), _region, true, 10, BuffTotals.None);
            MapBattle.Begin(fight);

            Assert.AreSame(fight, MapBattle.Fight);
            Assert.AreEqual(fight.Target, MapBattle.Target);
            Assert.AreEqual(2f, MapBattle.HealthFactor, 1e-5f);
            Assert.AreEqual(3f, MapBattle.BossHealthFactor, 1e-5f);
            Assert.IsTrue(MapBattle.IsBoss);
            Assert.AreEqual("meadow", MapBattle.RegionId);

            Assert.IsTrue(MapBattle.TryConsume(out FightRequest taken));
            Assert.AreSame(fight, taken, "The spawner gets the fight itself.");
            Assert.IsFalse(MapBattle.TryConsume(out FightRequest again));
            Assert.IsNull(again);
            Assert.AreSame(fight, MapBattle.Fight, "Taking the waves does not end the fight.");

            MapBattle.Clear();
            Assert.IsNull(MapBattle.Fight);
            Assert.AreEqual(1f, MapBattle.HealthFactor);
            Assert.IsFalse(MapBattle.IsBoss);
        }

        [Test]
        public void FirstWin_IsOncePerFightObject()
        {
            Assert.IsFalse(MapBattle.TakeFirstWin(), "No fight, no first win.");

            MapBattle.Begin(FightRequest.ForRegion(new HexCoord(1, 0), _region, false, 0, BuffTotals.None));
            Assert.IsTrue(MapBattle.TakeFirstWin());
            MapBattle.Rearm(); // a restart
            Assert.IsFalse(MapBattle.TakeFirstWin(), "The same fight again is not a first win.");

            MapBattle.Begin(FightRequest.ForRegion(new HexCoord(1, 0), _region, false, 0, BuffTotals.None));
            Assert.IsTrue(MapBattle.TakeFirstWin(), "A new fight has its own first win.");
        }

        [Test]
        public void TutorialFight_HasNoWavesToTake()
        {
            MapBattle.Begin(FightRequest.ForTutorial(new HexCoord(0, 0), 9));
            Assert.IsTrue(MapBattle.Active);
            Assert.IsTrue(MapBattle.IsTutorial);
            Assert.AreEqual(FightTuning.WedgesPerHex, MapBattle.Wedge, "Clamped to the hex's wedges.");
            Assert.IsFalse(MapBattle.HasPending);
            Assert.IsFalse(MapBattle.TryConsume(out FightRequest _));
        }
    }
}
