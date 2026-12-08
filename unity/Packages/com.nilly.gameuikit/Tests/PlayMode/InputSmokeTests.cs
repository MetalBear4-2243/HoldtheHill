using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UiButton = UnityEngine.UI.Button;
using UiImage = UnityEngine.UI.Image;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// Plan step 6, first: does input from a simulated gamepad and touchscreen reach each UI framework at
    /// all? The shared scenarios are only worth writing against <see cref="InputTestFixture"/> if it does.
    /// </summary>
    /// <remarks>
    /// The UI Toolkit half of these tests was deleted with the rest of that side after the tag
    /// <c>bakeoff-final</c> (milestone 2, step 1).
    /// </remarks>
    public class InputSmokeTests : InputTestFixture
    {
        private GameObject _root;
        private Gamepad _gamepad;
        private Touchscreen _touch;
        private readonly System.Collections.Generic.List<GameObject> _otherRoots = new System.Collections.Generic.List<GameObject>();

        public override void Setup()
        {
            base.Setup();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            _touch = InputSystem.AddDevice<Touchscreen>();
            _root = new GameObject("Input smoke");
        }

        // A game that loads scenes of its own at player start (Hold the Hill's Bootstrap brings an
        // EventSystem and canvases, a few frames after the first scene) must not take part: these tests need
        // the only EventSystem and the only raycaster under the tap. Waits until the loaded scenes stop
        // changing, then deactivates every root outside the test's own scene; TearDown puts them back.
        private IEnumerator IsolateFromOtherScenes()
        {
            int stableFrames = 0;
            int lastCount = -1;
            for (int frame = 0; frame < 300 && stableFrames < 10; frame++)
            {
                int loaded = 0;
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    if (SceneManager.GetSceneAt(i).isLoaded) loaded++;
                }
                stableFrames = loaded == lastCount && loaded == SceneManager.sceneCount ? stableFrames + 1 : 0;
                lastCount = loaded;
                yield return null;
            }

            Scene own = SceneManager.GetActiveScene();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene == own || !scene.isLoaded) continue;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (!root.activeSelf) continue;
                    root.SetActive(false);
                    _otherRoots.Add(root);
                }
            }
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(_root);
            foreach (GameObject root in _otherRoots)
            {
                if (root != null) root.SetActive(true);
            }
            _otherRoots.Clear();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator UGui_GamepadSouth_ClicksTheSelectedButton()
        {
            yield return IsolateFromOtherScenes();
            AddEventSystem();
            UiButton button = AddUGuiButton();
            int clicks = 0;
            button.onClick.AddListener(() => clicks++);
            yield return null;
            EventSystem.current.SetSelectedGameObject(button.gameObject);
            yield return null;

            yield return Tap(_gamepad.buttonSouth);

            Assert.AreEqual(1, clicks);
        }

        [UnityTest]
        public IEnumerator UGui_TouchTap_ClicksTheButtonUnderIt()
        {
            yield return IsolateFromOtherScenes();
            AddEventSystem();
            UiButton button = AddUGuiButton();
            int clicks = 0;
            button.onClick.AddListener(() => clicks++);
            yield return null;
            yield return null;

            yield return TouchTap(new Vector2(Screen.width / 2f, Screen.height / 2f));

            Assert.AreEqual(1, clicks);
        }

        private IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl button)
        {
            Press(button);
            yield return null;
            yield return null;
            Release(button);
            yield return null;
            yield return null;
        }

        private IEnumerator TouchTap(Vector2 position)
        {
            BeginTouch(1, position, screen: _touch);
            yield return null;
            yield return null;
            EndTouch(1, position, screen: _touch);
            yield return null;
            yield return null;
        }

        private void AddEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.transform.SetParent(_root.transform);
        }

        private UiButton AddUGuiButton()
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.transform.SetParent(_root.transform);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var go = new GameObject("Button", typeof(RectTransform), typeof(UiImage), typeof(UiButton));
            var rect = (RectTransform)go.transform;
            rect.SetParent(canvasObject.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one; // fills the screen, so a tap in the middle hits it
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return go.GetComponent<UiButton>();
        }
    }
}
