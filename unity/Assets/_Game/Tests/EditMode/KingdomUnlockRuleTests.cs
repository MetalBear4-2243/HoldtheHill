using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Progression;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class KingdomUnlockRuleTests
    {
        private static readonly List<string> All = KingdomCatalogue.AllIds();
        private static readonly List<string> Starters = KingdomCatalogue.StarterIds();

        private static List<string> Apply(SaveData data, bool tutorialDone = true, int seed = 1234) =>
            KingdomUnlockRule.Apply(data, tutorialDone, All, Starters, seed);

        [Test]
        public void Catalogue_HasNineteenUniqueKingdoms_AndThreeStarters()
        {
            Assert.AreEqual(19, All.Count);
            Assert.AreEqual(19, new HashSet<string>(All).Count, "Ids are unique.");
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "winter" }, Starters);
        }

        [Test]
        public void NothingOpens_BeforeTheTutorialIsDone()
        {
            SaveData data = SaveData.CreateNew();
            data.colonyGrowth = 5;

            CollectionAssert.IsEmpty(Apply(data, tutorialDone: false));
            CollectionAssert.IsEmpty(data.unlockedKingdoms);
            CollectionAssert.IsEmpty(data.kingdomOrder);
        }

        [Test]
        public void TheTutorial_OpensExactlyTheThreeStarters_AndTagsThemNew()
        {
            SaveData data = SaveData.CreateNew();

            List<string> opened = Apply(data);

            CollectionAssert.AreEqual(Starters, opened);
            CollectionAssert.AreEquivalent(Starters, data.unlockedKingdoms);
            CollectionAssert.AreEquivalent(Starters, data.newKingdoms);
            Assert.AreEqual(16, data.kingdomOrder.Count, "The other 16 wait in a shuffled line.");
            CollectionAssert.IsEmpty(Apply(data), "A second call opens nothing more.");
        }

        [Test]
        public void EachGrowthStep_OpensTheNextKingdomInLine()
        {
            SaveData data = SaveData.CreateNew();
            Apply(data);
            List<string> line = new List<string>(data.kingdomOrder);

            data.colonyGrowth = 1;
            CollectionAssert.AreEqual(new[] { line[0] }, Apply(data));

            data.colonyGrowth = 3;
            CollectionAssert.AreEqual(new[] { line[1], line[2] }, Apply(data));
            Assert.AreEqual(6, data.unlockedKingdoms.Count);
        }

        [Test]
        public void TheSameSeed_GivesTheSameOrder_AndADifferentSeedUsuallyDoesNot()
        {
            SaveData a = SaveData.CreateNew();
            SaveData b = SaveData.CreateNew();
            SaveData c = SaveData.CreateNew();
            Apply(a, seed: 77);
            Apply(b, seed: 77);
            Apply(c, seed: 78);

            CollectionAssert.AreEqual(a.kingdomOrder, b.kingdomOrder);
            CollectionAssert.AreNotEqual(a.kingdomOrder, c.kingdomOrder);
            CollectionAssert.AreEquivalent(a.kingdomOrder, c.kingdomOrder, "Same kingdoms, other order.");
            Assert.AreEqual(77, a.kingdomSeed);
        }

        [Test]
        public void TheSavedOrder_IsKept_WhateverSeedComesLater()
        {
            SaveData data = SaveData.CreateNew();
            Apply(data, seed: 5);
            List<string> line = new List<string>(data.kingdomOrder);

            data.colonyGrowth = 2;
            Apply(data, seed: 999);

            CollectionAssert.AreEqual(line, data.kingdomOrder);
            Assert.AreEqual(5, data.kingdomSeed);
        }

        [Test]
        public void SixteenSteps_OpenAllNineteen_AndMoreStepsChangeNothing()
        {
            SaveData data = SaveData.CreateNew();
            data.colonyGrowth = 16;
            Apply(data);
            CollectionAssert.AreEquivalent(All, data.unlockedKingdoms);

            data.colonyGrowth = 40;
            CollectionAssert.IsEmpty(Apply(data));
            Assert.AreEqual(19, data.unlockedKingdoms.Count);
            CollectionAssert.IsEmpty(KingdomUnlockRule.StillLocked(data));
        }

        [Test]
        public void AnOpenKingdom_NeverLocksAgain()
        {
            SaveData data = SaveData.CreateNew();
            data.colonyGrowth = 4;
            Apply(data);
            List<string> before = new List<string>(data.unlockedKingdoms);

            data.colonyGrowth = 0;
            Apply(data);
            Apply(data, tutorialDone: false);

            CollectionAssert.AreEqual(before, data.unlockedKingdoms);
        }

        [Test]
        public void AKingdomAddedLater_GoesOnTheEndOfTheLine()
        {
            SaveData data = SaveData.CreateNew();
            Apply(data);
            List<string> line = new List<string>(data.kingdomOrder);

            var withMoon = new List<string>(All) { "moon" };
            KingdomUnlockRule.Apply(data, true, withMoon, Starters, 1);

            Assert.AreEqual(17, data.kingdomOrder.Count);
            CollectionAssert.AreEqual(line, data.kingdomOrder.GetRange(0, 16));
            Assert.AreEqual("moon", data.kingdomOrder[16]);
        }

        [Test]
        public void ASeedOfZero_IsReplaced_SoTheShuffleIsMarkedDone()
        {
            SaveData data = SaveData.CreateNew();
            Apply(data, seed: 0);

            Assert.AreNotEqual(0, data.kingdomSeed);
        }

        [Test]
        public void TutorialPhase_IsComplete_OnlyAfterTheTutorialWin()
        {
            SaveData data = SaveData.CreateNew();
            Assert.IsFalse(TutorialPhase.IsComplete(data));

            data.RecordWin("L01_Meadow", 1f);
            Assert.IsFalse(TutorialPhase.IsComplete(data), "Another level is not the tutorial.");

            data.RecordWin(TutorialPhase.LastLevelId, 0.5f);
            Assert.IsTrue(TutorialPhase.IsComplete(data));
            Assert.IsFalse(TutorialPhase.IsComplete(null));
        }

        [Test]
        public void KingdomFields_SurviveASaveAndReload()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hth-kingdom-tests-" + System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            try
            {
                string path = System.IO.Path.Combine(folder, "save.json");
                var save = new SaveFile(path);
                save.Load();
                save.Data.RecordWin(TutorialPhase.LastLevelId, 1f);
                save.Data.colonyGrowth = 2;
                Apply(save.Data, seed: 42);
                save.Data.chosenKingdom = "winter";
                Assert.IsTrue(save.Save());

                var again = new SaveFile(path);
                again.Load();

                Assert.AreEqual("winter", again.Data.chosenKingdom);
                CollectionAssert.AreEqual(save.Data.unlockedKingdoms, again.Data.unlockedKingdoms);
                CollectionAssert.AreEqual(save.Data.kingdomOrder, again.Data.kingdomOrder);
                CollectionAssert.AreEqual(save.Data.newKingdoms, again.Data.newKingdoms);
                Assert.AreEqual(42, again.Data.kingdomSeed);
                Assert.AreEqual(2, again.Data.colonyGrowth);
            }
            finally
            {
                System.IO.Directory.Delete(folder, true);
            }
        }

        [Test]
        public void Upgrade_FromVersionOne_KeepsLevels_AndAddsEmptyKingdomFields()
        {
            var data = new SaveData
            {
                version = 1,
                levels = new List<LevelRecord> { new LevelRecord { id = "L00_TutorialHill", completed = true, bestHillHealth = 0.7f } },
                chosenKingdom = null,
                unlockedKingdoms = null,
                newKingdoms = null,
                kingdomOrder = null,
            };

            Assert.IsTrue(SaveMigrations.Upgrade(data));

            Assert.AreEqual(SaveMigrations.CurrentVersion, data.version);
            Assert.AreEqual(1, data.levels.Count);
            Assert.AreEqual(0.7f, data.levels[0].bestHillHealth, 1e-5f);
            Assert.AreEqual("", data.chosenKingdom);
            Assert.IsNotNull(data.unlockedKingdoms);
            Assert.IsNotNull(data.newKingdoms);
            Assert.IsNotNull(data.kingdomOrder);
            Assert.AreEqual(0, data.colonyGrowth);
        }
    }
}
