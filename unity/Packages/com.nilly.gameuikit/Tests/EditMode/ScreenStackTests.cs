using System.Collections.Generic;
using NUnit.Framework;

namespace Nilly.GameUiKit.Tests
{
    public class ScreenStackTests
    {
        private ScreenStack _stack;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _stack = new ScreenStack();
            _log = new List<string>();
            _stack.Opened += k => _log.Add("opened " + k);
            _stack.Closing += k => _log.Add("closing " + k);
            _stack.TurnedRound += k => _log.Add("turned " + k);
            _stack.Closed += k => _log.Add("closed " + k);
            _stack.TopChanged += k => _log.Add("top " + (k ?? "none"));
            _stack.HiddenChanged += (k, h) => _log.Add((h ? "hidden " : "shown ") + k);
        }

        // ---- order and top ----

        [Test]
        public void New_IsEmpty_NoTop()
        {
            Assert.AreEqual(0, _stack.Count);
            Assert.IsNull(_stack.Top);
        }

        [Test]
        public void Open_Screens_KeepOrder_LastOpenedIsTop()
        {
            Assert.AreEqual(OpenResult.Opened, _stack.Open("title", ScreenKind.Screen));
            _stack.Open("settings", ScreenKind.Screen);

            Assert.AreEqual(2, _stack.Count);
            Assert.AreEqual("title", _stack.KeyAt(0));
            Assert.AreEqual("settings", _stack.KeyAt(1));
            Assert.AreEqual("settings", _stack.Top);
        }

        [Test]
        public void Open_AlreadyOpen_ChangesNothing_RaisesNothing()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            _log.Clear();

            Assert.AreEqual(OpenResult.AlreadyOpen, _stack.Open("title", ScreenKind.Screen));

            Assert.AreEqual("settings", _stack.Top);
            Assert.AreEqual(2, _stack.Count);
            Assert.IsEmpty(_log);
        }

        [Test]
        public void Open_RaisesOpened_ThenTopChanged()
        {
            _stack.Open("title", ScreenKind.Screen);

            CollectionAssert.AreEqual(new[] { "opened title", "top title" }, _log);
        }

        // ---- one Back, one close ----

        [Test]
        public void Back_ClosesTheTopOnly()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);

            BackResult result = _stack.Back(out object key);

            Assert.AreEqual(BackResult.Closed, result);
            Assert.AreEqual("settings", key);
            Assert.IsTrue(_stack.IsClosing("settings"));
            Assert.IsFalse(_stack.IsClosing("title"));
        }

        [Test]
        public void Back_TwiceBeforeTheCloseEnds_ClosesOneThing()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            _stack.Back(out _);

            // Settings is still closing: the press is ignored, so a double press cannot also ask the root to quit.
            BackResult second = _stack.Back(out object key);

            Assert.AreEqual(BackResult.Ignored, second);
            Assert.IsNull(key);
            Assert.IsFalse(_stack.IsClosing("title"));
        }

        [Test]
        public void Back_PopupOverScreen_ClosesPopupThenScreen()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            _stack.Open("confirm", ScreenKind.Popup);

            _stack.Back(out object first);
            _stack.Finish("confirm");
            _stack.Back(out object second);

            Assert.AreEqual("confirm", first);
            Assert.AreEqual("settings", second);
        }

        [Test]
        public void Back_OnTheRootScreen_ClosesNothing_ReportsAtRoot()
        {
            _stack.Open("title", ScreenKind.Screen);
            _log.Clear();

            BackResult result = _stack.Back(out object key);

            Assert.AreEqual(BackResult.AtRoot, result);
            Assert.AreEqual("title", key);
            Assert.IsFalse(_stack.IsClosing("title"));
            Assert.IsEmpty(_log);
        }

        [Test]
        public void Back_OnAnEmptyStack_IsIgnored()
        {
            Assert.AreEqual(BackResult.Ignored, _stack.Back(out object key));
            Assert.IsNull(key);
        }

        [Test]
        public void Back_PopupOnTheRootScreen_ClosesThePopup()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("quit", ScreenKind.Popup);

            Assert.AreEqual(BackResult.Closed, _stack.Back(out object key));
            Assert.AreEqual("quit", key);
        }

        [Test]
        public void Back_WhileTheOnlyPopupCloses_DoesNotCloseTheScreenUnderIt()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            _stack.Open("confirm", ScreenKind.Popup);
            _stack.Back(out _); // confirm starts closing

            BackResult second = _stack.Back(out object key);

            // One press, one close: the press that comes while the popup is still closing is ignored.
            Assert.AreEqual(BackResult.Ignored, second);
            Assert.IsNull(key);
            Assert.IsFalse(_stack.IsClosing("settings"));
        }

        // ---- closing ----

        [Test]
        public void Close_MarksClosingAtOnce_RaisesClosing_ButKeepsItInOrderUntilFinished()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            _log.Clear();

            Assert.IsTrue(_stack.Close("settings"));

            Assert.IsTrue(_stack.IsClosing("settings"));
            Assert.IsFalse(_stack.IsOpen("settings"));
            Assert.IsTrue(_stack.Contains("settings"));
            Assert.AreEqual(2, _stack.Count);
            Assert.AreEqual("title", _stack.Top);
            CollectionAssert.AreEqual(new[] { "closing settings", "shown title", "top title" }, _log);
        }

        [Test]
        public void Finish_RemovesIt_RaisesClosed()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            _stack.Close("settings");
            _log.Clear();

            Assert.IsTrue(_stack.Finish("settings"));

            Assert.IsFalse(_stack.Contains("settings"));
            Assert.AreEqual(1, _stack.Count);
            CollectionAssert.AreEqual(new[] { "closed settings" }, _log);
        }

        [Test]
        public void Finish_OfSomethingNotClosing_DoesNothing()
        {
            _stack.Open("title", ScreenKind.Screen);

            Assert.IsFalse(_stack.Finish("title"));
            Assert.IsFalse(_stack.Finish("unknown"));
            Assert.IsTrue(_stack.Contains("title"));
        }

        [Test]
        public void Close_AlreadyClosingOrUnknown_ReturnsFalse_RaisesNothing()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            _stack.Close("settings");
            _log.Clear();

            Assert.IsFalse(_stack.Close("settings"));
            Assert.IsFalse(_stack.Close("unknown"));
            Assert.IsEmpty(_log);
        }

        [Test]
        public void Close_ANonTopScreen_LeavesTopAlone()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);

            _stack.Close("title");

            Assert.AreEqual("settings", _stack.Top);
            Assert.IsTrue(_stack.IsClosing("title"));
        }

        [Test]
        public void Open_DuringAClose_TurnsItRound()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            _stack.Close("settings");
            _log.Clear();

            Assert.AreEqual(OpenResult.TurnedRound, _stack.Open("settings", ScreenKind.Screen));

            Assert.IsTrue(_stack.IsOpen("settings"));
            Assert.IsFalse(_stack.IsClosing("settings"));
            Assert.AreEqual("settings", _stack.Top);
            Assert.AreEqual(2, _stack.Count);
            CollectionAssert.AreEqual(new[] { "turned settings", "hidden title", "top settings" }, _log);
        }

        [Test]
        public void TurnedRound_ThenFinish_DoesNotRemoveIt()
        {
            _stack.Open("settings", ScreenKind.Screen);
            _stack.Open("other", ScreenKind.Screen);
            _stack.Close("other");
            _stack.Open("other", ScreenKind.Screen);

            Assert.IsFalse(_stack.Finish("other"));
            Assert.IsTrue(_stack.Contains("other"));
        }

        [Test]
        public void TurnedRound_KeepsItsPlaceInOrder()
        {
            _stack.Open("a", ScreenKind.Screen);
            _stack.Open("b", ScreenKind.Screen);
            _stack.Open("c", ScreenKind.Screen);
            _stack.Close("b");

            _stack.Open("b", ScreenKind.Screen);

            // b was closing under c; turned round it is open again, still under c. c stays the top.
            Assert.AreEqual("b", _stack.KeyAt(1));
            Assert.AreEqual("c", _stack.Top);
        }

        [Test]
        public void ClosingTheLastThing_TopBecomesNull()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Close("title");

            Assert.IsNull(_stack.Top);
            Assert.AreEqual(1, _stack.Count);
        }

        // ---- hidden ----

        [Test]
        public void Screen_HidesTheOneUnderIt()
        {
            _stack.Open("title", ScreenKind.Screen);
            _log.Clear();
            _stack.Open("settings", ScreenKind.Screen);

            Assert.IsTrue(_stack.IsHidden("title"));
            Assert.IsFalse(_stack.IsHidden("settings"));
            CollectionAssert.AreEqual(new[] { "opened settings", "hidden title", "top settings" }, _log);
        }

        [Test]
        public void Screen_HidesEverythingUnderIt_NotJustTheNext()
        {
            _stack.Open("a", ScreenKind.Screen);
            _stack.Open("b", ScreenKind.Screen);
            _stack.Open("c", ScreenKind.Screen);

            Assert.IsTrue(_stack.IsHidden("a"));
            Assert.IsTrue(_stack.IsHidden("b"));
            Assert.IsFalse(_stack.IsHidden("c"));
        }

        [Test]
        public void Popup_DoesNotHideTheScreenUnderIt()
        {
            _stack.Open("title", ScreenKind.Screen);
            _log.Clear();
            _stack.Open("quit", ScreenKind.Popup);

            Assert.IsFalse(_stack.IsHidden("title"));
            Assert.IsFalse(_stack.IsHidden("quit"));
            CollectionAssert.AreEqual(new[] { "opened quit", "top quit" }, _log);
        }

        [Test]
        public void Closing_AScreen_ShowsTheOneUnderItAtOnce()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);

            _stack.Close("settings");

            Assert.IsFalse(_stack.IsHidden("title"));
            Assert.IsFalse(_stack.IsHidden("settings"), "a closing screen is still playing its motion, so it is not hidden");
        }

        [Test]
        public void Screen_OpenedOverAClosingScreen_DoesNotHideIt()
        {
            _stack.Open("a", ScreenKind.Screen);
            _stack.Open("b", ScreenKind.Screen);
            _stack.Close("b");
            _stack.Open("c", ScreenKind.Screen);

            Assert.IsFalse(_stack.IsHidden("b"));
            Assert.IsTrue(_stack.IsHidden("a"));
        }

        [Test]
        public void Hidden_OfUnknownKey_IsFalse()
        {
            Assert.IsFalse(_stack.IsHidden("nope"));
        }

        [Test]
        public void HiddenChanged_RaisedOnlyWhenTheStateChanges()
        {
            _stack.Open("a", ScreenKind.Screen);
            _stack.Open("b", ScreenKind.Screen);
            _log.Clear();

            _stack.Open("c", ScreenKind.Screen); // a already hidden, b becomes hidden

            CollectionAssert.AreEqual(new[] { "opened c", "hidden b", "top c" }, _log);
        }

        // ---- popup queue ----

        [Test]
        public void Popup_WhileAnotherShows_Waits()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("first", ScreenKind.Popup);
            _log.Clear();

            Assert.AreEqual(OpenResult.Queued, _stack.Open("second", ScreenKind.Popup));

            Assert.IsFalse(_stack.Contains("second"));
            Assert.IsTrue(_stack.IsQueued("second"));
            Assert.AreEqual(1, _stack.QueuedCount);
            Assert.AreEqual("first", _stack.Top);
            Assert.IsEmpty(_log);
        }

        [Test]
        public void QueuedPopup_ShowsWhenTheFirstFinishesClosing_NotBefore()
        {
            _stack.Open("first", ScreenKind.Popup);
            _stack.Open("second", ScreenKind.Popup);
            _stack.Close("first");

            Assert.IsFalse(_stack.Contains("second"), "the slot is busy until the close motion ends");

            _log.Clear();
            _stack.Finish("first");

            Assert.IsTrue(_stack.IsOpen("second"));
            Assert.AreEqual("second", _stack.Top);
            Assert.AreEqual(0, _stack.QueuedCount);
            CollectionAssert.AreEqual(new[] { "closed first", "opened second", "top second" }, _log);
        }

        [Test]
        public void Queue_ShowsInTheOrderAsked()
        {
            _stack.Open("p1", ScreenKind.Popup);
            _stack.Open("p2", ScreenKind.Popup);
            _stack.Open("p3", ScreenKind.Popup);

            _stack.Close("p1");
            _stack.Finish("p1");
            Assert.AreEqual("p2", _stack.Top);
            _stack.Close("p2");
            _stack.Finish("p2");
            Assert.AreEqual("p3", _stack.Top);
        }

        [Test]
        public void Open_QueuedKeyAgain_DoesNotQueueItTwice()
        {
            _stack.Open("p1", ScreenKind.Popup);
            _stack.Open("p2", ScreenKind.Popup);

            Assert.AreEqual(OpenResult.AlreadyOpen, _stack.Open("p2", ScreenKind.Popup));
            Assert.AreEqual(1, _stack.QueuedCount);
        }

        [Test]
        public void Close_AQueuedPopup_DropsItFromTheQueue_WithoutEvents()
        {
            _stack.Open("p1", ScreenKind.Popup);
            _stack.Open("p2", ScreenKind.Popup);
            _log.Clear();

            Assert.IsTrue(_stack.Close("p2"));

            Assert.AreEqual(0, _stack.QueuedCount);
            Assert.IsEmpty(_log);
            _stack.Close("p1");
            _stack.Finish("p1");
            Assert.IsNull(_stack.Top);
        }

        [Test]
        public void Open_PopupDuringItsOwnClose_TurnsItRound_NotQueued()
        {
            _stack.Open("p1", ScreenKind.Popup);
            _stack.Close("p1");

            Assert.AreEqual(OpenResult.TurnedRound, _stack.Open("p1", ScreenKind.Popup));
            Assert.AreEqual(0, _stack.QueuedCount);
            Assert.IsTrue(_stack.IsOpen("p1"));
        }

        [Test]
        public void Popup_AfterTheFirstIsGone_ShowsAtOnce()
        {
            _stack.Open("p1", ScreenKind.Popup);
            _stack.Close("p1");
            _stack.Finish("p1");

            Assert.AreEqual(OpenResult.Opened, _stack.Open("p2", ScreenKind.Popup));
        }

        [Test]
        public void Screen_OpenedWhilePopupShows_GoesOnTop_NotQueued()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("pop", ScreenKind.Popup);

            Assert.AreEqual(OpenResult.Opened, _stack.Open("settings", ScreenKind.Screen));
            Assert.AreEqual("settings", _stack.Top);
        }

        // ---- the state is settled before any event (step 11) ----

        [Test]
        public void Opened_Handler_SeesTheScreenUnderItHiddenAlready_AndItselfOnTop()
        {
            _stack.Open("title", ScreenKind.Screen);
            bool? titleHidden = null;
            object top = null;
            _stack.Opened += k =>
            {
                titleHidden = _stack.IsHidden("title");
                top = _stack.Top;
            };

            _stack.Open("settings", ScreenKind.Screen);

            Assert.AreEqual(true, titleHidden);
            Assert.AreEqual("settings", top);
        }

        [Test]
        public void Closing_Handler_SeesTheScreenUnderItShownAlready_AndOnTop()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            bool? titleHidden = null;
            object top = null;
            _stack.Closing += k =>
            {
                titleHidden = _stack.IsHidden("title");
                top = _stack.Top;
            };

            _stack.Close("settings");

            Assert.AreEqual(false, titleHidden);
            Assert.AreEqual("title", top);
        }

        [Test]
        public void TurnedRound_Handler_SeesTheScreenUnderItHiddenAgain()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            _stack.Close("settings");
            bool? titleHidden = null;
            _stack.TurnedRound += k => titleHidden = _stack.IsHidden("title");

            _stack.Open("settings", ScreenKind.Screen);

            Assert.AreEqual(true, titleHidden);
        }

        [Test]
        public void Closed_Handler_OpeningAPopup_WaitsBehindTheOneAlreadyQueued()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("p1", ScreenKind.Popup);
            _stack.Open("p2", ScreenKind.Popup);
            _stack.Closed += k =>
            {
                if (Equals(k, "p1")) _stack.Open("p3", ScreenKind.Popup);
            };

            _stack.Close("p1");
            _stack.Finish("p1");

            Assert.AreEqual("p2", _stack.Top, "the popup that was waiting shows first");
            Assert.IsTrue(_stack.IsQueued("p3"), "the one asked for in the handler waits");
        }

        [Test]
        public void ACallFromAHandler_ChangesTheStateAtOnce_ButItsEventsComeAfterThoseAlreadyPending()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("settings", ScreenKind.Screen);
            bool removedAtOnce = false;
            _stack.Closing += k =>
            {
                _stack.Finish(k); // a close with no motion
                removedAtOnce = !_stack.Contains(k);
            };
            _log.Clear();

            _stack.Close("settings");

            Assert.IsTrue(removedAtOnce, "Finish changed the state before it returned");
            CollectionAssert.AreEqual(new[] { "closing settings", "shown title", "top title", "closed settings" }, _log);
        }

        [Test]
        public void Clear_EmptiesEverything_IncludingTheQueue()
        {
            _stack.Open("title", ScreenKind.Screen);
            _stack.Open("p1", ScreenKind.Popup);
            _stack.Open("p2", ScreenKind.Popup);

            _stack.Clear();

            Assert.AreEqual(0, _stack.Count);
            Assert.AreEqual(0, _stack.QueuedCount);
            Assert.IsNull(_stack.Top);
        }
    }
}
