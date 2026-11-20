using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    public class WorldMapScreenTests
    {
        RegionData _region;

        [SetUp]
        public void SetUp()
        {
            _region = ScriptableObject.CreateInstance<RegionData>();
            _region.BossName = "Queen Mantis";
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_region);

        [Test]
        public void StartHexWhileChoosing_ReadsStartHere()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Unreachable, HexKind.Start, true, _region);
            Assert.AreEqual("Start here", a.label);
            Assert.IsTrue(a.enabled);
        }

        [Test]
        public void NonStartHexWhileChoosing_IsDisabled()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Unreachable, HexKind.Normal, true, _region);
            Assert.IsFalse(a.enabled);
        }

        [Test]
        public void AttackableHex_ReadsAttack()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Attackable, HexKind.Normal, false, _region);
            Assert.AreEqual("Attack", a.label);
            Assert.IsTrue(a.enabled);
        }

        [Test]
        public void BorderClosedHex_IsDisabledWithBossNote()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.BorderClosed, HexKind.Normal, false, _region);
            Assert.AreEqual("Attack", a.label);
            Assert.IsFalse(a.enabled);
            Assert.AreEqual("Border closed: beat the Queen Mantis", a.note);
        }

        [Test]
        public void MoonHex_ReadsLocked()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Locked, HexKind.Moon, false, null);
            Assert.AreEqual("Locked", a.label);
            Assert.IsFalse(a.enabled);
        }

        [Test]
        public void UnreachableHex_ReadsLocked()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Unreachable, HexKind.Normal, false, _region);
            Assert.AreEqual("Locked", a.label);
            Assert.IsFalse(a.enabled);
        }

        [Test]
        public void OwnedHex_ReadsOwned_DisabledWithNoNote()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Owned, HexKind.Normal, false, _region);
            Assert.AreEqual("Owned", a.label);
            Assert.IsFalse(a.enabled);
            Assert.AreEqual("", a.note);
        }

        [Test]
        public void SaveForAnotherLayout_StartsFresh()
        {
            var old = new CampaignState { LayoutId = "old-map" };
            old.ChooseStart(new HexCoord(1, 1));

            CampaignState result = WorldMapScreen.Reconcile(old, "handmade-v1");

            Assert.AreNotSame(old, result);
            Assert.IsFalse(result.HasStart);
            Assert.IsEmpty(result.Owned);
        }

        [Test]
        public void SaveForThisLayoutOrNoLayout_IsKept()
        {
            var same = new CampaignState { LayoutId = "handmade-v1" };
            var blank = new CampaignState();

            Assert.AreSame(same, WorldMapScreen.Reconcile(same, "handmade-v1"));
            Assert.AreSame(blank, WorldMapScreen.Reconcile(blank, "handmade-v1"));
        }

        [Test]
        public void AttackWhileBusy_DoesNotBeginBattle()
        {
            Assert.IsFalse(WorldMapScreen.CanAttack(true, HexStatus.Attackable));
            Assert.IsFalse(WorldMapScreen.CanAttack(false, HexStatus.BorderClosed));
            Assert.IsTrue(WorldMapScreen.CanAttack(false, HexStatus.Attackable));
        }
    }
}
