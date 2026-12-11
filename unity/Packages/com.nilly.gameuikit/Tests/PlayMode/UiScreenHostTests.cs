using System.Collections;
using System.IO;
using Nilly.GameUiKit.UGui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// <see cref="UiScreenHost"/> with two screens: the Settings screen of the bake-off scene and a copy of it
    /// opened on top. What the scenarios cannot reach: a screen taken away by something other than the host
    /// while it plays its close motion must not leave Back waiting for a close that never ends.
    /// </summary>
    public class UiScreenHostTests : InputTestFixture
    {
        private UGuiDriver _ui;
        private string _folder;
        private UiScreenHost _host;
        private UiScreen _settings;
        private UiScreen _second;

        public override void Setup()
        {
            base.Setup();
            _ui = new UGuiDriver();
            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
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

        [UnityTest]
        public IEnumerator ASecondScreen_TakesInput_AndBackClosesOnlyIt()
        {
            yield return LoadWithASecondScreen();

            Assert.AreSame(_second, _host.Top, "the screen opened last is on top");
            Assert.IsFalse(_settings.IsTop, "the screen under it takes no input");
            Assert.IsFalse(_settings.GetComponent<CanvasGroup>().blocksRaycasts, "nor clicks");

            Assert.AreEqual(BackResult.Closed, _host.Back());

            Assert.IsTrue(_host.IsClosing(_second), "the second screen plays its close motion");
            Assert.AreSame(_settings, _host.Top, "the Settings screen is on top again at once");
            Assert.AreEqual(BackResult.Ignored, _host.Back(), "a second Back while it closes");
            yield return WaitUntil(() => !_second.gameObject.activeSelf);
            Assert.IsTrue(_settings.IsOpen, "the Settings screen stays open");
        }

        [UnityTest]
        public IEnumerator AScreenDeactivatedWhileItCloses_LeavesTheStack_AndBackWorks()
        {
            yield return LoadWithASecondScreen();
            _host.Back();
            Assert.IsTrue(_host.IsClosing(_second), "closing");

            _second.gameObject.SetActive(false); // its close motion can no longer run
            yield return null;

            Assert.IsFalse(_host.IsClosing(_second), "it left the stack");
            Assert.IsFalse(_host.IsOpen(_second));
            Assert.AreEqual(BackResult.Closed, _host.Back(), "Back closes the Settings screen");
            Assert.IsTrue(_host.IsClosing(_settings));
        }

        [UnityTest]
        public IEnumerator AScreenDestroyedWhileItCloses_LeavesTheStack_AndBackWorks()
        {
            yield return LoadWithASecondScreen();
            _host.Back();
            Assert.IsTrue(_host.IsClosing(_second), "closing");

            Object.Destroy(_second.gameObject);
            yield return null;

            Assert.IsTrue(_second == null, "destroyed");
            Assert.AreEqual(BackResult.Closed, _host.Back(), "Back closes the Settings screen");
            Assert.IsTrue(_host.IsClosing(_settings));
        }

        [UnityTest]
        public IEnumerator AnOpenScreenDeactivatedByHand_LeavesTheStack_AndTheOneUnderItTakesInputAgain()
        {
            yield return LoadWithASecondScreen();

            _second.gameObject.SetActive(false);
            yield return null;

            Assert.IsFalse(_host.IsOpen(_second));
            Assert.AreSame(_settings, _host.Top);
            Assert.IsTrue(_settings.IsTop);
            Assert.IsTrue(_settings.GetComponent<CanvasGroup>().blocksRaycasts);
        }

        // ---- popups waiting their turn (ruling 89, review of step 11) ----

        [UnityTest]
        public IEnumerator APopupActivatedByHandWhileAnotherShows_WaitsUnseenAndUntouchable_ThenShowsAfterIt()
        {
            yield return Load();
            UiScreen dialog = Dialog();
            UiScreen second = CopyOfDialog();
            Assert.AreEqual(OpenResult.Opened, _host.Open(dialog));

            second.gameObject.SetActive(true); // by hand, while the dialog shows
            Assert.IsTrue(_host.IsQueued(second), "it waits its turn");
            Assert.IsFalse(Showing(second), "it is neither seen nor hit while it waits (at once)");
            yield return null;
            yield return null;
            Assert.IsTrue(_host.IsQueued(second), "still waiting");
            Assert.IsFalse(Showing(second), "neither seen nor hit while it waits (frames later)");
            Assert.IsFalse(second.gameObject.activeSelf, "parked inactive by the host's next Update");
            Assert.AreSame(dialog, _host.Top);

            Assert.AreEqual(BackResult.Closed, _host.Back());
            yield return WaitUntil(() => !dialog.gameObject.activeSelf); // the popup plays its close motion
            yield return WaitUntil(() => Mathf.Approximately(second.GetComponent<CanvasGroup>().alpha, 1f)); // then its open motion

            Assert.AreSame(second, _host.Top, "its turn came when the dialog closed");
            Assert.IsTrue(second.gameObject.activeInHierarchy, "active");
            Assert.IsTrue(Showing(second), "seen and taking clicks");
        }

        [UnityTest]
        public IEnumerator APopupDestroyedWhileItWaits_IsDropped_AndTheScreenUnderTakesInputAfterTheFirst()
        {
            yield return Load();
            UiScreen dialog = Dialog();
            UiScreen second = CopyOfDialog();
            _host.Open(dialog);
            second.gameObject.SetActive(true); // woken, then parked
            yield return null;
            Assert.IsTrue(_host.IsQueued(second));

            Object.Destroy(second.gameObject);
            yield return null;

            Assert.IsFalse(_host.IsQueued(second), "dropped from the queue when destroyed");
            Assert.AreEqual(BackResult.Closed, _host.Back());
            yield return WaitUntil(() => !dialog.gameObject.activeSelf); // the popup plays its close motion
            Assert.AreSame(_settings, _host.Top, "the Settings screen is on top after the dialog");
            Assert.IsTrue(_settings.IsTop);
        }

        [UnityTest]
        public IEnumerator APopupNeverWokenAndDestroyedBeforeItsTurn_IsSkipped_WhenItsTurnComes()
        {
            yield return Load();
            UiScreen dialog = Dialog();
            UiScreen second = CopyOfDialog();
            _host.Open(dialog);
            Assert.AreEqual(OpenResult.Queued, _host.Open(second)); // inactive: it never woke, so it gets no OnDestroy

            Object.Destroy(second.gameObject);
            yield return null;
            Assert.AreEqual(BackResult.Closed, _host.Back());
            yield return WaitUntil(() => !dialog.gameObject.activeSelf); // the popup plays its close motion

            Assert.AreSame(_settings, _host.Top, "the destroyed popup was skipped");
            Assert.IsTrue(_settings.IsTop);
            Assert.AreEqual(BackResult.Closed, _host.Back(), "Back still works: it closes the Settings screen");
        }

        private UiScreen Dialog() => Object.FindAnyObjectByType<UiPopup>(FindObjectsInactive.Include).Screen;

        // An inactive copy of the Reset popup, under the same host.
        private UiScreen CopyOfDialog()
        {
            UiScreen dialog = Dialog();
            Assert.IsFalse(dialog.gameObject.activeSelf, "the dialog starts hidden");
            GameObject copy = Object.Instantiate(dialog.gameObject, dialog.transform.parent);
            copy.name = "SecondPopup";
            return copy.GetComponent<UiScreen>();
        }

        // Drawn and in the way of the pointer.
        private static bool Showing(UiScreen screen)
        {
            if (!screen.gameObject.activeInHierarchy) return false;

            var group = screen.GetComponent<CanvasGroup>();
            return group.alpha > 0f && group.blocksRaycasts;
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
            _settings = Object.FindAnyObjectByType<SettingsScreen>().Screen;
        }

        private IEnumerator LoadWithASecondScreen()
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
            _settings = Object.FindAnyObjectByType<SettingsScreen>().Screen;

            // A copy of the Settings screen, under the same host: being active, it opens itself on top.
            GameObject copy = Object.Instantiate(_settings.gameObject, _settings.transform.parent);
            copy.name = "SecondScreen";
            _second = copy.GetComponent<UiScreen>();
            Assert.IsTrue(_host.IsOpen(_second), "the copy opened itself");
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
