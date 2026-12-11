using System.Collections.Generic;
using System.IO;
using Nilly.GameUiKit;
using Nilly.GameUiKit.EditorTools;
using Nilly.GameUiKit.UGui;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Makes the uGUI Settings screen, laid out from <c>docs\bakeoff\SPEC.md</c>: the widget prefabs, the
/// popup and the Settings screen as prefabs that nest them, and the kit root a scene holds.
/// uGUI has no layout file, so this script is the layout; the prefabs are its output.
/// </summary>
/// <remarks>
/// Positions are layout units from the top-left corner of the parent, as in the spec's table.
///
/// Each prefab is built inside its existing file (find or create): every object, component and nested
/// instance the builder asks for is found by name and kind and reused, so the file keeps its ids and a
/// rerun leaves it byte-identical. Saving a prefab made from new keeps the ids only of objects with unique
/// names, and gives repeated nested instances new ones (milestone 2 ledger, step 5). A reused nested
/// instance is reverted first, then set up again; whatever the builder no longer asks for is deleted.
/// One trap: a value the builder used to set on a reused object and no longer sets keeps its old value,
/// so set it back to its default rather than deleting the line.
/// Hand edits to a prefab are lost on the next run (ruling 61): change the numbers here.
/// </remarks>
public static class UGuiSettingsBuilder
{
    public const string PrefabFolder = "Packages/com.nilly.gameuikit/Prefabs";
    public const string ButtonPrefabPath = PrefabFolder + "/Button.prefab";
    public const string TabPrefabPath = PrefabFolder + "/Tab.prefab";
    public const string SliderRowPrefabPath = PrefabFolder + "/SliderRow.prefab";
    public const string ToggleRowPrefabPath = PrefabFolder + "/ToggleRow.prefab";
    public const string StepperRowPrefabPath = PrefabFolder + "/StepperRow.prefab";
    public const string PopupPrefabPath = PrefabFolder + "/Popup.prefab";
    public const string ToastsPrefabPath = PrefabFolder + "/Toasts.prefab";
    public const string SettingsScreenPrefabPath = PrefabFolder + "/SettingsScreen.prefab";

    private const float RowHeight = 20f;
    private const float RowPitch = 24f;
    private const float RowWidth = 384f;
    private const float TextTop = 5f; // body text starts this far below the top of its row or button
    private const float ButtonWidth = 72f; // the prefab's own width; an instance sets its own
    private const float ToastHeight = 20f;
    private const int ToastSortingOrder = 10; // above everything else under the kit canvas
    private const float TabWidth = 93f;
    private const float TabPitch = 97f;

    private static UiSkin s_skin;
    private static TMP_FontAsset s_font;

    /// <summary>
    /// Writes the kit's prefabs, baked with the default skin (Hold the Hill) so a prefab looks right when
    /// opened: the widgets first, then the popup and the Settings screen, which nest them.
    /// </summary>
    public static void BuildPrefabs()
    {
        s_skin = UiSkinBuilder.Load(UiSkinBuilder.HoldTheHillAsset);
        s_font = s_skin.Font;
        BuildPrefabEnvironment();

        BuildPrefab(ButtonPrefabPath, "Button", null, FillButton);
        BuildPrefab(TabPrefabPath, "Tab", ButtonPrefabPath, FillTab);
        BuildPrefab(SliderRowPrefabPath, "SliderRow", null, FillSliderRow);
        BuildPrefab(ToggleRowPrefabPath, "ToggleRow", null, FillToggleRow);
        BuildPrefab(StepperRowPrefabPath, "StepperRow", null, FillStepperRow);
        BuildPrefab(PopupPrefabPath, "Popup", null, FillPopup);
        BuildPrefab(ToastsPrefabPath, "Toasts", null, FillToasts);
        BuildPrefab(SettingsScreenPrefabPath, "SettingsScreen", null, FillSettingsScreen);
    }

    public const string PrefabEnvironmentPath = "Packages/com.nilly.gameuikit/Prefabs/PrefabEnvironment.unity";

    // The scene Prefab Mode opens UI prefabs in: one canvas at the kit's 32 pixels per unit. Unity's own
    // environment uses 100, which draws every 9-slice border about three times too thick (ledger, step 4).
    // Written only when missing: a scene built from nothing gets new file ids every time.
    private static void BuildPrefabEnvironment()
    {
        if (!File.Exists(PrefabEnvironmentPath))
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            var canvasObject = new GameObject("Canvas (Kit Environment)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)) { layer = 5 };
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.referencePixelsPerUnit = 32f;
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, PrefabEnvironmentPath);
            Debug.Log("[Kit] wrote " + PrefabEnvironmentPath);
        }

        var environment = KitEditorAssets.Require<SceneAsset>(PrefabEnvironmentPath);
        if (EditorSettings.prefabUIEnvironment != environment)
        {
            EditorSettings.prefabUIEnvironment = environment; // ProjectSettings\EditorSettings.asset, named in the plan
            AssetDatabase.SaveAssets();
        }
    }

    // ---------- the kit root, in a scene ----------

    /// <summary>
    /// The kit root of a bake-off scene: the canvas with the input mode and the screen host, an instance of
    /// the Settings screen and one of the popup, which asks the Reset question. The screen's links to the scene (the settings,
    /// the canvas scaler, the popup) are overrides on its instance. A skin other than Hold the Hill is set on the instances as
    /// overrides too, until the skin is swapped at run time (milestone 2, step 7).
    /// </summary>
    public static void Build(SettingsHost host, UiSkin skin)
    {
        s_skin = skin;
        s_font = skin.Font;
        ForgetClaims();

        var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UiPixelCanvasScaler)) { layer = 5 };
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.referencePixelsPerUnit = 32f;

        Fields(canvasObject.AddComponent<UiInputMode>(),
            ("_navigate", Action("Navigate")), ("_submit", Action("Submit")), ("_cancel", Action("Cancel")),
            ("_previousTab", Action("PreviousTab")), ("_nextTab", Action("NextTab")),
            ("_point", Action("Point")), ("_click", Action("Click")));

        // The one reader of Back and the tab actions. Settings is the only screen here, so Back closes it.
        Fields(canvasObject.AddComponent<UiScreenHost>(),
            ("_cancel", Action("Cancel")), ("_previousTab", Action("PreviousTab")), ("_nextTab", Action("NextTab")),
            ("_settings", host), ("_backClosesRoot", true));

        // The flat background is the camera's clear colour. A tinted Image is not exact in a linear-colour
        // project: #2A1D14 came out as #2A1C16 (ledger, step 7 findings).
        Camera.main.backgroundColor = skin.Background;

        GameObject screen = NewInstance(SettingsScreenPrefabPath, canvasObject.transform, "SettingsScreen");
        GameObject popup = NewInstance(PopupPrefabPath, canvasObject.transform, "ResetPopup");
        popup.SetActive(false); // the prefab is left showing, so it looks right when opened

        // Last under the canvas; its own sorting order, not its place among the siblings, keeps it above the popups.
        GameObject toasts = NewInstance(ToastsPrefabPath, canvasObject.transform, "Toasts");
        Fields(canvasObject.GetComponent<UiScreenHost>(), ("_toasts", toasts.GetComponent<UiToasts>()));

        Fields(screen.GetComponent<SettingsScreen>(), ("_host", host),
            ("_scaler", canvasObject.GetComponent<UiPixelCanvasScaler>()), ("_resetPopup", popup.GetComponent<UiPopup>()));

        if (skin != UiSkinBuilder.Load(UiSkinBuilder.HoldTheHillAsset))
        {
            Reskin(screen);
            Reskin(popup);
            Reskin(toasts);
        }

        RecordInstances(canvasObject);
    }

    // ---------- the screens ----------

    // The Settings screen: title, four tabs over four pages of rows, Reset and Back. Its links to the
    // scene (_host, _scaler, _resetPopup) are left empty here and set on the instance.
    private static void FillSettingsScreen(GameObject root)
    {
        var screenRect = (RectTransform)root.transform;
        Stretch(screenRect);
        var group = Add<CanvasGroup>(root);
        var stack = Add<UiScreen>(root);
        var screen = Add<SettingsScreen>(root);
        var transition = Add<UiTransition>(root);
        AddWindowHitArea(screenRect);

        // The holder is what gets centred on whole units; the panel inside it is what the open transition moves.
        RectTransform holder = NewRect("Holder", screenRect);
        Place(holder, 0f, 0f, 400f, 200f);
        Fields(Add<UiCentreOnGrid>(root), ("_target", holder));

        RectTransform panel = NewRect("Panel", holder);
        Stretch(panel);
        AddImage(panel, "Panel", raycast: true);
        Fields(transition, ("_group", group), ("_panel", panel), ("_skin", s_skin));

        AddText(panel, "Title", "Settings", 20, s_skin.Title, TextAlignmentOptions.TopLeft, 8f, 9f, 200f, 20f);

        RectTransform tabs = NewRect("Tabs", panel);
        Place(tabs, 8f, 32f, RowWidth, RowHeight);
        Add<UiRowGroup>(tabs.gameObject);
        var tabBar = Add<UiTabBar>(tabs.gameObject);
        Fields(tabBar, ("_activeSprite", Sprite("TabActive")), ("_inactiveSprite", Sprite("TabInactive")),
            ("_activeColour", (Color)s_skin.Text), ("_inactiveColour", (Color)s_skin.TextDim));
        ClearTabs(tabBar);

        RectTransform pages = NewRect("Pages", panel);
        Place(pages, 8f, 58f, RowWidth, 100f);

        RectTransform audio = NewPage(pages, "PageAudio");
        UiSliderField master = AddSlider(audio, 0, "MasterVolume", "Master volume", 1f);
        UiSliderField music = AddSlider(audio, 1, "MusicVolume", "Music volume", 0.8f);
        UiSliderField sfx = AddSlider(audio, 2, "SfxVolume", "Effects volume", 0.8f);
        UiToggleField mute = AddToggle(audio, 3, "Muted", "Mute", false);

        RectTransform display = NewPage(pages, "PageDisplay");
        UiToggleField fullscreen = AddToggle(display, 0, "Fullscreen", "Fullscreen", true);
        UiToggleField vsync = AddToggle(display, 1, "VSync", "VSync", true);
        UiStepper uiSize = AddStepper(display, 2, "UiScaleOffset", "UI size", new[] { "Small", "Normal", "Large" }, 1);

        RectTransform gameplay = NewPage(pages, "PageGameplay");
        UiToggleField autoStart = AddToggle(gameplay, 0, "AutoStartWaves", "Auto-start waves", false);
        UiToggleField damageNumbers = AddToggle(gameplay, 1, "ShowDamageNumbers", "Show damage numbers", true);

        RectTransform accessibility = NewPage(pages, "PageAccessibility");
        UiToggleField reducedMotion = AddToggle(accessibility, 0, "ReducedMotion", "Reduced motion", false);
        UiToggleField pauseOnFocusLoss = AddToggle(accessibility, 1, "PauseOnFocusLoss", "Pause on focus loss", true);

        // The tabs come after the pages exist: adding a tab shows or hides its page.
        string[] tabNames = { "Audio", "Display", "Gameplay", "Accessibility" };
        RectTransform[] tabPages = { audio, display, gameplay, accessibility };
        for (int i = 0; i < tabNames.Length; i++)
        {
            UiButton tab = AddButton(TabPrefabPath, tabs, "Tab" + tabNames[i], tabNames[i], i * TabPitch, TabWidth);
            tabBar.AddTab(tab, tabPages[i].gameObject);
        }

        RectTransform divider = NewRect("Divider", panel);
        Place(divider, 8f, 164f, RowWidth, 2f);
        AddImage(divider, "Divider", raycast: false);

        RectTransform buttons = NewRect("Buttons", panel);
        Place(buttons, 8f, 172f, RowWidth, RowHeight);
        Add<UiRowGroup>(buttons.gameObject);
        UiButton reset = AddButton(ButtonPrefabPath, buttons, "Reset", "Reset to defaults", 0f, 120f);
        UiButton back = AddButton(ButtonPrefabPath, buttons, "Back", "Back", 320f, 64f);

        Fields(stack, ("_firstSelected", master.Slider), ("_kind", ScreenKind.Screen));

        Fields(screen, ("_tabs", tabBar),
            ("_master", master), ("_music", music), ("_sfx", sfx), ("_mute", mute),
            ("_fullscreen", fullscreen), ("_vsync", vsync), ("_uiSize", uiSize),
            ("_autoStart", autoStart), ("_damageNumbers", damageNumbers),
            ("_reducedMotion", reducedMotion), ("_pauseOnFocusLoss", pauseOnFocusLoss),
            ("_reset", reset), ("_back", back));
    }

    // A reused tab bar still lists the tabs of the last build; they are added again below.
    private static void ClearTabs(UiTabBar tabBar)
    {
        var serialized = new SerializedObject(tabBar);
        serialized.FindProperty("_tabs").ClearArray();
        serialized.FindProperty("_selectedIndex").intValue = 0;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // The popup: a message and two buttons over the screen under it, which the host makes modal. Its text is
    // set by whoever shows it (UiPopup.Show); the prefab holds the Reset question so it looks right when opened.
    // The prefab is left showing; a scene's instance starts hidden.
    private static void FillPopup(GameObject root)
    {
        var rect = (RectTransform)root.transform;
        Stretch(rect);
        var group = Add<CanvasGroup>(root);
        var stack = Add<UiScreen>(root);
        var transition = Add<UiTransition>(root);

        // 50% black over the whole window: the popup's full-window hit area, taking every press that misses it.
        RectTransform overlay = NewRect("Overlay", rect);
        Stretch(overlay);
        Add<Image>(overlay.gameObject).color = new Color(0f, 0f, 0f, 0.5f);

        // The holder is what gets centred on whole units; the panel inside it is what the open motion moves.
        RectTransform holder = NewRect("PopupHolder", rect);
        Place(holder, 0f, 0f, 260f, 84f);
        Fields(Add<UiCentreOnGrid>(root), ("_target", holder));

        RectTransform panel = NewRect("PopupPanel", holder);
        Stretch(panel);
        AddImage(panel, "Panel", raycast: true);
        Fields(transition, ("_group", group), ("_panel", panel), ("_skin", s_skin));

        TextMeshProUGUI message = AddText(panel, "Message", "Reset all settings to their defaults?", 10, s_skin.Text,
            TextAlignmentOptions.Top, 0f, 12f, 260f, 10f);
        var centred = Add<UiCentredText>(message.gameObject);

        RectTransform buttons = NewRect("Buttons", panel);
        Place(buttons, 54f, 56f, 152f, RowHeight);
        Add<UiRowGroup>(buttons.gameObject);
        UiButton safe = AddButton(ButtonPrefabPath, buttons, "PopupSafe", "Cancel", 0f, ButtonWidth);
        UiButton confirm = AddButton(ButtonPrefabPath, buttons, "PopupConfirm", "Reset", 80f, ButtonWidth);

        Fields(stack, ("_firstSelected", safe.Button), ("_kind", ScreenKind.Popup));
        Fields(Add<UiPopup>(root), ("_message", centred), ("_safe", safe), ("_confirm", confirm));
    }

    // The toast layer: a nested canvas that overrides sorting, set by UiToasts (so it draws above every screen and popup, whatever
    // their sibling order), with no raycaster, no selectable and no graphic that takes a click (ruling 100). The
    // holder is sized and centred by UiToasts for each toast; the prefab is left showing a sample line.
    private static void FillToasts(GameObject root)
    {
        var rect = (RectTransform)root.transform;
        Stretch(rect);
        Add<Canvas>(root); // UiToasts makes it override sorting when it is under the kit canvas
        var group = Add<CanvasGroup>(root);
        group.interactable = false;
        group.blocksRaycasts = false;

        RectTransform holder = NewRect("ToastHolder", rect);
        Place(holder, 112f, UiToasts.TopMargin, 160f, ToastHeight);

        RectTransform panel = NewRect("ToastPanel", holder);
        Stretch(panel);
        AddImage(panel, "Panel", raycast: false);

        TextMeshProUGUI label = AddText(panel, "ToastLabel", "No game in this demo yet.", 10, s_skin.Text,
            TextAlignmentOptions.Top, 0f, TextTop, 160f, 10f);
        Add<UiCentredText>(label.gameObject);

        Fields(Add<UiToasts>(root), ("_sortingOrder", ToastSortingOrder), ("_skin", s_skin), ("_holder", holder), ("_panel", panel), ("_group", group), ("_label", label));
    }

    private static UnityEngine.InputSystem.InputActionReference Action(string name) => KitEditorAssets.Action(name);

    // ---------- widget prefabs ----------

    // A button: the sprite, Unity's Button, the label and the focus brackets. The label and the brackets
    // stretch with the root, so an instance sets only its name, its place and size, and its label text.
    private static void FillButton(GameObject go)
    {
        var root = (RectTransform)go.transform;
        Place(root, 0f, 0f, ButtonWidth, RowHeight);
        Image image = AddImage(root, "Button", raycast: true);

        var button = Add<Button>(go);
        button.transition = Selectable.Transition.None;

        TextMeshProUGUI text = AddText(root, "Label", "Button", 10, s_skin.Text, TextAlignmentOptions.Top, 0f, TextTop, ButtonWidth, 10f);
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = new Vector2(0f, 10f);
        Add<UiCentredText>(text.gameObject);

        AddFocusable(root, go, image, "ButtonHover", -2f, -2f, ButtonWidth + 4f, RowHeight + 4f, "ButtonPressed", text.rectTransform);
        var ring = (RectTransform)root.Find("FocusRing");
        ring.anchorMin = Vector2.zero;
        ring.anchorMax = Vector2.one;
        ring.offsetMin = new Vector2(-2f, -2f);
        ring.offsetMax = new Vector2(2f, 2f);

        Fields(Add<UiButton>(go), ("_label", text));
    }

    // A tab: a variant of the button with the tab sprites, a dim label one unit in from the right edge,
    // and no pressed look (a tab shows its page instead).
    private static void FillTab(GameObject tab)
    {
        Place((RectTransform)tab.transform, 0f, 0f, TabWidth, RowHeight);
        SetSprite(tab.GetComponent<Image>(), Sprite("TabInactive"));

        var label = tab.transform.Find("Label").GetComponent<TextMeshProUGUI>();
        label.text = "Tab";
        label.color = s_skin.TextDim;
        label.rectTransform.sizeDelta = new Vector2(-1f, 10f);

        Fields(tab.GetComponent<UiFocusable>(), ("_hoverSprite", Sprite("TabHover")), ("_pressedSprite", null), ("_label", null));
    }

    // A row: the page's width, with the label on the left at the row's text height.
    private static RectTransform FillRow(GameObject go, string label)
    {
        var row = (RectTransform)go.transform;
        Place(row, 0f, 0f, RowWidth, RowHeight);
        AddText(row, "Label", label, 10, s_skin.Text, TextAlignmentOptions.TopLeft, 8f, TextTop, 184f, 10f);
        return row;
    }

    private static void FillSliderRow(GameObject go)
    {
        RectTransform row = FillRow(go, "Slider");

        // The band takes drags: the track's width, the row's height.
        RectTransform band = NewRect("Slider", row);
        Place(band, 200f, 0f, 140f, RowHeight);
        AddHitArea(band);

        RectTransform track = NewRect("Track", band);
        Place(track, 0f, 4f, 140f, 12f);
        AddImage(track, "Well", raycast: false);

        RectTransform fill = NewRect("Fill", band);
        Place(fill, 3f, 7f, 2f, 6f);
        AddImage(fill, "SliderFill", raycast: false);

        RectTransform handle = NewRect("Handle", band);
        Place(handle, 3f, 3f, 8f, 14f);
        Image handleImage = AddImage(handle, "SliderHandle", raycast: false);

        // What Unity's Slider moves: an invisible thumb whose centre runs over the 126 units the drawn
        // handle's centre can reach. It gives the Slider its drag maths; UiSliderField draws the result.
        RectTransform slide = NewRect("SlideArea", band);
        Place(slide, 7f, 0f, 126f, RowHeight);
        RectTransform thumb = NewRect("Thumb", slide);
        thumb.sizeDelta = new Vector2(8f, 0f);

        var slider = Add<Slider>(band.gameObject);
        slider.handleRect = thumb;
        slider.transition = Selectable.Transition.None;
        slider.wholeNumbers = true;
        slider.minValue = 0f;
        slider.maxValue = 20f; // 5% a step

        TextMeshProUGUI valueText = AddText(row, "Value", string.Empty, 10, s_skin.Text, TextAlignmentOptions.TopRight, 344f, TextTop, 32f, 10f);

        AddFocusable(row, band.gameObject, handleImage, "SliderHandleHover", 198f, 1f, 144f, 18f);

        var field = Add<UiSliderField>(go);
        Fields(field, ("_slider", slider), ("_valueText", valueText), ("_fill", fill), ("_handle", handle));
        field.Value = 1f;
    }

    private static void FillToggleRow(GameObject go)
    {
        RectTransform row = FillRow(go, "Toggle");
        AddHitArea(row); // a click anywhere on the row flips it

        RectTransform box = NewRect("Box", row);
        Place(box, 362f, 3f, 14f, 14f);
        Image boxImage = AddImage(box, "ToggleBox", raycast: false);

        RectTransform check = NewRect("Check", box);
        Stretch(check);
        Image checkImage = AddImage(check, "ToggleCheck", raycast: false);

        var toggle = Add<Toggle>(go);
        toggle.graphic = checkImage;
        toggle.toggleTransition = Toggle.ToggleTransition.None;
        toggle.transition = Selectable.Transition.None;
        toggle.isOn = false;

        AddFocusable(row, go, boxImage, "ToggleBoxHover", 360f, 1f, 18f, 18f);

        Fields(Add<UiToggleField>(go), ("_toggle", toggle));
    }

    // The stepper's 100x20 area starts at row x 276 (ledger ruling 26): arrow, value in a well, arrow.
    // The arrows' hit areas are named Previous and Next here; an instance names them after its row.
    private static void FillStepperRow(GameObject go)
    {
        const float area = 276f;
        RectTransform row = FillRow(go, "Stepper");

        RectTransform well = NewRect("Well", row);
        Place(well, area + 10f, 2f, 80f, 16f);
        AddImage(well, "Well", raycast: false);

        TextMeshProUGUI value = AddText(row, "Value", string.Empty, 10, s_skin.Text, TextAlignmentOptions.Top, area + 10f, TextTop, 80f, 10f);
        var valueText = Add<UiCentredText>(value.gameObject);

        RectTransform previous = AddArrow(row, "Previous", area + 2f, area - 3f, flipped: true);
        RectTransform next = AddArrow(row, "Next", area + 92f, area + 87f, flipped: false);

        var stepper = Add<UiStepper>(go);
        stepper.transition = Selectable.Transition.None;
        Fields(stepper, ("_valueText", valueText), ("_previous", previous), ("_next", next));

        AddFocusable(row, go, null, null, area - 2f, -2f, 104f, RowHeight + 4f);
    }

    // A stepper arrow, 6x9, and its 16x20 hit area. Returns the hit area.
    private static RectTransform AddArrow(RectTransform row, string hitName, float arrowX, float hitX, bool flipped)
    {
        RectTransform arrow = NewRect("Arrow", row);
        Place(arrow, arrowX, 5f, 6f, 9f);
        AddImage(arrow, "Arrow", raycast: false);
        arrow.localScale = Vector3.one;
        if (flipped)
        {
            // Mirrored about its own centre, so it stays where it was placed.
            arrow.pivot = new Vector2(0.5f, 1f);
            arrow.anchoredPosition += new Vector2(3f, 0f);
            arrow.localScale = new Vector3(-1f, 1f, 1f);
        }

        RectTransform hit = NewRect(hitName, row);
        Place(hit, hitX, 0f, 16f, RowHeight);
        AddHitArea(hit);
        Fields(Add<UiStepperArrow>(hit.gameObject), ("_arrow", arrow.GetComponent<Image>()), ("_hoverSprite", Sprite("ArrowHover")));
        return hit;
    }

    // ---------- widget instances ----------

    private static RectTransform NewPage(RectTransform pages, string name)
    {
        RectTransform page = NewRect(name, pages);
        Stretch(page);
        return page;
    }

    // A row instance: its name, its place on the page and its label are its own.
    private static GameObject AddRow(string prefabPath, RectTransform page, int index, string name, string label)
    {
        GameObject row = NewInstance(prefabPath, page, name);
        Place((RectTransform)row.transform, 0f, index * RowPitch, RowWidth, RowHeight);
        row.transform.Find("Label").GetComponent<TMP_Text>().text = label;
        return row;
    }

    private static UiSliderField AddSlider(RectTransform page, int index, string name, string label, float value)
    {
        var field = AddRow(SliderRowPrefabPath, page, index, name, label).GetComponent<UiSliderField>();
        field.Value = value;
        return field;
    }

    private static UiToggleField AddToggle(RectTransform page, int index, string name, string label, bool on)
    {
        var field = AddRow(ToggleRowPrefabPath, page, index, name, label).GetComponent<UiToggleField>();
        field.IsOn = on;
        return field;
    }

    private static UiStepper AddStepper(RectTransform page, int index, string name, string label, string[] options, int selected)
    {
        GameObject row = AddRow(StepperRowPrefabPath, page, index, name, label);
        row.transform.Find("Previous").name = name + "Previous";
        row.transform.Find("Next").name = name + "Next";
        var stepper = row.GetComponent<UiStepper>();
        stepper.SetOptions(options, selected);
        return stepper;
    }

    // An instance of a button prefab: its name, its place and width and its label are its own.
    private static UiButton AddButton(string prefabPath, RectTransform parent, string name, string label, float x, float width)
    {
        GameObject instance = NewInstance(prefabPath, parent, name);
        Place((RectTransform)instance.transform, x, 0f, width, RowHeight);
        instance.transform.Find("Label").GetComponent<TMP_Text>().text = label;
        return instance.GetComponent<UiButton>();
    }

    // The one highlight of a control: the corner brackets, two units outside the part that takes the
    // input, and the sprite its image shows under the mouse. A button also has a pressed sprite, and
    // its label moves with it.
    private static void AddFocusable(RectTransform parent, GameObject selectable, Image image, string hover,
        float x, float y, float width, float height, string pressed = null, RectTransform label = null)
    {
        RectTransform ring = NewRect("FocusRing", parent);
        Place(ring, x, y, width, height);
        AddImage(ring, "FocusRing", raycast: false);
        ring.gameObject.SetActive(false);
        Fields(Add<UiFocusable>(selectable), ("_focusRing", ring.gameObject), ("_image", image),
            ("_hoverSprite", hover != null ? Sprite(hover) : null),
            ("_pressedSprite", pressed != null ? Sprite(pressed) : null), ("_label", pressed != null ? label : null));
    }

    // ---------- skins on instances (until step 7) ----------

    // Puts the current skin on an instance built in Hold the Hill: every sprite by its file name, every
    // text colour by its role. The changes become overrides once recorded.
    private static void Reskin(GameObject root)
    {
        foreach (Image image in root.GetComponentsInChildren<Image>(true))
        {
            if (image.sprite != null) SetSprite(image, Sprite(image.sprite.name));
        }

        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            text.color = SkinColour(text.color);
        }

        foreach (UiFocusable focusable in root.GetComponentsInChildren<UiFocusable>(true))
        {
            ReskinFields(focusable, "_hoverSprite", "_pressedSprite");
        }

        foreach (UiStepperArrow arrow in root.GetComponentsInChildren<UiStepperArrow>(true))
        {
            ReskinFields(arrow, "_hoverSprite");
        }

        foreach (UiTabBar tabBar in root.GetComponentsInChildren<UiTabBar>(true))
        {
            ReskinFields(tabBar, "_activeSprite", "_inactiveSprite", "_activeColour", "_inactiveColour");
        }
    }

    private static void ReskinFields(Object target, params string[] names)
    {
        var serialized = new SerializedObject(target);
        foreach (string name in names)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null) throw new System.MissingFieldException(target.GetType().Name, name);
            if (property.propertyType == SerializedPropertyType.Color)
            {
                property.colorValue = SkinColour(property.colorValue);
            }
            else if (property.objectReferenceValue is Sprite sprite)
            {
                property.objectReferenceValue = Sprite(sprite.name);
            }
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // A Hold the Hill text colour turned into the same role's colour in the current skin.
    private static Color SkinColour(Color colour)
    {
        Color32 from = colour;
        UiSkin hill = UiSkinBuilder.Load(UiSkinBuilder.HoldTheHillAsset);
        if (Same(from, hill.Text)) return s_skin.Text;
        if (Same(from, hill.TextDim)) return s_skin.TextDim;
        if (Same(from, hill.Title)) return s_skin.Title;
        throw new System.ArgumentException("No skin role has the colour " + from);
    }

    private static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

    // ---------- find or create ----------

    private static readonly HashSet<Object> s_claimed = new HashSet<Object>();
    private static readonly Dictionary<Transform, int> s_nextSibling = new Dictionary<Transform, int>();
    private static bool s_loaded;

    // Builds one prefab inside its file when it exists, from new when it does not. A variant's root is an
    // instance of its base prefab, reverted to the base before the builder sets it up again.
    private static void BuildPrefab(string path, string name, string basePrefab, System.Action<GameObject> fill)
    {
        ForgetClaims();
        s_loaded = File.Exists(path);
        GameObject root;
        if (s_loaded)
        {
            root = PrefabUtility.LoadPrefabContents(path);
            if (basePrefab != null) PrefabUtility.RevertPrefabInstance(root, InteractionMode.AutomatedAction);
        }
        else if (basePrefab != null)
        {
            root = (GameObject)PrefabUtility.InstantiatePrefab(KitEditorAssets.Require<GameObject>(basePrefab));
        }
        else
        {
            root = new GameObject(name, typeof(RectTransform)) { layer = 5 };
        }

        root.name = name;
        s_claimed.Add(root);
        fill(root);

        if (!PrefabUtility.IsPartOfPrefabInstance(root)) DeleteUnclaimed(root.transform);
        RecordInstances(root);
        PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
        if (s_loaded) PrefabUtility.UnloadPrefabContents(root);
        else Object.DestroyImmediate(root);
        if (!saved) throw new System.InvalidOperationException("Could not save " + path);
        Debug.Log("[Kit] wrote " + path);
    }

    private static void ForgetClaims()
    {
        s_claimed.Clear();
        s_nextSibling.Clear();
    }

    // A child object: the next unclaimed one of that name under the parent, or a new one.
    private static RectTransform NewRect(string name, Transform parent)
    {
        Transform found = null;
        foreach (Transform child in parent)
        {
            if (child.name == name && !s_claimed.Contains(child.gameObject) && !PrefabUtility.IsPartOfPrefabInstance(child))
            {
                found = child;
                break;
            }
        }

        RectTransform rect;
        if (found != null)
        {
            rect = (RectTransform)found;
        }
        else
        {
            rect = (RectTransform)new GameObject(name, typeof(RectTransform)) { layer = 5 }.transform;
            rect.SetParent(parent, false);
        }

        Claim(rect.gameObject, parent);
        return rect;
    }

    // A nested prefab instance: the unclaimed one of that name and prefab under the parent, reverted to its
    // prefab, or a new one.
    private static GameObject NewInstance(string prefabPath, Transform parent, string name)
    {
        GameObject instance = null;
        foreach (Transform child in parent)
        {
            if (child.name == name && !s_claimed.Contains(child.gameObject)
                && PrefabUtility.IsOutermostPrefabInstanceRoot(child.gameObject)
                && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject) == prefabPath)
            {
                instance = child.gameObject;
                break;
            }
        }

        if (instance != null)
        {
            PrefabUtility.RevertPrefabInstance(instance, InteractionMode.AutomatedAction);
        }
        else
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(KitEditorAssets.Require<GameObject>(prefabPath), parent);
        }

        instance.name = name;
        Claim(instance, parent);
        return instance;
    }

    // A component: the first unclaimed one of that type on the object, or a new one.
    private static T Add<T>(GameObject go) where T : Component
    {
        foreach (T existing in go.GetComponents<T>())
        {
            if (s_claimed.Add(existing)) return existing;
        }

        T added = go.AddComponent<T>();
        s_claimed.Add(added);
        return added;
    }

    // Children keep the order the builder asks for them in.
    private static void Claim(GameObject go, Transform parent)
    {
        s_claimed.Add(go);
        s_nextSibling.TryGetValue(parent, out int index);
        go.transform.SetSiblingIndex(index);
        s_nextSibling[parent] = index + 1;
    }

    // What the builder did not ask for this time. Inside a nested instance nothing is the builder's own,
    // so its objects are left to the instance.
    private static void DeleteUnclaimed(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (!s_claimed.Contains(child.gameObject)) Object.DestroyImmediate(child.gameObject);
            else if (!PrefabUtility.IsPartOfPrefabInstance(child)) DeleteUnclaimed(child);
        }

        foreach (Component component in parent.GetComponents<Component>())
        {
            if (component is Transform || component is CanvasRenderer || s_claimed.Contains(component)) continue;
            Object.DestroyImmediate(component);
        }
    }

    // Changes made through C# setters on a prefab instance only stay as overrides once recorded. Every
    // object of every instance under the root is recorded; one that matches its prefab records nothing.
    private static void RecordInstances(GameObject root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(t)) continue;
            PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            foreach (Component component in t.GetComponents<Component>())
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
        }
    }

    // ---------- primitives ----------

    // Sets serialized fields by name, the way the Inspector would.
    private static void Fields(Object target, params (string Name, object Value)[] fields)
    {
        var serialized = new SerializedObject(target);
        foreach ((string name, object value) in fields)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null) throw new System.MissingFieldException(target.GetType().Name, name);

            switch (value)
            {
                case null: property.objectReferenceValue = null; break;
                case Object reference: property.objectReferenceValue = reference; break;
                case Color colour: property.colorValue = colour; break;
                case int number: property.intValue = number; break;
                case float number: property.floatValue = number; break;
                case bool flag: property.boolValue = flag; break;
                case System.Enum choice: property.intValue = System.Convert.ToInt32(choice); break;
                default: throw new System.ArgumentException(name + " has a value this builder cannot set: " + value);
            }
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // A sprite of the current skin by its slot name, which is also its file name.
    private static Sprite Sprite(string name) => s_skin.GetSprite((UiSkinSlot)System.Enum.Parse(typeof(UiSkinSlot), name));

    // A sliced image when the sprite has a border, a simple one when it has none.
    private static void SetSprite(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
    }

    private static Image AddImage(RectTransform rect, string spriteName, bool raycast)
    {
        var image = Add<Image>(rect.gameObject);
        SetSprite(image, Sprite(spriteName));
        image.raycastTarget = raycast;
        return image;
    }

    // An invisible graphic: uGUI only delivers clicks to something that draws.
    private static void AddHitArea(RectTransform rect)
    {
        Add<Image>(rect.gameObject).color = Color.clear;
    }

    // A screen takes every click in the window (Nilly's pick on ruling 41): an invisible graphic over the whole
    // window, first under the screen's root so everything else draws on top of it.
    private static void AddWindowHitArea(RectTransform screen)
    {
        RectTransform hit = NewRect("HitArea", screen);
        Stretch(hit);
        AddHitArea(hit);
    }

    private static TextMeshProUGUI AddText(RectTransform parent, string name, string value, int size, Color32 colour,
        TextAlignmentOptions alignment, float x, float y, float width, float height)
    {
        RectTransform rect = NewRect(name, parent);
        Place(rect, x, y, width, height);
        var text = Add<TextMeshProUGUI>(rect.gameObject);
        text.font = s_font;
        text.fontSize = size;
        text.color = colour;
        text.alignment = alignment;
        text.text = value;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        return text;
    }
}
