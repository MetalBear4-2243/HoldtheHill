using System.Collections;
using System.Collections.Generic;
using System.IO;
using Nilly.GameUiKit.UGui;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// <see cref="UiPopup"/> shown from code with its own text, the way a game asks "Leave the colony?", played
    /// with a simulated gamepad over the Settings screen of the bake-off scene. Its popup instance (the Reset
    /// question) is the one shown.
    /// </summary>
    public class UiPopupTests : InputTestFixture
    {
        private UGuiDriver _ui;
        private Gamepad _pad;
        private string _folder;
        private UiScreenHost _host;
        private UiPopup _popup;
        private readonly List<string> _answers = new List<string>();

        public override void Setup()
        {
            base.Setup();
            _pad = InputSystem.AddDevice<Gamepad>();
            _ui = new UGuiDriver();
            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _answers.Clear();
        }

        public override void TearDown()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path == _ui.ScenePath)
            {
                foreach (GameObject root in scene.GetRootGameObjects()) Object.DestroyImmediate(root);
            }

            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            base.TearDown();
        }

        // ---------- one popup ----------

        [UnityTest]
        public IEnumerator Show_PutsItsTextUp_WithFocusOnTheSafeButton()
        {
            yield return Load();

            UiPopup shown = _popup.Show("Leave the colony?", "Stay", "Leave", Record("leave"));
            yield return null;
            yield return null;

            Assert.AreSame(_popup, shown, "the popup was free, so it shows the question itself");
            Assert.AreSame(shown.Screen, _host.Top, "on top");
            Assert.AreEqual("Leave the colony?", Text(shown, "Message"));
            Assert.AreEqual("Stay", Label(shown, Ids.PopupSafe));
            Assert.AreEqual("Leave", Label(shown, Ids.PopupConfirm));
            Assert.IsTrue(Child(shown, Ids.PopupConfirm).gameObject.activeInHierarchy, "two buttons");
            Assert.AreEqual(Ids.PopupSafe, _ui.Focused, "focus on the safe button");
            CollectionAssert.IsEmpty(_answers, "no answer yet");
        }

        [UnityTest]
        public IEnumerator Back_AnswersSafe_OnceOnly()
        {
            yield return Load();
            UiPopup shown = _popup.Show("Leave the colony?", "Stay", "Leave", Record("leave"));
            yield return null;

            yield return Tap(_pad.buttonEast);

            CollectionAssert.AreEqual(new[] { "leave:Safe" }, _answers);
            Assert.IsFalse(shown.Screen.IsOpen, "closing");
            yield return WaitUntil(() => !shown.gameObject.activeSelf);
            CollectionAssert.AreEqual(new[] { "leave:Safe" }, _answers, "still one answer after the close motion");
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused, "focus back where it was on the screen under it");
            Assert.IsTrue(_ui.IsOpen, "the Settings screen stays open");
        }

        [UnityTest]
        public IEnumerator TheSafeButton_AnswersSafe()
        {
            yield return Load();
            _popup.Show("Leave the colony?", "Stay", "Leave", Record("leave"));
            yield return null;

            yield return Tap(_pad.buttonSouth);

            CollectionAssert.AreEqual(new[] { "leave:Safe" }, _answers);
        }

        [UnityTest]
        public IEnumerator TheConfirmButton_AnswersConfirm()
        {
            yield return Load();
            _popup.Show("Leave the colony?", "Stay", "Leave", Record("leave"));
            yield return null;

            yield return Tap(_pad.dpad.right);
            Assert.AreEqual(Ids.PopupConfirm, _ui.Focused);
            yield return Tap(_pad.buttonSouth);

            CollectionAssert.AreEqual(new[] { "leave:Confirm" }, _answers);
            Assert.IsFalse(_popup.Screen.IsOpen, "it closes itself");
        }

        [UnityTest]
        public IEnumerator OneButton_HidesConfirm_CentresTheSafeButton_AndTwoButtonsPutItBack()
        {
            yield return Load();
            Vector2 home = SafeRect(_popup).center;

            _popup.Show("No game in this demo yet.", "OK", Record("note"));
            yield return WaitUntil(() => Settled(_popup));

            Assert.IsFalse(Child(_popup, Ids.PopupConfirm).gameObject.activeInHierarchy, "no confirm button");
            Assert.AreEqual("OK", Label(_popup, Ids.PopupSafe));
            Rect panel = RectOf(Child(_popup, "PopupPanel"));
            Assert.AreEqual(panel.center.x, SafeRect(_popup).center.x, _ui.Scale, "the safe button is centred in the panel");
            yield return Tap(_pad.dpad.right);
            Assert.AreEqual(Ids.PopupSafe, _ui.Focused, "nowhere else to go");
            yield return Tap(_pad.buttonSouth);
            CollectionAssert.AreEqual(new[] { "note:Safe" }, _answers);
            yield return WaitUntil(() => !_popup.gameObject.activeSelf);

            _popup.Show("Leave the colony?", "Stay", "Leave", Record("leave"));
            yield return WaitUntil(() => Settled(_popup));
            Assert.IsTrue(Child(_popup, Ids.PopupConfirm).gameObject.activeInHierarchy, "the confirm button is back");
            Assert.AreEqual(home, SafeRect(_popup).center, "the safe button is back in its place");
        }

        [UnityTest]
        public IEnumerator ItOpensWithMotion_AndAtOnceWithReducedMotion()
        {
            yield return Load();
            CanvasGroup group = _popup.GetComponent<CanvasGroup>();

            _popup.Show("Leave the colony?", "Stay", "Leave", Record("leave"));
            yield return null;
            Assert.Less(group.alpha, 1f, "still fading in a frame after it opened");
            yield return WaitUntil(() => Settled(_popup));
            yield return Tap(_pad.buttonEast);
            yield return WaitUntil(() => !_popup.gameObject.activeSelf);

            _ui.Host.Model.ReducedMotion = true;
            _popup.Show("Leave the colony?", "Stay", "Leave", Record("leave"));
            Assert.AreEqual(1f, group.alpha, "Reduced motion: shown at once");
            Assert.IsTrue(Settled(_popup), "and at rest");
        }

        // ---------- the queue ----------

        [UnityTest]
        public IEnumerator ASecondPopup_WaitsItsTurn_ThenIsSeenAndTouchable_WithMotion()
        {
            yield return Load();
            Assert.IsNotNull(_popup.GetComponent<UiTransition>(), "the popup has its motion");
            yield return QueueOfTwo();
        }

        [UnityTest]
        public IEnumerator ASecondPopup_WaitsItsTurn_ThenIsSeenAndTouchable_WithoutMotion()
        {
            yield return Load();
            Object.DestroyImmediate(_popup.GetComponent<UiTransition>());
            yield return QueueOfTwo();
        }

        [UnityTest]
        public IEnumerator AnAnswerThatShowsAnotherPopup_ShowsItNext()
        {
            yield return Load();
            UiPopup second = null;
            _popup.Show("Leave the colony?", "Stay", "Leave", answer =>
            {
                _answers.Add("leave:" + answer);
                second = _popup.Show("Left the colony.", "OK", Record("left"));
            });
            yield return null;

            yield return Tap(_pad.dpad.right);
            yield return Tap(_pad.buttonSouth);

            Assert.IsNotNull(second, "shown from the answer");
            Assert.AreNotSame(_popup, second, "the first is still closing, so another instance shows it");
            yield return WaitUntil(() => Settled(second));
            Assert.AreSame(second.Screen, _host.Top);
            Assert.AreEqual("Left the colony.", Text(second, "Message"));
            Assert.AreEqual(Ids.PopupSafe, _ui.Focused);
            yield return Tap(_pad.buttonEast);
            CollectionAssert.AreEqual(new[] { "leave:Confirm", "left:Safe" }, _answers);
        }

        // Shows two at once, answers both in turn, then two more: the instances are reused.
        private IEnumerator QueueOfTwo()
        {
            UiPopup first = _popup.Show("Leave the colony?", "Stay", "Leave", Record("first"));
            UiPopup second = _popup.Show("Sell the tower?", "Keep", "Sell", Record("second"));
            yield return null;

            Assert.AreSame(_popup, first);
            Assert.AreNotSame(first, second, "a busy popup shows the next question in another instance");
            Assert.IsTrue(_host.IsQueued(second.Screen), "the second waits");
            Assert.IsFalse(Showing(second), "unseen and untouchable while it waits");
            Assert.AreSame(first.Screen, _host.Top);
            yield return null;
            Assert.IsFalse(Showing(second), "still unseen frames later");

            yield return Tap(_pad.buttonEast);
            CollectionAssert.AreEqual(new[] { "first:Safe" }, _answers);
            yield return WaitUntil(() => Settled(second));

            Assert.AreSame(second.Screen, _host.Top, "its turn came");
            Assert.IsTrue(Showing(second), "seen and taking clicks");
            Assert.AreEqual("Sell the tower?", Text(second, "Message"));
            Assert.AreEqual("Keep", Label(second, Ids.PopupSafe));
            Assert.AreEqual("Sell", Label(second, Ids.PopupConfirm));
            Assert.AreEqual(Ids.PopupSafe, _ui.Focused, "focus on its safe button");
            Assert.IsFalse(first.gameObject.activeSelf, "the first has gone");

            yield return Tap(_pad.dpad.right);
            yield return Tap(_pad.buttonSouth);
            CollectionAssert.AreEqual(new[] { "first:Safe", "second:Confirm" }, _answers);
            yield return WaitUntil(() => !second.gameObject.activeSelf);
            Assert.AreEqual(2, Count(), "two instances");

            UiPopup third = _popup.Show("Again?", "No", "Yes", Record("third"));
            UiPopup fourth = _popup.Show("And again?", "No", "Yes", Record("fourth"));
            Assert.AreSame(first, third, "free again, so reused");
            Assert.AreSame(second, fourth, "the second instance is reused too");
            Assert.AreEqual(2, Count(), "no third instance");
        }

        // ---------- helpers ----------

        private System.Action<PopupAnswer> Record(string name) => answer => _answers.Add(name + ":" + answer);

        private static int Count() => Object.FindObjectsByType<UiPopup>(FindObjectsInactive.Include).Length;

        private static Transform Child(UiPopup popup, string name)
        {
            foreach (Transform child in popup.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }

            throw new MissingReferenceException("The popup has no child named " + name + ".");
        }

        private static string Text(UiPopup popup, string name) => Child(popup, name).GetComponent<TMP_Text>().text;

        private static string Label(UiPopup popup, string button) => Child(Child(popup, button).GetComponent<UiButton>(), "Label");

        private static string Child(UiButton button, string name)
        {
            foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.name == name) return text.text;
            }

            return null;
        }

        private static Rect SafeRect(UiPopup popup) => RectOf(Child(popup, Ids.PopupSafe));

        private static Rect RectOf(Transform transform)
        {
            var corners = new Vector3[4];
            ((RectTransform)transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        // Drawn and in the way of the pointer.
        private static bool Showing(UiPopup popup)
        {
            if (!popup.gameObject.activeInHierarchy) return false;

            var group = popup.GetComponent<CanvasGroup>();
            return group.alpha > 0f && group.blocksRaycasts;
        }

        // Fully shown, its panel at rest.
        private static bool Settled(UiPopup popup)
        {
            if (!popup.gameObject.activeInHierarchy) return false;

            var panel = (RectTransform)Child(popup, "PopupPanel");
            return Mathf.Approximately(popup.GetComponent<CanvasGroup>().alpha, 1f) && Mathf.Approximately(panel.anchoredPosition.y, 0f);
        }

        private IEnumerator Load()
        {
            _ui.RequireScene();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                _ui.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _ui.Bind();
            _ui.Host.Open(Path.Combine(_folder, SettingsFile.FileName));
            yield return WaitUntil(() => _ui.IsSettled);

            _host = Object.FindAnyObjectByType<UiScreenHost>();
            Assert.IsNotNull(_host, "a screen host in the scene");
            _popup = Object.FindAnyObjectByType<UiPopup>(FindObjectsInactive.Include);
            Assert.IsNotNull(_popup, "a popup in the scene");
            Assert.IsFalse(_popup.gameObject.activeSelf, "the popup starts hidden");
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            yield return null;
            Release(button);
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 2f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out");
        }
    }
}
