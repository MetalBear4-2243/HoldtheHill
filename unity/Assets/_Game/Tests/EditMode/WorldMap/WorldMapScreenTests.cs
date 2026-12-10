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
            var a = WorldMapScreen.ActionFor(HexStatus.Unreachable, HexKind.Start, true, 0, _region);
            Assert.AreEqual("Start here", a.label);
            Assert.IsTrue(a.enabled);
        }

        [Test]
        public void NonStartHexWhileChoosing_IsDisabled()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Unreachable, HexKind.Normal, true, 0, _region);
            Assert.IsFalse(a.enabled);
        }

        [Test]
        public void AttackableHex_ReadsFight()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Attackable, HexKind.Normal, false, 1, _region);
            Assert.AreEqual("Fight", a.label);
            Assert.IsTrue(a.enabled);
        }

        [Test]
        public void BorderClosedHex_IsDisabledWithBossNote()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.BorderClosed, HexKind.Normal, false, 0, _region);
            // Rule changed 2026-12-10 (owner's brief, BCG): a closed border reads "Locked"; it said "Fight" on a button that could not be pressed.
            Assert.AreEqual("Locked", a.label);
            Assert.IsFalse(a.enabled);
            Assert.AreEqual("Border closed: beat the Queen Mantis", a.note);
        }

        [Test]
        public void MoonHex_ReadsLocked()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Locked, HexKind.Moon, false, 0, null);
            Assert.AreEqual("Locked", a.label);
            Assert.IsFalse(a.enabled);
        }

        [Test]
        public void UnreachableHex_ReadsLocked()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Unreachable, HexKind.Normal, false, 0, _region);
            Assert.AreEqual("Locked", a.label);
            Assert.IsFalse(a.enabled);
        }

        [Test]
        public void OwnedHex_ReadsYours_DisabledWithNoNote()
        {
            var a = WorldMapScreen.ActionFor(HexStatus.Owned, HexKind.Normal, false, 0, _region);
            Assert.AreEqual("Yours", a.label);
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

        [Test]
        public void ChooseStart_DoesNotClaim()
        {
            var s = new CampaignState();
            s.ChooseStart(new HexCoord(1, 1));
            Assert.IsTrue(s.HasStart);
            Assert.IsFalse(s.Owns(new HexCoord(1, 1)));
            Assert.IsFalse(s.TutorialWon);
        }

        [Test]
        public void ModeFor_StartChosenNotWon_IsTutorialPending_EvenWhenNothingAttackable()
        {
            var s = new CampaignState();
            s.ChooseStart(new HexCoord(1, 1));
            // Nothing owned means nothing is attackable, so IsComplete would be true: pending must win.
            Assert.AreEqual(WorldMapScreen.Mode.TutorialPending, WorldMapScreen.ModeFor(s, true));
            Assert.AreEqual(WorldMapScreen.Mode.TutorialPending, WorldMapScreen.ModeFor(s, false));
        }

        [Test]
        public void ModeFor_NoStart_IsChoosingStart_AndWonStartIsCampaignOrComplete()
        {
            var s = new CampaignState();
            Assert.AreEqual(WorldMapScreen.Mode.ChoosingStart, WorldMapScreen.ModeFor(s, true));
            s.ChooseStart(new HexCoord(1, 1));
            s.Claim(new HexCoord(1, 1));
            Assert.AreEqual(WorldMapScreen.Mode.Campaign, WorldMapScreen.ModeFor(s, false));
            Assert.AreEqual(WorldMapScreen.Mode.Complete, WorldMapScreen.ModeFor(s, true));
        }

        [Test]
        public void ModeFor_OldSaveWithOwnedStart_IsCampaign()
        {
            // The pre-change format: start chosen and already in Owned, nothing else.
            const string json = "{\"LayoutId\":\"handmade-v1\",\"HasStart\":true,\"Start\":{\"Q\":1,\"R\":1},\"Owned\":[{\"Q\":1,\"R\":1}],\"BeatenBosses\":[]}";
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hth-old-save-" + System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(dir);
            try
            {
                string path = System.IO.Path.Combine(dir, "campaign.json");
                System.IO.File.WriteAllText(path, json);
                CampaignState loaded = CampaignSave.Load(path);
                Assert.IsTrue(loaded.TutorialWon);
                Assert.AreEqual(WorldMapScreen.Mode.Campaign, WorldMapScreen.ModeFor(loaded, false));
            }
            finally
            {
                System.IO.Directory.Delete(dir, true);
            }
        }

        [Test]
        public void ActionFor_TutorialPending_StartHexFights_OthersLocked()
        {
            var start = WorldMapScreen.ActionFor(HexStatus.Attackable, HexKind.Start, false, 1, _region);
            Assert.AreEqual("Fight", start.label);
            Assert.IsTrue(start.enabled);

            var other = WorldMapScreen.ActionFor(HexStatus.Unreachable, HexKind.Normal, false, 0, _region);
            Assert.AreEqual("Locked", other.label);
            Assert.IsFalse(other.enabled);
        }

        [Test]
        public void ClearStart_ForgetsStartAndOwned()
        {
            var s = new CampaignState();
            s.ChooseStart(new HexCoord(1, 1));
            s.Claim(new HexCoord(1, 1));
            s.MarkBossBeaten("x");

            s.ClearStart();

            Assert.IsFalse(s.HasStart);
            Assert.IsEmpty(s.Owned);
            Assert.IsEmpty(s.BeatenBosses);
            Assert.IsFalse(s.TutorialWon);
        }

        [Test]
        public void CanSelect_TutorialPending_AnyHexCanBeInspected_ChoosingOnlyStarts()
        {
            Assert.IsTrue(WorldMapScreen.CanSelect(WorldMapScreen.Mode.TutorialPending, HexKind.Normal));
            Assert.IsTrue(WorldMapScreen.CanSelect(WorldMapScreen.Mode.TutorialPending, HexKind.Boss));
            Assert.IsTrue(WorldMapScreen.CanSelect(WorldMapScreen.Mode.TutorialPending, HexKind.Start));
            Assert.IsTrue(WorldMapScreen.CanSelect(WorldMapScreen.Mode.Campaign, HexKind.Moon));
            Assert.IsTrue(WorldMapScreen.CanSelect(WorldMapScreen.Mode.ChoosingStart, HexKind.Start));
            Assert.IsFalse(WorldMapScreen.CanSelect(WorldMapScreen.Mode.ChoosingStart, HexKind.Normal));
        }

        [Test]
        public void ActionFor_TutorialPending_OtherStartHexIsLocked()
        {
            // Another region's start is inspectable but only the chosen start (Attackable) can be fought.
            var other = WorldMapScreen.ActionFor(HexStatus.Unreachable, HexKind.Start, false, 0, _region);
            Assert.AreEqual("Locked", other.label);
            Assert.IsFalse(other.enabled);
        }

        [Test]
        public void SiegeNext_ReadsSiege_AndContestedHexCanBeFought()
        {
            var siege = WorldMapScreen.ActionFor(HexStatus.Contested, HexKind.Normal, false, FightTuning.SiegeFight, _region);
            Assert.AreEqual("Siege", siege.label);
            Assert.IsTrue(siege.enabled);

            var wedge = WorldMapScreen.ActionFor(HexStatus.Contested, HexKind.Normal, false, 4, _region);
            Assert.AreEqual("Fight", wedge.label);
            Assert.IsTrue(wedge.enabled);
        }

        [Test]
        public void LockedMoon_SaysHowManyThreadsStillHoldHer()
        {
            var held = WorldMapScreen.ActionFor(HexStatus.Locked, HexKind.Moon, false, 0, null, threadsLeft: 14, threadsToCut: 4);
            Assert.IsFalse(held.enabled);
            StringAssert.Contains("14", held.note);
            StringAssert.Contains("4", held.note);

            var needsLand = WorldMapScreen.ActionFor(HexStatus.Locked, HexKind.Moon, false, 0, null, threadsLeft: 10, threadsToCut: 0);
            Assert.AreEqual(CampaignStrings.MoonNeedsLand, needsLand.note);
        }
    }
}
