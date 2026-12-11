using System.Collections.Generic;
using HoldTheHill.Features.Tutorial;
using NUnit.Framework;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// <see cref="Lessons"/>, the "teach it once" door other packages call: a line is said once, a
    /// name card opens once (and waits its turn), a coach mark shows once, and all of it is remembered.
    /// </summary>
    public class LessonsTests
    {
        private sealed class MemoryStore : ILessonStore
        {
            public readonly HashSet<string> Lessons = new HashSet<string>();
            public readonly HashSet<string> Cards = new HashSet<string>();

            public bool HasLesson(string key) => Lessons.Contains(key);

            public bool HasCard(string key) => Cards.Contains(key);

            public void AddLesson(string key) => Lessons.Add(key);

            public void AddCard(string key) => Cards.Add(key);
        }

        private MemoryStore _store;
        private List<string> _lines;
        private int _cardChanges;

        [SetUp]
        public void SetUp()
        {
            _store = new MemoryStore();
            _lines = new List<string>();
            _cardChanges = 0;
            Lessons.BeginRun();
            Lessons.Store = _store;
            Lessons.LineRequested += HandleLine;
        }

        [TearDown]
        public void TearDown()
        {
            Lessons.LineRequested -= HandleLine;
            Lessons.CardChanged -= HandleCard;
            Lessons.BeginRun();
            Lessons.Store = null;
        }

        private void HandleLine(string line) => _lines.Add(line);

        private void HandleCard() => _cardChanges++;

        [Test]
        public void ALine_IsSaidOnce_AndRemembered()
        {
            Assert.IsFalse(Lessons.IsSeen("cluster"));

            Assert.IsTrue(Lessons.ShowOnce("cluster"));
            Assert.IsFalse(Lessons.ShowOnce("cluster"));

            CollectionAssert.AreEqual(new[] { LessonStrings.LineFor("cluster") }, _lines);
            Assert.IsTrue(Lessons.IsSeen("cluster"));
        }

        [Test]
        public void ALineWithASlot_IsFilledIn()
        {
            Lessons.ShowOnce("wave-pay", null, 60);
            StringAssert.Contains("60", _lines[0]);
        }

        [Test]
        public void AnUnknownKey_DoesNothing()
        {
            Assert.IsFalse(Lessons.ShowOnce("no-such-lesson"));
            Assert.IsFalse(Lessons.ShowOnce(null));
            Assert.IsFalse(Lessons.ShowOnceFor("Enemy_Nobody"));
            Assert.AreEqual(0, _lines.Count);
            Assert.IsFalse(Lessons.CardOpen);
        }

        [Test]
        public void ACard_OpensOnce_AndItsLineFollowsWhenItCloses()
        {
            Lessons.CardChanged += HandleCard;

            Assert.IsTrue(Lessons.ShowOnceFor("Enemy_Tick(Clone)"));
            Assert.IsTrue(Lessons.CardOpen);
            Assert.AreEqual("Tick", Lessons.CurrentCard.Text.Title);
            Assert.AreEqual(0, _lines.Count, "the line waits for the card");

            Lessons.CloseCard();
            Assert.IsFalse(Lessons.CardOpen);
            CollectionAssert.AreEqual(new[] { LessonStrings.LineFor("enemy-tick") }, _lines);
            Assert.AreEqual(2, _cardChanges);

            Assert.IsFalse(Lessons.ShowOnceFor("Enemy_Tick"), "never a second time");
            Assert.IsFalse(Lessons.CardOpen);
            Assert.IsTrue(Lessons.IsSeen("enemy-tick"));
        }

        [Test]
        public void TwoCards_WaitTheirTurn()
        {
            Lessons.CardChanged += HandleCard;

            Lessons.ShowOnce("enemy-wasp");
            Lessons.ShowOnce("haz-gust");
            Assert.AreEqual("Wasp", Lessons.CurrentCard.Text.Title);

            Lessons.CloseCard();
            Assert.IsTrue(Lessons.CardOpen, "the second card opens when the first closes");
            Assert.AreEqual("Wind Gust", Lessons.CurrentCard.Text.Title);

            Lessons.CloseCard();
            Assert.IsFalse(Lessons.CardOpen);
            Assert.AreEqual(2, _lines.Count);
        }

        [Test]
        public void DropCards_ClosesTheOpenCard_AndForgetsTheWaitingOnes()
        {
            Lessons.CardChanged += HandleCard;
            Lessons.RaiseFlag("siege");

            Lessons.ShowOnce("enemy-wasp");
            Lessons.ShowOnce("haz-gust");
            Assert.IsTrue(Lessons.CardOpen);
            int changes = _cardChanges;

            Lessons.DropCards();

            Assert.IsFalse(Lessons.CardOpen, "Pause > Home must not leave a card over the nest.");
            Assert.AreEqual(changes + 1, _cardChanges, "The card panel hears it closed.");
            Lessons.CloseCard();
            Assert.IsFalse(Lessons.CardOpen, "The waiting card was dropped too.");
            Assert.AreEqual(0, _lines.Count, "A dropped card says no line.");
            Assert.IsTrue(Lessons.RunFlags.Contains("siege"), "Only the cards go; the run's flags stay until the next run.");

            Lessons.DropCards();
            Assert.AreEqual(changes + 1, _cardChanges, "Nothing open: nothing to tell.");
        }

        [Test]
        public void WithNothingToDrawACard_NothingIsHeld_ButTheLineIsStillSaid()
        {
            // A level scene opened alone has no HUD: a card nobody can close must never hold the run.
            Assert.IsTrue(Lessons.ShowOnce("pu-jelly"));
            Assert.IsFalse(Lessons.CardOpen);
            CollectionAssert.AreEqual(new[] { LessonStrings.LineFor("pu-jelly") }, _lines);
        }

        [Test]
        public void ThePlainBeetle_IsNotedWithoutAPopUp()
        {
            Lessons.CardChanged += HandleCard;
            Assert.IsFalse(Lessons.ShowOnceFor("Enemy_Basic"));
            Assert.IsFalse(Lessons.CardOpen);
            Assert.AreEqual(0, _lines.Count);
            Assert.IsTrue(_store.HasCard("enemy-basic"));
        }

        [Test]
        public void ACoachMark_ShowsOnce_WithItsPoint()
        {
            var shown = new List<Lessons.CoachRequest>();
            void Handle(Lessons.CoachRequest request) => shown.Add(request);
            Lessons.CoachRequested += Handle;
            try
            {
                Assert.IsTrue(Lessons.Coach("map", new UnityEngine.Vector2(100f, 200f)));
                Assert.IsFalse(Lessons.Coach("map"));
                Assert.IsTrue(Lessons.ShowOnce("amber"), "ShowOnce on a coach key shows the coach mark");
            }
            finally
            {
                Lessons.CoachRequested -= Handle;
            }

            Assert.AreEqual(2, shown.Count);
            Assert.AreEqual(LessonStrings.LineFor("map"), shown[0].Text.Line);
            Assert.AreEqual(new UnityEngine.Vector2(100f, 200f), shown[0].ScreenPoint.Value);
            Assert.IsNull(shown[1].ScreenPoint);
        }

        [Test]
        public void RunFlags_AreRaisedOnce_AndClearedByANewRun()
        {
            var raised = new List<string>();
            void Handle(string flag) => raised.Add(flag);
            Lessons.FlagRaised += Handle;
            try
            {
                Lessons.RaiseFlag("siege");
                Lessons.RaiseFlag("siege");
                Lessons.RaiseFlag(null);
            }
            finally
            {
                Lessons.FlagRaised -= Handle;
            }

            CollectionAssert.AreEqual(new[] { "siege" }, raised);
            Assert.IsTrue(Lessons.RunFlags.Contains("siege"));

            Lessons.BeginRun();
            Assert.AreEqual(0, Lessons.RunFlags.Count);
        }

        [Test]
        public void ANewRun_DropsACardLeftOpen()
        {
            Lessons.CardChanged += HandleCard;
            Lessons.ShowOnce("enemy-wasp");
            Assert.IsTrue(Lessons.CardOpen);

            Lessons.BeginRun();
            Assert.IsFalse(Lessons.CardOpen);
        }

        [Test]
        public void MarkSeen_MakesALessonSeen_WithoutSayingIt()
        {
            Lessons.MarkSeen("burrow");
            Assert.IsTrue(Lessons.IsSeen("burrow"));
            Assert.IsFalse(Lessons.ShowOnce("burrow"));
            Assert.AreEqual(0, _lines.Count);
        }
    }
}
