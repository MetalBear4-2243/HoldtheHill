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
    /// The Beta ships three playable kingdoms (owner, 2026-12-09): Fire, Carpenter and Army, all starters.
    /// Winter and Sugar left with this cut; 14 more left on 12-08 and are kept on nilly/kingdoms-all-20. A save
    /// may still name any of the 16. These tests pin how such a save is read: a leaving id is filtered at read
    /// (never deleted from the save, so it comes back with the kingdom), a save that leads a leaving kingdom is
    /// asked to choose again, and an old campaign restarts. A map win never opens a kingdom any more.
    /// </summary>
    public class ThreeKingdomsTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";
        private const string TowerDataFolder = "Assets/_Game/Features/Towers/Data";

        private static readonly string[] Leaving =
        {
            "acrobat", "argentine", "bighead", "bull", "crazy", "field", "goo", "grease", "leafcutter", "odorous",
            "pharaoh", "redwood", "trapjaw", "turtle", "winter", "sugar",
        };

        private string _savedJson;
        private SaveFixtures _f;

        // The kingdom door (ColonyGrowth) reads the game's one save; EditModeSaveFolder keeps it in a temp folder.
        [SetUp]
        public void SetUp()
        {
            _savedJson = JsonUtility.ToJson(SaveStore.Data);
            _f = new SaveFixtures("three-kingdoms");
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
        public void TheCatalogue_IsFireCarpenterAndArmy_AndAllThreeAreStarters()
        {
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "army" }, KingdomCatalogue.AllIds());
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "army" }, KingdomCatalogue.StarterIds());
            foreach (string id in Leaving)
            {
                Assert.IsFalse(KingdomCatalogue.TryFind(id, out _), id + " has left the Beta");
            }
        }

        // ---- (a) A save that leads a leaving kingdom ----

        [TestCase("bull")]
        [TestCase("winter")]
        [TestCase("sugar")]
        public void ASaveLeadingALeavingKingdom_IsAskedToChooseAgain_AndKeepsItsFields(string leader)
        {
            SaveData data = BootCampWon();
            data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter", "sugar", "bull" };
            data.chosenKingdom = leader;
            data.ownedNodes = new List<string> { "winter.1", "winter.2" };
            Into(data);

            Assert.AreEqual(leader, ColonyGrowth.Chosen, "the save still says what it said");
            Assert.IsFalse(ColonyGrowth.HasChosen, "a kingdom that is not in the game is not a choice");
            Assert.IsFalse(ColonyGrowth.IsUnlocked(leader));
            Assert.IsTrue(FirstRun.KingdomChoiceDue, "the throne asks again");
            Assert.AreEqual("", SkillTreeStats.ActiveKingdom(SaveStore.Data), "no crown for a kingdom that is not here");

            // Nothing was deleted: the all-20 branch reads the same file. (Army, a starter now, is added.)
            Assert.AreEqual(leader, SaveStore.Data.chosenKingdom);
            CollectionAssert.IsSubsetOf(new[] { "fire", "carpenter", "winter", "sugar", "bull" }, SaveStore.Data.unlockedKingdoms);
            CollectionAssert.AreEqual(new[] { "winter.1", "winter.2" }, SaveStore.Data.ownedNodes, "owned Winter crown nodes stay in the file");
        }

        [Test]
        public void ArmyOpensForAnOldSave_ThatOnlyHadTheOldStarters()
        {
            // A five-kingdom save: Fire, Carpenter and Winter open, Army still waiting behind its thread.
            SaveData data = BootCampWon();
            data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter" };
            data.chosenKingdom = "winter";
            Into(data);

            Assert.IsFalse(ColonyGrowth.IsUnlocked("army"));
            CollectionAssert.AreEqual(new[] { "army" }, ColonyGrowth.Refresh(), "Army is a starter now");
            Assert.IsTrue(ColonyGrowth.IsUnlocked("army"));
            Assert.AreEqual(3, ColonyGrowth.OpenCount, "Fire, Carpenter and Army; Winter is not counted");
            Assert.IsTrue(ColonyGrowth.Choose("army"));
            Assert.IsTrue(ColonyGrowth.HasChosen);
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
            Assert.IsFalse(ColonyGrowth.Choose("winter"), "Winter is open in the file but not in the game");
            Assert.IsTrue(ColonyGrowth.Choose("carpenter"));
            Assert.IsTrue(ColonyGrowth.HasChosen);
            Assert.IsFalse(FirstRun.KingdomChoiceDue);
        }

        // ---- (b) Leaving ids in the unlock lists ----

        [Test]
        public void LeavingKingdomsInTheSave_AreNotCountedOpenOrNew_AndStayInTheFile()
        {
            SaveData data = BootCampWon();
            data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter", "bighead", "sugar", "army", "goo" };
            data.newKingdoms = new List<string> { "bighead", "sugar", "army", "goo" };
            data.chosenKingdom = "fire";
            Into(data);

            Assert.IsTrue(ColonyGrowth.IsUnlocked("army"));
            Assert.IsFalse(ColonyGrowth.IsUnlocked("sugar"));
            Assert.IsFalse(ColonyGrowth.IsUnlocked("winter"));
            Assert.IsFalse(ColonyGrowth.IsUnlocked("bighead"));
            Assert.IsTrue(ColonyGrowth.IsNew("army"));
            Assert.IsFalse(ColonyGrowth.IsNew("sugar"));
            Assert.IsFalse(ColonyGrowth.IsNew("goo"));
            Assert.AreEqual(1, ColonyGrowth.NewCount, "only Army has a tile to show as new");
            Assert.AreEqual(3, ColonyGrowth.OpenCount, "Fire, Carpenter and Army");

            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter", "bighead", "sugar", "army", "goo" }, SaveStore.Data.unlockedKingdoms);
            CollectionAssert.AreEqual(new[] { "bighead", "sugar", "army", "goo" }, SaveStore.Data.newKingdoms);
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

            CollectionAssert.AreEquivalent(new[] { "fire", "carpenter", "army" }, opened);
            CollectionAssert.AreEquivalent(new[] { "fire", "carpenter", "army" }, data.unlockedKingdoms);
            CollectionAssert.AreEqual(line, data.kingdomOrder, "the saved line is not rewritten");
        }

        [Test]
        public void ALeavingKingdom_CannotBeUnlockedByName()
        {
            Into(BootCampWon());
            ColonyGrowth.Refresh();

            Assert.IsFalse(ColonyGrowth.Unlock("leafcutter"));
            Assert.IsFalse(ColonyGrowth.Unlock("winter"));
            Assert.IsFalse(ColonyGrowth.Unlock("sugar"));
            CollectionAssert.DoesNotContain(SaveStore.Data.unlockedKingdoms, "leafcutter");
            CollectionAssert.AreEquivalent(new[] { "fire", "carpenter", "army" }, SaveStore.Data.unlockedKingdoms, "the three starters, opened by Boot Camp");
        }

        // ---- A map win opens no kingdom ----

        [Test]
        public void ASiegeWin_CutsTheThread_AndItsNoticeFreesNobody()
        {
            var state = new CampaignState { Version = CampaignState.CurrentVersion };
            var tile = new HexCoord(1, 0);
            state.ChooseStart(new HexCoord(0, 0));
            state.RecordWedge(tile, 6);
            var siege = new FightContext { Target = tile, Fight = FightTuning.SiegeFight, HasSiege = true, KingdomId = "army" };

            FightResult result = CampaignRules.ApplyWin(state, siege);

            Assert.AreEqual("army", result.FreedKingdom, "the field names the kingdom whose thread was cut");
            CollectionAssert.AreEqual(new[] { "army" }, state.SeveredLinks);
            Assert.AreEqual("The Army Ants' thread is cut.", MapBattleResult.NoticeFor(result, 0));
            Assert.AreEqual("Cuts the Army Ants' thread", WorldMapScreen.KingdomRewardLine("Army Ants", owned: false));
            Assert.AreEqual("The Army Ants' thread is cut", WorldMapScreen.KingdomRewardLine("Army Ants", owned: true));
        }

        [Test]
        public void NoMapText_PromisesToFreeAKingdom()
        {
            foreach (System.Reflection.FieldInfo field in typeof(CampaignStrings).GetFields())
            {
                if (field.FieldType != typeof(string)) continue;
                string text = (string)field.GetValue(null);
                StringAssert.DoesNotContain("Frees the", text, field.Name);
                StringAssert.DoesNotContain("are free", text, field.Name);
            }
        }

        // ---- (c) An old campaign ----

        [Test]
        public void AnOldBoardsCampaign_Restarts_AndItsCutThreadsAreNotCounted()
        {
            MapLayout map = SaveFixtures.Map;
            Assert.AreEqual("handmade-v3", map.LayoutId);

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
        public void AFiveKingdomBoardsCampaign_Restarts()
        {
            var old = new CampaignState { Version = CampaignState.CurrentVersion, LayoutId = "handmade-v2" };
            old.ChooseStart(new HexCoord(-1, 3));
            old.Claim(new HexCoord(-1, 3));
            foreach (string id in new[] { "winter", "sugar", "army" }) old.Sever(id);

            CampaignState now = WorldMapScreen.Reconcile(old, SaveFixtures.Map.LayoutId);

            Assert.IsFalse(now.HasStart, "the board changed again: the campaign starts over");
            Assert.AreEqual(0, now.ThreadsCut, "Winter's and Sugar's threads do not open the Moon");
        }

        [Test]
        public void ACampaignWithNoLayoutId_ButAStart_AlsoRestarts()
        {
            // A campaign from before layout ids was made on the old board.
            var old = new CampaignState();
            old.ChooseStart(new HexCoord(-2, 5));
            old.Claim(new HexCoord(-2, 5));

            Assert.IsFalse(WorldMapScreen.Reconcile(old, "handmade-v3").HasStart);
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
            Assert.AreEqual(2, ColonyGrowth.OpenCount, "Fire and Carpenter; her Winter is not counted, and Army opens at the next refresh");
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

            // Its growth of 1 opened Big-Head on the old build; a refresh on this one opens only Army, the new starter.
            CollectionAssert.AreEqual(new[] { "army" }, ColonyGrowth.Refresh());
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter", "bighead", "army" }, SaveStore.Data.unlockedKingdoms);
        }
    }
}
