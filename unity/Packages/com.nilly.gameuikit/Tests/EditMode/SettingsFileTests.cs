using System.IO;
using NUnit.Framework;

namespace Nilly.GameUiKit.Tests
{
    public class SettingsFileTests
    {
        private string _folder;
        private string _path;

        [SetUp]
        public void MakeAnEmptyFolder()
        {
            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _path = Path.Combine(_folder, SettingsFile.FileName);
        }

        [TearDown]
        public void RemoveTheFolder()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void Load_WithNoFile_GivesTheDefaults()
        {
            SettingsData data = new SettingsFile(_path).Load();

            Assert.IsNotNull(data);
            Assert.AreEqual(0.8f, data.musicVolume);
            Assert.IsTrue(data.fullscreen);
        }

        [Test]
        public void SaveThenLoad_GivesBackWhatWasSaved()
        {
            var saved = new SettingsData
            {
                masterVolume = 0.25f, musicVolume = 0.5f, sfxVolume = 0.75f, muted = true,
                fullscreen = false, vsync = false, uiScaleOffset = 1,
                autoStartWaves = true, showDamageNumbers = false,
                reducedMotion = true, pauseOnFocusLoss = false,
            };

            Assert.IsTrue(new SettingsFile(_path).Save(saved));
            SettingsData loaded = new SettingsFile(_path).Load();

            Assert.AreEqual(0.25f, loaded.masterVolume);
            Assert.AreEqual(0.5f, loaded.musicVolume);
            Assert.AreEqual(0.75f, loaded.sfxVolume);
            Assert.IsTrue(loaded.muted);
            Assert.IsFalse(loaded.fullscreen);
            Assert.IsFalse(loaded.vsync);
            Assert.AreEqual(1, loaded.uiScaleOffset);
            Assert.IsTrue(loaded.autoStartWaves);
            Assert.IsFalse(loaded.showDamageNumbers);
            Assert.IsTrue(loaded.reducedMotion);
            Assert.IsFalse(loaded.pauseOnFocusLoss);
        }

        [Test]
        public void Save_MakesTheFolderWhenItIsMissing()
        {
            string nested = Path.Combine(_folder, "deeper", SettingsFile.FileName);

            Assert.IsTrue(new SettingsFile(nested).Save(new SettingsData()));

            Assert.IsTrue(File.Exists(nested));
        }

        [Test]
        public void Save_WritesTheCurrentVersion_AndLeavesNoTempFile()
        {
            new SettingsFile(_path).Save(new SettingsData());

            StringAssert.Contains($"\"version\": {SettingsFile.CurrentVersion}", File.ReadAllText(_path));
            Assert.IsFalse(File.Exists(_path + ".tmp"));
        }

        [Test]
        public void ASecondSave_KeepsThePreviousFileAsTheBackup()
        {
            var file = new SettingsFile(_path);
            file.Save(new SettingsData { musicVolume = 0.1f });
            file.Save(new SettingsData { musicVolume = 0.9f });

            SettingsData backup = new SettingsFile(_path + ".bak").Load();

            Assert.AreEqual(0.1f, backup.musicVolume);
            Assert.AreEqual(0.9f, new SettingsFile(_path).Load().musicVolume);
        }

        [Test]
        public void Load_WithAnUnreadableFile_UsesTheBackup_AndKeepsTheBadFile()
        {
            var file = new SettingsFile(_path);
            file.Save(new SettingsData { musicVolume = 0.1f });
            file.Save(new SettingsData { musicVolume = 0.9f });
            File.WriteAllText(_path, "{ this is not json");

            SettingsData loaded = new SettingsFile(_path).Load();

            Assert.AreEqual(0.1f, loaded.musicVolume);
            Assert.AreEqual("{ this is not json", File.ReadAllText(_path + ".corrupt"));
        }

        [Test]
        public void Load_WithAnUnreadableFileAndNoBackup_GivesTheDefaults()
        {
            File.WriteAllText(_path, "not json at all");

            SettingsData loaded = new SettingsFile(_path).Load();

            Assert.AreEqual(0.8f, loaded.musicVolume);
        }

        [Test]
        public void Load_WithAnEmptyFile_GivesTheDefaults()
        {
            File.WriteAllText(_path, string.Empty);

            SettingsData loaded = new SettingsFile(_path).Load();

            Assert.AreEqual(0.8f, loaded.musicVolume);
        }

        [Test]
        public void Load_WithNoSettingsInTheFile_GivesTheDefaults()
        {
            File.WriteAllText(_path, "{ \"version\": 1 }");

            SettingsData loaded = new SettingsFile(_path).Load();

            Assert.IsNotNull(loaded);
            Assert.AreEqual(0.8f, loaded.musicVolume);
        }

        [Test]
        public void Load_OfAFileFromANewerBuild_KeepsACopyOfIt()
        {
            string newer = "{ \"version\": 99, \"settings\": { \"musicVolume\": 0.3 } }";
            File.WriteAllText(_path, newer);

            SettingsData loaded = new SettingsFile(_path).Load();

            Assert.AreEqual(0.3f, loaded.musicVolume);
            Assert.AreEqual(newer, File.ReadAllText(_path + ".v99"));
        }
    }
}
