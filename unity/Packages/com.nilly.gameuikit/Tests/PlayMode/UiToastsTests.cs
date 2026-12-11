using System.Collections;
using System.Collections.Generic;
using System.IO;
using Nilly.GameUiKit.UGui;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// Toasts asked for through <see cref="UiScreenHost.Toast"/> over the Settings screen of the bake-off
    /// scene: where they sit, when they end (also with the game paused), that a click goes through them and
    /// focus never moves to them, Reduced motion, order, and that they draw above a popup's copy.
    /// </summary>
    public class UiToastsTests : InputTestFixture
    {
        private UGuiDriver _ui;
        private Gamepad _pad;
        private Mouse _mouse;
        private string _folder;
        private UiScreenHost _host;
        private UiToasts _toasts;
        private readonly List<UiCue> _cues = new List<UiCue>();

        public override void Setup()
        {
            base.Setup();
            _pad = InputSystem.AddDevice<Gamepad>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _ui = new UGuiDriver();
            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _cues.Clear();
            UiFeedback.Cue += OnCue;
        }

        public override void TearDown()
        {
            UiFeedback.Cue -= OnCue;
            Time.timeScale = 1f;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path == _ui.ScenePath)
            {
                foreach (GameObject root in scene.GetRootGameObjects()) Object.DestroyImmediate(root);
            }

            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            base.TearDown();
        }

        private void OnCue(UiCue cue) => _cues.Add(cue);

        // ---------- where and what ----------

        [UnityTest]
        public IEnumerator Toast_ShowsItsText_AtTheTopCentre_8UnitsBelowTheEdge_OnWholeUnits()
        {
            yield return Load();

            _host.Toast("No game in this demo yet.");
            yield return WaitUntil(() => Mathf.Approximately(Group().alpha, 1f));

            Assert.AreEqual("No game in this demo yet.", Label().text);
            Assert.AreEqual("No game in this demo yet.", _toasts.Current);
            Rect holder = RectOf(Find("ToastHolder"));
            int scale = _ui.Scale;
            Assert.AreEqual(Screen.height - 8f * scale, holder.yMax, 0.01f, "8 canvas units below the top edge");
            Assert.AreEqual(0f, holder.xMin % scale, 0.01f, "left edge on a whole canvas unit");
            Assert.AreEqual(0f, holder.width % scale, 0.01f, "width on whole canvas units");
            Assert.AreEqual(Screen.width / 2f, holder.center.x, scale, "centred, to within one unit");
            Assert.AreEqual(1, _cues.FindAll(c => c == UiCue.Notify).Count, "the Notify cue, once");

            Rect panel = RectOf(Find("ToastPanel"));
            Assert.AreEqual(holder, panel, "at rest the panel is on its holder");
            Rect text = RectOf(Find("ToastLabel"));
            Assert.GreaterOrEqual(panel.width, Label().preferredWidth * scale, "the panel fits the text");
            Assert.GreaterOrEqual(text.xMin, panel.xMin - 0.01f);
        }

        [UnityTest]
        public IEnumerator Toast_FadesInFromAboveWithMotion()
        {
            yield return Load();

            _host.Toast("Saved");

            Assert.AreEqual(0f, Group().alpha, 0.01f, "starts unseen");
            Assert.Greater(Panel().anchoredPosition.y, 0f, "starts above its place");
            yield return WaitUntil(() => Mathf.Approximately(Group().alpha, 1f));
            Assert.AreEqual(0f, Panel().anchoredPosition.y, 0.001f, "at rest");
        }

        [UnityTest]
        public IEnumerator ASecondToast_WaitsItsTurn_AndNeverShowsTwoAtOnce()
        {
            yield return Load();

            _host.Toast("First");
            _host.Toast("Second");
            yield return null;

            Assert.AreEqual("First", Label().text);
            Assert.AreEqual(1, _toasts.Waiting);
            yield return WaitUntil(() => Label().text == "Second", 4f);

            Assert.AreEqual(0, _toasts.Waiting);
            Assert.AreEqual(2, _cues.FindAll(c => c == UiCue.Notify).Count, "a cue for each");
        }

        [UnityTest]
        public IEnumerator TheSameToastAskedAgain_WhileItShows_IsNotShownTwice()
        {
            yield return Load();

            _host.Toast("No game in this demo yet.");
            yield return null;
            _host.Toast("No game in this demo yet.");
            _host.Toast("No game in this demo yet.");

            Assert.AreEqual(0, _toasts.Waiting);
            Assert.AreEqual(1, _cues.FindAll(c => c == UiCue.Notify).Count);
        }

        // ---------- time ----------

        [UnityTest]
        public IEnumerator Toast_EndsOnTime_AtTimeScaleZero()
        {
            yield return Load();
            Time.timeScale = 0f;
            float start = Time.realtimeSinceStartup;

            _host.Toast("Paused and still ending");
            yield return WaitUntil(() => Mathf.Approximately(Group().alpha, 1f), 1f);
            Assert.IsTrue(Holder().gameObject.activeSelf, "shown while the game is paused");

            yield return WaitUntil(() => !Holder().gameObject.activeSelf, 4f);
            float lived = Time.realtimeSinceStartup - start;

            Assert.IsNull(_toasts.Current);
            Assert.That(lived, Is.InRange(2.5f, 3.2f), "2.5 s from the start plus the 0.1 s fade out");
        }

        [UnityTest]
        public IEnumerator ReducedMotion_ShowsAtOnce_AndEndsAtOnce()
        {
            yield return Load();
            _ui.Host.Model.ReducedMotion = true;
            float start = Time.realtimeSinceStartup;

            _host.Toast("No motion");

            Assert.AreEqual(1f, Group().alpha, "shown at once");
            Assert.AreEqual(0f, Panel().anchoredPosition.y, "and in place");
            yield return WaitUntil(() => Mathf.Approximately(Group().alpha, 1f) && Time.realtimeSinceStartup - start > 2.2f, 3f);
            Assert.IsTrue(Holder().gameObject.activeSelf, "still there at 2.2 s, not shorter");
            Assert.AreEqual(1f, Group().alpha, "no fade at the end");

            yield return WaitUntil(() => !Holder().gameObject.activeSelf, 2f);
            Assert.That(Time.realtimeSinceStartup - start, Is.InRange(2.45f, 2.9f), "gone at 2.5 s");
        }

        // ---------- no focus, no blocked click ----------

        [UnityTest]
        public IEnumerator Toast_NeverTakesFocus_AndTheDpadKeepsMovingThroughTheScreen()
        {
            yield return Load();
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused);

            _host.Toast("Look, no focus");
            yield return null;
            yield return null;

            Assert.AreEqual(Ids.MasterVolume, _ui.Focused, "the toast did not take focus");
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.MusicVolume, _ui.Focused, "navigation works as before while it shows");
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            Assert.IsTrue(selected != null && !selected.transform.IsChildOf(_toasts.transform), "selection is never inside the toast layer");
            CollectionAssert.IsEmpty(_toasts.GetComponentsInChildren<UnityEngine.UI.Selectable>(true));
        }

        [UnityTest]
        public IEnumerator AClickOnTheToast_GoesThroughToWhatIsUnderIt()
        {
            yield return Load();
            _host.Toast("Over the Muted row");
            yield return WaitUntil(() => Mathf.Approximately(Group().alpha, 1f));

            // Put the toast right over the Muted row, then click the row's middle.
            Rect row = _ui.ScreenRect(Ids.Muted);
            Vector2 point = row.center;
            RectTransform holder = Holder();
            Rect size = RectOf(holder);
            int scale = _ui.Scale;
            holder.anchoredPosition = new Vector2((point.x - size.width / 2f) / scale, -(Screen.height - (point.y + size.height / 2f)) / scale);
            yield return null;
            Assert.IsTrue(RectOf(Find("ToastPanel")).Contains(point), "the toast is over the point");

            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Assert.IsNotEmpty(hits, "something is under the toast");
            foreach (RaycastResult hit in hits)
            {
                Assert.IsFalse(hit.gameObject.transform.IsChildOf(_toasts.transform), "a toast graphic takes the pointer: " + hit.gameObject.name);
            }

            Assert.IsFalse(_ui.Host.Model.Muted);
            yield return Click(point);

            Assert.IsTrue(_ui.Host.Model.Muted, "the click reached the toggle under the toast");
        }

        // ---------- the layer ----------

        [UnityTest]
        public IEnumerator Toasts_AreAboveAPopupCopy_WhichIsMadeAsALaterSibling()
        {
            yield return Load();
            UiPopup popup = Object.FindAnyObjectByType<UiPopup>(FindObjectsInactive.Include);
            UiPopup first = popup.Show("Leave the colony?", "Stay", "Leave", null);
            UiPopup copy = popup.Show("Sell the tower?", "Keep", "Sell", null);
            _host.Toast("Over everything");
            yield return null;

            Assert.AreNotSame(first, copy, "the second question is on a copy");
            Assert.Greater(copy.transform.GetSiblingIndex(), _toasts.transform.GetSiblingIndex(),
                "the copy is a later sibling than the toast layer, so sibling order alone would draw it on top");
            Canvas layer = _toasts.GetComponent<Canvas>();
            Canvas kit = layer.rootCanvas;
            Assert.IsTrue(layer.overrideSorting, "the toast layer sorts by its own order");
            Assert.Greater(layer.sortingOrder, kit.sortingOrder, "above the kit canvas's own content, where popups draw");
            foreach (Canvas other in kit.GetComponentsInChildren<Canvas>(true))
            {
                if (other == layer || other == kit || !other.overrideSorting) continue;
                Assert.Greater(layer.sortingOrder, other.sortingOrder, other.name + " sorts above the toasts");
            }

        }

        [Test]
        public void ToastWithNoToastLayer_WarnsAndDoesNothing()
        {
            var host = new GameObject("Host").AddComponent<UiScreenHost>();

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("has no UiToasts"));
            host.Toast("nobody home");

            Object.DestroyImmediate(host.gameObject);
        }

        // ---------- helpers ----------

        private Transform Find(string name)
        {
            foreach (Transform child in _toasts.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }

            throw new MissingReferenceException("The toast layer has no child named " + name + ".");
        }

        private RectTransform Holder() => (RectTransform)Find("ToastHolder");
        private RectTransform Panel() => (RectTransform)Find("ToastPanel");
        private TMP_Text Label() => Find("ToastLabel").GetComponent<TMP_Text>();
        private CanvasGroup Group() => _toasts.GetComponent<CanvasGroup>();

        private static Rect RectOf(Transform transform)
        {
            var corners = new Vector3[4];
            ((RectTransform)transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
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
            _toasts = Object.FindAnyObjectByType<UiToasts>(FindObjectsInactive.Include);
            Assert.IsNotNull(_toasts, "a toast layer in the scene");
            Assert.IsFalse(Holder().gameObject.activeSelf, "nothing shows until a toast is asked for");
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

        private IEnumerator Click(Vector2 position)
        {
            Move(_mouse.position, position);
            yield return null;
            yield return null;
            Press(_mouse.leftButton);
            yield return null;
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float seconds = 2f)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out");
        }
    }
}
