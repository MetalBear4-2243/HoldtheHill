using System.Collections.Generic;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    /// <summary>The five new hex bonuses (DESIGN 3.5): how they add up and what they change in a fight.</summary>
    public class CampaignBuffsTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) Object.DestroyImmediate(o);
            _made.Clear();
            Stats.Remove(MapBattleBuffs.StatSource);
        }

        private HexBuffData Buff(HexBuffKind kind, int amount)
        {
            var buff = ScriptableObject.CreateInstance<HexBuffData>();
            buff.Kind = kind;
            buff.Amount = amount;
            _made.Add(buff);
            return buff;
        }

        [Test]
        public void NewKinds_AddUpInTheirOwnTotals()
        {
            BuffTotals t = BuffTotals.None;
            t = HexBuffs.Add(t, Buff(HexBuffKind.BuildCostPercent, 2));
            t = HexBuffs.Add(t, Buff(HexBuffKind.BuildCostPercent, 2));
            t = HexBuffs.Add(t, Buff(HexBuffKind.WaveReward, 5));
            t = HexBuffs.Add(t, Buff(HexBuffKind.SiegeBrood, 10));
            t = HexBuffs.Add(t, Buff(HexBuffKind.StartPowerUp, 1));

            Assert.AreEqual(4, t.BuildCostPercent);
            Assert.AreEqual(5, t.WaveReward);
            Assert.AreEqual(10, t.SiegeBrood);
            Assert.AreEqual(1, t.StartPowerUps);
            Assert.IsFalse(t.IsEmpty);
            Assert.AreEqual(0, t.Honeydew + t.DamagePercent + t.SpeedPercent + t.QueenHealth);
        }

        [Test]
        public void AnAmberCache_IsPaidOnce_AndCarriesNothingIntoFights()
        {
            BuffTotals t = HexBuffs.Add(BuffTotals.None, Buff(HexBuffKind.AmberCache, 10));

            Assert.IsTrue(t.IsEmpty);
        }

        [Test]
        public void ColonyLine_NamesTheNewBonuses()
        {
            BuffTotals t = BuffTotals.None;
            t.BuildCostPercent = 4;
            t.WaveReward = 10;
            t.SiegeBrood = 10;
            t.StartPowerUps = 1;

            string line = HexBuffs.ColonyLine(t);

            StringAssert.Contains("-4% build cost", line);
            StringAssert.Contains("+10 wave pay", line);
            StringAssert.Contains("+10 siege ants", line);
            StringAssert.Contains("a starting power-up", line);
        }

        [Test]
        public void StatModifiers_CheaperBuilding_AndMoreWavePay_GoThroughTheStatBook()
        {
            BuffTotals t = BuffTotals.None;
            Assert.IsEmpty(MapBattleBuffs.StatModifiers(t));

            t.BuildCostPercent = 4;
            t.WaveReward = 10;
            List<StatModifier> mods = MapBattleBuffs.StatModifiers(t);

            Assert.AreEqual(2, mods.Count);
            Assert.AreEqual(StatId.TowerBuildCost, mods[0].Stat);
            Assert.AreEqual(ModOp.Percent, mods[0].Op);
            Assert.AreEqual(-4f, mods[0].Value);
            Assert.AreEqual(StatId.WaveReward, mods[1].Stat);
            Assert.AreEqual(ModOp.Add, mods[1].Op);
            Assert.AreEqual(10f, mods[1].Value);

            Stats.Set(MapBattleBuffs.StatSource, mods);
            Assert.AreEqual(96, Stats.GetInt(StatId.TowerBuildCost, 100));
            Assert.AreEqual(30, Stats.GetInt(StatId.WaveReward, 20));

            MapBattleBuffs.ResetFactors();
            Assert.AreEqual(100, Stats.GetInt(StatId.TowerBuildCost, 100));
            Assert.AreEqual(20, Stats.GetInt(StatId.WaveReward, 20));
        }
    }
}
