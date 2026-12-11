using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// Screenshots of the stepper arrow's hover look (milestone 2, step 14), in both skins, to look at: the UI size
    /// row with the mouse over its right arrow. Runs only in a windowed Editor started with
    /// <c>-bakeoffCapture &lt;folder&gt;</c>.
    /// </summary>
    public class StepperHoverCapture : InputTestFixture
    {
        private ISettingsDriver _ui;
        private string _folder;
        private Mouse _mouse;
        private Gamepad _pad;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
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
        public IEnumerator ArrowHover(
            [Values("", "Plain")] string skin,
            [Values("1280x720", "2560x1440", "660x380")] string size)
        {
            Shots.RequireCaptureRun();
            string[] parts = size.Split('x');
            _ui = new UGuiDriver("Assets/Bakeoff/UGui" + skin + ".unity");
            UGuiDriver.RequireScene(_ui.ScenePath);

            yield return Shots.SetWindow(int.Parse(parts[0]), int.Parse(parts[1]));
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                _ui.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _ui.Bind();
            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _ui.Host.Open(Path.Combine(_folder, SettingsFile.FileName));
            float deadline = Time.realtimeSinceStartup + 2f;
            while (!_ui.IsSettled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(_ui.IsSettled, "the screen did not finish opening");

            Press(_pad.rightShoulder);
            yield return null;
            yield return null;
            Release(_pad.rightShoulder);
            yield return null;
            yield return null;

            Move(_mouse.position, _ui.ScreenRect(Ids.UiScaleNext).center);
            yield return null;
            yield return null;
            Assert.AreEqual("ArrowHover", _ui.ArrowSprite(Ids.UiScaleNext));

            yield return Shots.Capture($"stepper/hover{skin}-{Screen.width}x{Screen.height}", _ui.Scale);
        }
    }
}
