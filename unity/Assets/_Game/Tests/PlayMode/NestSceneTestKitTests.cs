using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The settings backup the scene tests share must survive a Unity that died mid-test. These run on a temp
    /// folder, never the player's real settings file.
    /// </summary>
    public class NestSceneTestKitTests
    {
        private string _dir;
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "nest-kit-test-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _path = Path.Combine(_dir, "settings.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir))
            {
                Directory.Delete(_dir, true);
            }
        }

        [Test]
        public void BackUp_AfterACrash_PutsTheRealFileBackFirst()
        {
            // The state a killed run leaves: the real file waits in the backup, a test-written one is live.
            File.WriteAllText(_path + ".nest-test-backup", "REAL");
            File.WriteAllText(_path, "written by the dead test");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("stale"));

            NestSceneTestKit.BackUpSettings(_path);

            Assert.IsFalse(File.Exists(_path), "The test starts from no settings file.");
            Assert.AreEqual("REAL", File.ReadAllText(_path + ".nest-test-backup"), "The real file is set aside again.");

            NestSceneTestKit.RestoreSettings(_path);

            Assert.AreEqual("REAL", File.ReadAllText(_path), "The real file is back, byte for byte.");
            Assert.IsFalse(File.Exists(_path + ".nest-test-backup"), "No backup is left behind.");
        }

        [Test]
        public void BackUpThenRestore_WithNoCrash_KeepsTheFile()
        {
            File.WriteAllText(_path, "REAL");
            File.WriteAllText(_path + ".bak", "OLD");

            NestSceneTestKit.BackUpSettings(_path);
            Assert.IsFalse(File.Exists(_path));
            File.WriteAllText(_path, "test");
            NestSceneTestKit.RestoreSettings(_path);

            Assert.AreEqual("REAL", File.ReadAllText(_path));
            Assert.AreEqual("OLD", File.ReadAllText(_path + ".bak"));
        }
    }
}
