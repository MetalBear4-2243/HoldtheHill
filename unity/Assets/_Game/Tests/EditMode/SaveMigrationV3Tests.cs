using System.Collections.Generic;
using HoldTheHill.Core.Save;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class SaveMigrationV3Tests
    {
        [Test]
        public void V2_WithBothLevelsCompleted_BackPays15_AndKeepsKingdomFields()
        {
            var data = new SaveData
            {
                version = 2,
                levels = new List<LevelRecord>
                {
                    new LevelRecord { id = "L00_TutorialHill", completed = true },
                    new LevelRecord { id = "L01_Meadow", completed = true },
                },
                chosenKingdom = "fire",
                unlockedKingdoms = new List<string> { "fire", "winter" },
                colonyGrowth = 3,
            };

            Assert.IsTrue(SaveMigrations.Upgrade(data));

            Assert.AreEqual(SaveMigrations.CurrentVersion, data.version);
            Assert.AreEqual(15, data.amber);
            Assert.IsNotNull(data.ownedNodes);
            Assert.AreEqual("fire", data.chosenKingdom);
            Assert.AreEqual(2, data.unlockedKingdoms.Count);
            Assert.AreEqual(3, data.colonyGrowth);
        }

        [Test]
        public void V2_WithNothingCompleted_PaysNothing()
        {
            var data = new SaveData
            {
                version = 2,
                levels = new List<LevelRecord> { new LevelRecord { id = "L01_Meadow", completed = false } },
            };

            Assert.IsTrue(SaveMigrations.Upgrade(data));

            Assert.AreEqual(SaveMigrations.CurrentVersion, data.version);
            Assert.AreEqual(0, data.amber);
        }

        [Test]
        public void DuplicateOwnedNodes_AreRemovedOnLoad_KeepingOrder()
        {
            var data = new SaveData
            {
                version = 3,
                ownedNodes = new List<string> { "trunk.root", "ballistics.1", "ballistics.1", "trunk.root", "control.1" },
            };

            Assert.IsTrue(SaveMigrations.Upgrade(data));

            CollectionAssert.AreEqual(new[] { "trunk.root", "ballistics.1", "control.1" }, data.ownedNodes);
        }

        [Test]
        public void ANewerVersion_IsRefused()
        {
            var data = new SaveData { version = SaveMigrations.CurrentVersion + 1 };

            Assert.IsFalse(SaveMigrations.Upgrade(data));
            Assert.AreEqual(SaveMigrations.CurrentVersion + 1, data.version);
        }
    }
}
