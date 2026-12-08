using System.Collections.Generic;
using System.Linq;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    public class MapRulesTests
    {
        // Row r = 0:  A.Start(0,0)  A.Boss(1,0) | B.Normal(2,0)  B.Boss(3,0)  Moon(4,0);  A.Normal(0,1) below the start.
        static readonly HexCoord StartC = new HexCoord(0, 0);
        static readonly HexCoord ABoss = new HexCoord(1, 0);
        static readonly HexCoord ANormal = new HexCoord(0, 1);
        static readonly HexCoord BNormal = new HexCoord(2, 0);
        static readonly HexCoord BBoss = new HexCoord(3, 0);
        static readonly HexCoord MoonC = new HexCoord(4, 0);

        class FakeView : ICampaignView
        {
            public HexCoord Start { get; set; } = StartC;
            public HashSet<HexCoord> Owned = new HashSet<HexCoord> { StartC };
            public HashSet<string> Beaten = new HashSet<string>();
            public bool Owns(HexCoord c) => Owned.Contains(c);
            public bool BossBeaten(string regionId) => Beaten.Contains(regionId);
            public Dictionary<HexCoord, int> Wins = new Dictionary<HexCoord, int>();
            public HashSet<HexCoord> Sieges = new HashSet<HexCoord>();
            public int Threads;
            public bool QueenBeaten;
            public int ThreadsCut => Threads;
            public bool MoonQueenBeaten => QueenBeaten;
            public int WinsOn(HexCoord c) => Wins.TryGetValue(c, out int n) ? n : Owned.Contains(c) ? FightTuning.WedgesPerHex : 0;
            public bool SiegeWonOn(HexCoord c) => Sieges.Contains(c);
        }

        MapLayout _layout;
        RegionData _a, _b;

        [SetUp]
        public void SetUp()
        {
            _a = ScriptableObject.CreateInstance<RegionData>();
            _a.Id = "A";
            _b = ScriptableObject.CreateInstance<RegionData>();
            _b.Id = "B";
            _layout = ScriptableObject.CreateInstance<MapLayout>();
            _layout.Hexes = new List<HexEntry>
            {
                Entry(StartC, _a, HexKind.Start),
                Entry(ABoss, _a, HexKind.Boss),
                Entry(ANormal, _a, HexKind.Normal),
                Entry(BNormal, _b, HexKind.Normal),
                Entry(BBoss, _b, HexKind.Boss),
                Entry(MoonC, null, HexKind.Moon),
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_layout);
            Object.DestroyImmediate(_a);
            Object.DestroyImmediate(_b);
        }

        static HexEntry Entry(HexCoord c, RegionData r, HexKind k) =>
            new HexEntry { Coord = c, Region = r, Kind = k };

        [Test]
        public void StartHexes_ReturnsOnlyStartKind()
        {
            var starts = MapRules.StartHexes(_layout).ToList();

            Assert.AreEqual(1, starts.Count);
            Assert.AreEqual(StartC, starts[0].Coord);
        }

        [Test]
        public void Moon_IsLockedWhileNoThreadIsCut()
        {
            var s = new FakeView();
            s.Owned.Add(BBoss);

            Assert.AreEqual(HexStatus.Locked, MapRules.StatusOf(_layout, s, MoonC));
        }

        [Test]
        public void Owned_IsOwned()
        {
            Assert.AreEqual(HexStatus.Owned, MapRules.StatusOf(_layout, new FakeView(), StartC));
        }

        [Test]
        public void NeighbourInStartRegion_IsAttackable()
        {
            Assert.AreEqual(HexStatus.Attackable, MapRules.StatusOf(_layout, new FakeView(), ANormal));
        }

        [Test]
        public void StartRegionBoss_Adjacent_IsAttackable()
        {
            Assert.AreEqual(HexStatus.Attackable, MapRules.StatusOf(_layout, new FakeView(), ABoss));
        }

        [Test]
        public void NeighbourInOtherRegion_BossNotBeaten_IsBorderClosed()
        {
            var s = new FakeView();
            s.Owned.Add(ABoss);

            Assert.AreEqual(HexStatus.BorderClosed, MapRules.StatusOf(_layout, s, BNormal));
        }

        [Test]
        public void NeighbourInOtherRegion_AfterOwnBossBeaten_IsAttackable()
        {
            var s = new FakeView();
            s.Owned.Add(ABoss);
            s.Beaten.Add("A");

            Assert.AreEqual(HexStatus.Attackable, MapRules.StatusOf(_layout, s, BNormal));
        }

        [Test]
        public void FarHex_IsUnreachable()
        {
            Assert.AreEqual(HexStatus.Unreachable, MapRules.StatusOf(_layout, new FakeView(), BBoss));
        }

        [Test]
        public void IsComplete_OnlyWhenTheMoonQueenIsBeatenAndTheMoonIsOwned()
        {
            // Six-fights campaign: the campaign ends on the Moon, not when nothing is left to attack.
            var s = new FakeView();
            Assert.IsFalse(MapRules.IsComplete(_layout, s));

            s.Owned.Add(ABoss);
            s.Owned.Add(ANormal);
            Assert.AreEqual(HexStatus.BorderClosed, MapRules.StatusOf(_layout, s, BNormal));
            Assert.IsFalse(MapRules.IsComplete(_layout, s));

            s.Beaten.Add("A");
            s.Owned.Add(BNormal);
            s.Owned.Add(BBoss);
            Assert.IsFalse(MapRules.IsComplete(_layout, s));

            s.QueenBeaten = true;
            Assert.IsFalse(MapRules.IsComplete(_layout, s), "the Moon Hill still stands");

            s.Owned.Add(MoonC);
            Assert.IsTrue(MapRules.IsComplete(_layout, s));
        }

        [Test]
        public void Moon_OpensOnlyWithEnoughThreadsCut_AndLandBesideIt()
        {
            var s = new FakeView();
            s.Owned.Add(BBoss);
            s.Beaten.Add("A");
            int needed = _layout.Tuning.ThreadsToReachMoon;

            s.Threads = needed - 1;
            Assert.AreEqual(HexStatus.Locked, MapRules.StatusOf(_layout, s, MoonC));

            s.Threads = needed;
            Assert.AreEqual(HexStatus.Attackable, MapRules.StatusOf(_layout, s, MoonC));

            s.Owned.Remove(BBoss);
            Assert.AreEqual(HexStatus.Locked, MapRules.StatusOf(_layout, s, MoonC), "no owned land touches the Moon");
        }

        [Test]
        public void FightOf_WalksTheSixWedges_ThenTheSiegeOnAKingdomTile()
        {
            var s = new FakeView();
            _layout.Find(ANormal).KingdomId = "sugar";

            Assert.AreEqual(1, MapRules.FightOf(_layout, s, ANormal));
            Assert.AreEqual(HexStatus.Attackable, MapRules.StatusOf(_layout, s, ANormal));

            s.Wins[ANormal] = 3;
            Assert.AreEqual(4, MapRules.FightOf(_layout, s, ANormal));
            Assert.AreEqual(HexStatus.Contested, MapRules.StatusOf(_layout, s, ANormal));

            s.Wins[ANormal] = 6;
            Assert.AreEqual(FightTuning.SiegeFight, MapRules.FightOf(_layout, s, ANormal), "siege pending");

            s.Sieges.Add(ANormal);
            s.Owned.Add(ANormal);
            Assert.AreEqual(0, MapRules.FightOf(_layout, s, ANormal));

            Assert.AreEqual(0, MapRules.FightOf(_layout, s, BBoss), "out of reach");
        }

        [Test]
        public void FightOf_APlainHexHasNoSiege()
        {
            var s = new FakeView();
            s.Wins[ABoss] = 5;
            Assert.AreEqual(6, MapRules.FightOf(_layout, s, ABoss));
            Assert.IsFalse(MapLayout.HasSiege(_layout.Find(ABoss)));
            Assert.IsTrue(MapLayout.HasSiege(_layout.Find(MoonC)));
        }

        [Test]
        public void StepOf_IsDistanceFromStart()
        {
            var s = new FakeView();

            Assert.AreEqual(0, MapRules.StepOf(s, StartC));
            Assert.AreEqual(3, MapRules.StepOf(s, BBoss));
        }

        [Test]
        public void BossThatOpens_IsTheOwnedNeighbourRegion()
        {
            Assert.AreSame(_a, MapRules.BossThatOpens(_layout, new FakeView(), BNormal));
        }

        [Test]
        public void BossThatOpens_NoOwnedNeighbour_FallsBackToTargetRegion()
        {
            var s = new FakeView { Owned = new HashSet<HexCoord>() };
            Assert.AreSame(_b, MapRules.BossThatOpens(_layout, s, BNormal));
        }

        [Test]
        public void BossThatOpens_TwoQualify_FirstInLayoutOrderWins()
        {
            var c = ScriptableObject.CreateInstance<RegionData>();
            c.Id = "C";
            var cHex = new HexCoord(2, 1); // touches B.Normal (2,0)
            _layout.Hexes.Insert(0, Entry(cHex, c, HexKind.Normal));
            var s = new FakeView();
            s.Owned.Add(cHex);
            try
            {
                Assert.AreSame(c, MapRules.BossThatOpens(_layout, s, BNormal));
            }
            finally
            {
                Object.DestroyImmediate(c);
            }
        }

        [Test]
        public void BossThatOpens_Moon_IsNull()
        {
            Assert.IsNull(MapRules.BossThatOpens(_layout, new FakeView(), MoonC));
        }
    }
}
