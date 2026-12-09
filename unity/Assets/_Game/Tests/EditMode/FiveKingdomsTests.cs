using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Home;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.SkillTree;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The Beta ships five kingdoms (owner, 2026-12-08): Fire, Carpenter, Winter, Army and Sugar. The other
    /// 14 are kept on nilly/kingdoms-all-20, and a save may still name them. These tests pin how such a save
    /// is read: a leaving id is filtered at read (never deleted from the save, so it comes back with the
    /// kingdom), a save that leads a leaving kingdom is asked to choose again, and an old campaign restarts.
    /// </summary>
    public class FiveKingdomsTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";
        private const string TowerDataFolder = "Assets/_Game/Features/Towers/Data";

        private static readonly string[] Leaving =
        {
            "acrobat", "argentine", "bighead", "bull", "crazy", "field", "goo", "grease", "leafcutter", "odorous",
            "pharaoh", "redwood", "trapjaw", "turtle",
        };

        private string _savedJson;
        private SaveFixtures _f;

        // The kingdom door (ColonyGrowth) reads the game's one save; EditModeSaveFolder keeps it in a temp folder.
        [SetUp]
        public void SetUp()
        {
            _savedJson = JsonUtility.ToJson(SaveStore.Data);
            _f = new SaveFixtures("five-kingdoms");
        }

        [TearDown]
        public void TearDown()
        {
            JsonUtility.FromJsonOverwrite(_savedJson, SaveStore.Data);
            _f.Delete();
        }

        private static void Into(SaveData source)
        {
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source), SaveStore.Data);
        }

        private static SaveData BootCampWon()
        {
            SaveData data = SaveData.CreateNew();
            data.RecordWin("B4_RoyalDecree", 1f);
            return data;
        }

        [Test]
        public void TheCatalogue_IsTheFiveBetaKingdoms_WithTheSameThreeStarters()
        {
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "sugar", "winter", "army" }, KingdomCatalogue.AllIds());
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter" }, KingdomCatalogue.StarterIds());
            foreach (string id in Leaving)
            {
                Assert.IsFalse(KingdomCatalogue.TryFind(id, out _), id + " has left the Beta");
            }
        }

        // ---- (a) A save that leads a leaving kingdom ----

        [Test]
        public void ASaveLeadingALeavingKingdom_IsAskedToChooseAgain_AndKeepsItsFields()
        {
            SaveData data = BootCampWon();
            data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter", "bull" };
            data.chosenKingdom = "bull";
            Into(data);

            Assert.AreEqual("bull", ColonyGrowth.Chosen, "the save still says what it said");
            Assert.IsFalse(ColonyGrowth.HasChosen, "a kingdom that is not in the game is not a choice");
            Assert.IsFalse(ColonyGrowth.IsUnlocked("bull"));
            Assert.IsTrue(FirstRun.KingdomChoiceDue, "the throne asks again");
            Assert.AreEqual("", SkillTreeStats.ActiveKingdom(SaveStore.Data), "no crown for a kingdom that is not here");

            // Nothing was deleted: the all-20 branch reads the same file.
            Assert.AreEqual("bull", SaveStore.Data.chosenKingdom);
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter", "bull" }, SaveStore.Data.unlockedKingdoms);
        }

        [Test]
        public void ASaveLeadingALeavingKingdom_FightsInThePlainKit()
        {
            SaveData data = BootCampWon();
            data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter", "leafcutter" };
            data.chosenKingdom = "leafcutter";
            Into(data);

            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            var tower = AssetDatabase.LoadAssetAtPath<HoldTheHill.Features.Towers.TowerData>($"{TowerDataFolder}/Ant.asset");
            Assert.IsNotNull(roster);
            Assert.IsNotNull(tower);
            Assert.That(KingdomTowerLook.SetForChosen(roster), Is.SameAs(roster.PlainTowerArt));
            Assert.That(KingdomTowerLook.ForChosen(roster, tower), Is.SameAs(roster.PlainTowerArt.Find(tower)));
        }

        [Test]
        public void ChoosingAgain_PicksAKeptKingdom_AndALeavingOneIsRefused()
        {
            SaveData data = BootCampWon();
            data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter", "bull" };
            data.chosenKingdom = "bull";
            Into(data);

            Assert.IsFalse(ColonyGrowth.Choose("bull"));
            Assert.IsTrue(ColonyGrowth.Choose("winter"));
            Assert.IsTrue(ColonyGrowth.HasChosen);
            Assert.IsFalse(FirstRun.KingdomChoiceDue);
        }

        // ---- (b) Leaving ids in the unlock lists ----

        [Test]
        public void LeavingKingdomsInTheSave_AreNotCountedOpenOrNew_AndStayInTheFile()
        {
            SaveData data = BootCampWon();
            data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter", "bighead", "sugar", "goo" };
            data.newKingdoms = new List<string> { "bighead", "sugar", "goo" };
            data.chosenKingdom = "fire";
            Into(data);

            Assert.IsTrue(ColonyGrowth.IsUnlocked("sugar"));
            Assert.IsFalse(ColonyGrowth.IsUnlocked("bighead"));
            Assert.IsTrue(ColonyGrowth.IsNew("sugar"));
            Assert.IsFalse(ColonyGrowth.IsNew("goo"));
            Assert.AreEqual(1, ColonyGrowth.NewCount, "only Sugar has a tile to show as new");
            Assert.AreEqual(4, ColonyGrowth.OpenCount, "Fire, Carpenter, Winter and Sugar");

            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter", "bighead", "sugar", "goo" }, SaveStore.Data.unlockedKingdoms);
            CollectionAssert.AreEqual(new[] { "bighead", "sugar", "goo" }, SaveStore.Data.newKingdoms);
        }

        [Test]
        public void TheOldGrowthRule_NeverOpensAKingdomThatHasLeft()
        {
            // An old save's shuffled line names all 16 old non-starters; growth 16 used to open every one.
            SaveData data = BootCampWon();
            data.kingdomOrder = new List<string>
            {
                "bighead", "trapjaw", "argentine", "redwood", "field", "bull", "crazy", "sugar", "goo",
                "leafcutter", "odorous", "grease", "acrobat", "turtle", "pharaoh", "army",
            };
            data.kingdomSeed = 12345;
            data.colonyGrowth = 16;
            var line = new List<string>(data.kingdomOrder);

            List<string> opened = KingdomUnlockRule.Apply(data, true, KingdomCatalogue.AllIds(), KingdomCatalogue.StarterIds(), 1);

            CollectionAssert.AreEquivalent(new[] { "fire", "carpenter", "winter", "sugar", "army" }, opened);
            CollectionAssert.AreEquivalent(new[] { "fire", "carpenter", "winter", "sugar", "army" }, data.unlockedKingdoms);
            CollectionAssert.AreEqual(line, data.kingdomOrder, "the saved line is not rewritten");
        }

        [Test]
        public void ALeavingKingdom_CannotBeUnlockedByName()
        {
            Into(BootCampWon());
            ColonyGrowth.Refresh();

            Assert.IsFalse(ColonyGrowth.Unlock("leafcutter"));
            CollectionAssert.DoesNotContain(SaveStore.Data.unlockedKingdoms, "leafcutter");
            Assert.IsTrue(ColonyGrowth.Unlock("army"));
        }

        // ---- (c) An old campaign ----

        [Test]
        public void AnOldBoardsCampaign_Restarts_AndItsCutThreadsAreNotCounted()
        {
            MapLayout map = SaveFixtures.Map;
            Assert.AreEqual("handmade-v2", map.LayoutId);

            var old = new CampaignState { Version = CampaignState.CurrentVersion, LayoutId = "handmade-v1" };
            old.ChooseStart(new HexCoord(-2, 5));
            old.Claim(new HexCoord(-2, 5));
            foreach (string id in new[] { "leafcutter", "bull", "goo", "army", "turtle", "crazy" })
            {
                old.Sever(id);
            }

            Assert.AreEqual(6, old.ThreadsCut, "on the old board this opened the Moon");

            CampaignState now = WorldMapScreen.Reconcile(old, map.LayoutId);

            Assert.AreNotSame(old, now);
            Assert.IsFalse(now.HasStart, "the campaign starts again on the new board");
            Assert.AreEqual(0, now.ThreadsCut, "threads of the old board do not open the Moon or weaken her Queen");
            Assert.IsEmpty(now.Owned);
            HexEntry moon = map.MoonHex();
            Assert.AreEqual(HexStatus.Locked, MapRules.StatusOf(map, now, moon.Coord));
        }

        [Test]
        public void ACampaignWithNoLayoutId_ButAStart_AlsoRestarts()
        {
            // A campaign from before layout ids was made on the old board.
            var old = new CampaignState();
            old.ChooseStart(new HexCoord(-2, 5));
            old.Claim(new HexCoord(-2, 5));

            Assert.IsFalse(WorldMapScreen.Reconcile(old, "handmade-v2").HasStart);
        }

        // ---- (d) The real fixtures ----

        [Test]
        public void V5Full_KeepsUnlocksAmberAndTree_RestartsTheCampaign_AndHidesLeafcutter()
        {
            _f.Put("v5-full.json", _f.SavePath);
            SaveFile file = _f.Load();
            Into(file.Data);

            Assert.AreEqual("carpenter", ColonyGrowth.Chosen);
            Assert.IsTrue(ColonyGrowth.HasChosen, "Carpenter stays: no second choice is asked");
            Assert.IsFalse(ColonyGrowth.IsUnlocked("leafcutter"));
            Assert.AreEqual(0, ColonyGrowth.NewCount, "her only new kingdom has left");
            Assert.AreEqual(23, SaveStore.Data.amber);
            CollectionAssert.AreEqual(new[] { "economy", "fire", "control" }, SaveStore.Data.ownedNodes);
            Assert.IsTrue(SaveStore.Data.FindLevel("L00_TutorialHill").completed);

            CampaignState saved = CampaignSave.LoadFrom(file, _f.LegacyCampaignPath);
            CollectionAssert.AreEqual(new[] { "leafcutter" }, saved.SeveredLinks, "the file still holds the old campaign");
            CampaignState now = WorldMapScreen.Reconcile(saved, SaveFixtures.Map.LayoutId);
            Assert.IsFalse(now.HasStart);
            Assert.AreEqual(0, now.ThreadsCut);

            // The file itself is untouched by reading it this way.
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter", "leafcutter" }, file.Data.unlockedKingdoms);
            CollectionAssert.AreEqual(new[] { "leafcutter" }, file.Data.newKingdoms);
        }

        [Test]
        public void NillysRealSave_KeepsCarpenter_AndRestartsTheCampaign()
        {
            _f.Put("v3-nilly-real.json", _f.SavePath);
            _f.Put("v3-nilly-real.bak.json", _f.BackupPath);
            _f.Put("v3-nilly-real.campaign.json", _f.LegacyCampaignPath);
            SaveFile file = _f.Load();
            Into(file.Data);

            Assert.IsTrue(ColonyGrowth.HasChosen);
            Assert.AreEqual("carpenter", ColonyGrowth.Chosen);
            Assert.AreEqual(3, ColonyGrowth.OpenCount);
            Assert.AreEqual(5, SaveStore.Data.amber);
            Assert.AreEqual(16, SaveStore.Data.kingdomOrder.Count, "her old line stays in the file");

            CampaignState now = WorldMapScreen.Reconcile(CampaignSave.LoadFrom(file, _f.LegacyCampaignPath), SaveFixtures.Map.LayoutId);
            Assert.IsFalse(now.HasStart, "her campaign starts again on the new board");
        }

        [Test]
        public void V2KingdomSelect_LeadsFire_AndBigHeadIsHidden()
        {
            _f.Put("v2-kingdom-select.json", _f.SavePath);
            SaveFile file = _f.Load();
            Into(file.Data);

            Assert.IsTrue(ColonyGrowth.HasChosen);
            Assert.AreEqual("fire", ColonyGrowth.Chosen);
            Assert.IsFalse(ColonyGrowth.IsUnlocked("bighead"));
            Assert.AreEqual(0, ColonyGrowth.NewCount);

            // Its growth of 1 opened Big-Head on the old build; a refresh on this one opens nothing in its place.
            CollectionAssert.IsEmpty(ColonyGrowth.Refresh());
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter", "bighead" }, SaveStore.Data.unlockedKingdoms);
        }
    }
}
