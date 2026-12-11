using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// Screenshots of the uGUI Settings screen in every state the scorecard names, at each window size,
    /// for <c>tools\shot_check.py</c> and for looking at. Before each shot it also checks that every control
    /// is inside the window (scorecard criterion 2).
    /// Runs only in a windowed Editor started with <c>-bakeoffCapture &lt;folder&gt;</c>.
    /// </summary>
    public class SettingsCapture : InputTestFixture
    {
        private const string PlainTextColour = "#20262E"; // Packages/com.nilly.gameuikit/Skins/Plain

        private ISettingsDriver _ui;
        private string _folder;
        private Gamepad _pad;

        public override void Setup()
        {
            base.Setup();
            _pad = InputSystem.AddDevice<Gamepad>();
        }

        public override void TearDown()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (_ui != null && scene.path == _ui.ScenePath)
            {
                foreach (GameObject root in scene.GetRootGameObjects()) Object.DestroyImmediate(root);
            }

            if (_folder != null && Directory.Exists(_folder)) Directory.Delete(_folder, true);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator States(
            [Values("1280x720", "1920x1080", "2560x1440", "1024x768", "2400x1080", "660x380")] string size)
        {
            Shots.RequireCaptureRun();
            string[] parts = size.Split('x');
            yield return Open(int.Parse(parts[0]), int.Parse(parts[1]));

            yield return Shoot("audio", Ids.MasterVolume);

            yield return Tap(_pad.rightShoulder);
            yield return Shoot("display", Ids.Fullscreen);
            yield return Tap(_pad.rightShoulder);
            yield return Shoot("gameplay", Ids.AutoStartWaves);
            yield return Tap(_pad.rightShoulder);
            yield return Shoot("accessibility", Ids.ReducedMotion);

            // A slider with the brackets on it, moved off its default.
            yield return Tap(_pad.rightShoulder);
            yield return Tap(_pad.dpad.down);
            for (int i = 0; i < 5; i++) yield return Tap(_pad.dpad.left);
            Assert.AreEqual("55%", _ui.ValueText(Ids.MusicVolume));
            yield return Shoot("slider", Ids.MasterVolume);

            // The confirm dialog. Its overlay dims the cream text under it, so no cream box here.
            for (int i = 0; i < 3; i++) yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.Reset, _ui.Focused, "focus on Reset before South");
            yield return Tap(_pad.buttonSouth);
            Assert.IsTrue(_ui.IsDialogOpen, "the dialog opened");

            // The button that opened it shows pressed for 0.1 s after the South press; shoot once that is over.
            yield return new WaitForSecondsRealtime(0.25f);
            yield return Shoot("dialog", null);
            yield return Tap(_pad.buttonEast);

            // The popup fades out for 0.1 s; at a few hundred frames a second the taps below are done sooner.
            yield return new WaitForSecondsRealtime(0.25f);

            // UI size Large. This is the real check of the live rescale: the batch window is too small to
            // grow in, so the scenario for it cannot fail there.
            yield return Tap(_pad.rightShoulder);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.right);
            Assert.AreEqual("Large", _ui.ValueText(Ids.UiScaleOffset));
            Assert.AreEqual(PixelScale.Compute(Screen.width, Screen.height, 1), _ui.Scale, "the scale at UI size Large");
            yield return Shoot("large", Ids.Fullscreen);
            yield return Tap(_pad.dpad.left);
            Assert.AreEqual(PixelScale.Compute(Screen.width, Screen.height, 0), _ui.Scale, "the scale back at Normal");
        }

        /// <summary>The Plain skin: the same screen from the Plain scenes, at each window size.</summary>
        [UnityTest]
        public IEnumerator Plain(
            [Values("1280x720", "1920x1080", "2560x1440", "1024x768", "2400x1080", "660x380")] string size)
        {
            Shots.RequireCaptureRun();
            string[] parts = size.Split('x');
            yield return Open(int.Parse(parts[0]), int.Parse(parts[1]), "Plain");
            yield return Shoot("plain", Ids.MasterVolume, PlainTextColour);
        }

        /// <summary>The screen over a stand-in for a game's uGUI canvas, to see which draws on top.</summary>
        [UnityTest]
        public IEnumerator Mixed()
        {
            Shots.RequireCaptureRun();
            yield return Open(1280, 720, "Mixed");
            yield return Shoot("mixed", Ids.MasterVolume);
        }

        // variant: "" for the bake-off scene, "Plain" or "Mixed" for the scenes built beside it.
        private IEnumerator Open(int width, int height, string variant = "")
        {
            _ui = new UGuiDriver("Assets/Bakeoff/UGui" + variant + ".unity");
            UGuiDriver.RequireScene(_ui.ScenePath);

            yield return Shots.SetWindow(width, height);
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                _ui.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _ui.Bind();

            // A file of its own, so a capture never reads or writes the player's real settings.
            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _ui.Host.Open(Path.Combine(_folder, SettingsFile.FileName));

            float deadline = Time.realtimeSinceStartup + 2f;
            while (!_ui.IsSettled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(_ui.IsSettled, "the screen did not finish opening");
            yield return null;
        }

        // Saves the screen as ugui/<state>-<width>x<height>.png, after checking nothing is off-screen.
        private IEnumerator Shoot(string state, string creamRow, string textColour = null)
        {
            yield return null;
            var window = new Rect(0, 0, Screen.width, Screen.height);
            foreach (string id in _ui.ShownControls)
            {
                Rect rect = _ui.ScreenRect(id);
                Assert.IsTrue(window.Contains(rect.min) && window.Contains(rect.max - Vector2.one * 0.01f),
                    $"{state}: {id} at {rect} is outside the {Screen.width}x{Screen.height} window");
            }

            Rect? cream = null;
            if (creamRow != null)
            {
                // The label of a row, as a rectangle from the top left of the screen: it holds cream body text.
                Rect label = _ui.LabelScreenRect(creamRow);
                cream = new Rect(label.x, Screen.height - label.yMax, label.width, label.height);
            }

            yield return Shots.Capture($"ugui/{state}-{Screen.width}x{Screen.height}", _ui.Scale, cream, textColour);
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
    }
}
