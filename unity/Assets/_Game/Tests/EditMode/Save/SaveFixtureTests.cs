using System.IO;
using System.Linq;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Every save a player can have on disk (Nilly's real version 3 save, the shapes older branches wrote,
    /// and hand-edited oddities), loaded through the game's own path: <see cref="SaveFile.Load"/> with its
    /// migrations, then <see cref="CampaignSave.LoadFrom"/> and <see cref="WorldMapScreen.Reconcile"/>.
    /// Nothing may throw and no progress may be lost. Each test works in its own temp folder.
    /// </summary>
    public class SaveFixtureTests
    {
        private static readonly string[] Order =
        {
            "bighead", "trapjaw", "argentine", "redwood", "field", "bull", "crazy", "sugar", "goo",
            "leafcutter", "odorous", "grease", "acrobat", "turtle", "pharaoh", "army",
        };

        private const string L00 = "L00_TutorialHill";
        private const string L01 = "L01_Meadow";

        private SaveFixtures _f;

        [SetUp]
        public void SetUp() => _f = new SaveFixtures("save-fixtures");

        [TearDown]
        public void TearDown() => _f.Delete();

        private static void AssertLevel(SaveData data, string id, float bestHillHealth)
        {
            LevelRecord record = data.FindLevel(id);
            Assert.IsNotNull(record, id + " is still won");
            Assert.IsTrue(record.completed, id + " is still completed");
            Assert.AreEqual(bestHillHealth, record.bestHillHealth, 1e-4f, id + " keeps its best hill health");
        }

        private static void AssertFirstDigLessonsSeen(SaveData data)
        {
            CollectionAssert.IsSubsetOf(SaveMigrations.FirstDigLessons, data.seenLessons, "a save that won First Dig has its lessons marked seen");
        }

        // Saving what was loaded and loading it again gives the same data: nothing is lost on the next write.
        private void AssertSurvivesResave(SaveFile file)
        {
            string before = JsonUtility.ToJson(file.Data);
            Assert.IsTrue(file.Save(), "the loaded save can be written");
            SaveFile again = _f.Load();
            Assert.AreEqual(SaveFile.Source.File, again.LoadedFrom);
            Assert.AreEqual(before, JsonUtility.ToJson(again.Data), "a save and reload keeps every field");
        }

        [Test]
        public void EveryFixture_IsATextAsset()
        {
            string[] names = SaveFixtures.AllNames().ToArray();
            Assert.GreaterOrEqual(names.Length, 25, "the fixture set is on disk");
            foreach (string name in names)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TextAsset>(SaveFixtures.AssetFolder + "/" + name), name + " imports as a text asset");
            }
        }

        // ---- Nilly's real save (version 3, its version 2 backup, and a version 1 campaign.json) ----

        private void PutNillysFolder()
        {
            _f.Put("v3-nilly-real.json", _f.SavePath);
            _f.Put("v3-nilly-real.bak.json", _f.BackupPath);
            _f.Put("v3-nilly-real.campaign.json", _f.LegacyCampaignPath);
        }

        [Test]
        public void NillysRealSave_KeepsEveryProgressField()
        {
            PutNillysFolder();
            SaveFile file = _f.Load();
            SaveData data = file.Data;

            Assert.AreEqual(SaveFile.Source.File, file.LoadedFrom);
            Assert.IsFalse(file.ReadOnly);
            Assert.AreEqual(SaveMigrations.CurrentVersion, data.version);
            AssertLevel(data, L00, 1f);
            Assert.AreEqual(1, data.levels.Count);
            Assert.AreEqual("carpenter", data.chosenKingdom);
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter" }, data.unlockedKingdoms);
            CollectionAssert.IsEmpty(data.newKingdoms);
            CollectionAssert.AreEqual(Order, data.kingdomOrder);
            Assert.AreEqual(1781473376, data.kingdomSeed);
            Assert.AreEqual(0, data.colonyGrowth);
            Assert.AreEqual(5, data.amber, "version 3 already had its amber: none is paid twice");
            CollectionAssert.IsEmpty(data.ownedNodes);
            AssertFirstDigLessonsSeen(data);
        }

        [Test]
        public void NillysRealSave_BringsInHerCampaign_AndKeepsHerOriginalAsTheBackup()
        {
            PutNillysFolder();
            byte[] original = SaveFixtures.Bytes("v3-nilly-real.json");
            byte[] campaignFile = SaveFixtures.Bytes("v3-nilly-real.campaign.json");

            SaveFile file = _f.Load();
            CampaignState campaign = _f.Campaign(file);

            Assert.IsTrue(campaign.HasStart, "her chosen start is kept");
            Assert.AreEqual(SaveFixtures.Hex(-2, 5), campaign.Start);
            Assert.IsTrue(campaign.Owns(SaveFixtures.Hex(-2, 5)));
            Assert.AreEqual(FightTuning.WedgesPerHex, campaign.WinsOn(SaveFixtures.Hex(-2, 5)), "a hex claimed before the six fights counts as all six won");
            Assert.AreEqual(CampaignState.CurrentVersion, campaign.Version);
            Assert.IsTrue(file.Data.campaignImported);
            Assert.IsNotEmpty(file.Data.campaignJson);

            // The import saved once: the file on disk is now the current version with the campaign in it,
            // her version 3 file is the backup, and the old campaign.json is untouched.
            CollectionAssert.AreEqual(original, File.ReadAllBytes(_f.BackupPath), "her original save is kept as the backup");
            CollectionAssert.AreEqual(campaignFile, File.ReadAllBytes(_f.LegacyCampaignPath), "campaign.json is never written");
            SaveFile again = _f.Load();
            Assert.AreEqual(SaveMigrations.CurrentVersion, again.Data.version);
            Assert.AreEqual(SaveFixtures.Hex(-2, 5), _f.Campaign(again).Start);
            Assert.AreEqual("carpenter", again.Data.chosenKingdom);
            AssertSurvivesResave(again);
        }

        [Test]
        // Rule changed 2026-12-08 (owner, five kingdoms): the board is new, so her campaign starts again. It was
        // "her campaign still fits the current map" (same layout id, her start hex still a start).
        public void NillysCampaign_StartsAgainOnTheNewBoard_AndEverythingElseIsKept()
        {
            MapLayout map = SaveFixtures.Map;
            Assert.IsNotNull(map, "the World Map layout asset exists");
            CampaignState legacy = JsonUtility.FromJson<CampaignState>(System.Text.Encoding.UTF8.GetString(SaveFixtures.Bytes("v3-nilly-real.campaign.json")));
            Assert.AreEqual(SaveFixtures.FixtureLayoutId, legacy.LayoutId);
            Assert.AreNotEqual(legacy.LayoutId, map.LayoutId, "the five-kingdom board has its own layout id");

            PutNillysFolder();
            SaveFile file = _f.Load();
            CampaignState today = _f.OnTodaysMap(file);
            Assert.IsFalse(today.HasStart, "she chooses a start again");
            Assert.IsEmpty(today.Owned);
            Assert.AreEqual(0, today.ThreadsCut);

            AssertLevel(file.Data, L00, 1f);
            Assert.AreEqual("carpenter", file.Data.chosenKingdom);
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter" }, file.Data.unlockedKingdoms);
            Assert.AreEqual(5, file.Data.amber);
        }

        [Test]
        public void EveryCampaignFixture_StartsAgainOnTheNewBoard_WithoutThrowing()
        {
            foreach (string name in new[] { "v4-integrator.json", "v5-full.json", "v5-campaign-odd-wins.json", "v5-own-campaign-not-imported.json" })
            {
                _f.Put(name, _f.SavePath);
                SaveFile file = _f.Load();
                int amber = file.Data.amber;
                string chosen = file.Data.chosenKingdom;

                CampaignState today = _f.OnTodaysMap(file);

                Assert.IsFalse(today.HasStart, name);
                Assert.AreEqual(0, today.ThreadsCut, name + ": threads cut on the old board are not counted");
                Assert.AreEqual(amber, file.Data.amber, name);
                Assert.AreEqual(chosen, file.Data.chosenKingdom, name);
            }
        }

        [Test]
        public void NillysBackup_V2_IsRecovered_WhenTheSaveIsLost()
        {
            _f.Put("v3-nilly-real.bak.json", _f.BackupPath);
            SaveFile file = _f.Load();

            Assert.AreEqual(SaveFile.Source.Backup, file.LoadedFrom);
            Assert.IsFalse(file.ReadOnly);
            Assert.AreEqual("fire", file.Data.chosenKingdom);
            AssertLevel(file.Data, L00, 1f);
            Assert.AreEqual(SaveFixtures.BackPay(L00), file.Data.amber, "the version 3 step pays the won level's amber once");
            CollectionAssert.AreEqual(Order, file.Data.kingdomOrder);
        }

        // ---- Older versions ----

        [Test]
        public void V0_NoVersionField_KeepsItsLevels()
        {
            _f.Put("v0-no-version.json", _f.SavePath);
            SaveFile file = _f.Load();

            Assert.AreEqual(SaveFile.Source.File, file.LoadedFrom);
            Assert.AreEqual(SaveMigrations.CurrentVersion, file.Data.version);
            AssertLevel(file.Data, L00, 0.4f);
            Assert.AreEqual(SaveFixtures.BackPay(L00), file.Data.amber);
            AssertFirstDigLessonsSeen(file.Data);
            AssertSurvivesResave(file);
        }

        [Test]
        public void V1_DevToolsWithAudioBlock_KeepsItsLevels()
        {
            _f.Put("v1-dev-tools-audio.json", _f.SavePath);
            SaveFile file = _f.Load();

            Assert.AreEqual(SaveFile.Source.File, file.LoadedFrom);
            AssertLevel(file.Data, L00, 0.85f);
            AssertLevel(file.Data, L01, 0.4f);
            Assert.AreEqual(SaveFixtures.BackPay(L00, L01), file.Data.amber, "first-win and boss amber back-paid once each");
            Assert.AreEqual("", file.Data.chosenKingdom);
            CollectionAssert.IsEmpty(file.Data.unlockedKingdoms);
            AssertFirstDigLessonsSeen(file.Data);
            AssertSurvivesResave(file);
        }

        [Test]
        public void V1_LevelsOnly_KeepsItsLevels()
        {
            _f.Put("v1-levels.json", _f.SavePath);
            SaveFile file = _f.Load();

            AssertLevel(file.Data, L00, 0.6f);
            Assert.AreEqual(SaveFixtures.BackPay(L00), file.Data.amber);
            AssertSurvivesResave(file);
        }

        [Test]
        public void V2_KingdomSelect_KeepsKingdomsAndLevels()
        {
            _f.Put("v2-kingdom-select.json", _f.SavePath);
            SaveFile file = _f.Load();
            SaveData data = file.Data;

            AssertLevel(data, L00, 1f);
            AssertLevel(data, L01, 0.7f);
            Assert.AreEqual("fire", data.chosenKingdom);
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter", "bighead" }, data.unlockedKingdoms);
            CollectionAssert.AreEqual(new[] { "bighead" }, data.newKingdoms);
            CollectionAssert.AreEqual(Order, data.kingdomOrder);
            Assert.AreEqual(12345, data.kingdomSeed);
            Assert.AreEqual(1, data.colonyGrowth);
            Assert.AreEqual(SaveFixtures.BackPay(L00, L01), data.amber);
            AssertSurvivesResave(file);
        }

        [Test]
        public void V2_BootCampPlan_KeepsItsSeenCards()
        {
            _f.Put("v2-boot-camp.json", _f.SavePath);
            SaveFile file = _f.Load();

            AssertLevel(file.Data, L00, 0.9f);
            CollectionAssert.AreEqual(new[] { "enemy-basic", "enemy-scarab" }, file.Data.seenCards);
            Assert.AreEqual(SaveFixtures.BackPay(L00), file.Data.amber);
            AssertFirstDigLessonsSeen(file.Data);
            AssertSurvivesResave(file);
        }

        [Test]
        public void V4_Integrator_KeepsSkillTreeKingdomsCardsAndCampaign()
        {
            _f.Put("v4-integrator.json", _f.SavePath);
            SaveFile file = _f.Load();
            SaveData data = file.Data;

            Assert.AreEqual(SaveMigrations.CurrentVersion, data.version);
            AssertLevel(data, L00, 1f);
            Assert.AreEqual("winter", data.chosenKingdom);
            Assert.AreEqual(12, data.amber, "no back-pay after version 3");
            CollectionAssert.AreEqual(new[] { "economy", "fire" }, data.ownedNodes);
            CollectionAssert.AreEqual(new[] { "enemy-scarab" }, data.seenCards);
            AssertFirstDigLessonsSeen(data);

            CampaignState campaign = _f.Campaign(file);
            Assert.IsTrue(campaign.HasStart);
            Assert.AreEqual(SaveFixtures.Hex(-2, 5), campaign.Start);
            foreach (HexCoord owned in new[] { SaveFixtures.Hex(-2, 5), SaveFixtures.Hex(-1, 4) })
            {
                Assert.IsTrue(campaign.Owns(owned));
                Assert.AreEqual(FightTuning.WedgesPerHex, campaign.WinsOn(owned));
                Assert.IsTrue(campaign.SiegeWonOn(owned));
            }

            Assert.IsTrue(campaign.BossBeaten("garden"));
            AssertSurvivesResave(file);
        }

        [Test]
        public void V5_Full_KeepsEverything()
        {
            _f.Put("v5-full.json", _f.SavePath);
            SaveFile file = _f.Load();
            SaveData data = file.Data;

            Assert.AreEqual(SaveFile.Source.File, file.LoadedFrom);
            AssertLevel(data, L00, 1f);
            AssertLevel(data, L01, 0.5f);
            Assert.AreEqual("carpenter", data.chosenKingdom);
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter", "leafcutter" }, data.unlockedKingdoms);
            CollectionAssert.AreEqual(new[] { "leafcutter" }, data.newKingdoms);
            Assert.AreEqual(23, data.amber);
            CollectionAssert.AreEqual(new[] { "economy", "fire", "control" }, data.ownedNodes);
            CollectionAssert.AreEqual(new[] { "enemy-basic", "enemy-scarab" }, data.seenCards);
            CollectionAssert.AreEqual(new[] { "place", "upgrade", "map", "map-border" }, data.seenLessons, "a version 5 save's lessons are left as they are");

            CampaignState campaign = _f.Campaign(file);
            Assert.AreEqual(SaveFixtures.Hex(-2, 5), campaign.Start);
            Assert.AreEqual(6, campaign.WinsOn(SaveFixtures.Hex(-2, 5)));
            Assert.AreEqual(3, campaign.WinsOn(SaveFixtures.Hex(-1, 4)));
            Assert.IsTrue(campaign.TriedOn(SaveFixtures.Hex(-1, 4)));
            CollectionAssert.AreEqual(new[] { "leafcutter" }, campaign.SeveredLinks);
            AssertSurvivesResave(file);
        }

        // ---- The campaign and the old campaign.json ----

        [Test]
        public void V5_NotYetImported_BringsInTheOldCampaignJsonOnce()
        {
            _f.Put("v5-not-imported.json", _f.SavePath);
            _f.Put("legacy-campaign.json", _f.LegacyCampaignPath);
            byte[] legacy = SaveFixtures.Bytes("legacy-campaign.json");

            SaveFile file = _f.Load();
            CampaignState campaign = _f.Campaign(file);

            Assert.IsTrue(campaign.HasStart);
            Assert.IsTrue(campaign.Owns(SaveFixtures.Hex(-1, 4)));
            Assert.IsTrue(campaign.BossBeaten("garden"));
            Assert.AreEqual(23, file.Data.amber, "the rest of the save is untouched");
            CollectionAssert.AreEqual(legacy, File.ReadAllBytes(_f.LegacyCampaignPath), "campaign.json is never written");

            SaveFile again = _f.Load();
            Assert.IsTrue(again.Data.campaignImported, "the import was saved");
            Assert.IsTrue(_f.Campaign(again).BossBeaten("garden"));
        }

        [Test]
        public void V5_OwnCampaign_WinsOverAnOldCampaignJson()
        {
            _f.Put("v5-own-campaign-not-imported.json", _f.SavePath);
            _f.Put("legacy-campaign.json", _f.LegacyCampaignPath);

            CampaignState campaign = _f.Campaign(_f.Load());

            Assert.AreEqual(3, campaign.WinsOn(SaveFixtures.Hex(-1, 4)), "the save's own campaign is kept");
            Assert.IsFalse(campaign.BossBeaten("garden"), "the old file is not mixed in");
        }

        [Test]
        public void V5_AlreadyImported_IgnoresAnOldCampaignJson()
        {
            _f.Put("v5-full.json", _f.SavePath);
            _f.Put("legacy-campaign.json", _f.LegacyCampaignPath);

            CampaignState campaign = _f.Campaign(_f.Load());

            Assert.IsFalse(campaign.BossBeaten("garden"));
            Assert.AreEqual(3, campaign.WinsOn(SaveFixtures.Hex(-1, 4)));
        }

        [Test]
        public void V5_BrokenCampaignText_KeepsTheRestOfTheSave()
        {
            _f.Put("v5-bad-campaign.json", _f.SavePath);
            SaveFile file = _f.Load();
            CampaignState campaign = _f.Campaign(file);

            Assert.IsFalse(campaign.HasStart, "an unreadable campaign loads as a fresh one");
            Assert.AreEqual(SaveFile.Source.File, file.LoadedFrom);
            Assert.AreEqual(23, file.Data.amber);
            Assert.AreEqual("carpenter", file.Data.chosenKingdom);
            AssertLevel(file.Data, L01, 0.5f);
        }

        [Test]
        public void V5_BrokenCampaignText_IsKeptAside()
        {
            _f.Put("v5-bad-campaign.json", _f.SavePath);
            _f.Campaign(_f.Load());

            string[] kept = Directory.GetFiles(_f.Folder, "save.campaign.corrupt-*.json");
            Assert.AreEqual(1, kept.Length, "the campaign text that could not be read is kept beside the save");
            StringAssert.Contains("HasStart\":tru", File.ReadAllText(kept[0]));
        }

        [Test]
        public void CampaignWithWedgeCountsOutOfRange_IsClampedAndNeverThrows()
        {
            _f.Put("v5-campaign-odd-wins.json", _f.SavePath);
            CampaignState campaign = _f.Campaign(_f.Load());

            Assert.AreEqual(0, campaign.WinsOn(SaveFixtures.Hex(-2, 5)));
            Assert.AreEqual(FightTuning.WedgesPerHex, campaign.WinsOn(SaveFixtures.Hex(-1, 4)));
            Assert.DoesNotThrow(() => CampaignRules.SyncBootCamp(campaign, id => true), "the World Map's repair step reads wins as an index");
        }

        // ---- Hand-edited or damaged fields ----

        [Test]
        public void MissingFields_FillInEmpty_AndKeepWhatIsThere()
        {
            _f.Put("missing-fields.json", _f.SavePath);
            SaveFile file = _f.Load();
            SaveData data = file.Data;

            Assert.AreEqual(SaveFile.Source.File, file.LoadedFrom);
            Assert.AreEqual(7, data.amber);
            Assert.IsTrue(data.FindLevel(L00).completed);
            Assert.AreEqual("", data.chosenKingdom);
            Assert.IsNotNull(data.unlockedKingdoms);
            Assert.IsNotNull(data.newKingdoms);
            Assert.IsNotNull(data.kingdomOrder);
            Assert.IsNotNull(data.ownedNodes);
            Assert.IsNotNull(data.seenCards);
            Assert.IsNotNull(data.seenLessons);
            Assert.IsNotNull(data.campaignJson);
            Assert.IsFalse(_f.Campaign(file).HasStart);
            AssertSurvivesResave(file);
        }

        [Test]
        public void WrongTypes_KeepTheFieldsThatAreRight()
        {
            _f.Put("wrong-types.json", _f.SavePath);
            SaveFile file = _f.Load();
            SaveData data = file.Data;

            TestContext.WriteLine($"wrong-types: from {file.LoadedFrom}, levels {data.levels?.Count}, chosen '{data.chosenKingdom}', "
                + $"unlocked [{string.Join(",", data.unlockedKingdoms ?? new System.Collections.Generic.List<string>())}], amber {data.amber}, "
                + $"nodes [{string.Join(",", data.ownedNodes ?? new System.Collections.Generic.List<string>())}], seed {data.kingdomSeed}, "
                + $"campaign '{data.campaignJson}', imported {data.campaignImported}");
            Assert.AreEqual(SaveFile.Source.File, file.LoadedFrom, "a file with a readable version is not thrown away for one bad field");
            Assert.IsFalse(file.ReadOnly);
            Assert.AreEqual(SaveMigrations.CurrentVersion, data.version);
            Assert.AreEqual(2, data.colonyGrowth, "a right field next to wrong ones is kept");
            CollectionAssert.AreEqual(new[] { "place" }, data.seenLessons);
            Assert.IsNotNull(data.levels);
            Assert.IsNotNull(data.unlockedKingdoms);
            Assert.IsNotNull(data.ownedNodes);
            Assert.IsNotNull(data.chosenKingdom);
            Assert.IsNotNull(data.campaignJson);
            Assert.GreaterOrEqual(data.amber, 0);
            Assert.IsNotNull(_f.Campaign(file));

            // JsonUtility's own reading of the wrong types, as seen on 6000.6.0f1: a number where a string
            // goes becomes its text, anything else is skipped (the field keeps its empty default).
            Assert.AreEqual("12", data.chosenKingdom);
            CollectionAssert.AreEqual(new[] { "1", "2" }, data.ownedNodes);
            CollectionAssert.IsEmpty(data.levels);
            CollectionAssert.IsEmpty(data.unlockedKingdoms);
            Assert.AreEqual(0, data.amber);
            Assert.AreEqual("", data.campaignJson);
            AssertSurvivesResave(file);
        }

        [Test]
        public void VersionInQuotes_IsReadAsTheNumber_KeepingEverything()
        {
            // JsonUtility reads "version": "5" as 5, so the file is not thrown away (and no amber is paid twice).
            _f.Put("wrong-version-type.json", _f.SavePath);
            SaveFile file = _f.Load();

            Assert.AreEqual(SaveFile.Source.File, file.LoadedFrom);
            Assert.AreEqual(23, file.Data.amber);
            Assert.AreEqual("carpenter", file.Data.chosenKingdom);
            AssertSurvivesResave(file);
        }

        [Test]
        public void Duplicates_AndOutOfRangeValues_AreTidied_KeepingTheBest()
        {
            _f.Put("duplicates.json", _f.SavePath);
            SaveData data = _f.Load().Data;

            Assert.AreEqual(2, data.levels.Count, "one record per level id, none without an id");
            AssertLevel(data, L00, 0.9f);
            AssertLevel(data, L01, 1f);
            CollectionAssert.AreEqual(new[] { "fire", "winter" }, data.unlockedKingdoms);
            CollectionAssert.AreEqual(new[] { "economy" }, data.ownedNodes);
            CollectionAssert.AreEqual(new[] { "place" }, data.seenLessons);
            Assert.AreEqual(0, data.amber, "amber is never negative");
            Assert.AreEqual(0, data.colonyGrowth);
        }
    }
}
