using System.Collections.Generic;
using System.Linq;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    /// <summary>
    /// The tile gate: the two tower hexes and the three bosses open level 3 for roster slots 1 to 5 in the order
    /// the player takes them, and the first rival hill broken opens slot 6. Checked on a small made-up board and
    /// on the real one from every start.
    /// </summary>
    public class TowerGateRuleTests
    {
        private const string MapPath = "Assets/_Game/Features/WorldMap/Data/Map_Handmade.asset";

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made)
            {
                Object.DestroyImmediate(o);
            }

            _made.Clear();
        }

        private static HexCoord At(int col, int row) => new HexCoord(col - (row - (row & 1)) / 2, row);

        private static HexEntry Hex(int q, HexKind kind = HexKind.Normal, string kingdom = null, int from = 0, int to = 0)
        {
            var e = new HexEntry { Coord = new HexCoord(q, 0), Kind = kind, KingdomId = kingdom };
            if (from > 0)
            {
                e.Unlocks.Add(new TowerUnlock { Level = TowerGateRule.GatedLevel, SlotFrom = from, SlotTo = to });
            }

            return e;
        }

        // Start, three gate hexes on slots 1 to 3, two rival hills on slot 4, and a plain hex.
        private MapLayout SmallBoard()
        {
            var layout = ScriptableObject.CreateInstance<MapLayout>();
            _made.Add(layout);
            layout.Hexes = new List<HexEntry>
            {
                Hex(0, HexKind.Start), Hex(1, from: 1, to: 3), Hex(2, HexKind.Boss, from: 1, to: 3), Hex(3, from: 1, to: 3),
                Hex(4, kingdom: "fire", from: 4, to: 4), Hex(5, kingdom: "army", from: 4, to: 4), Hex(6),
            };
            return layout;
        }

        private static CampaignState StateOwning(params HexCoord[] owned)
        {
            var state = new CampaignState { Version = CampaignState.CurrentVersion };
            foreach (HexCoord c in owned)
            {
                state.Claim(c);
            }

            return state;
        }

        [Test]
        public void NothingOwned_NothingOpen()
        {
            MapLayout layout = SmallBoard();
            Assert.IsEmpty(TowerGateRule.OpenSlots(layout, StateOwning()));
            Assert.IsEmpty(TowerGateRule.OpenSlots(layout, StateOwning(new HexCoord(0, 0), new HexCoord(6, 0))), "the start and a plain hex open nothing");
        }

        [Test]
        public void GateHexes_OpenSlotsInTheOrderTheyAreTaken_WhicheverComesFirst()
        {
            MapLayout layout = SmallBoard();
            CollectionAssert.AreEqual(new[] { 1 }, TowerGateRule.OpenSlots(layout, StateOwning(new HexCoord(3, 0))));
            CollectionAssert.AreEqual(new[] { 1 }, TowerGateRule.OpenSlots(layout, StateOwning(new HexCoord(2, 0))));
            CollectionAssert.AreEqual(new[] { 1, 2 }, TowerGateRule.OpenSlots(layout, StateOwning(new HexCoord(3, 0), new HexCoord(1, 0))));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 },
                TowerGateRule.OpenSlots(layout, StateOwning(new HexCoord(3, 0), new HexCoord(1, 0), new HexCoord(2, 0))));
        }

        [Test]
        public void TheFirstRivalHill_OpensItsSlot_AndTheSecondOpensNothingMore()
        {
            MapLayout layout = SmallBoard();
            CollectionAssert.AreEqual(new[] { 4 }, TowerGateRule.OpenSlots(layout, StateOwning(new HexCoord(5, 0))));
            CollectionAssert.AreEqual(new[] { 4 }, TowerGateRule.OpenSlots(layout, StateOwning(new HexCoord(5, 0), new HexCoord(4, 0))));
            CollectionAssert.AreEqual(new[] { 1, 4 }, TowerGateRule.OpenSlots(layout, StateOwning(new HexCoord(5, 0), new HexCoord(1, 0))));
        }

        [Test]
        public void NextSlot_IsWhatTheHexWouldOpenNow()
        {
            MapLayout layout = SmallBoard();
            CampaignState state = StateOwning(new HexCoord(3, 0));
            Assert.AreEqual(2, TowerGateRule.NextSlot(layout, state, layout.Find(new HexCoord(1, 0))));
            Assert.AreEqual(2, TowerGateRule.NextSlot(layout, state, layout.Find(new HexCoord(2, 0))));
            Assert.AreEqual(0, TowerGateRule.NextSlot(layout, state, layout.Find(new HexCoord(3, 0))), "owned: nothing left to open");
            Assert.AreEqual(4, TowerGateRule.NextSlot(layout, state, layout.Find(new HexCoord(4, 0))));
            Assert.AreEqual(0, TowerGateRule.NextSlot(layout, state, layout.Find(new HexCoord(6, 0))), "a plain hex");
            Assert.AreEqual(0, TowerGateRule.NextSlot(layout, state, null));

            state.Claim(new HexCoord(5, 0));
            Assert.AreEqual(0, TowerGateRule.NextSlot(layout, state, layout.Find(new HexCoord(4, 0))), "the rival slot is open already");
        }

        [Test]
        public void IsGateHex_AndTheHints()
        {
            MapLayout layout = SmallBoard();
            Assert.IsTrue(TowerGateRule.IsGateHex(layout.Find(new HexCoord(1, 0))));
            Assert.IsTrue(TowerGateRule.IsGateHex(layout.Find(new HexCoord(4, 0))));
            Assert.IsFalse(TowerGateRule.IsGateHex(layout.Find(new HexCoord(0, 0))));
            Assert.IsFalse(TowerGateRule.IsGateHex(null));

            Assert.AreEqual(CampaignStrings.GateHintLand, TowerGateRule.HintFor(layout, 2));
            Assert.AreEqual(CampaignStrings.GateHintSiege, TowerGateRule.HintFor(layout, 4));
            Assert.AreEqual(CampaignStrings.GateHintLand, TowerGateRule.HintFor(null, 1), "with no map known the plain hint");
        }

        [Test]
        public void AnUnlockByTowerId_IsNotASlotUnlock()
        {
            var layout = ScriptableObject.CreateInstance<MapLayout>();
            _made.Add(layout);
            var e = new HexEntry { Coord = new HexCoord(1, 0) };
            e.Unlocks.Add(new TowerUnlock { TowerId = "Ant", Level = 3 });
            layout.Hexes = new List<HexEntry> { e };

            Assert.IsFalse(TowerGateRule.IsGateHex(e));
            Assert.IsEmpty(TowerGateRule.OpenSlots(layout, StateOwning(new HexCoord(1, 0))));
        }

        // ---- The real board ----

        private static readonly (int col, int row)[] TowerHexes = { (2, 0), (4, 1) };
        private static readonly (int col, int row)[] RivalHills = { (2, 1), (1, 2), (3, 3) };

        private static MapLayout RealBoard()
        {
            var layout = AssetDatabase.LoadAssetAtPath<MapLayout>(MapPath);
            Assert.That(layout, Is.Not.Null);
            return layout;
        }

        [Test]
        public void TheRealBoard_HasFiveLandGateHexes_OnSlotsOneToFive_AndThreeRivalHillsOnSlotSix()
        {
            MapLayout layout = RealBoard();
            List<HexEntry> land = layout.Hexes.Where(e => TowerGateRule.IsGateHex(e) && !e.IsKingdomTile).ToList();
            Assert.AreEqual(5, land.Count);
            Assert.AreEqual(3, land.Count(e => e.Kind == HexKind.Boss), "the three bosses");
            foreach ((int col, int row) in TowerHexes)
            {
                CollectionAssert.Contains(land, layout.Find(At(col, row)), $"tower hex column {col}, row {row}");
            }

            foreach (HexEntry e in land)
            {
                Assert.AreEqual(1, e.Unlocks.Count, e.Coord.ToString());
                Assert.AreEqual(TowerGateRule.GatedLevel, e.Unlocks[0].Level);
                Assert.AreEqual(1, e.Unlocks[0].SlotFrom);
                Assert.AreEqual(5, e.Unlocks[0].SlotTo);
                Assert.That(e.Unlocks[0].TowerId, Is.Null.Or.Empty, "slot numbers, not tower ids");
            }

            foreach ((int col, int row) in RivalHills)
            {
                HexEntry e = layout.Find(At(col, row));
                Assert.IsTrue(e.IsKingdomTile);
                Assert.AreEqual(1, e.Unlocks.Count);
                Assert.AreEqual(TowerGateRule.GatedLevel, e.Unlocks[0].Level);
                Assert.AreEqual(6, e.Unlocks[0].SlotFrom);
                Assert.AreEqual(6, e.Unlocks[0].SlotTo);
            }

            Assert.AreEqual(8, layout.Hexes.Count(e => e.Unlocks.Count > 0), "no other hex unlocks anything");
        }

        [Test]
        public void TheRealBoard_OpensSlotsOneToFive_InAnyOrderOfTaking_FromEveryStart()
        {
            MapLayout layout = RealBoard();
            List<HexEntry> land = layout.Hexes.Where(e => TowerGateRule.IsGateHex(e) && !e.IsKingdomTile).ToList();
            List<HexEntry> starts = MapRules.StartHexes(layout).ToList();
            Assert.AreEqual(3, starts.Count);

            var random = new System.Random(20261209);
            foreach (HexEntry start in starts)
            {
                for (int trial = 0; trial < 20; trial++)
                {
                    List<HexEntry> order = land.OrderBy(_ => random.Next()).ToList();
                    var state = new CampaignState { Version = CampaignState.CurrentVersion };
                    state.ChooseStart(start.Coord);
                    state.Claim(start.Coord);
                    for (int taken = 0; taken < order.Count; taken++)
                    {
                        Assert.AreEqual(taken + 1, TowerGateRule.NextSlot(layout, state, order[taken]), "the next hex taken opens the next slot");
                        state.Claim(order[taken].Coord);
                        CollectionAssert.AreEqual(Enumerable.Range(1, taken + 1), TowerGateRule.OpenSlots(layout, state));
                    }

                    CollectionAssert.DoesNotContain(TowerGateRule.OpenSlots(layout, state), 6, "slot 6 waits for a siege");
                }
            }
        }

        [Test]
        public void TheRealBoard_TheFirstSiegeWon_OpensSlotSix_WhicheverHillItIs()
        {
            MapLayout layout = RealBoard();
            foreach ((int col, int row) in RivalHills)
            {
                var state = new CampaignState { Version = CampaignState.CurrentVersion };
                HexEntry hill = layout.Find(At(col, row));
                Assert.AreEqual(6, TowerGateRule.NextSlot(layout, state, hill));
                state.Claim(hill.Coord);
                CollectionAssert.AreEqual(new[] { 6 }, TowerGateRule.OpenSlots(layout, state));
                foreach ((int c2, int r2) in RivalHills)
                {
                    Assert.AreEqual(0, TowerGateRule.NextSlot(layout, state, layout.Find(At(c2, r2))), "later sieges open no more levels");
                }
            }
        }

        [Test]
        public void TheRealBoard_SixWedgesOnARivalHill_OpenNothing_UntilTheSiegeIsWon()
        {
            MapLayout layout = RealBoard();
            HexEntry hill = layout.Find(At(2, 1));
            var state = new CampaignState { Version = CampaignState.CurrentVersion };
            for (int wedge = 1; wedge <= FightTuning.WedgesPerHex; wedge++)
            {
                state.RecordWedge(hill.Coord, wedge);
            }

            Assert.IsEmpty(TowerGateRule.OpenSlots(layout, state), "a rival hill is owned only once its siege is won");
        }
    }
}
