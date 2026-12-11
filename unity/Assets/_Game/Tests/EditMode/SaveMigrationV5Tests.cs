using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Tutorial;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Save version 5: the lessons the player has been taught (<c>seenLessons</c>). A save that already
    /// won First Dig keeps its lessons as seen, so a replay never holds the game; nothing else changes.
    /// </summary>
    public class SaveMigrationV5Tests
    {
        private string _dir;
        private string _savePath;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "hth-save-v5-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _savePath = Path.Combine(_dir, "save.json");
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
        public void CurrentVersion_IsFive()
        {
            Assert.AreEqual(5, SaveMigrations.CurrentVersion);
            Assert.AreEqual(5, SaveData.CreateNew().version, "a new save is written in the current layout");
            Assert.IsNotNull(SaveData.CreateNew().seenLessons);
            Assert.AreEqual(0, SaveData.CreateNew().seenLessons.Count);
        }

        [Test]
        public void V4_WithFirstDigWon_GetsItsLessonsAsSeen_AndKeepsEverythingElse()
        {
            var data = new SaveData
            {
                version = 4,
                levels = new List<LevelRecord> { new LevelRecord { id = "L00_TutorialHill", completed = true, bestHillHealth = 0.75f } },
                chosenKingdom = "fire",
                amber = 9,
                ownedNodes = new List<string> { "trunk.root" },
                seenCards = new List<string> { "enemy-scarab" },
                campaignJson = "{}",
                seenLessons = null,
            };

            Assert.IsTrue(SaveMigrations.Upgrade(data));

            Assert.AreEqual(5, data.version);
            CollectionAssert.AreEquivalent(SaveMigrations.FirstDigLessons, data.seenLessons);
            Assert.AreEqual(1, data.levels.Count);
            Assert.AreEqual(0.75f, data.levels[0].bestHillHealth);
            Assert.AreEqual("fire", data.chosenKingdom);
            Assert.AreEqual(9, data.amber);
            CollectionAssert.AreEqual(new[] { "trunk.root" }, data.ownedNodes);
            CollectionAssert.AreEqual(new[] { "enemy-scarab" }, data.seenCards);
            Assert.AreEqual("{}", data.campaignJson);
        }

        [Test]
        public void V4_WithoutAFirstDigWin_StartsWithNoLessonsSeen()
        {
            var data = new SaveData
            {
                version = 4,
                levels = new List<LevelRecord>
                {
                    new LevelRecord { id = "L00_TutorialHill", completed = false },
                    new LevelRecord { id = "L01_Meadow", completed = true },
                },
            };

            Assert.IsTrue(SaveMigrations.Upgrade(data));

            Assert.AreEqual(5, data.version);
            Assert.IsNotNull(data.seenLessons);
            Assert.AreEqual(0, data.seenLessons.Count, "only a First Dig win counts as having been taught");
        }

        [Test]
        public void Upgrade_Twice_AddsNothingTwice()
        {
            var data = new SaveData
            {
                version = 4,
                levels = new List<LevelRecord> { new LevelRecord { id = "L00_TutorialHill", completed = true } },
            };

            SaveMigrations.Upgrade(data);
            int count = data.seenLessons.Count;
            data.version = 4;
            SaveMigrations.Upgrade(data);

            Assert.AreEqual(count, data.seenLessons.Count);
        }

        [Test]
        public void V4File_OnDisk_LoadsAsV5_AndRoundTripsItsLessons()
        {
            File.WriteAllText(_savePath,
                "{\"version\":4,\"levels\":[{\"id\":\"L00_TutorialHill\",\"completed\":true,\"bestHillHealth\":1.0}],"
                + "\"chosenKingdom\":\"carpenter\",\"amber\":4,\"seenCards\":[\"enemy-wasp\"]}");

            var file = new SaveFile(_savePath);
            file.Load();

            Assert.IsFalse(file.ReadOnly);
            Assert.AreEqual(5, file.Data.version);
            Assert.AreEqual("carpenter", file.Data.chosenKingdom);
            Assert.AreEqual(4, file.Data.amber);
            CollectionAssert.Contains(file.Data.seenLessons, "upgrade");
            CollectionAssert.Contains(file.Data.seenCards, "enemy-wasp");

            file.Data.seenLessons.Add("burrow");
            file.Save();
            var again = new SaveFile(_savePath);
            again.Load();
            CollectionAssert.Contains(again.Data.seenLessons, "burrow");
            Assert.AreEqual(5, again.Data.version);
        }

        [Test]
        public void ASaveFromANewerBuild_IsLeftAlone()
        {
            var data = new SaveData { version = 6 };
            Assert.IsFalse(SaveMigrations.Upgrade(data));
            Assert.AreEqual(6, data.version);
        }

        [Test]
        public void TheLessonsMarkedForOldSaves_AreRealLessons_AndAreFirstDigs()
        {
            var firstDig = new HashSet<string>();
            foreach (TutorialStep step in BootCampPlan.Steps(BootCampPlan.B1, null))
            {
                firstDig.Add(step.LessonId);
            }

            Assert.AreEqual(BootCampPlan.B1, SaveMigrations.FirstDigLevelId);
            foreach (string key in SaveMigrations.FirstDigLessons)
            {
                Assert.IsTrue(LessonStrings.TryGet(key, out _), $"'{key}' is not in LessonStrings.");
                Assert.IsTrue(firstDig.Contains(key), $"'{key}' is not a First Dig lesson.");
            }
        }
    }
}
