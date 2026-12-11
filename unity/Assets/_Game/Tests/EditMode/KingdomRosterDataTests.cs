using HoldTheHill.Features.Kingdoms;
using NUnit.Framework;
using UnityEditor;

namespace HoldTheHill.Tests
{
    /// <summary>The kingdom roster asset matches the catalogue and every kingdom has its art and trait.</summary>
    public class KingdomRosterDataTests
    {
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";

        [Test]
        public void Roster_ListsEveryCatalogueKingdom_InOrder_WithArtAndTrait()
        {
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            Assert.IsNotNull(roster, $"No roster at {RosterPath}; run Tools > Hold the Hill > Kingdoms > Build Kingdom Data.");
            Assert.AreEqual(KingdomCatalogue.All.Count, roster.Kingdoms.Count);

            int starters = 0;
            for (int i = 0; i < roster.Kingdoms.Count; i++)
            {
                KingdomData kingdom = roster.Kingdoms[i];
                Assert.IsNotNull(kingdom, $"Roster slot {i} is empty.");
                Assert.AreEqual(KingdomCatalogue.All[i].Id, kingdom.Id, $"Roster slot {i} is out of catalogue order.");
                Assert.IsNotNull(kingdom.Crest, $"{kingdom.Id} has no crest.");
                Assert.IsNotNull(kingdom.CrestSmall, $"{kingdom.Id} has no small crest.");
                Assert.IsNotNull(kingdom.Wordmark, $"{kingdom.Id} has no wordmark.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(kingdom.Trait), $"{kingdom.Id} has no trait line.");
                Assert.AreEqual(32, (int)kingdom.Crest.rect.width, $"{kingdom.Id}'s crest is not 32 px.");
                if (kingdom.IsStarter)
                {
                    starters++;
                }
            }

            Assert.AreEqual(3, starters);
        }
    }
}
