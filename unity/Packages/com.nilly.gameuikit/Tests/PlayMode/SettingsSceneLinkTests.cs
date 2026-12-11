using System.Collections;
using System.IO;
using System.Reflection;
using Nilly.GameUiKit.UGui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// A SettingsHost that lives in another scene than the Settings screen (Hold the Hill keeps it in Bootstrap):
    /// <see cref="SettingsScreen.Host"/> and <see cref="UiScreenHost.Settings"/> are set from code, since a
    /// serialized reference cannot cross scenes.
    /// </summary>
    public class SettingsSceneLinkTests : InputTestFixture
    {
        private UGuiDriver _ui;
        private string _folder;
        private SettingsScreen _scene;
        private UiScreenHost _host;
        private Transform _canvas;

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
        public IEnumerator AHostSetFromCodeBeforeTheFirstEnable_IsShownWhenTheScreenOpens()
        {
            yield return Load();
            SettingsHost other = NewHost("other");
            other.Model.MasterVolume = 0.3f;

            SettingsScreen copy = InstantiateInactive();
            copy.Host = other;
            copy.transform.SetParent(_canvas, false); // enables it

            Assert.AreSame(other, copy.Host);
            Assert.AreEqual(0.3f, Master(copy).Value, 0.01f, "the slider shows the other host's value");
        }

        [UnityTest]
        public IEnumerator AHostSetWhileEnabled_MovesTheScreenToTheNewModel()
        {
            yield return Load();
            SettingsHost first = _ui.Host;
            SettingsHost second = NewHost("second");
            second.Model.MasterVolume = 0.8f;

            SettingsScreen screen = _scene;
            Assert.IsTrue(screen.isActiveAndEnabled);
            screen.Host = second;
            Assert.AreEqual(0.8f, Master(screen).Value, 0.01f, "shows the new host at once");

            second.Model.MasterVolume = 0.2f;
            Assert.AreEqual(0.2f, Master(screen).Value, 0.01f, "follows the second model");

            // A sentinel put on the slider without notice: a screen still subscribed to the first model would
            // overwrite it (Show reads the current host), so only a real unsubscribe leaves it alone.
            Master(screen).Slider.SetValueWithoutNotify(Master(screen).Slider.maxValue * 0.7f);
            first.Model.MasterVolume = 0.9f;
            Assert.AreEqual(0.7f, Master(screen).Value, 0.01f, "no longer follows the first");

            // The screen's own controls now write to the second host.
            Master(screen).Slider.value = Master(screen).Slider.maxValue * 0.5f;
            Assert.AreEqual(0.5f, second.Model.MasterVolume, 0.01f);
            Assert.AreEqual(0.9f, first.Model.MasterVolume, 0.01f);

            // Closing and opening again leaves one subscription: no leak from the move.
            screen.gameObject.SetActive(false);
            first.Model.MasterVolume = 0.1f;
            second.Model.MasterVolume = 0.4f;
            screen.gameObject.SetActive(true);
            Assert.AreEqual(0.4f, Master(screen).Value, 0.01f);
            Master(screen).Slider.SetValueWithoutNotify(Master(screen).Slider.maxValue * 0.7f);
            first.Model.MasterVolume = 0.6f;
            Assert.AreEqual(0.7f, Master(screen).Value, 0.01f, "still not following the first after a re-enable");
        }

        [UnityTest]
        public IEnumerator NullWhileEnabled_LogsAnError_AndKeepsTheHost()
        {
            yield return Load();
            SettingsHost before = _scene.Host;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("SettingsScreen.Host.*null"));
            _scene.Host = null;
            Assert.AreSame(before, _scene.Host);
        }

        [UnityTest]
        public IEnumerator UiScreenHostSettings_SetFromCode_DecidesReducedMotion()
        {
            yield return Load();
            Assert.AreSame(_ui.Host, _host.Settings, "the scene's own link is readable");

            SettingsHost off = NewHost("off");
            SettingsHost on = NewHost("on");
            on.Model.ReducedMotion = true;

            _host.Settings = off;
            SettingsScreen moving = InstantiateOnCanvas();
            Assert.Less(moving.GetComponent<CanvasGroup>().alpha, 1f, "with Reduced motion off the screen fades in");

            _host.Settings = on;
            Assert.AreSame(on, _host.Settings);
            SettingsScreen still = InstantiateOnCanvas();
            Assert.AreEqual(1f, still.GetComponent<CanvasGroup>().alpha, "with it on the screen is there at once");
        }

        // ---------- helpers ----------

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
            _scene = Object.FindAnyObjectByType<SettingsScreen>();
            _host = Object.FindAnyObjectByType<UiScreenHost>();
            _canvas = _scene.transform.parent;
            for (int i = 0; i < 30; i++) yield return null;
        }

        private SettingsHost NewHost(string name)
        {
            var go = new GameObject("Settings Host " + name);
            go.SetActive(false); // inactive first, so Awake does not open the player's real settings file
            var host = go.AddComponent<SettingsHost>();
            host.Open(Path.Combine(_folder, name + ".json"));
            go.SetActive(true);
            return host;
        }

        // A copy of the scene's screen that has not been enabled: under an inactive holder.
        private SettingsScreen InstantiateInactive()
        {
            var holder = new GameObject("Holder", typeof(RectTransform));
            holder.SetActive(false);
            holder.transform.SetParent(_canvas, false);
            return Object.Instantiate(_scene.gameObject, holder.transform).GetComponent<SettingsScreen>();
        }

        private SettingsScreen InstantiateOnCanvas() =>
            Object.Instantiate(_scene.gameObject, _canvas).GetComponent<SettingsScreen>();

        private static UiSliderField Master(SettingsScreen screen)
        {
            FieldInfo info = typeof(SettingsScreen).GetField("_master", BindingFlags.Instance | BindingFlags.NonPublic);
            return (UiSliderField)info.GetValue(screen);
        }
    }
}
