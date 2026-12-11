using System.Collections.Generic;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    public class HexBuffsTests
    {
        class FakeView : ICampaignView
        {
            public HexCoord Start { get; set; } = new HexCoord(0, 0);
            public HashSet<HexCoord> Owned = new HashSet<HexCoord>();
            public bool Owns(HexCoord c) => Owned.Contains(c);
            public bool BossBeaten(string regionId) => false;
        }

        readonly List<Object> _made = new List<Object>();
        MapLayout _layout;
        FakeView _view;

        [SetUp]
        public void SetUp()
        {
            _layout = Make<MapLayout>();
            _layout.Hexes = new List<HexEntry>();
            _view = new FakeView();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) Object.DestroyImmediate(o);
            _made.Clear();
        }

        T Make<T>() where T : ScriptableObject
        {
            T t = ScriptableObject.CreateInstance<T>();
            _made.Add(t);
            return t;
        }

        HexBuffData Buff(HexBuffKind kind, int amount)
        {
            HexBuffData b = Make<HexBuffData>();
            b.Kind = kind;
            b.Amount = amount;
            return b;
        }

        void AddHex(int q, int r, HexBuffData buff, bool owned)
        {
            var c = new HexCoord(q, r);
            _layout.Hexes.Add(new HexEntry { Coord = c, Kind = HexKind.Normal, Buff = buff });
            if (owned) _view.Owned.Add(c);
        }

        [Test]
        public void Sum_NothingOwned_IsEmpty()
        {
            AddHex(1, 0, Buff(HexBuffKind.TowerDamagePercent, 3), false);
            Assert.IsTrue(HexBuffs.Sum(_layout, _view).IsEmpty);
        }

        [Test]
        public void Sum_TwoDamageHexes_Gives6Percent()
        {
            HexBuffData dmg = Buff(HexBuffKind.TowerDamagePercent, 3);
            AddHex(1, 0, dmg, true);
            AddHex(2, 0, dmg, true);
            BuffTotals t = HexBuffs.Sum(_layout, _view);
            Assert.AreEqual(6, t.DamagePercent);
            Assert.AreEqual(1.06f, t.DamageFactor, 0.0001f);
        }

        [Test]
        public void Sum_IgnoresUnownedAndNullBuffs()
        {
            AddHex(0, 0, null, true);
            AddHex(1, 0, Buff(HexBuffKind.StartingHoneydew, 25), false);
            Assert.IsTrue(HexBuffs.Sum(_layout, _view).IsEmpty);
        }

        [Test]
        public void Sum_BossAssetCountsItsOwnAmount()
        {
            AddHex(1, 0, Buff(HexBuffKind.StartingHoneydew, 50), true);
            Assert.AreEqual(50, HexBuffs.Sum(_layout, _view).Honeydew);
        }

        [Test]
        public void ColonyLine_Empty()
        {
            Assert.AreEqual("Your colony: no buffs yet", HexBuffs.ColonyLine(BuffTotals.None));
        }

        [Test]
        public void ColonyLine_MixedKinds_OrderedAndZeroOmitted()
        {
            var t = new BuffTotals { Honeydew = 50, DamagePercent = 6, SpeedPercent = 6, QueenHealth = 10 };
            Assert.AreEqual("Your colony: +50 Honeydew, +6% damage, +6% attack speed, +10 Queen health", HexBuffs.ColonyLine(t));
        }
    }
}
