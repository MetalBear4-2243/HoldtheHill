using System.Collections;
using System.IO;
using Nilly.GameUiKit.UGui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// Screenshots of a toast over the Settings screen at the six window sizes, and over a popup, for
    /// <c>tools\shot_check.py</c> and for looking at; plus the one check that needs real pixels: a toast draws
    /// above a popup's copy, which is made as a later sibling. Runs only in a windowed Editor started with
    /// <c>-bakeoffCapture &lt;folder&gt;</c>.
    /// </summary>
    public class UiToastsCapture : InputTestFixture
    {
        private const string Line = "No game in this demo yet.";

        private UGuiDriver _ui;
        private Gamepad _pad;
        private string _folder;
        private UiScreenHost _host;
        private UiToasts _toasts;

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
        public IEnumerator ToastOverSettings(
            [Values("1280x720", "1920x1080", "2560x1440", "1024x768", "2400x1080", "660x380")] string size)
        {
            Shots.RequireCaptureRun();
            string[] parts = size.Split('x');
            yield return Open(int.Parse(parts[0]), int.Parse(parts[1]));

            _host.Toast(Line);
            yield return WaitSettled();

            yield return Shoot("toast");
        }

        [UnityTest]
        public IEnumerator ToastOverAPopupCopy(
            [Values("1280x720", "660x380")] string size)
        {
            Shots.RequireCaptureRun();
            string[] parts = size.Split('x');
            yield return Open(int.Parse(parts[0]), int.Parse(parts[1]));

            // The toast on its own: what its pixels look like when nothing is over it.
            _host.Toast(Line);
            yield return WaitSettled();
            yield return new WaitForEndOfFrame();
            Texture2D alone = ScreenCapture.CaptureScreenshotAsTexture();
            Rect box = ToastBox();

            // Wait it out, then ask two questions: the second one is on a copy, made as a later sibling.
            yield return WaitUntil(() => _toasts.Current == null, 4f);
            UiPopup popup = Object.FindAnyObjectByType<UiPopup>(FindObjectsInactive.Include);
            popup.Show("Leave the colony?", "Stay", "Leave", null);
            UiPopup copy = popup.Show("Sell the tower?", "Keep", "Sell", null);
            Assert.AreNotSame(popup, copy);
            yield return Tap(_pad.buttonEast); // the first answers; the copy takes its turn
            yield return WaitUntil(() => copy.Screen.IsTop && Mathf.Approximately(copy.GetComponent<CanvasGroup>().alpha, 1f), 3f);
            Assert.IsFalse(popup.gameObject.activeSelf);

            _host.Toast(Line);
            yield return WaitSettled();
            yield return new WaitForEndOfFrame();
            Texture2D over = ScreenCapture.CaptureScreenshotAsTexture();

            yield return Shoot("toast-over-popup");

            // The panel is see-through, so its fill changes with what is behind it; the text is opaque cream. Under the
            // popup's 50% black overlay it would come out half as bright and none would be exactly cream.
            int before = Cream(alone, box);
            int after = Cream(over, box);
            Object.Destroy(alone);
            Object.Destroy(over);
            Assert.Greater(before, 20, "the toast's text is cream on its own");
            Assert.AreEqual(before, after, "cream pixels in the toast with a popup copy showing: the popup's overlay must not draw over the toast");
        }

        // How many pixels in the box are exactly the skin's text colour (#FFF1D6).
        private static int Cream(Texture2D shot, Rect box)
        {
            var cream = new Color32(0xFF, 0xF1, 0xD6, 0xFF);
            int count = 0;
            for (int y = Mathf.FloorToInt(box.yMin); y < Mathf.CeilToInt(box.yMax); y++)
            {
                for (int x = Mathf.FloorToInt(box.xMin); x < Mathf.CeilToInt(box.xMax); x++)
                {
                    Color32 pixel = shot.GetPixel(x, y);
                    if (pixel.r == cream.r && pixel.g == cream.g && pixel.b == cream.b) count++;
                }
            }

            return count;
        }

        // The toast's panel in screen pixels from the bottom left (the order a texture reads in).
        private Rect ToastBox()
        {
            var corners = new Vector3[4];
            ((RectTransform)Find("ToastPanel")).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private Transform Find(string name)
        {
            foreach (Transform child in _toasts.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }

            throw new MissingReferenceException("The toast layer has no child named " + name + ".");
        }

        private IEnumerator Open(int width, int height)
        {
            _ui = new UGuiDriver();
            _ui.RequireScene();
            yield return Shots.SetWindow(width, height);
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                _ui.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return null;
            _ui.Bind();

            _folder = Path.Combine(Path.GetTempPath(), "game-ui-kit-tests", Path.GetRandomFileName());
            Directory.CreateDirectory(_folder);
            _ui.Host.Open(Path.Combine(_folder, SettingsFile.FileName));
            yield return WaitUntil(() => _ui.IsSettled, 2f);

            _host = Object.FindAnyObjectByType<UiScreenHost>();
            _toasts = Object.FindAnyObjectByType<UiToasts>(FindObjectsInactive.Include);
            Assert.IsNotNull(_toasts, "a toast layer in the scene");
        }

        private IEnumerator WaitSettled() =>
            WaitUntil(() => Mathf.Approximately(_toasts.GetComponent<CanvasGroup>().alpha, 1f), 2f);

        // Saves toast/<state>-<width>x<height>.png, with the toast's text as the cream box.
        private IEnumerator Shoot(string state)
        {
            yield return null;
            Rect panel = ToastBox();
            var corners = new Vector3[4];
            ((RectTransform)Find("ToastLabel")).GetWorldCorners(corners);
            var cream = new Rect(corners[0].x, Screen.height - corners[2].y, corners[2].x - corners[0].x, corners[2].y - corners[0].y);
            Assert.IsTrue(new Rect(0, 0, Screen.width, Screen.height).Contains(panel.min) &&
                          new Rect(0, 0, Screen.width, Screen.height).Contains(panel.max - Vector2.one * 0.01f),
                $"{state}: the toast at {panel} is outside the {Screen.width}x{Screen.height} window");
            yield return Shots.Capture($"toast/{state}-{Screen.width}x{Screen.height}", _ui.Scale, cream);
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

        private static IEnumerator WaitUntil(System.Func<bool> condition, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), "timed out");
        }
    }
}
