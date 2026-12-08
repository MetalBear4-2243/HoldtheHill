using System.Collections.Generic;
using NUnit.Framework;

namespace Nilly.GameUiKit.Tests
{
    public class ToastQueueTests
    {
        // Hold 2.5 s from the moment a toast starts, fade in over 0.2 s, fade out over 0.1 s.
        private static ToastQueue Make() => new ToastQueue(2.5f, 0.2f, 0.1f);

        private static void Run(ToastQueue queue, float seconds, float step = 0.05f)
        {
            int steps = (int)System.Math.Round(seconds / step);
            for (int i = 0; i < steps; i++) queue.Tick(step);
        }

        [Test]
        public void New_IsIdle()
        {
            var queue = Make();

            Assert.AreEqual(ToastPhase.Idle, queue.Phase);
            Assert.IsNull(queue.Current);
            Assert.AreEqual(0, queue.Waiting);
            Assert.AreEqual(0, queue.Serial);
            Assert.AreEqual(0f, queue.Shown);
        }

        [Test]
        public void Add_WhenIdle_StartsAtOnce()
        {
            var queue = Make();

            queue.Add("No game in this demo yet.");

            Assert.AreEqual("No game in this demo yet.", queue.Current);
            Assert.AreEqual(ToastPhase.Entering, queue.Phase);
            Assert.AreEqual(1, queue.Serial);
            Assert.AreEqual(0, queue.Waiting);
        }

        [Test]
        public void Add_NothingOrEmpty_IsIgnored()
        {
            var queue = Make();

            queue.Add(null);
            queue.Add("");

            Assert.AreEqual(ToastPhase.Idle, queue.Phase);
            Assert.AreEqual(0, queue.Serial);
        }

        [Test]
        public void ItFadesIn_HoldsAtFull_FadesOut_AndGoesIdle()
        {
            var queue = Make();
            queue.Add("Saved");

            Run(queue, 0.1f);
            Assert.AreEqual(ToastPhase.Entering, queue.Phase);
            Assert.That(queue.Shown, Is.GreaterThan(0f).And.LessThan(1f));

            Run(queue, 0.15f);
            Assert.AreEqual(ToastPhase.Holding, queue.Phase);
            Assert.AreEqual(1f, queue.Shown);

            Run(queue, 2.2f); // 2.45 s in
            Assert.AreEqual(ToastPhase.Holding, queue.Phase);

            Run(queue, 0.1f); // 2.55 s in
            Assert.AreEqual(ToastPhase.Leaving, queue.Phase);
            Assert.That(queue.Shown, Is.LessThan(1f));

            Run(queue, 0.1f);
            Assert.AreEqual(ToastPhase.Idle, queue.Phase);
            Assert.IsNull(queue.Current);
            Assert.AreEqual(0f, queue.Shown);
        }

        [Test]
        public void ItStartsToLeave_AfterTheHoldTime_NotTheFrameCount()
        {
            var slow = Make();
            slow.Add("Saved");
            for (int i = 0; i < 5; i++) slow.Tick(0.5f); // five slow frames, 2.5 s

            Assert.AreEqual(ToastPhase.Leaving, slow.Phase, "2.5 s have passed");

            var fast = Make();
            fast.Add("Saved");
            for (int i = 0; i < 249; i++) fast.Tick(0.01f); // 2.49 s

            Assert.AreEqual(ToastPhase.Holding, fast.Phase);
            fast.Tick(0.02f);
            Assert.AreEqual(ToastPhase.Leaving, fast.Phase);
        }

        [Test]
        public void AHugeFrame_EndsTheToast_AndNeverOvershoots()
        {
            var queue = Make();
            queue.Add("Saved");

            queue.Tick(30f);

            Assert.AreEqual(ToastPhase.Idle, queue.Phase);
            Assert.AreEqual(0f, queue.Shown);
        }

        [Test]
        public void ASecondToast_WaitsForTheFirstToLeave_ThenStarts()
        {
            var queue = Make();
            queue.Add("First");
            queue.Add("Second");

            Assert.AreEqual("First", queue.Current);
            Assert.AreEqual(1, queue.Waiting);
            Run(queue, 2.55f);
            Assert.AreEqual("First", queue.Current, "still leaving");

            Run(queue, 0.1f);

            Assert.AreEqual("Second", queue.Current, "its turn came");
            Assert.AreEqual(0, queue.Waiting);
            Assert.AreEqual(2, queue.Serial);
            Assert.AreEqual(ToastPhase.Entering, queue.Phase);
            Assert.AreEqual(0f, queue.Shown, "it fades in from nothing");
        }

        [Test]
        public void ManyToasts_ShowInTheOrderTheyWereAsked()
        {
            var queue = Make();
            queue.Add("A");
            queue.Add("B");
            queue.Add("C");

            var seen = new List<string> { queue.Current };
            for (int i = 0; i < 400; i++)
            {
                queue.Tick(0.05f);
                if (queue.Current != null && queue.Current != seen[seen.Count - 1]) seen.Add(queue.Current);
            }

            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, seen);
            Assert.AreEqual(ToastPhase.Idle, queue.Phase);
        }

        [Test]
        public void ReducedMotion_ShowsAtOnce_AndEndsAtOnce_AfterTheSameHold()
        {
            var queue = Make();
            queue.Immediate = true;

            queue.Add("Saved");
            Assert.AreEqual(ToastPhase.Holding, queue.Phase, "no fade in");
            Assert.AreEqual(1f, queue.Shown);

            queue.Tick(2.4f);
            Assert.AreEqual(ToastPhase.Holding, queue.Phase);
            queue.Tick(0.1f);

            Assert.AreEqual(ToastPhase.Idle, queue.Phase, "no fade out");
            Assert.AreEqual(0f, queue.Shown);
        }

        [Test]
        public void ReducedMotion_NextToastStartsAtFull()
        {
            var queue = Make();
            queue.Immediate = true;
            queue.Add("First");
            queue.Add("Second");

            queue.Tick(2.5f);

            Assert.AreEqual("Second", queue.Current);
            Assert.AreEqual(1f, queue.Shown);
        }

        [Test]
        public void TheSameTextAsked_WhileItShows_RestartsTheHold_AndIsNotQueued()
        {
            var queue = Make();
            queue.Add("No game in this demo yet.");
            Run(queue, 2f);

            queue.Add("No game in this demo yet.");

            Assert.AreEqual(0, queue.Waiting);
            Assert.AreEqual(1, queue.Serial, "still the same toast");
            Run(queue, 2f);
            Assert.AreEqual(ToastPhase.Holding, queue.Phase, "4 s after it started, but only 2 s after the last ask");
            Run(queue, 0.6f);
            Assert.AreEqual(ToastPhase.Leaving, queue.Phase);
        }

        [Test]
        public void TheSameTextAsked_AsTheLastOneWaiting_IsDropped()
        {
            var queue = Make();
            queue.Add("A");
            queue.Add("B");
            queue.Add("B");
            queue.Add("B");

            Assert.AreEqual(1, queue.Waiting);

            queue.Add("A"); // not the last waiting: a real second ask
            Assert.AreEqual(2, queue.Waiting);
        }

        [Test]
        public void TheSameTextAsked_WhileItLeaves_ShowsAgainAfterwards()
        {
            var queue = Make();
            queue.Add("A");
            Run(queue, 2.55f);
            Assert.AreEqual(ToastPhase.Leaving, queue.Phase);

            queue.Add("A");

            Assert.AreEqual(1, queue.Waiting);
            Run(queue, 0.1f);
            Assert.AreEqual("A", queue.Current);
            Assert.AreEqual(2, queue.Serial);
        }

        [Test]
        public void Clear_DropsTheToastAndEverythingWaiting()
        {
            var queue = Make();
            queue.Add("A");
            queue.Add("B");

            queue.Clear();

            Assert.AreEqual(ToastPhase.Idle, queue.Phase);
            Assert.IsNull(queue.Current);
            Assert.AreEqual(0, queue.Waiting);
            Assert.AreEqual(0f, queue.Shown);
            queue.Tick(5f);
            Assert.IsNull(queue.Current);
        }

        [Test]
        public void Tick_WhenIdle_DoesNothing()
        {
            var queue = Make();

            queue.Tick(1f);

            Assert.AreEqual(ToastPhase.Idle, queue.Phase);
            Assert.AreEqual(0, queue.Serial);
        }
    }
}
