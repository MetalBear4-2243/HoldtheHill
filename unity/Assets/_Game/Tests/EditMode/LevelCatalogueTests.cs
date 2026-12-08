using System.Collections.Generic;
using HoldTheHill.Core;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class LevelCatalogueTests
    {
        [Test]
        public void HasBootCampThenTheMeadow_InOrder()
        {
            // Boot Camp's four levels, then the Meadow (12-08: B2 to B4 joined the list).
            Assert.AreEqual(5, LevelCatalogue.All.Count);
            Assert.AreEqual("L00_TutorialHill", LevelCatalogue.All[0].Id);
            Assert.AreEqual("B2_KnowYourAnts", LevelCatalogue.All[1].Id);
            Assert.AreEqual("B3_WeatherTheHill", LevelCatalogue.All[2].Id);
            Assert.AreEqual("B4_RoyalDecree", LevelCatalogue.All[3].Id);
            Assert.AreEqual("L01_Meadow", LevelCatalogue.All[4].Id);
        }

        [Test]
        public void TryNext_ChainsTheListedLevels_AndStopsAtTheLast()
        {
            Assert.IsTrue(LevelCatalogue.TryNext("L00_TutorialHill", out LevelInfo next));
            Assert.AreEqual("B2_KnowYourAnts", next.Id);
            Assert.IsTrue(LevelCatalogue.TryNext("B2_KnowYourAnts", out next));
            Assert.AreEqual("B3_WeatherTheHill", next.Id);
            Assert.IsTrue(LevelCatalogue.TryNext("B3_WeatherTheHill", out next));
            Assert.AreEqual("B4_RoyalDecree", next.Id);
            Assert.IsTrue(LevelCatalogue.TryNext("B4_RoyalDecree", out next));
            Assert.AreEqual("L01_Meadow", next.Id);

            Assert.IsFalse(LevelCatalogue.TryNext("L01_Meadow", out _), "The last level has no next.");
            Assert.IsFalse(LevelCatalogue.TryNext(LevelCatalogue.FieldLevelId, out _), "A battlefield goes back to the map.");
            Assert.IsFalse(LevelCatalogue.TryNext(null, out _));
        }

        [Test]
        public void EveryLevel_HasAUniqueIdAndATitle()
        {
            var ids = new HashSet<string>();
            foreach (LevelInfo level in LevelCatalogue.All)
            {
                Assert.IsTrue(ids.Add(level.Id), $"Duplicate level id '{level.Id}'.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(level.Title), $"Level '{level.Id}' has no title.");
            }
        }

        [Test]
        public void EveryLevelId_RoundTripsThroughTheSceneNameRule()
        {
            foreach (LevelInfo level in LevelCatalogue.All)
            {
                Assert.IsTrue(LevelScenes.TryGetLevelId(LevelScenes.Gameplay(level.Id), out string fromGameplay));
                Assert.IsTrue(LevelScenes.TryGetLevelId(LevelScenes.Terrain(level.Id), out string fromTerrain));
                Assert.AreEqual(level.Id, fromGameplay);
                Assert.AreEqual(level.Id, fromTerrain);
            }
        }

        [Test]
        public void TryFind_FindsListedIds_AndRejectsOthers()
        {
            Assert.IsTrue(LevelCatalogue.TryFind("L01_Meadow", out LevelInfo meadow));
            Assert.AreEqual("Meadow", meadow.Title);

            Assert.IsFalse(LevelCatalogue.TryFind("Hill01", out LevelInfo missing));
            Assert.IsNull(missing.Id);
            Assert.IsFalse(LevelCatalogue.TryFind(null, out _));
        }

        [Test]
        public void TheControlsHelp_OpensOnNoListedLevel()
        {
            // Boot Camp's lessons teach the keys, and on Meadow the box would sit over the entry road.
            // F1 still opens it anywhere.
            for (int i = 0; i < LevelCatalogue.All.Count; i++)
            {
                Assert.IsFalse(LevelCatalogue.All[i].ShowsControlsHelp, LevelCatalogue.All[i].Title);
            }

            Assert.IsFalse(default(LevelInfo).ShowsControlsHelp, "a level not on the list");
        }
    }
}
