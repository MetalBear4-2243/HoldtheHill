using System.IO;
using System.Text.RegularExpressions;
using HoldTheHill.Core.Save;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// What happens to a save file that can't be used as it is: an unreadable one is kept aside (never
    /// overwritten) and the backup is loaded, or play starts fresh; a lost one is recovered from the backup
    /// or a whole temp file; a newer build's file is refused read-only and never overwritten; writes go
    /// through a temp file and keep the previous file as the backup.
    /// </summary>
    public class SaveRecoveryTests
    {
        private static readonly Regex CorruptName = new Regex(@"^save\.corrupt-\d{8}-\d{6}(-\d+)?\.json$");

        private static readonly string[] Unreadable =
        {
            "empty.json", "whitespace.json", "zeroed.json", "truncated.json", "truncated-mid-string.json",
            "not-object.json", "null-literal.json", "two-objects.json", "version-not-a-number.json", "negative-version.json",
        };

        private SaveFixtures _f;

        [SetUp]
        public void SetUp() => _f = new SaveFixtures("save-recovery");

        [TearDown]
        public void TearDown() => _f.Delete();

        private void AssertKeptAside(SaveFile file, string fixture)
        {
            Assert.IsNotNull(file.CorruptPath, "the unreadable file was moved aside");
            StringAssert.IsMatch(CorruptName.ToString(), Path.GetFileName(file.CorruptPath));
            CollectionAssert.AreEqual(SaveFixtures.Bytes(fixture), File.ReadAllBytes(file.CorruptPath), "the unreadable file is kept byte for byte");
        }

        // ---- Unreadable files ----

        [TestCaseSource(nameof(Unreadable))]
        public void Unreadable_WithABackup_LoadsTheBackup_AndKeepsTheBadFile(string fixture)
        {
            _f.Put(fixture, _f.SavePath);
            _f.Put("v3-nilly-real.json", _f.BackupPath);
            byte[] backup = SaveFixtures.Bytes("v3-nilly-real.json");

            SaveFile file = _f.Load();

            Assert.AreEqual(SaveFile.Source.Backup, file.LoadedFrom);
            Assert.IsFalse(file.ReadOnly);
            Assert.AreEqual("carpenter", file.Data.chosenKingdom, "the backup's progress is loaded");
            Assert.AreEqual(5, file.Data.amber);
            AssertKeptAside(file, fixture);
            Assert.IsFalse(File.Exists(_f.SavePath), "the bad file no longer sits where the next save goes");

            // The next save writes a new file and leaves the good backup alone.
            Assert.IsTrue(file.Save());
            CollectionAssert.AreEqual(backup, File.ReadAllBytes(_f.BackupPath), "the backup is not replaced by the bad file");
            CollectionAssert.AreEqual(SaveFixtures.Bytes(fixture), File.ReadAllBytes(file.CorruptPath));
            SaveFile again = _f.Load();
            Assert.AreEqual(SaveFile.Source.File, again.LoadedFrom);
            Assert.AreEqual("carpenter", again.Data.chosenKingdom);
        }

        [TestCaseSource(nameof(Unreadable))]
        public void Unreadable_WithNoBackup_StartsFresh_WithoutOverwritingTheBadFile(string fixture)
        {
            _f.Put(fixture, _f.SavePath);

            SaveFile file = _f.Load();

            Assert.AreEqual(SaveFile.Source.New, file.LoadedFrom);
            Assert.IsFalse(file.ReadOnly);
            Assert.AreEqual(SaveMigrations.CurrentVersion, file.Data.version);
            Assert.IsEmpty(file.Data.levels);
            AssertKeptAside(file, fixture);

            file.Data.RecordWin("L00_TutorialHill", 1f);
            Assert.IsTrue(file.Save());
            Assert.IsTrue(file.Save(), "a second save rotates the new file, not the bad one");
            CollectionAssert.AreEqual(SaveFixtures.Bytes(fixture), File.ReadAllBytes(file.CorruptPath), "saving never touches the kept bad file");
            Assert.AreEqual(1, _f.CorruptCopies().Length);
        }

        [Test]
        public void Unreadable_Twice_KeepsBothBadFiles()
        {
            _f.Put("truncated.json", _f.SavePath);
            SaveFile first = _f.Load();
            first.Save();

            _f.Put("zeroed.json", _f.SavePath);
            SaveFile second = _f.Load();

            Assert.AreNotEqual(first.CorruptPath, second.CorruptPath);
            CollectionAssert.AreEqual(SaveFixtures.Bytes("truncated.json"), File.ReadAllBytes(first.CorruptPath));
            CollectionAssert.AreEqual(SaveFixtures.Bytes("zeroed.json"), File.ReadAllBytes(second.CorruptPath));
            Assert.AreEqual(2, _f.CorruptCopies().Length);
        }

        [Test]
        public void Unreadable_WithAnUnreadableBackup_StartsFresh()
        {
            _f.Put("truncated.json", _f.SavePath);
            _f.Put("empty.json", _f.BackupPath);

            SaveFile file = _f.Load();

            Assert.AreEqual(SaveFile.Source.New, file.LoadedFrom);
            Assert.IsFalse(file.ReadOnly);
            AssertKeptAside(file, "truncated.json");
        }

        // ---- Lost files ----

        [Test]
        public void Missing_WithABackup_RecoversTheBackup()
        {
            _f.Put("v5-full.json", _f.BackupPath);

            SaveFile file = _f.Load();

            Assert.AreEqual(SaveFile.Source.Backup, file.LoadedFrom);
            Assert.AreEqual(23, file.Data.amber);
            Assert.IsNull(file.CorruptPath);
        }

        [Test]
        public void Missing_WithAWholeTempFile_RecoversIt_BeforeTheBackup()
        {
            // A save cut short between writing the temp file and swapping it in.
            _f.Put("v5-full.json", _f.TempPath);
            _f.Put("v3-nilly-real.json", _f.BackupPath);

            SaveFile file = _f.Load();

            Assert.AreEqual(SaveFile.Source.Temp, file.LoadedFrom);
            Assert.AreEqual(23, file.Data.amber);
            Assert.IsTrue(file.Save());
            Assert.IsFalse(File.Exists(_f.TempPath));
            CollectionAssert.AreEqual(SaveFixtures.Bytes("v3-nilly-real.json"), File.ReadAllBytes(_f.BackupPath));
        }

        [Test]
        public void Missing_WithAHalfWrittenTempFile_RecoversTheBackup()
        {
            _f.Put("truncated.json", _f.TempPath);
            _f.Put("v3-nilly-real.json", _f.BackupPath);

            SaveFile file = _f.Load();

            Assert.AreEqual(SaveFile.Source.Backup, file.LoadedFrom);
            Assert.AreEqual("carpenter", file.Data.chosenKingdom);
        }

        // ---- A newer build's file ----

        [Test]
        public void FutureVersion_IsRefusedReadOnly_AndNothingOnDiskChanges()
        {
            _f.Put("future-v99.json", _f.SavePath);
            _f.Put("v3-nilly-real.json", _f.BackupPath);
            _f.Put("legacy-campaign.json", _f.LegacyCampaignPath);

            SaveFile file = _f.Load();

            Assert.IsTrue(file.ReadOnly);
            Assert.AreEqual(SaveFile.Source.New, file.LoadedFrom, "a newer layout is not read (nor its backup)");
            Assert.IsNull(file.CorruptPath, "a newer file is not corrupt");
            Assert.IsNotNull(_f.Campaign(file), "the campaign load copes with a read-only file");
            file.Data.RecordWin("L01_Meadow", 1f);
            Assert.IsFalse(file.Save(), "this build never writes over a newer file");
        }

        [Test]
        public void FutureVersion_LoadAndSave_LeaveEveryFileByteForByte()
        {
            _f.Put("future-v99.json", _f.SavePath);
            _f.Put("v3-nilly-real.json", _f.BackupPath);
            _f.Put("legacy-campaign.json", _f.LegacyCampaignPath);

            SaveFile file = _f.Load();
            _f.Campaign(file);
            file.Data.amber = 999;
            file.Save();

            CollectionAssert.AreEqual(SaveFixtures.Bytes("future-v99.json"), File.ReadAllBytes(_f.SavePath));
            CollectionAssert.AreEqual(SaveFixtures.Bytes("v3-nilly-real.json"), File.ReadAllBytes(_f.BackupPath));
            CollectionAssert.AreEqual(SaveFixtures.Bytes("legacy-campaign.json"), File.ReadAllBytes(_f.LegacyCampaignPath));
            Assert.AreEqual(3, Directory.GetFiles(_f.Folder).Length, "no temp, corrupt or new file was made");
        }

        [Test]
        public void FutureVersionBackup_WhenTheSaveIsLost_IsReadOnly()
        {
            _f.Put("future-v99.json", _f.BackupPath);

            SaveFile file = _f.Load();

            Assert.IsTrue(file.ReadOnly);
            Assert.IsFalse(file.Save());
            CollectionAssert.AreEqual(SaveFixtures.Bytes("future-v99.json"), File.ReadAllBytes(_f.BackupPath));
        }

        // ---- The dev console's reset ----

        [Test]
        public void ResetToNew_DoesNotBringBackTheOldCampaignJson()
        {
            _f.Put("v5-full.json", _f.SavePath);
            _f.Put("legacy-campaign.json", _f.LegacyCampaignPath);
            SaveFile file = _f.Load();

            Assert.IsTrue(file.ResetToNew());

            Assert.IsFalse(_f.Campaign(file).HasStart, "the reset campaign stays reset");
            SaveFile again = _f.Load();
            Assert.IsTrue(again.Data.campaignImported, "the fresh save on disk counts campaign.json as imported");
            Assert.IsFalse(_f.Campaign(again).HasStart);
            Assert.IsEmpty(again.Data.levels);
            CollectionAssert.AreEqual(SaveFixtures.Bytes("v5-full.json"), File.ReadAllBytes(_f.BackupPath), "the reset save is kept as the backup");
            CollectionAssert.AreEqual(SaveFixtures.Bytes("legacy-campaign.json"), File.ReadAllBytes(_f.LegacyCampaignPath));
        }

        [Test]
        public void ResetToNew_OnANewerBuildsFile_WritesNothing()
        {
            _f.Put("future-v99.json", _f.SavePath);
            SaveFile file = _f.Load();

            Assert.IsFalse(file.ResetToNew());

            Assert.IsTrue(file.ReadOnly, "still read-only");
            Assert.IsFalse(file.Save());
            CollectionAssert.AreEqual(SaveFixtures.Bytes("future-v99.json"), File.ReadAllBytes(_f.SavePath));
            Assert.AreEqual(1, Directory.GetFiles(_f.Folder).Length);
        }

        // ---- Writing ----

        [Test]
        public void Save_WithAStaleTempFile_StillWorks_AndLeavesNoTempFile()
        {
            _f.Put("v5-full.json", _f.SavePath);
            _f.Put("truncated.json", _f.TempPath);

            SaveFile file = _f.Load();
            Assert.AreEqual(SaveFile.Source.File, file.LoadedFrom, "a good file wins over a leftover temp file");
            file.Data.amber = 30;

            Assert.IsTrue(file.Save());
            Assert.IsFalse(File.Exists(_f.TempPath));
            Assert.AreEqual(30, _f.Load().Data.amber);
            CollectionAssert.AreEqual(SaveFixtures.Bytes("v5-full.json"), File.ReadAllBytes(_f.BackupPath));
        }

        [Test]
        public void Save_WritesWholeJson_WithNoByteOrderMark()
        {
            SaveFile file = _f.Load();
            file.Data.RecordWin("L01_Meadow", 0.5f);
            Assert.IsTrue(file.Save());

            byte[] bytes = File.ReadAllBytes(_f.SavePath);
            Assert.AreEqual((byte)'{', bytes[0]);
            Assert.IsTrue(SaveFile.IsWholeObject(File.ReadAllText(_f.SavePath)));
        }

        [Test]
        public void SetAsideText_KeepsEachCopy()
        {
            var file = new SaveFile(_f.SavePath);
            string first = file.SetAsideText("campaign", "{ bad");
            string second = file.SetAsideText("campaign", "{ worse");

            Assert.AreNotEqual(first, second);
            StringAssert.StartsWith("save.campaign.corrupt-", Path.GetFileName(first));
            Assert.AreEqual("{ bad", File.ReadAllText(first));
            Assert.AreEqual("{ worse", File.ReadAllText(second));
        }

        [TestCase("{}", true)]
        [TestCase("  {\"a\": [1, {\"b\": 2}]}\n", true)]
        [TestCase("{\"a\": \"}\"}", true)]
        [TestCase("{\"a\": \"\\\"}\"}", true)]
        [TestCase("{\"a\": [1, 2}", false)]
        [TestCase("{\"a\": 1}}", false)]
        [TestCase("{\"a\": 1} x", false)]
        [TestCase("{\"a\": \"x", false)]
        [TestCase("{\"a\": 1", false)]
        [TestCase("[]", false)]
        [TestCase("", false)]
        [TestCase("null", false)]
        public void IsWholeObject_SpotsFilesCutShort(string json, bool whole)
        {
            Assert.AreEqual(whole, SaveFile.IsWholeObject(json));
        }

        // ---- The store's folder ----

        [Test]
        public void SaveStore_UsesTheTestsFolder_NotThePlayersSave()
        {
            string previous = SaveStore.Folder;
            try
            {
                _f.Put("v5-full.json", _f.SavePath);
                SaveStore.UseFolderForTests(_f.Folder);

                Assert.AreEqual(_f.SavePath, SaveStore.File.Path);
                Assert.AreEqual(23, SaveStore.Data.amber, "the store loads through the same path");
                StringAssert.DoesNotStartWith(Path.GetFullPath(Application.persistentDataPath), Path.GetFullPath(SaveStore.File.Path));
            }
            finally
            {
                SaveStore.UseFolderForTests(previous == Application.persistentDataPath ? null : previous);
            }
        }
        [Test]
        public void SaveStore_FolderRule_ABatchRunNeverGetsThePlayersFolder()
        {
            Assert.AreEqual("tests", SaveStore.FolderFor("tests", true, "batch", "player"));
            Assert.AreEqual("tests", SaveStore.FolderFor("tests", false, "batch", "player"));
            Assert.AreEqual("batch", SaveStore.FolderFor(null, true, "batch", "player"), "fixtures hand back null; a batch run must not fall through to the player's save");
            Assert.AreEqual("batch", SaveStore.FolderFor("", true, "batch", "player"));
            Assert.AreEqual("player", SaveStore.FolderFor(null, false, "batch", "player"), "the game and a windowed Editor keep the player's folder");
        }

        [Test]
        public void SaveStore_WithNoTestsFolder_ABatchRunStaysOutOfThePlayersSave()
        {
            if (!BatchRunFolder.Active)
            {
                Assert.Ignore("Only a batch run is redirected.");
            }

            string previous = SaveStore.Folder;
            try
            {
                SaveStore.UseFolderForTests(null);
                Assert.AreEqual(Path.GetFullPath(BatchRunFolder.Path), Path.GetFullPath(SaveStore.Folder));
                Assert.AreNotEqual(Path.GetFullPath(Application.persistentDataPath), Path.GetFullPath(SaveStore.Folder));
            }
            finally
            {
                SaveStore.UseFolderForTests(previous);
            }
        }
    }
}
