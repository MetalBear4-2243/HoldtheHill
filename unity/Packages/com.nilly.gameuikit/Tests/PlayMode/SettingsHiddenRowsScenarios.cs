using System.Collections;
using System.Collections.Generic;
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
    /// A game hides the Settings rows it does not use and opens Settings on a chosen tab. Played with a
    /// simulated gamepad against the uGUI screen.
    /// </summary>
    public class SettingsHiddenRowsScenarios : InputTestFixture
    {
        private UGuiDriver _ui;
        private UGui.SettingsScreen _screen;
        private Gamepad _pad;
        private string _folder;
        private string _path;
        private float _timeScale;

        public override void Setup()
        {
            base.Setup();
            _pad = InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();

            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _path = Path.Combine(_folder, SettingsFile.FileName);
            _timeScale = Time.timeScale;
            _ui = new UGuiDriver();
        }

        public override void TearDown()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path == _ui.ScenePath)
            {
                foreach (GameObject root in scene.GetRootGameObjects()) Object.DestroyImmediate(root);
            }

            Time.timeScale = _timeScale;
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator HidingBothGameplayRows_RemovesGameplayTab()
        {
            yield return Load();

            _screen.HiddenRows = UGui.SettingsRows.AutoStartWaves | UGui.SettingsRows.DamageNumbers;
            yield return null;

            CollectionAssert.AreEqual(new[] { "Audio", "Display", "Accessibility" }, TabLabels());
        }

        [UnityTest]
        public IEnumerator TabWrap_SkipsRemovedTab()
        {
            yield return Load();
            _screen.HiddenRows = UGui.SettingsRows.AutoStartWaves | UGui.SettingsRows.DamageNumbers;
            yield return null;

            yield return Tap(_pad.rightShoulder);
            Assert.AreEqual(1, _ui.ActiveTab, "Audio to Display");
            yield return Tap(_pad.rightShoulder);
            Assert.AreEqual(3, _ui.ActiveTab, "Display to Accessibility, past the removed Gameplay");
            yield return Tap(_pad.rightShoulder);
            Assert.AreEqual(0, _ui.ActiveTab, "Accessibility wraps to Audio");
            yield return Tap(_pad.leftShoulder);
            Assert.AreEqual(3, _ui.ActiveTab, "and back");
        }

        [UnityTest]
        public IEnumerator HiddenRow_IsSkippedByDown()
        {
            yield return Load();

            // With Mute showing: what follows it in the Down order.
            yield return Tap(_pad.dpad.down);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.SfxVolume, _ui.Focused);
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(Ids.Muted, _ui.Focused);
            yield return Tap(_pad.dpad.down);
            string afterMute = _ui.Focused;
            Assert.IsNotNull(afterMute);
            Assert.AreNotEqual(Ids.Muted, afterMute);

            _screen.HiddenRows = UGui.SettingsRows.Mute;
            yield return null;
            yield return Tap(_pad.dpad.up);
            Assert.AreEqual(Ids.SfxVolume, _ui.Focused, "Up from there lands on Sfx, not Mute");
            yield return Tap(_pad.dpad.down);
            Assert.AreEqual(afterMute, _ui.Focused);
            Assert.AreNotEqual(Ids.Muted, _ui.Focused);
        }

        [UnityTest]
        public IEnumerator OpenTab_LandsOnFirstRow()
        {
            yield return Load();
            yield return Close();

            _screen.Open(1);
            yield return Settle();

            Assert.AreEqual(1, _ui.ActiveTab);
            Assert.AreEqual(Ids.Fullscreen, _ui.Focused);
        }

        // Hold the Hill hides the Gameplay rows and opens Settings at tab 2: the index counts the tabs that show,
        // so that is Accessibility, not Display (3 among all four).
        [UnityTest]
        public IEnumerator OpenTab_CountsVisibleTabsOnly()
        {
            yield return Load();
            _screen.HiddenRows = UGui.SettingsRows.AutoStartWaves | UGui.SettingsRows.DamageNumbers;
            yield return null;
            yield return Close();

            _screen.Open(2);
            yield return Settle();

            Assert.AreEqual(3, _ui.ActiveTab, "tab 2 of Audio, Display, Accessibility is Accessibility");
            Assert.AreEqual(Ids.ReducedMotion, _ui.Focused);
        }

        [UnityTest]
        public IEnumerator OpenTab_OutOfRange_OpensFirstTab()
        {
            yield return Load();
            yield return Close();

            _screen.Open(9);
            yield return Settle();

            Assert.AreEqual(0, _ui.ActiveTab);
            Assert.AreEqual(Ids.MasterVolume, _ui.Focused);
        }

        [UnityTest]
        public IEnumerator HiddenRow_KeepsValueOnSave()
        {
            yield return Load();

            _ui.Host.Model.AutoStartWaves = true;
            _screen.HiddenRows = UGui.SettingsRows.AutoStartWaves;
            yield return null;
            Assert.IsTrue(_ui.Host.Save(), "wrote the file");

            SettingsData saved = new SettingsFile(_path).Load();
            Assert.IsTrue(saved.autoStartWaves);

            _ui.Host.Open(_path);
            Assert.IsTrue(_ui.Host.Model.AutoStartWaves, "still on after a reload");
        }

        // ---------- helpers ----------

        private List<string> TabLabels()
        {
            var labels = new List<string>();
            foreach (string id in _ui.ShownControls)
            {
                if (System.Array.IndexOf(Ids.Tabs, id) >= 0) labels.Add(id.Substring("Tab".Length));
            }

            return labels;
        }

        private IEnumerator Load()
        {
            _ui.RequireScene();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                _ui.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(_ui.ScenePath));
#endif
            yield return null;
            _ui.Bind();
            _screen = Object.FindAnyObjectByType<UGui.SettingsScreen>(FindObjectsInactive.Include);
            _ui.Host.Open(_path);
            yield return Settle();
        }

        private IEnumerator Settle()
        {
            float deadline = Time.realtimeSinceStartup + 2f;
            while (!_ui.IsSettled && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(_ui.IsSettled, "the screen did not finish opening");
            yield return null;
        }

        private IEnumerator Close()
        {
            yield return Tap(_pad.buttonEast);
            float deadline = Time.realtimeSinceStartup + 2f;
            while (_ui.IsOpen && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(_ui.IsOpen, "the screen did not close");
            yield return null;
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
