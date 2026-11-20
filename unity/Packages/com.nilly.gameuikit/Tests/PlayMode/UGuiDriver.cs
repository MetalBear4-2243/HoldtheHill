using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// Reads the uGUI Settings screen the way a player sees it: which GameObjects are active, which
    /// sprites are drawn, where the rectangles are, what the EventSystem has selected.
    /// </summary>
    internal sealed class UGuiDriver : ISettingsDriver
    {
        private UGui.SettingsScreen _screen;
        private Canvas _canvas;
        private CanvasGroup _group;
        private RectTransform _panel;
        private readonly Vector3[] _corners = new Vector3[4];

        public UGuiDriver(string scenePath = "Assets/Bakeoff/UGui.unity") => ScenePath = scenePath;

        public string ScenePath { get; }

        /// <summary>
        /// Ignores the calling test when the scene file is not in this project. The kit's PlayMode tests run
        /// on this repo's bake-off scenes; a game that copies the package has none, and its tests skip.
        /// </summary>
        public static void RequireScene(string path)
        {
            if (!File.Exists(path)) Assert.Ignore("No " + path + " in this project");
        }

        /// <summary><see cref="RequireScene(string)"/> for this driver's scene.</summary>
        public void RequireScene() => RequireScene(ScenePath);

        public SettingsHost Host { get; private set; }

        public void Bind()
        {
            _screen = Object.FindAnyObjectByType<UGui.SettingsScreen>(FindObjectsInactive.Include);
            if (_screen == null) throw new MissingReferenceException("No uGUI SettingsScreen in the scene.");

            Host = Object.FindAnyObjectByType<SettingsHost>(FindObjectsInactive.Include);
            if (Host == null) throw new MissingReferenceException("No SettingsHost in the scene.");

            _canvas = _screen.GetComponentInParent<Canvas>(true).rootCanvas;
            _group = _screen.GetComponent<CanvasGroup>();
            _panel = (RectTransform)Find(Ids.Panel);
        }

        public void Open() => _screen.Open();

        public bool IsOpen => _screen.gameObject.activeInHierarchy;

        public bool IsSettled => IsOpen && Mathf.Approximately(PanelOpacity, 1f) && Mathf.Approximately(_panel.anchoredPosition.y, 0f);

        public float PanelOpacity => IsOpen && _group != null ? _group.alpha : 0f;

        // Read from the stack, not the object: the popup stays active while it plays its close motion
        // (plan, risks: "popup motion breaks the timing three scenarios assume").
        public bool IsDialogOpen
        {
            get
            {
                Transform dialog = Find(Ids.Dialog);
                return dialog != null && dialog.GetComponent<UGui.UiScreen>().IsOpen;
            }
        }

        public int ActiveTab
        {
            get
            {
                string[] pages = { "PageAudio", "PageDisplay", "PageGameplay", "PageAccessibility" };
                for (int i = 0; i < pages.Length; i++)
                {
                    Transform page = Find(pages[i]);
                    if (page != null && page.gameObject.activeInHierarchy) return i;
                }

                return -1;
            }
        }

        public string Focused
        {
            get
            {
                EventSystem events = EventSystem.current;
                GameObject selected = events != null ? events.currentSelectedGameObject : null;
                for (Transform t = selected != null ? selected.transform : null; t != null; t = t.parent)
                {
                    if (Ids.Focusable.Contains(t.name)) return t.name;
                }

                return null;
            }
        }

        public bool FocusBracketsShown => CountBrackets() > 0;

        public int Highlights
        {
            get
            {
                int hover = 0;
                foreach (Image image in _canvas.GetComponentsInChildren<Image>(false))
                {
                    Sprite shown = image.overrideSprite;
                    if (image.enabled && shown != null && shown.name.EndsWith("Hover")) hover++;
                }

                return hover + CountBrackets();
            }
        }

        public bool IsChecked(string id)
        {
            Transform check = FindUnder(Require(id), "Check");
            if (check == null || !check.gameObject.activeInHierarchy) return false;

            var graphic = check.GetComponent<Graphic>();
            return graphic != null && graphic.enabled && graphic.canvasRenderer.GetAlpha() > 0.5f;
        }

        public string ValueText(string id)
        {
            Transform value = FindUnder(Require(id), "Value");
            return value != null ? value.GetComponent<TMP_Text>().text : null;
        }

        public string Sprite(string id)
        {
            Sprite shown = Require(id).GetComponent<Image>().overrideSprite;
            return shown != null ? shown.name : null;
        }

        public string ArrowSprite(string id)
        {
            Sprite shown = Require(id).GetComponent<UGui.UiStepperArrow>().Arrow.overrideSprite;
            return shown != null ? shown.name : null;
        }

        public Rect ScreenRect(string id) => RectOf((RectTransform)Require(id));

        public Rect LabelScreenRect(string id) => RectOf((RectTransform)FindUnder(Require(id), "Label"));

        public IReadOnlyList<string> ShownControls
        {
            get
            {
                var shown = new List<string>();
                var all = new List<string>(Ids.Tabs);
                foreach (string[] rows in Ids.Rows) all.AddRange(rows);
                all.Add(Ids.Reset);
                all.Add(Ids.Back);
                foreach (string id in all)
                {
                    Transform control = Find(id);
                    if (control != null && control.gameObject.activeInHierarchy) shown.Add(id);
                }

                return shown;
            }
        }

        public int Scale => Mathf.RoundToInt(_canvas.scaleFactor);

        private int CountBrackets()
        {
            int count = 0;
            foreach (Image image in _canvas.GetComponentsInChildren<Image>(false))
            {
                if (image.name == "FocusRing" && image.enabled && image.canvasRenderer.GetAlpha() > 0.5f) count++;
            }

            return count;
        }

        // An overlay canvas draws in screen pixels, so world corners are already screen positions.
        private Rect RectOf(RectTransform rect)
        {
            rect.GetWorldCorners(_corners);
            return Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y);
        }

        private Transform Require(string id)
        {
            Transform found = Find(id);
            if (found == null) throw new MissingReferenceException("The uGUI screen has no control named " + id + ".");
            return found;
        }

        private Transform Find(string id) => FindUnder(_canvas.transform, id);

        private static Transform FindUnder(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child != root && child.name == name) return child;
            }

            return null;
        }
    }
}
