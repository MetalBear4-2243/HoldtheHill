using HoldTheHill.Features.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// The Settings panel with the volume sliders: makes the <see cref="VolumeSettingsPanel"/> prefab,
    /// puts a Settings button between Play and Quit on the home title page and between Restart and
    /// Home in the pause menu, and places one copy of the prefab behind each. The home and run-frame
    /// builders call the two Ensure methods too, so a full rebuild keeps them.
    /// </summary>
    /// <remarks>Safe to run again: each piece is added only when missing.</remarks>
    internal static class SettingsMenuBuilder
    {
        internal const string PrefabPath = "Assets/_Game/Features/UI/Prefabs/VolumeSettingsPanel.prefab";
        private const string HomeScenePath = "Assets/_Game/Scenes/Home.unity";
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";
        private const string BootstrapScenePath = "Assets/_Game/Scenes/Bootstrap.unity";

        private const int RowFontSize = 32;
        // Opaque: over the bright map a see-through backdrop let the pause buttons show through.
        private static readonly Color PanelColor = new Color(0.05f, 0.07f, 0.06f, 1f);
        private static readonly Color TrackColor = new Color(0.25f, 0.25f, 0.28f, 1f);
        private static readonly Color FillColor = new Color(0.55f, 0.8f, 0.45f, 1f);
        private static readonly Vector2 SliderSize = new Vector2(520f, 36f);

        [MenuItem("Tools/Hold the Hill/Alpha/Add Settings Menu (Volume Sliders)")]
        private static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            int layer = LayerMask.NameToLayer("UI");
            EnsurePrefab();

            Scene home = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
            EnsureHomeSettings(home, layer);
            EditorSceneManager.MarkSceneDirty(home);
            EditorSceneManager.SaveScene(home);

            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            EnsurePauseSettings(ui, layer);
            EditorSceneManager.MarkSceneDirty(ui);
            EditorSceneManager.SaveScene(ui);

            ReportAfterReload();
            EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
        }

        /// <summary>Entry point for a batch run: <c>-executeMethod HoldTheHill.EditorTools.SettingsMenuBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            Build();
        }

        /// <summary>Settings button on the title page, between Play and Quit, opening its own page.</summary>
        internal static void EnsureHomeSettings(Scene scene, int layer)
        {
            HomeScreen screen = AlphaRunFrameBuilder.FindInScene<HomeScreen>(scene);
            if (screen == null)
            {
                Debug.LogError("The Home scene has no HomeScreen; build the home screen first.");
                return;
            }

            var so = new SerializedObject(screen);
            var titlePage = (GameObject)so.FindProperty("_titlePage").objectReferenceValue;
            var quit = (Button)so.FindProperty("_quit").objectReferenceValue;

            SerializedProperty settingsButton = so.FindProperty("_settings");
            if (settingsButton.objectReferenceValue == null)
            {
                Button settings = AlphaRunFrameBuilder.MakeButton(titlePage.transform, "Settings", UiStrings.Settings, layer);
                AlphaRunFrameBuilder.Anchor((RectTransform)settings.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), AlphaRunFrameBuilder.MenuButtonSize);
                settings.transform.SetSiblingIndex(quit.transform.GetSiblingIndex());
                settingsButton.objectReferenceValue = settings;
            }

            // Quit moves down one row to make room.
            AlphaRunFrameBuilder.Anchor((RectTransform)quit.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -220f), AlphaRunFrameBuilder.MenuButtonSize);

            SerializedProperty page = so.FindProperty("_settingsPage");
            if (page.objectReferenceValue == null)
            {
                VolumeSettingsPanel panel = PlacePanel(screen.transform);
                page.objectReferenceValue = panel;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Settings button in the pause panel, between Restart and Home, opening the panel over it.</summary>
        internal static void EnsurePauseSettings(Scene scene, int layer)
        {
            PauseMenu menu = AlphaRunFrameBuilder.FindInScene<PauseMenu>(scene);
            if (menu == null)
            {
                Debug.LogError("The UI scene has no PauseMenu; build the run frame first.");
                return;
            }

            var so = new SerializedObject(menu);
            var pausePanel = (GameObject)so.FindProperty("_panel").objectReferenceValue;
            var home = (Button)so.FindProperty("_home").objectReferenceValue;

            SerializedProperty settingsButton = so.FindProperty("_settings");
            if (settingsButton.objectReferenceValue == null)
            {
                Button settings = AlphaRunFrameBuilder.MakeButton(pausePanel.transform, "Settings", UiStrings.Settings, layer);
                AlphaRunFrameBuilder.Anchor((RectTransform)settings.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), AlphaRunFrameBuilder.MenuButtonSize);
                settings.transform.SetSiblingIndex(home.transform.GetSiblingIndex());
                settingsButton.objectReferenceValue = settings;
            }

            // Home moves down one row to make room.
            AlphaRunFrameBuilder.Anchor((RectTransform)home.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), AlphaRunFrameBuilder.MenuButtonSize);

            SerializedProperty panelProp = so.FindProperty("_settingsPanel");
            if (panelProp.objectReferenceValue == null)
            {
                // Last child of the pause panel, so it draws over (and blocks) the pause buttons.
                VolumeSettingsPanel panel = PlacePanel(pausePanel.transform);
                panel.transform.SetAsLastSibling();
                panelProp.objectReferenceValue = panel;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // A hidden copy of the prefab under the parent, linked to the prefab.
        private static VolumeSettingsPanel PlacePanel(Transform parent)
        {
            GameObject prefab = EnsurePrefab();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.SetActive(false);
            return instance.GetComponent<VolumeSettingsPanel>();
        }

        private static GameObject EnsurePrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null)
            {
                KeepBackdropColor();
                return existing;
            }

            int layer = LayerMask.NameToLayer("UI");
            var root = new GameObject("Volume Settings", typeof(RectTransform));
            root.layer = layer;
            AlphaRunFrameBuilder.Stretch((RectTransform)root.transform, Vector2.zero);

            // A full-screen backdrop that also catches clicks meant for whatever is underneath.
            Image backdrop = root.AddComponent<Image>();
            backdrop.color = PanelColor;

            TextMeshProUGUI title = AlphaRunFrameBuilder.MakeText(root.transform, "Title", UiStrings.Settings,
                AlphaRunFrameBuilder.TitleFontSize, TextAlignmentOptions.Center, layer);
            AlphaRunFrameBuilder.Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(900f, 90f));

            (Slider master, TMP_Text masterValue) = MakeRow(root.transform, "Master", UiStrings.MasterVolume, 80f, layer);
            (Slider music, TMP_Text musicValue) = MakeRow(root.transform, "Music", UiStrings.MusicVolume, -20f, layer);
            (Slider sfx, TMP_Text sfxValue) = MakeRow(root.transform, "Sound Effects", UiStrings.SfxVolume, -120f, layer);

            Button back = AlphaRunFrameBuilder.MakeButton(root.transform, "Back", UiStrings.Back, layer);
            AlphaRunFrameBuilder.Anchor((RectTransform)back.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -260f), AlphaRunFrameBuilder.MenuButtonSize);

            // Up and down move between the sliders and Back; left and right change a slider.
            LinkVertical(master, music, sfx, back);

            VolumeSettingsPanel panel = root.AddComponent<VolumeSettingsPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("_master").objectReferenceValue = master;
            so.FindProperty("_music").objectReferenceValue = music;
            so.FindProperty("_sfx").objectReferenceValue = sfx;
            so.FindProperty("_masterValue").objectReferenceValue = masterValue;
            so.FindProperty("_musicValue").objectReferenceValue = musicValue;
            so.FindProperty("_sfxValue").objectReferenceValue = sfxValue;
            so.FindProperty("_back").objectReferenceValue = back;
            so.ApplyModifiedPropertiesWithoutUndo();

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PrefabPath));
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"Made {PrefabPath}.");
            return saved;
        }

        // The backdrop colour is the builder's, also on a prefab made by an earlier run.
        private static void KeepBackdropColor()
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            Image backdrop = contents.GetComponent<Image>();
            if (backdrop != null && backdrop.color != PanelColor)
            {
                backdrop.color = PanelColor;
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
            }

            PrefabUtility.UnloadPrefabContents(contents);
        }

        // One row: the name on the left, the slider in the middle, the percentage on the right.
        private static (Slider, TMP_Text) MakeRow(Transform parent, string name, string label, float y, int layer)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.layer = layer;
            row.transform.SetParent(parent, worldPositionStays: false);
            AlphaRunFrameBuilder.Anchor((RectTransform)row.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(1000f, 64f));

            TextMeshProUGUI nameText = AlphaRunFrameBuilder.MakeText(row.transform, "Label", label, RowFontSize, TextAlignmentOptions.MidlineRight, layer);
            AlphaRunFrameBuilder.Anchor(nameText.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(240f, 64f));

            Slider slider = MakeSlider(row.transform, layer);
            AlphaRunFrameBuilder.Anchor((RectTransform)slider.transform, new Vector2(0.5f, 0.5f), new Vector2(20f, 0f), SliderSize);

            TextMeshProUGUI value = AlphaRunFrameBuilder.MakeText(row.transform, "Value", "100%", RowFontSize, TextAlignmentOptions.MidlineLeft, layer);
            AlphaRunFrameBuilder.Anchor(value.rectTransform, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(140f, 64f));

            return (slider, value);
        }

        // Unity's standard slider (track, fill, knob) from the built-in UI sprites.
        private static Slider MakeSlider(Transform parent, int layer)
        {
            var resources = new DefaultControls.Resources
            {
                standard = AlphaRunFrameBuilder.BuiltinSprite("UI/Skin/UISprite.psd"),
                background = AlphaRunFrameBuilder.BuiltinSprite("UI/Skin/Background.psd"),
                knob = AlphaRunFrameBuilder.BuiltinSprite("UI/Skin/Knob.psd"),
            };

            GameObject go = DefaultControls.CreateSlider(resources);
            go.name = "Slider";
            go.transform.SetParent(parent, worldPositionStays: false);
            foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = layer;
            }

            var slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;

            go.transform.Find("Background").GetComponent<Image>().color = TrackColor;
            go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = FillColor;
            ((RectTransform)go.transform.Find("Handle Slide Area/Handle")).sizeDelta = new Vector2(36f, 0f);
            return slider;
        }

        private static void LinkVertical(params Selectable[] order)
        {
            for (int i = 0; i < order.Length; i++)
            {
                Navigation nav = order[i].navigation;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = i > 0 ? order[i - 1] : null;
                nav.selectOnDown = i < order.Length - 1 ? order[i + 1] : null;
                if (order[i] is Slider)
                {
                    // Left and right stay with the slider so the arrow keys change the volume.
                    nav.selectOnLeft = null;
                    nav.selectOnRight = null;
                }

                order[i].navigation = nav;
            }
        }

        // Opens the saved scenes again and says what they hold, so a batch log shows the truth.
        private static void ReportAfterReload()
        {
            Scene home = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
            HomeScreen screen = AlphaRunFrameBuilder.FindInScene<HomeScreen>(home);
            string homeReport = screen == null ? "no HomeScreen" : Describe(new SerializedObject(screen), "_settings", "_settingsPage");

            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            PauseMenu menu = AlphaRunFrameBuilder.FindInScene<PauseMenu>(ui);
            string pauseReport = menu == null ? "no PauseMenu" : Describe(new SerializedObject(menu), "_settings", "_settingsPanel");

            Debug.Log($"Settings menu: prefab = {(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null ? "yes" : "MISSING")}, home {homeReport}, pause {pauseReport}");
        }

        private static string Describe(SerializedObject so, string button, string panel)
        {
            Object b = so.FindProperty(button).objectReferenceValue;
            Object p = so.FindProperty(panel).objectReferenceValue;
            return $"button = {(b != null ? b.name : "MISSING")}, panel = {(p != null ? p.name : "MISSING")}";
        }
    }
}
