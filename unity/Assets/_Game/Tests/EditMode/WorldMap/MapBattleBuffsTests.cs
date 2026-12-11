using HoldTheHill.Features.Economy;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    public class MapBattleBuffsTests
    {
        static readonly BuffTotals Buffs = new BuffTotals { Honeydew = 25, QueenHealth = 10 };

        GameObject _go;

        [SetUp]
        public void SetUp()
        {
            MapBattle.Clear();
            MapBattleBuffs.ResetFactors();
        }

        [TearDown]
        public void TearDown()
        {
            MapBattle.Clear();
            MapBattleBuffs.ResetFactors();
            if (_go != null) Object.DestroyImmediate(_go);
        }

        (HoneydewWallet, Queen) Fresh()
        {
            if (_go != null) Object.DestroyImmediate(_go);
            _go = new GameObject("run");
            var wallet = _go.AddComponent<HoneydewWallet>();
            var queen = _go.AddComponent<Queen>();
            // EditMode does not run Awake on AddComponent; the wallet builds its counter there.
            typeof(HoneydewWallet).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(wallet, null);
            return (wallet, queen);
        }

        [Test]
        public void ApplyTo_AddsHoneydewAndQueenHealth()
        {
            var (wallet, queen) = Fresh();
            Assert.AreEqual(300, wallet.Honeydew.Amount);
            Assert.AreEqual(100.0, queen.MaxHealth, 1e-6);

            MapBattleBuffs.ApplyTo(wallet, queen, Buffs);

            Assert.AreEqual(325, wallet.Honeydew.Amount);
            Assert.AreEqual(110.0, queen.MaxHealth, 1e-6);
            Assert.AreEqual(110.0, queen.CurrentHealth, 1e-6);
        }

        [Test]
        public void ApplyTo_CalledOncePerFreshLevel_DoesNotStack()
        {
            var (w1, q1) = Fresh();
            MapBattleBuffs.ApplyTo(w1, q1, Buffs);
            var (w2, q2) = Fresh();
            MapBattleBuffs.ApplyTo(w2, q2, Buffs);

            Assert.AreEqual(325, w2.Honeydew.Amount);
            Assert.AreEqual(110.0, q2.MaxHealth, 1e-6);
            Assert.AreEqual(110.0, q2.CurrentHealth, 1e-6);
        }

        [Test]
        public void ApplyTo_NullPartsAreSkipped()
        {
            Assert.DoesNotThrow(() => MapBattleBuffs.ApplyTo(null, null, Buffs));
        }

        [Test]
        public void Bind_OutsideMapBattle_ResetsFactors()
        {
            Tower.DamageFactor = 1.06f;
            TowerTempo.CampaignFactor = 1.06f;
            var (wallet, queen) = Fresh();

            MapBattleBuffs.ApplyForBattle(wallet, queen);

            Assert.AreEqual(1f, Tower.DamageFactor);
            Assert.AreEqual(1f, TowerTempo.CampaignFactor);
            Assert.AreEqual(300, wallet.Honeydew.Amount);
        }

        [Test]
        public void Bind_InMapBattle_SetsFactorsAndAppliesBuffs()
        {
            var region = ScriptableObject.CreateInstance<RegionData>();
            var waves = ScriptableObject.CreateInstance<MapWaveDataSO>();
            waves.waves = new System.Collections.Generic.List<Wave> { new Wave() };
            region.Id = "m";
            region.NormalWaves = waves;
            region.BossWaves = waves;
            try
            {
                MapBattle.Begin(new HexCoord(1, 0), region, false, 0,
                    new BuffTotals { Honeydew = 25, QueenHealth = 10, DamagePercent = 6, SpeedPercent = 4 });
                var (wallet, queen) = Fresh();

                MapBattleBuffs.ApplyForBattle(wallet, queen);

                Assert.AreEqual(1.06f, Tower.DamageFactor, 1e-5f);
                Assert.AreEqual(1.04f, TowerTempo.CampaignFactor, 1e-5f);
                Assert.AreEqual(325, wallet.Honeydew.Amount);
                Assert.AreEqual(110.0, queen.MaxHealth, 1e-6);
            }
            finally
            {
                Object.DestroyImmediate(region);
                Object.DestroyImmediate(waves);
            }
        }

        [Test]
        public void Bind_InTutorial_ResetsFactorsAndAppliesNothing()
        {
            MapBattle.BeginTutorial(new HexCoord(0, 0));
            Tower.DamageFactor = 1.06f;
            var (wallet, queen) = Fresh();

            MapBattleBuffs.ApplyForBattle(wallet, queen);

            Assert.AreEqual(1f, Tower.DamageFactor);
            Assert.AreEqual(300, wallet.Honeydew.Amount);
        }
    }
}
