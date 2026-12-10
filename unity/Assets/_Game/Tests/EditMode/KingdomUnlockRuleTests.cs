using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Progression;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    // Rule changed 2026-12-08 (owner): the Beta has five kingdoms, three of them starters, so two wait in
    // the line (it was 19, 3 and 16). The counts below follow; the rule itself is as it was. The two
    // shuffle tests run the rule over a longer made-up list, because two ids have only two orders.
    public class KingdomUnlockRuleTests
    {
        // Since 2026-12-09 (owner, three kingdoms) every kingdom of the catalogue is a starter, so the live
        // catalogue has no line to grow through. The growth rule is kept for old saves and the dev console;
        // these tests run it on the five-kingdom build's lists (three starters, two waiting).
        private static readonly List<string> All = new List<string> { "fire", "carpenter", "sugar", "winter", "army" };
        private static readonly List<string> Starters = new List<string> { "fire", "carpenter", "winter" };

        private static readonly List<string> Many = new List<string>
        {
            "fire", "carpenter", "winter", "k01", "k02", "k03", "k04", "k05", "k06", "k07", "k08", "k09", "k10", "k11", "k12",
        };

        private static List<string> Apply(SaveData data, bool tutorialDone = true, int seed = 1234) =>
            KingdomUnlockRule.Apply(data, tutorialDone, All, Starters, seed);

        private static List<string> ApplyMany(SaveData data, int seed) =>
            KingdomUnlockRule.Apply(data, true, Many, Starters, seed);

        [Test]
        public void Catalogue_HasThreeUniqueKingdoms_AllStarters()
        {
            List<string> live = KingdomCatalogue.AllIds();
            Assert.AreEqual(3, live.Count);
            Assert.AreEqual(3, new HashSet<string>(live).Count, "Ids are unique.");
            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "army" }, KingdomCatalogue.StarterIds());
        }

        [Test]
        public void WithTheLiveCatalogue_TheTutorialOpensAllThree_AndNobodyWaitsInTheLine()
        {
            SaveData data = SaveData.CreateNew();
            data.colonyGrowth = 7;

            List<string> opened = KingdomUnlockRule.Apply(data, true, KingdomCatalogue.AllIds(), KingdomCatalogue.StarterIds(), 1234);

            CollectionAssert.AreEqual(new[] { "fire", "carpenter", "army" }, opened);
            CollectionAssert.IsEmpty(data.kingdomOrder, "every kingdom is a starter: no line");
            CollectionAssert.IsEmpty(KingdomUnlockRule.StillLocked(data));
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
            Assert.AreEqual(2, data.kingdomOrder.Count, "The other two wait in a shuffled line.");
            CollectionAssert.AreEquivalent(new[] { "sugar", "army" }, data.kingdomOrder);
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

            data.colonyGrowth = 2;
            CollectionAssert.AreEqual(new[] { line[1] }, Apply(data));
            Assert.AreEqual(5, data.unlockedKingdoms.Count);
        }

        [Test]
        public void SeveralGrowthStepsAtOnce_OpenThatManyInLineOrder()
        {
            SaveData data = SaveData.CreateNew();
            ApplyMany(data, 1234);
            List<string> line = new List<string>(data.kingdomOrder);

            data.colonyGrowth = 1;
            CollectionAssert.AreEqual(new[] { line[0] }, ApplyMany(data, 1234));

            data.colonyGrowth = 3;
            CollectionAssert.AreEqual(new[] { line[1], line[2] }, ApplyMany(data, 1234));
            Assert.AreEqual(6, data.unlockedKingdoms.Count);
        }

        [Test]
        public void TheSameSeed_GivesTheSameOrder_AndADifferentSeedUsuallyDoesNot()
        {
            SaveData a = SaveData.CreateNew();
            SaveData b = SaveData.CreateNew();
            SaveData c = SaveData.CreateNew();
            ApplyMany(a, 77);
            ApplyMany(b, 77);
            ApplyMany(c, 78);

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
        public void TwoSteps_OpenAllFive_AndMoreStepsChangeNothing()
        {
            SaveData data = SaveData.CreateNew();
            data.colonyGrowth = 2;
            Apply(data);
            CollectionAssert.AreEquivalent(All, data.unlockedKingdoms);

            data.colonyGrowth = 40;
            CollectionAssert.IsEmpty(Apply(data));
            Assert.AreEqual(5, data.unlockedKingdoms.Count);
            CollectionAssert.IsEmpty(KingdomUnlockRule.StillLocked(data));
        }

        [Test]
        public void AnOpenKingdom_NeverLocksAgain()
        {
            SaveData data = SaveData.CreateNew();
            data.colonyGrowth = 1;
            Apply(data);
            List<string> before = new List<string>(data.unlockedKingdoms);
            Assert.AreEqual(4, before.Count);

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

            Assert.AreEqual(3, data.kingdomOrder.Count);
            CollectionAssert.AreEqual(line, data.kingdomOrder.GetRange(0, 2));
            Assert.AreEqual("moon", data.kingdomOrder[2]);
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
