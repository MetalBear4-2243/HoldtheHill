using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Siege;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Tests.Siege
{
    /// <summary>The siege's plain rules: the muster, the win and lose rule, the amber, the numbers.</summary>
    public class SiegeRulesTests
    {
        // Play-test round 3 (12-11, owner: "the siege mode needs to be easier"): every hill came down, the near and
        // middle ones the most, and the clock waits for the first charge. Before: 172, 194, 216 and a Moon Hill of 240.
        [Test]
        public void HillHealth_IsLowerSincePlayTestRound3()
        {
            var tuning = new SiegeTuning();
            Assert.AreEqual(153, tuning.HillHealth(1, false), "near (step 1): was 172");
            Assert.AreEqual(179, tuning.HillHealth(3, false), "middle (step 3): was 194");
            Assert.AreEqual(205, tuning.HillHealth(5, false), "far (step 5): was 216");
            Assert.AreEqual(228, tuning.HillHealth(6, true, 1f), "the Moon Hill, three threads cut: was 240");
            Assert.AreEqual(194, tuning.HillHealth(6, true, 0.85f), "a weakened Moon Hill keeps its share");
            Assert.AreEqual(160, tuning.HillHealth(6, true, 0.7f));
            Assert.AreEqual(20f, tuning.FirstChargeGraceSeconds, "the clock waits this long for the first charge");
            Assert.AreEqual(180f, tuning.TimerSeconds, "the timer itself did not change");
            Assert.AreEqual(0.65f, tuning.DefenderDamageFactor, 1e-5f, "nor did the defenders");
        }

        // Owner (12-08): the besieged hill never relies on its label or on colour alone.
        [Test]
        public void RivalFlag_IsAShape_BlackClothWhiteCrossOnAPole()
        {
            Color32[] pixels = RivalHillMark.FlagPixels();
            Assert.AreEqual(RivalHillMark.FlagWidth * RivalHillMark.FlagHeight, pixels.Length);
            int clear = 0, black = 0, white = 0;
            foreach (Color32 pixel in pixels)
            {
                if (pixel.a == 0) clear++;
                else if (pixel.r < 40) black++;
                else if (pixel.r > 240) white++;
            }

            Assert.Greater(black, 40, "black cloth");
            Assert.Greater(white, 40, "a white edge and cross, so it shows on a dark and on a light hill");
            Assert.Greater(clear, 100, "a flag's outline, not a filled box");
            // The pole runs the whole height; the cloth hangs from its top half only.
            Assert.AreNotEqual(0, pixels[1].a, "the pole reaches the foot");
            Assert.AreEqual(0, pixels[RivalHillMark.FlagWidth - 1].a, "nothing beside the pole's foot");
        }

        [Test]
        public void RivalMark_DarkensTheHill_AndPlantsTheFlagOnIt()
        {
            var hill = new GameObject("hill").AddComponent<SpriteRenderer>();
            try
            {
                var texture = new Texture2D(32, 32);
                hill.sprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0f), 16f);
                hill.sortingOrder = 5;
                SpriteRenderer flag = RivalHillMark.Mark(hill);
                Assert.IsNotNull(flag);
                Assert.AreEqual(RivalHillMark.FlagName, flag.name);
                Assert.AreSame(hill.transform, flag.transform.parent);
                Assert.IsNotNull(flag.sprite);
                Assert.Greater(flag.sortingOrder, hill.sortingOrder, "drawn over the hill");
                Assert.Less(hill.color.r, 0.7f, "the hill is drawn darker");
                Assert.AreEqual(Color.white, flag.color, "the flag itself is not darkened");
                Assert.AreSame(flag, RivalHillMark.Mark(hill), "marking twice keeps one flag");
                Assert.IsNull(RivalHillMark.Mark(null));
            }
            finally
            {
                Object.DestroyImmediate(hill.gameObject);
            }
        }

        // Five kingdoms (12-08): every kingdom has a tile, so a colony can besiege its own kingdom's hill.
        [Test]
        public void HillName_SaysRival_WhenTheHillIsOfThePlayersOwnKingdom()
        {
            Assert.AreEqual("Fire Ants hill", SiegeStrings.HillName("Fire Ants", false, false));
            Assert.AreEqual("Rival Fire Ants hill", SiegeStrings.HillName("Fire Ants", false, true));
            Assert.AreEqual(SiegeStrings.MoonHill, SiegeStrings.HillName("Fire Ants", true, true));
            Assert.AreEqual(SiegeStrings.EnemyHill, SiegeStrings.HillName("", false, false));
        }

        // Worker 20/1, Crazy Swarm 30/4, Fire Sapper 60/1.
        private static SiegeMuster Muster(int brood = 50, int cap = 12) => new SiegeMuster(
            new[] { new SiegeMuster.Card(20, 1), new SiegeMuster.Card(30, 4), new SiegeMuster.Card(60, 1) }, brood, cap);

        // ---- Muster: Honeydew, brood, the queue ----

        [Test]
        public void Add_PaysTheCardAndTakesItsBrood()
        {
            SiegeMuster muster = Muster();
            int honeydew = 150;

            Assert.AreEqual(SiegeMuster.Verdict.Ready, muster.Add(1, ref honeydew));

            Assert.AreEqual(120, honeydew);
            Assert.AreEqual(46, muster.BroodLeft, "the Crazy Swarm takes four ants");
            CollectionAssert.AreEqual(new[] { 1 }, muster.Queue);
            Assert.AreEqual(4, muster.QueuedAnts);
        }

        [Test]
        public void Add_TooDear_ChangesNothing()
        {
            SiegeMuster muster = Muster();
            int honeydew = 59;

            Assert.AreEqual(SiegeMuster.Verdict.TooDear, muster.Add(2, ref honeydew));

            Assert.AreEqual(59, honeydew);
            Assert.AreEqual(50, muster.BroodLeft);
            Assert.IsEmpty(muster.Queue);
        }

        [Test]
        public void Add_WithoutTheBrood_IsRefused()
        {
            SiegeMuster muster = Muster(brood: 3);
            int honeydew = 500;

            Assert.AreEqual(SiegeMuster.Verdict.NoBrood, muster.Add(1, ref honeydew), "four ants out of three");
            Assert.AreEqual(SiegeMuster.Verdict.Ready, muster.Add(0, ref honeydew));
            Assert.AreEqual(2, muster.BroodLeft);
        }

        [Test]
        public void Add_StopsAtTheQueueCap()
        {
            SiegeMuster muster = Muster(cap: 2);
            int honeydew = 500;
            muster.Add(0, ref honeydew);
            muster.Add(0, ref honeydew);

            Assert.IsTrue(muster.QueueFull);
            Assert.AreEqual(SiegeMuster.Verdict.QueueFull, muster.Add(0, ref honeydew));
            Assert.AreEqual(460, honeydew);
        }

        [Test]
        public void Add_UnknownCard_IsRefused()
        {
            SiegeMuster muster = Muster();
            int honeydew = 500;

            Assert.AreEqual(SiegeMuster.Verdict.NoSuchCard, muster.Add(7, ref honeydew));
            Assert.AreEqual(SiegeMuster.Verdict.NoSuchCard, muster.Add(-1, ref honeydew));
        }

        [Test]
        public void Remove_RefundsInFull()
        {
            SiegeMuster muster = Muster();
            int honeydew = 150;
            muster.Add(0, ref honeydew);
            muster.Add(1, ref honeydew);

            Assert.IsTrue(muster.Remove(1, ref honeydew));

            Assert.AreEqual(130, honeydew);
            Assert.AreEqual(49, muster.BroodLeft);
            CollectionAssert.AreEqual(new[] { 0 }, muster.Queue);
            Assert.IsFalse(muster.Remove(5, ref honeydew));
        }

        [Test]
        public void Charge_ReleasesTheQueueInOrder_AndTheBroodStaysSpent()
        {
            SiegeMuster muster = Muster();
            int honeydew = 500;
            muster.Add(2, ref honeydew);
            muster.Add(0, ref honeydew);
            muster.Add(1, ref honeydew);
            var released = new List<int>();

            Assert.AreEqual(3, muster.Charge(released));

            CollectionAssert.AreEqual(new[] { 2, 0, 1 }, released);
            Assert.IsEmpty(muster.Queue);
            Assert.AreEqual(6, muster.AntsSent);
            Assert.AreEqual(44, muster.BroodLeft, "sent ants do not come back");
            Assert.AreEqual(50, muster.BroodTotal);
        }

        [Test]
        public void BroodSpent_WhenNoCardFitsWhatIsLeft()
        {
            SiegeMuster muster = Muster(brood: 1);
            int honeydew = 500;
            Assert.IsFalse(muster.BroodSpent);

            muster.Add(0, ref honeydew);

            Assert.IsTrue(muster.BroodSpent);
        }

        // ---- Win and lose ----

        [Test]
        public void DecideSiege_HillDown_Wins_EvenAsTheClockRunsOut()
        {
            Assert.AreEqual(RunOutcome.Won, RunOutcomeRule.DecideSiege(true, 0f, 0, 0, 0));
            Assert.AreEqual(RunOutcome.Won, RunOutcomeRule.DecideSiege(true, 90f, 20, 3, 2));
        }

        [Test]
        public void DecideSiege_TimeOut_Loses()
        {
            Assert.AreEqual(RunOutcome.Lost, RunOutcomeRule.DecideSiege(false, 0f, 20, 5, 3));
            Assert.AreEqual(RunOutcome.Lost, RunOutcomeRule.DecideSiege(false, -0.1f, 20, 5, 3));
        }

        [Test]
        public void DecideSiege_BroodGone_LosesOnlyWhenNothingIsLeftOnTheRoadOrInTheMuster()
        {
            Assert.AreEqual(RunOutcome.Lost, RunOutcomeRule.DecideSiege(false, 60f, 0, 0, 0));
            Assert.AreEqual(RunOutcome.Playing, RunOutcomeRule.DecideSiege(false, 60f, 0, 1, 0), "an ant still walks");
            Assert.AreEqual(RunOutcome.Playing, RunOutcomeRule.DecideSiege(false, 60f, 0, 0, 1), "a card still waits");
            Assert.AreEqual(RunOutcome.Playing, RunOutcomeRule.DecideSiege(false, 60f, 1, 0, 0), "brood is left");
        }

        // ---- Amber ----

        [TestCase(240, 240, 0)]
        [TestCase(181, 240, 0)]
        [TestCase(180, 240, 1)]
        [TestCase(120, 240, 2)]
        [TestCase(1, 240, 3)]
        [TestCase(0, 240, 4)]
        [TestCase(-5, 240, 4)]
        [TestCase(10, 0, 0)]
        public void QuartersBroken(double health, double max, int quarters)
        {
            Assert.AreEqual(quarters, SiegeAmber.QuartersBroken(health, max));
        }

        [Test]
        public void Amber_CountsQuartersAsWaves_SoALostSiegeStillPays()
        {
            AmberBreakdown lost = SiegeAmber.For(120, 240, won: false, firstWin: false);
            AmberBreakdown expectedLost = AmberPayout.For(2, false, false, false);
            Assert.AreEqual(expectedLost.Total, lost.Total);
            Assert.Greater(lost.Total, 0);

            AmberBreakdown won = SiegeAmber.For(0, 240, won: true, firstWin: true);
            Assert.AreEqual(AmberPayout.For(4, true, true, false).Total, won.Total);
            Assert.Greater(won.Total, lost.Total);

            AmberBreakdown again = SiegeAmber.For(0, 240, won: true, firstWin: false);
            Assert.Less(again.Total, won.Total, "the first-win bonus is paid once");
        }

        // ---- Numbers (DESIGN 9.4) ----

        [Test]
        public void Tuning_HillAndDefenceGrowWithDistance()
        {
            var tuning = new SiegeTuning();

            Assert.AreEqual(tuning.HillHealthBase + tuning.HillHealthPerStep, tuning.HillHealth(1, false));
            Assert.Greater(tuning.HillHealth(6, false), tuning.HillHealth(1, false));
            Assert.AreEqual(Mathf.RoundToInt(tuning.HillHealth(6, false) * tuning.MoonHillFactor), tuning.HillHealth(6, true));
            Assert.GreaterOrEqual(tuning.Defenders(8), tuning.Defenders(1), "a far hill has no fewer defenders");
            Assert.GreaterOrEqual(tuning.StartLevels(8), tuning.StartLevels(1));
            Assert.AreEqual(tuning.DefendersBase, new SiegeTuning { StepsPerExtraDefender = 0 }.Defenders(8), "0 steps: never one more");
            Assert.AreEqual(tuning.Brood + 20, tuning.BroodFor(20), "two Brood tiles");
        }

        /// <summary>
        /// The battle scene keeps its own copy of the numbers. Build Siege writes the code's into it; this
        /// fails when a tuning change reached the code but not the scene (the balance runs read the scene's).
        /// </summary>
        [Test]
        public void FieldScene_KeepsTheCodesSiegeNumbers()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Levels/L10_Field/L10_Field_Gameplay.unity", OpenSceneMode.Additive);
            try
            {
                SiegeDirector director = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    director = director != null ? director : root.GetComponentInChildren<SiegeDirector>(true);
                }

                Assert.IsNotNull(director, "the field scene has a siege director");
                Assert.AreEqual(JsonUtility.ToJson(new SiegeTuning(), true), JsonUtility.ToJson(director.Tuning, true));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase(180f, "3:00")]
        [TestCase(160.2f, "2:41")]
        [TestCase(59f, "0:59")]
        [TestCase(0f, "0:00")]
        [TestCase(-3f, "0:00")]
        public void Clock(float seconds, string text)
        {
            Assert.AreEqual(text, SiegeTuning.Clock(seconds));
        }
    }
}
