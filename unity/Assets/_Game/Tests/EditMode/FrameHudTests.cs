using System.Collections.Generic;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>The frame HUD's small rules: stat lines, wave pips, the forecast's names, the too-dear mark.</summary>
    public class FrameHudTests
    {
        [Test]
        public void StatLines_ShowDamageRateRangeAndFlying()
        {
            string lines = TowerCardPanel.StatLines(damage: 12f, fireInterval: 1.25f, range: 3.5f, hitsFlying: true);

            StringAssert.Contains(string.Format(FrameStrings.StatDamageFormat, "12"), lines);
            StringAssert.Contains(string.Format(FrameStrings.StatRateFormat, "1.25"), lines);
            StringAssert.Contains(string.Format(FrameStrings.StatRangeFormat, "3.5"), lines);
            StringAssert.Contains(FrameStrings.StatHitsFlyingYes, lines);
            Assert.AreEqual(2, lines.Split('\n').Length, "two lines, so the card keeps its height");
        }

        [Test]
        public void StatLines_SayWhenATowerCannotHitFlying()
        {
            string lines = TowerCardPanel.StatLines(damage: 8f, fireInterval: 0.5f, range: 2f, hitsFlying: false);

            StringAssert.Contains(FrameStrings.StatHitsFlyingNo, lines);
            StringAssert.DoesNotContain(FrameStrings.StatHitsFlyingYes, lines);
        }

        [Test]
        public void StatLines_ATowerThatDealsNoDamage_SaysSo()
        {
            string lines = TowerCardPanel.StatLines(damage: 0f, fireInterval: 1f, range: 2f, hitsFlying: false);

            StringAssert.Contains(FrameStrings.StatNoDamage, lines);
        }

        [Test]
        public void Pips_AreClearedOnTheMapOrToCome()
        {
            // Three waves sent, the first two cleared.
            Assert.AreEqual(RailWaveTracker.Pip.Cleared, RailWaveTracker.StateOf(0, started: 3, cleared: 2));
            Assert.AreEqual(RailWaveTracker.Pip.Cleared, RailWaveTracker.StateOf(1, started: 3, cleared: 2));
            Assert.AreEqual(RailWaveTracker.Pip.OnTheMap, RailWaveTracker.StateOf(2, started: 3, cleared: 2));
            Assert.AreEqual(RailWaveTracker.Pip.ToCome, RailWaveTracker.StateOf(3, started: 3, cleared: 2));
        }

        [Test]
        public void CountKinds_GroupsAWaveByEnemy_MostNumerousFirst()
        {
            var ant = new GameObject("Ant");
            var beetle = new GameObject("Beetle");
            var wasp = new GameObject("Wasp");
            try
            {
                var wave = new Wave();
                foreach (GameObject prefab in new[] { beetle, ant, ant, wasp, ant, wasp, null })
                {
                    wave.enemies.Add(new EnemySpawnEntry { enemyPrefab = prefab });
                }

                var kinds = new List<RailWaveTracker.Kind>();
                RailWaveTracker.CountKinds(wave, kinds);

                Assert.AreEqual(3, kinds.Count);
                Assert.AreSame(ant, kinds[0].Prefab);
                Assert.AreEqual(3, kinds[0].Count);
                Assert.AreSame(wasp, kinds[1].Prefab);
                Assert.AreEqual(2, kinds[1].Count);
                Assert.AreSame(beetle, kinds[2].Prefab);
                Assert.AreEqual(1, kinds[2].Count);

                RailWaveTracker.CountKinds(null, kinds);
                Assert.AreEqual(0, kinds.Count, "no wave, no kinds");
            }
            finally
            {
                Object.DestroyImmediate(ant);
                Object.DestroyImmediate(beetle);
                Object.DestroyImmediate(wasp);
            }
        }

        [Test]
        public void TheObjectivePlate_NamesTheWaveCount()
        {
            Assert.AreEqual(string.Format(FrameStrings.ObjectiveHoldFormat, 10), RailObjective.DefaultLine(10));
            Assert.AreEqual(FrameStrings.ObjectiveHoldOne, RailObjective.DefaultLine(1));
            Assert.AreEqual(FrameStrings.ObjectiveDefend, RailObjective.DefaultLine(0));
        }

        [Test]
        public void HazardNames_ReadAsWords()
        {
            // The forecast and the hazard's own warning use one name (HazardStrings): "Poison cloud".
            Assert.AreEqual(HoldTheHill.Features.Hazards.HazardStrings.Name(HoldTheHill.Features.Hazards.HazardKind.Pesticide), FrameStrings.HazardName("Hazard_PesticideHuman"));
            Assert.AreEqual("Dust", FrameStrings.HazardName("Hazard_DiatomaceousEarth"));
            Assert.AreEqual("Wind Gust", FrameStrings.HazardName("Hazard_WindGust"));
            Assert.AreEqual(FrameStrings.HazardTitle, FrameStrings.HazardName(null));
        }

        [Test]
        public void ACard_IsTooDear_OnlyWhenItCostsMoreThanTheWallet()
        {
            Assert.IsTrue(ShopCardTooDear.IsTooDear(cost: 100, honeydew: 99));
            Assert.IsFalse(ShopCardTooDear.IsTooDear(cost: 100, honeydew: 100));
            Assert.IsFalse(ShopCardTooDear.IsTooDear(cost: 0, honeydew: 0));
        }

        [Test]
        public void TheRailFeed_KeepsBattleNewsThroughARestart_AndDropsRunNews()
        {
            try
            {
                int changes = 0;
                void Count() => changes++;
                RailFeed.Changed += Count;
                try
                {
                    RailFeed.SetObjective("Kill the mound");
                    RailFeed.AnnounceHazard("Wind Gust", null, 3f);
                    RailFeed.SetTriangles(won: 2, current: 2);

                    Assert.AreEqual(3, changes);
                    Assert.IsTrue(RailFeed.HazardAnnounced);
                    Assert.IsTrue(RailFeed.TrianglesShown);
                    Assert.AreEqual(6, RailFeed.TrianglesTotal);

                    RailFeed.ClearRunScoped();

                    Assert.IsNull(RailFeed.Objective);
                    Assert.IsFalse(RailFeed.HazardAnnounced);
                    Assert.IsTrue(RailFeed.TrianglesShown, "the campaign owns the badge; a restart keeps it");
                    Assert.AreEqual(2, RailFeed.TrianglesWon);
                }
                finally
                {
                    RailFeed.Changed -= Count;
                }
            }
            finally
            {
                RailFeed.ClearRunScoped();
                RailFeed.HideTriangles();
            }
        }
    }
}
