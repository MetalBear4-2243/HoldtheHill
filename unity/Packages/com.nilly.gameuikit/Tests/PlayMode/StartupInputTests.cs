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
    /// The scene loaded and left alone, with no test driver touching the screen before the first press.
    /// Written in bake-off step 9, when the built player showed the (since deleted) UI Toolkit screen
    /// ignoring the d-pad until the first click. In the Editor the first press works either way; the check
    /// that catches a screen deaf at start-up is the built player's own run (<c>-bakeoffAuto</c>), which
    /// counts the focus moves of 40 presses. This test only guards the same start in the Editor.
    /// </summary>
    public class StartupInputTests : InputTestFixture
    {
        private Gamepad _pad;
        private string _scenePath;
        private int _focusMoves;

        public override void Setup()
        {
            base.Setup();
            _pad = InputSystem.AddDevice<Gamepad>();
            _focusMoves = 0;
            UiFeedback.Cue += OnCue;
        }

        public override void TearDown()
        {
            UiFeedback.Cue -= OnCue;
            Scene scene = SceneManager.GetActiveScene();
            if (_scenePath != null && scene.path == _scenePath)
            {
                foreach (GameObject root in scene.GetRootGameObjects()) Object.DestroyImmediate(root);
            }

            base.TearDown();
        }

        [UnityTest]
        public IEnumerator TheFirstDpadPressAfterTheSceneStarts_MovesFocus()
        {
            _scenePath = "Assets/Bakeoff/UGui.unity";
            UGuiDriver.RequireScene(_scenePath);

#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                _scenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif

            // Let the screen finish opening by itself (0.15 s), as a player would see it.
            float opened = Time.realtimeSinceStartup + 0.5f;
            while (Time.realtimeSinceStartup < opened) yield return null;

            Press(_pad.dpad.down);
            yield return null;
            yield return null;
            Release(_pad.dpad.down);
            yield return null;
            yield return null;

            Assert.AreEqual(1, _focusMoves, "focus moves after one d-pad press");
        }

        private void OnCue(UiCue cue)
        {
            if (cue == UiCue.Focus) _focusMoves++;
        }
    }
}
