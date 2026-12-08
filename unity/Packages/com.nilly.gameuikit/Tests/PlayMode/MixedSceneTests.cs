using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// The Settings screen over a game's own uGUI (scorecard criterion 10). The scene has a
    /// "game" canvas that sorts below the screen and holds one button over the left half of the window;
    /// the right half has no game UI. A click on the screen must not reach the game, and the EventSystem
    /// must report the pointer as over UI on the screen as well as on the game's canvas.
    /// </summary>
    public class MixedSceneTests : InputTestFixture
    {
        private ISettingsDriver _ui;
        private Mouse _mouse;
        private Gamepad _pad;
        private string _folder;
        private int _gameClicks;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            _pad = InputSystem.AddDevice<Gamepad>();
            _ui = new UGuiDriver("Assets/Bakeoff/UGuiMixed.unity");
            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _gameClicks = 0;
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
        public IEnumerator AClickOnAToggleRow_FlipsIt_AndDoesNotReachTheGameButtonUnderIt()
        {
            yield return Load();
            Rect row = _ui.ScreenRect(Ids.Muted);
            var position = new Vector2(row.xMin + row.width * 0.1f, row.center.y);
            Assert.IsTrue(GameButtonRect().Contains(position), "the game's button is under this part of the row");

            yield return Click(position);

            Assert.IsTrue(_ui.Host.Model.Muted, "the toggle flipped");
            Assert.AreEqual(0, _gameClicks, "clicks that reached the game's button");
        }

        // Milestone 2, step 11 (Nilly's pick on ruling 41): a screen takes every click in the window, so a
        // click beside the panel is blocked. In the bake-off it reached the game.
        [UnityTest]
        public IEnumerator AClickBesideThePanel_DoesNotReachTheGame_AndThePointerIsOverUiEverywhere()
        {
            yield return Load();
            Rect panel = _ui.ScreenRect(Ids.Panel);

            // The blank part of the title row, on the right: only the Settings screen is here.
            var onPanel = new Vector2(panel.xMax - 20f * _ui.Scale, panel.yMax - 15f * _ui.Scale);
            Assert.IsFalse(GameButtonRect().Contains(onPanel), "no game UI under this part of the panel");
            yield return MoveMouse(onPanel);
            Assert.IsTrue(EventSystem.current.IsPointerOverGameObject(), "over the Settings panel");

            var besideOverGame = new Vector2(6f, 6f);
            Assert.IsFalse(panel.Contains(besideOverGame), "beside the panel");
            Assert.IsTrue(GameButtonRect().Contains(besideOverGame), "the game's button is under this spot");
            yield return Click(besideOverGame);
            Assert.IsTrue(EventSystem.current.IsPointerOverGameObject(), "over UI beside the panel");
            Assert.AreEqual(0, _gameClicks, "clicks beside the panel that reached the game's button");
            Assert.IsTrue(_ui.IsOpen, "a click beside the panel leaves the screen open");

            var besideNoGame = new Vector2(Screen.width - 6f, 6f);
            Assert.IsFalse(panel.Contains(besideNoGame) || GameButtonRect().Contains(besideNoGame), "nothing but the screen here");
            yield return MoveMouse(besideNoGame);
            Assert.IsTrue(EventSystem.current.IsPointerOverGameObject(), "over UI where neither the panel nor the game is");
        }

        [UnityTest]
        public IEnumerator WithTheDialogOpen_AClickBesideIt_DoesNotReachTheGameButton()
        {
            yield return Load();
            for (int i = 0; i < 8 && _ui.Focused != Ids.Reset; i++) yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.buttonSouth);
            Assert.IsTrue(_ui.IsDialogOpen, "the dialog opened");

            yield return Click(new Vector2(6f, 6f));

            Assert.AreEqual(0, _gameClicks, "clicks that reached the game's button");
            Assert.IsTrue(_ui.IsDialogOpen, "the dialog stays open");
        }

        private IEnumerator Load()
        {
            UGuiDriver.RequireScene(_ui.ScenePath);
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                _ui.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _ui.Bind();
            _ui.Host.Open(Path.Combine(_folder, SettingsFile.FileName));
            GameButton().onClick.AddListener(() => _gameClicks++);

            float deadline = Time.realtimeSinceStartup + 2f;
            while (!_ui.IsSettled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(_ui.IsSettled, "the screen did not finish opening");
            yield return null;
        }

        private static UnityEngine.UI.Button GameButton() => GameObject.Find("GameButton").GetComponent<UnityEngine.UI.Button>();

        // The game's canvas is an overlay at scale 1, so world corners are screen pixels.
        private static Rect GameButtonRect()
        {
            var corners = new Vector3[4];
            ((RectTransform)GameButton().transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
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

        private IEnumerator MoveMouse(Vector2 position)
        {
            Move(_mouse.position, position);
            yield return null;
            yield return null;
        }

        private IEnumerator Click(Vector2 position)
        {
            yield return MoveMouse(position);
            Press(_mouse.leftButton);
            yield return null;
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            yield return null;
        }
    }
}
