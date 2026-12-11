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
    /// Screenshots of Settings as Hold the Hill shows it: the rows it does not use hidden (Auto-start waves, Damage
    /// numbers, Pause on focus loss), one shot per tab that is left, to look at. Runs only in a windowed Editor
    /// started with <c>-bakeoffCapture &lt;folder&gt;</c>.
    /// </summary>
    public class HiddenRowsCapture : InputTestFixture
    {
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
        public IEnumerator Tabs([Values("1280x720", "1920x1080")] string size)
        {
            Shots.RequireCaptureRun();
            string[] parts = size.Split('x');
            _ui = new UGuiDriver("Assets/Bakeoff/UGui.unity");
            UGuiDriver.RequireScene(_ui.ScenePath);

            yield return Shots.SetWindow(int.Parse(parts[0]), int.Parse(parts[1]));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                _ui.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _ui.Bind();
            var screen = Object.FindAnyObjectByType<UGui.SettingsScreen>(FindObjectsInactive.Include);
            screen.HiddenRows = UGui.SettingsRows.AutoStartWaves | UGui.SettingsRows.DamageNumbers | UGui.SettingsRows.PauseOnFocusLoss;

            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _ui.Host.Open(Path.Combine(_folder, SettingsFile.FileName));
            float deadline = Time.realtimeSinceStartup + 2f;
            while (!_ui.IsSettled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(_ui.IsSettled, "the screen did not finish opening");
            yield return null;

            yield return Shoot("audio", Ids.MasterVolume);
            yield return Tap(_pad.rightShoulder);
            yield return Shoot("display", Ids.Fullscreen);
            yield return Tap(_pad.rightShoulder);
            Assert.AreEqual(3, _ui.ActiveTab, "Display to Accessibility, past the hidden Gameplay tab");
            yield return Shoot("accessibility", Ids.ReducedMotion);
        }

        private IEnumerator Shoot(string state, string creamRow)
        {
            yield return null;
            var window = new Rect(0, 0, Screen.width, Screen.height);
            foreach (string id in _ui.ShownControls)
            {
                Rect rect = _ui.ScreenRect(id);
                Assert.IsTrue(window.Contains(rect.min) && window.Contains(rect.max - Vector2.one * 0.01f),
                    $"{state}: {id} at {rect} is outside the {Screen.width}x{Screen.height} window");
            }

            Rect label = _ui.LabelScreenRect(creamRow);
            var cream = new Rect(label.x, Screen.height - label.yMax, label.width, label.height);
            yield return Shots.Capture($"hidden-rows/{state}-{Screen.width}x{Screen.height}", _ui.Scale, cream);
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
