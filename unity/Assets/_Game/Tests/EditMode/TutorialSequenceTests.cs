using System.Collections.Generic;
using HoldTheHill.Features.Tutorial;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    public class TutorialSequenceTests
    {
        private static TutorialStep Step(string id, TutorialTrigger trigger, TutorialDone done,
            int wave = 0, int amount = 0, float seconds = 0f, bool gate = false)
        {
            return new TutorialStep
            {
                Id = id, Trigger = trigger, Done = done, Wave = wave, Amount = amount,
                Seconds = seconds, Gate = gate, Line = id,
            };
        }

        [Test]
        public void FirstStep_ShowsAtOnce_AndEndsWhenItsActionHappens()
        {
            var steps = new List<TutorialStep>
            {
                Step("pick", TutorialTrigger.Immediately, TutorialDone.PlacementStarted, gate: true),
                Step("build", TutorialTrigger.Immediately, TutorialDone.TowerBuilt, gate: true),
            };
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var c = new TutorialCounters();

            Assert.IsTrue(sequence.Tick(c, 0f));
            Assert.AreEqual("pick", sequence.Current.Id);
            Assert.IsTrue(sequence.Holding);

            Assert.IsFalse(sequence.Tick(c, 5f), "nothing done yet, no timer");

            c.PlacementsStarted = 1;
            Assert.IsTrue(sequence.Tick(c, 6f));
            Assert.AreEqual("build", sequence.Current.Id, "an Immediately step follows in the same tick");

            c.TowersBuilt = 1;
            sequence.Tick(c, 7f);
            Assert.IsNull(sequence.Current);
            Assert.IsTrue(sequence.Finished);
            Assert.IsFalse(sequence.Holding);
        }

        [Test]
        public void DoneCounts_OnlyActionsAfterTheStepShowed()
        {
            var steps = new List<TutorialStep>
            {
                Step("build", TutorialTrigger.WaveCleared, TutorialDone.TowerBuilt, wave: 1),
            };
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var c = new TutorialCounters { TowersBuilt = 1 };

            sequence.Tick(c, 0f);
            Assert.IsNull(sequence.Current, "waits for wave 1 to clear");

            c.WavesCleared = 1;
            sequence.Tick(c, 1f);
            Assert.AreEqual("build", sequence.Current.Id);

            sequence.Tick(c, 2f);
            Assert.AreEqual("build", sequence.Current.Id, "the tower built before the step does not count");

            c.TowersBuilt = 2;
            sequence.Tick(c, 3f);
            Assert.IsTrue(sequence.Finished);
        }

        [Test]
        public void UpgradeLesson_StaysUpToRead_WhenTheyAlreadyUpgraded()
        {
            var steps = new List<TutorialStep>
            {
                Step("upgrade", TutorialTrigger.WaveCleared, TutorialDone.TowerUpgraded, wave: 1, gate: true),
            };
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var c = new TutorialCounters { Upgrades = 1, WavesCleared = 1 };

            sequence.Tick(c, 0f);
            Assert.AreEqual("upgrade", sequence.Current.Id);
            sequence.Tick(c, 0.1f);
            Assert.AreEqual("upgrade", sequence.Current.Id, "the tip stays up to be read");
            Assert.IsTrue(sequence.Reading);
            Assert.IsFalse(sequence.Holding, "a lesson counting down never freezes the game");
            Assert.AreEqual(1f, sequence.ReadLeft, 0.001f);

            sequence.Tick(c, 0.1f + TutorialSequence.ReadSeconds / 2f);
            Assert.AreEqual(0.5f, sequence.ReadLeft, 0.001f);

            sequence.Tick(c, 0.1f + TutorialSequence.ReadSeconds);
            Assert.IsTrue(sequence.Finished);
            Assert.AreEqual(0f, sequence.ReadLeft);
        }

        [Test]
        public void NextWaveLesson_LetsGo_WhenTheWaveWentOutBeforeItShowed()
        {
            // B1: wave 1 sent early (Space on the objective card, or the button during the 12 s
            // "second-ant" step). Waiting for wave 2 would freeze the run: wave 1's enemies stand
            // still under the held clock and the next wave waits for them to be cleared.
            var steps = new List<TutorialStep>
            {
                Step("second-ant", TutorialTrigger.Immediately, TutorialDone.Timer, seconds: 12f),
                Step("next-wave", TutorialTrigger.Immediately, TutorialDone.WaveSent, gate: true),
            };
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var c = new TutorialCounters();

            sequence.Tick(c, 0f);
            c.WavesStarted = 1;
            sequence.Tick(c, 12f);
            Assert.AreEqual("next-wave", sequence.Current.Id);
            sequence.Tick(c, 12.1f);
            Assert.IsTrue(sequence.Reading, "the tip stays up to be read");
            Assert.IsFalse(sequence.Holding, "and must not hold the clock");

            sequence.Tick(c, 12.1f + TutorialSequence.ReadSeconds);
            Assert.IsTrue(sequence.Finished);
        }

        [Test]
        public void TimedTip_DoesNotRunOutUnderThePauseMenu_NorIsRememberedUnseen()
        {
            var steps = new List<TutorialStep>
            {
                Step("second-ant", TutorialTrigger.Immediately, TutorialDone.TowerBuilt, seconds: 12f),
            };
            steps[0].LessonId = "second-ant";
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var ended = new List<string>();
            sequence.StepEnded += step => ended.Add(step.LessonId);
            var c = new TutorialCounters();
            float lessonTime = 0f;

            sequence.Tick(c, lessonTime);
            lessonTime = TutorialRunner.AdvanceLessonTime(lessonTime, 3f, paused: false);
            sequence.Tick(c, lessonTime);

            // Two minutes under the pause menu, a frame at a time.
            for (int i = 0; i < 1200; i++)
            {
                lessonTime = TutorialRunner.AdvanceLessonTime(lessonTime, 0.1f, paused: true);
                sequence.Tick(c, lessonTime);
            }

            Assert.AreEqual(3f, lessonTime, 0.0001f, "The lesson clock stood still while paused.");
            Assert.AreEqual("second-ant", sequence.Current?.Id, "The tip is still up after the pause.");
            Assert.IsEmpty(ended, "It was remembered as seen while hidden.");

            lessonTime = TutorialRunner.AdvanceLessonTime(lessonTime, 9f, paused: false);
            sequence.Tick(c, lessonTime);
            Assert.IsNull(sequence.Current, "12 s of play and it gives up.");
            Assert.AreEqual(new[] { "second-ant" }, ended);
        }

        [Test]
        public void DropsOnMap_CountsPickups_NotTheirTagsNorEffects()
        {
            var root = new UnityEngine.GameObject("Level Power-Ups");
            try
            {
                var powerUps = root.AddComponent<HoldTheHill.Features.PowerUps.LevelPowerUps>();
                var buffer = new List<HoldTheHill.Features.PowerUps.PowerUpPickup>();
                Assert.AreEqual(0, TutorialRunner.DropsOnMap(powerUps, buffer));

                // One drop: the pickup and its name tag (a sibling), and a power-up effect playing.
                var drop = new UnityEngine.GameObject("PowerUp_Pickup");
                drop.transform.SetParent(root.transform);
                drop.AddComponent<HoldTheHill.Features.PowerUps.PowerUpPickup>();
                new UnityEngine.GameObject("PowerUp_Tag").transform.SetParent(root.transform);
                new UnityEngine.GameObject("Frenzy FX").transform.SetParent(root.transform);

                Assert.AreEqual(1, TutorialRunner.DropsOnMap(powerUps, buffer), "One drop is one, however many children it brings.");
                Assert.AreEqual(0, buffer.Count, "The buffer is left empty.");
                Assert.AreEqual(0, TutorialRunner.DropsOnMap(null, buffer));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void UnburrowLesson_IsPassedOver_WhenTheCloudAlreadyRaisedEveryTower()
        {
            var steps = new List<TutorialStep>
            {
                Step("unburrow", TutorialTrigger.WaveCleared, TutorialDone.Unburrowed, wave: 1, seconds: 8f),
                Step("next", TutorialTrigger.WaveCleared, TutorialDone.Timer, wave: 1, seconds: 3f),
            };
            steps[0].LessonId = "unburrow";
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var ended = new List<string>();
            sequence.StepEnded += step => ended.Add(step.Id);
            var c = new TutorialCounters { WavesCleared = 1, TowersBurrowed = 0 };

            sequence.Tick(c, 0f);

            Assert.AreEqual("next", sequence.Current?.Id, "\"Press B to come back up\" with nothing burrowed is skipped.");
            Assert.IsEmpty(ended, "and never remembered as seen.");
        }

        [Test]
        public void UnburrowLesson_Closes_WhenNothingIsBurrowedAnyMore_EvenWhileBeingRead()
        {
            var steps = new List<TutorialStep>
            {
                Step("unburrow", TutorialTrigger.Immediately, TutorialDone.Unburrowed, seconds: 8f),
            };
            steps[0].LessonId = "unburrow";
            // Seen before: it would stay up 4 s to be read.
            var sequence = new TutorialSequence(steps, gatesOn: true, id => id == "unburrow");
            var c = new TutorialCounters { TowersBurrowed = 2 };

            sequence.Tick(c, 0f);
            Assert.AreEqual("unburrow", sequence.Current?.Id);
            Assert.IsTrue(sequence.Reading);

            c.TowersBurrowed = 0;
            sequence.Tick(c, 0.5f);
            Assert.IsNull(sequence.Current, "Closed at once, not left up for the rest of its 4 s.");
            Assert.IsTrue(sequence.Finished);
        }

        [Test]
        public void NextWaveLesson_HoldsUntilTheFirstWaveIsSent()
        {
            var steps = new List<TutorialStep>
            {
                Step("next-wave", TutorialTrigger.Immediately, TutorialDone.WaveSent, gate: true),
            };
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var c = new TutorialCounters();

            sequence.Tick(c, 0f);
            sequence.Tick(c, 30f);
            Assert.IsTrue(sequence.Holding);
            Assert.IsFalse(sequence.Reading);

            c.WavesStarted = 1;
            sequence.Tick(c, 31f);
            Assert.IsTrue(sequence.Finished);
        }

        [Test]
        public void HeldUpgradeLesson_CountsDown_WhenNoUpgradeIsPossible()
        {
            var steps = new List<TutorialStep>
            {
                Step("upgrade", TutorialTrigger.Immediately, TutorialDone.TowerUpgraded, gate: true),
            };
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var c = new TutorialCounters();

            sequence.Tick(c, 0f);
            sequence.Tick(c, 30f);
            Assert.IsTrue(sequence.Holding, "still waiting while an upgrade is possible");
            Assert.IsFalse(sequence.Reading);

            c.UpgradeBlocked = true;
            sequence.Tick(c, 31f);
            Assert.IsTrue(sequence.Reading, "top level or too little Honeydew must not freeze the game");
            Assert.IsFalse(sequence.Holding);

            sequence.Tick(c, 31f + TutorialSequence.ReadSeconds);
            Assert.IsTrue(sequence.Finished);
        }

        [Test]
        public void DoingTheAction_StillEndsTheLessonAtOnce()
        {
            var steps = new List<TutorialStep>
            {
                Step("upgrade", TutorialTrigger.Immediately, TutorialDone.TowerUpgraded, gate: true),
            };
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var c = new TutorialCounters();

            sequence.Tick(c, 0f);
            c.Upgrades = 1;
            sequence.Tick(c, 1f);
            Assert.IsTrue(sequence.Finished);
        }

        [TestCase(TutorialDone.TowerSold)]
        [TestCase(TutorialDone.SpeedToggled)]
        public void SellAndSpeedLessons_CountDown_WhenAlreadyDone(TutorialDone done)
        {
            var steps = new List<TutorialStep> { Step("t", TutorialTrigger.Immediately, done, seconds: 8f) };
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var c = new TutorialCounters { Sells = 1, SpeedToggles = 1 };

            sequence.Tick(c, 0f);
            sequence.Tick(c, 0.1f);
            Assert.IsTrue(sequence.Reading);
            Assert.IsFalse(sequence.Finished);

            sequence.Tick(c, 0.1f + TutorialSequence.ReadSeconds);
            Assert.IsTrue(sequence.Finished);
        }

        [Test]
        public void AfterAWin_LinesStillShow_ButNothingHolds()
        {
            var steps = new List<TutorialStep> { Step("pick", TutorialTrigger.Immediately, TutorialDone.PlacementStarted, gate: true) };
            var sequence = new TutorialSequence(steps, gatesOn: false);

            sequence.Tick(new TutorialCounters(), 0f);
            Assert.AreEqual("pick", sequence.Current.Id);
            Assert.IsFalse(sequence.Holding);
        }

        [Test]
        public void MissingEntries_AreSkipped()
        {
            var steps = new List<TutorialStep> { null, Step("only", TutorialTrigger.Immediately, TutorialDone.Timer, seconds: 1f), null };
            var sequence = new TutorialSequence(steps, gatesOn: true);

            sequence.Tick(new TutorialCounters(), 0f);
            Assert.AreEqual("only", sequence.Current.Id);
            sequence.Tick(new TutorialCounters(), 1f);
            Assert.IsTrue(sequence.Finished);
            Assert.IsNull(sequence.Current);
        }
    }
}
