using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Save version 4: the world map campaign moves from its own campaign.json into the one save file, and
    /// the tutorial's seen name cards get a list. Nothing an older save holds may be lost on the way.
    /// </summary>
    public class SaveMigrationV4Tests
    {
        private string _dir;
        private string _savePath;
        private string _legacyPath;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "hth-save-v4-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _savePath = Path.Combine(_dir, "save.json");
            _legacyPath = Path.Combine(_dir, "campaign.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir))
            {
                Directory.Delete(_dir, true);
            }
        }

        private SaveFile LoadSave()
        {
            var file = new SaveFile(_savePath);
            file.Load();
            return file;
        }

        private static CampaignState Started()
        {
            var state = new CampaignState { LayoutId = "handmade-v1" };
            state.ChooseStart(new HexCoord(1, 1));
            state.Claim(new HexCoord(1, 1));
            state.Claim(new HexCoord(2, 1));
            state.MarkBossBeaten("meadow");
            return state;
        }

        [Test]
        public void V3_UpgradesTo4_KeepingKingdomAndSkillTreeFields()
        {
            var data = new SaveData
            {
                version = 3,
                levels = new List<LevelRecord> { new LevelRecord { id = "L00_TutorialHill", completed = true, bestHillHealth = 0.5f } },
                chosenKingdom = "fire",
                unlockedKingdoms = new List<string> { "fire", "winter" },
                newKingdoms = new List<string> { "winter" },
                kingdomOrder = new List<string> { "moss", "storm" },
                kingdomSeed = 77,
                colonyGrowth = 2,
                amber = 12,
                ownedNodes = new List<string> { "trunk.root" },
                seenCards = null,
                campaignJson = null,
            };

            Assert.IsTrue(SaveMigrations.Upgrade(data));

            // Version 5 (seenLessons) came after; the version 4 fields must still arrive intact.
            Assert.AreEqual(SaveMigrations.CurrentVersion, data.version);
            Assert.GreaterOrEqual(SaveMigrations.CurrentVersion, 4);
            Assert.AreEqual(1, data.levels.Count);
            Assert.AreEqual(0.5f, data.levels[0].bestHillHealth);
            Assert.AreEqual("fire", data.chosenKingdom);
            CollectionAssert.AreEqual(new[] { "fire", "winter" }, data.unlockedKingdoms);
            CollectionAssert.AreEqual(new[] { "winter" }, data.newKingdoms);
            CollectionAssert.AreEqual(new[] { "moss", "storm" }, data.kingdomOrder);
            Assert.AreEqual(77, data.kingdomSeed);
            Assert.AreEqual(2, data.colonyGrowth);
            Assert.AreEqual(12, data.amber, "amber is back-paid at 2 to 3 only, not again at 3 to 4");
            CollectionAssert.AreEqual(new[] { "trunk.root" }, data.ownedNodes);
            Assert.AreEqual("", data.campaignJson);
            Assert.IsFalse(data.campaignImported);
            Assert.IsNotNull(data.seenCards);
            Assert.AreEqual(0, data.seenCards.Count);
        }

        [Test]
        public void V2File_OnDisk_LoadsAsV4_WithItsKingdomFields()
        {
            // A kingdom-select save (version 2), as that build wrote it.
            File.WriteAllText(_savePath,
                "{\"version\":2,\"levels\":[{\"id\":\"L00_TutorialHill\",\"completed\":true,\"bestHillHealth\":1.0}],"
                + "\"chosenKingdom\":\"carpenter\",\"unlockedKingdoms\":[\"fire\",\"carpenter\",\"winter\"],\"newKingdoms\":[],"
                + "\"kingdomOrder\":[\"moss\"],\"kingdomSeed\":5,\"colonyGrowth\":1}");

            SaveFile file = LoadSave();

            Assert.IsFalse(file.ReadOnly);
            Assert.AreEqual(SaveMigrations.CurrentVersion, file.Data.version);
            Assert.AreEqual("carpenter", file.Data.chosenKingdom);
            Assert.AreEqual(3, file.Data.unlockedKingdoms.Count);
            Assert.AreEqual(1, file.Data.colonyGrowth);
            Assert.Greater(file.Data.amber, 0, "the tutorial win is back-paid on the way through version 3");
            Assert.IsNotNull(file.Data.seenCards);
        }

        [Test]
        public void OldCampaignFile_IsCopiedIntoTheSaveOnce_AndSurvivesAReload()
        {
            CampaignSave.Save(Started(), _legacyPath);
            SaveFile file = LoadSave();
            file.Data.amber = 9;

            CampaignState loaded = CampaignSave.LoadFrom(file, _legacyPath);

            Assert.IsTrue(loaded.HasStart);
            Assert.IsTrue(loaded.Owns(new HexCoord(2, 1)));
            Assert.IsTrue(loaded.BossBeaten("meadow"));
            Assert.AreEqual("handmade-v1", loaded.LayoutId);
            Assert.IsTrue(file.Data.campaignImported);

            // On disk now, with the rest of the save, and no longer needing the old file.
            File.Delete(_legacyPath);
            SaveFile again = LoadSave();
            Assert.AreEqual(9, again.Data.amber);
            CampaignState reloaded = CampaignSave.LoadFrom(again, _legacyPath);
            Assert.IsTrue(reloaded.TutorialWon);
            Assert.IsTrue(reloaded.Owns(new HexCoord(2, 1)));
        }

        [Test]
        public void ClearedCampaign_IsNotBroughtBackFromTheOldFile()
        {
            CampaignSave.Save(Started(), _legacyPath);
            SaveFile file = LoadSave();
            Assert.IsTrue(CampaignSave.LoadFrom(file, _legacyPath).HasStart);

            Assert.IsTrue(CampaignSave.ClearIn(file));

            Assert.IsTrue(File.Exists(_legacyPath));
            Assert.IsFalse(CampaignSave.LoadFrom(file, _legacyPath).HasStart);
            Assert.IsFalse(CampaignSave.LoadFrom(LoadSave(), _legacyPath).HasStart);
        }

        [Test]
        public void OldCampaignFile_WithNoStart_OrMissing_LeavesAnEmptyCampaign()
        {
            SaveFile file = LoadSave();
            Assert.IsFalse(CampaignSave.LoadFrom(file, _legacyPath).HasStart);
            Assert.IsTrue(file.Data.campaignImported);

            File.Delete(_savePath);
            CampaignSave.Save(new CampaignState(), _legacyPath);
            SaveFile second = LoadSave();
            Assert.IsFalse(CampaignSave.LoadFrom(second, _legacyPath).HasStart);
            Assert.AreEqual("", second.Data.campaignJson);
        }

        [Test]
        public void SaveTo_KeepsTheRestOfTheSave_AndACampaignAlreadyInTheSaveWinsOverTheOldFile()
        {
            SaveFile file = LoadSave();
            file.Data.chosenKingdom = "fire";
            file.Data.seenCards.Add("card.worker");
            var mine = new CampaignState { LayoutId = "handmade-v1" };
            mine.ChooseStart(new HexCoord(0, 0));
            Assert.IsTrue(CampaignSave.SaveTo(file, mine));

            CampaignSave.Save(Started(), _legacyPath); // an old file from another build, still lying about

            SaveFile again = LoadSave();
            CampaignState loaded = CampaignSave.LoadFrom(again, _legacyPath);
            Assert.AreEqual("fire", again.Data.chosenKingdom);
            CollectionAssert.AreEqual(new[] { "card.worker" }, again.Data.seenCards);
            Assert.IsTrue(loaded.HasStart);
            Assert.IsFalse(loaded.Owns(new HexCoord(2, 1)));
        }
    }
}
