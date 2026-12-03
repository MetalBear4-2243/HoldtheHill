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
                Step("upgrade", TutorialTrigger.WaveCleared, TutorialDone.TowerUpgraded, wave: 1),
            };
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var c = new TutorialCounters { Upgrades = 1 };

            sequence.Tick(c, 0f);
            Assert.IsNull(sequence.Current, "waits for wave 1 to clear");

            c.WavesCleared = 1;
            sequence.Tick(c, 1f);
            Assert.AreEqual("upgrade", sequence.Current.Id);

            sequence.Tick(c, 2f);
            Assert.AreEqual("upgrade", sequence.Current.Id, "the upgrade made before the step does not count");

            c.Upgrades = 2;
            sequence.Tick(c, 3f);
            Assert.IsTrue(sequence.Finished);
        }

        [Test]
        public void Timer_EndsATimerStep_AndGivesUpOnAnActionStep()
        {
            var steps = new List<TutorialStep>
            {
                Step("note", TutorialTrigger.Immediately, TutorialDone.Timer, seconds: 3f),
                Step("sell", TutorialTrigger.Immediately, TutorialDone.TowerSold, seconds: 8f),
            };
            var sequence = new TutorialSequence(steps, gatesOn: true);
            var c = new TutorialCounters();

            sequence.Tick(c, 10f);
            sequence.Tick(c, 12.9f);
            Assert.AreEqual("note", sequence.Current.Id);

            sequence.Tick(c, 13f);
            Assert.AreEqual("sell", sequence.Current.Id);

            sequence.Tick(c, 20.9f);
            Assert.AreEqual("sell", sequence.Current.Id);
            sequence.Tick(c, 21f);
            Assert.IsTrue(sequence.Finished, "gave up after 8 s without a sale");
        }

        [Test]
        public void QueenHurt_FallsBackToTheWaveClear()
        {
            TutorialStep step = Step("queen", TutorialTrigger.QueenHurt, TutorialDone.Timer, wave: 1);
            Assert.IsFalse(TutorialSequence.HasTriggered(step, new TutorialCounters()));
            Assert.IsTrue(TutorialSequence.HasTriggered(step, new TutorialCounters { QueenHurt = true }));
            Assert.IsTrue(TutorialSequence.HasTriggered(step, new TutorialCounters { WavesCleared = 1 }));

            step.Wave = 0;
            Assert.IsFalse(TutorialSequence.HasTriggered(step, new TutorialCounters { WavesCleared = 3 }), "no fallback at wave 0");
        }

        [TestCase(TutorialTrigger.WaveStarted, 2)]
        [TestCase(TutorialTrigger.FirstKill, 1)]
        [TestCase(TutorialTrigger.HoneydewAtLeast, 100)]
        [TestCase(TutorialTrigger.PlacementStarted, 1)]
        [TestCase(TutorialTrigger.TowersBuilt, 2)]
        public void Triggers_HoldOnceTheirCountIsReached(TutorialTrigger trigger, int value)
        {
            TutorialStep step = Step("t", trigger, TutorialDone.Timer, wave: 2, amount: trigger == TutorialTrigger.TowersBuilt ? 2 : 100);
            Assert.IsFalse(TutorialSequence.HasTriggered(step, new TutorialCounters()));

            var c = new TutorialCounters
            {
                WavesStarted = value, Kills = value, Honeydew = value, PlacementsStarted = value, TowersBuilt = value,
            };
            Assert.IsTrue(TutorialSequence.HasTriggered(step, c));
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
