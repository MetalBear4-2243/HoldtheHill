using System.Collections.Generic;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using B = HoldTheHill.EditorTools.AlphaRunFrameBuilder;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// The kingdom page on the home screen, its pieces on the title page (Kingdom button, the chosen
    /// kingdom, a notice line), and the two UI scene pieces (the HUD badge and the result panel's
    /// "joined your colony" line). Runs <see cref="KingdomDataBuilder"/> first.
    /// </summary>
    /// <remarks>
    /// Everything here is builder-owned: each run deletes the objects it made last time and makes
    /// them again, so change this file, not the scenes. <see cref="AlphaHomeAndLevelsBuilder"/> calls
    /// <see cref="WireHome"/> after it builds the home screen, so a Home rebuild keeps the page.
    /// Layout is for the 1920x1080 reference canvas: the kingdom art is 1 px per unit, shown at whole
    /// multiples (crests 3x on tiles, 4x in the panel, wordmark 2x).
    /// </remarks>
    internal static class KingdomSelectBuilder
    {
        private const string HomeScenePath = "Assets/_Game/Scenes/Home.unity";
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";

        private const string PageName = "Kingdom Page";
        private const string KingdomButtonName = "Kingdom";
        private const string LeadingName = "Leading";
        private const string NoticeName = "Kingdom Notice";
        private const string BadgeName = "Kingdom Badge";
        internal const string UnlockLineName = "Kingdom Joined";

        private static readonly Color PanelColor = new Color(0.05f, 0.08f, 0.06f, 0.92f);
        private static readonly Color TileColor = new Color(0.13f, 0.18f, 0.14f, 1f);
        private static readonly Color SelectedColor = new Color(0.98f, 0.82f, 0.3f, 1f);
        private static readonly Color ChosenColor = new Color(0.55f, 0.85f, 0.45f, 1f);
        private static readonly Color NewTagColor = new Color(0.98f, 0.82f, 0.3f, 1f);
        private static readonly Color NoticeColor = new Color(1f, 0.88f, 0.45f, 1f);
        private static readonly Color HintColor = new Color(0.8f, 0.8f, 0.84f, 1f);
        private static readonly Color AmberColor = new Color(0.91f, 0.64f, 0.24f, 1f);
        private static readonly Color AmberTextColor = new Color(0.12f, 0.08f, 0.03f, 1f);
        private static readonly Color ButtonColor = new Color(0.3f, 0.38f, 0.32f, 1f);
        private static readonly Color ButtonTextColor = new Color(0.95f, 0.95f, 0.92f, 1f);
        // A kit button's frame is 11 kit px top and bottom and up to 14 at the sides (33 and 42 units): at 96 tall
        // its face is 30 high, and each width leaves a face wider than the label (KC, 12-08: at 72 and 56 tall the
        // Army kit's frame ran through "Chosen", "Back" and the amber count). Same rule as the map's buttons.
        private const float KitButtonHeight = 96f;
        private const float KitButtonLabelSize = 28f;
        private static readonly Vector2 DetailButtonSize = new Vector2(320f, KitButtonHeight);
        private static readonly Vector2 AmberButtonSize = new Vector2(300f, KitButtonHeight);

        private const float LeftColumnX = -330f;
        private static readonly Vector2 StarterTileSize = new Vector2(220f, 230f);
        private const float TileStep = 236f;
        private const float OpenRowY = 205f;
        private const float LockedRowY = -95f;
        private static readonly Vector2 SmallTileSize = new Vector2(140f, 170f);
        private const float SmallTileStep = 150f;
        private const int SmallTilesPerRow = 8;

        [MenuItem("Tools/Hold the Hill/Kingdoms/Build Kingdom Select (data, home page, HUD)")]
        private static void BuildMenu()
        {
            if (!BuilderFreeze.Allow(nameof(KingdomSelectBuilder)))
            {
                return;
            }

            BuildAll();
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.KingdomSelectBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(KingdomSelectBuilder)))
            {
                return;
            }

            BuildAll();
        }

        private static void BuildAll()
        {
            if (KingdomDataBuilder.Build() == null)
            {
                return;
            }

            KingdomUiKitBuilder.Build();
            KingdomQueenArtBuilder.Build();
            KingdomTowerArtBuilder.Build();
            WireHome();
            WireUiScene();
            KingdomThemeBuilder.DressShopPrefabs();
            HudLayoutBuilder.Build();
            AssetDatabase.SaveAssets();
            Debug.Log("Kingdom select built: Home has the kingdom page, UI has the HUD badge, the result line, the kingdom UI kits, the kingdom tower art and the battle layout.");
        }

        // ---- Home -----------------------------------------------------------------------------

        /// <summary>Opens the Home scene, rebuilds the kingdom pieces and wires them to the HomeScreen.</summary>
        internal static void WireHome()
        {
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Single);
            // Loaded after the scene opened: opening a scene unloads loose assets.
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            Sprite padlock = KingdomDataBuilder.Padlock();
            if (roster == null)
            {
                Debug.LogError($"No kingdom roster at {KingdomDataBuilder.RosterPath}; run Build Kingdom Data first.");
                return;
            }

            HomeScreen screen = B.FindInScene<HomeScreen>(scene);
            if (screen == null)
            {
                Debug.LogError("The Home scene has no HomeScreen; run Build Nest Home first.");
                return;
            }

            // The page opens over the nest from the Queen's Chamber throne (HomeScreen, QueensChamber); the
            // old title page's Kingdom button, chosen-kingdom line and notice went with the title page.
            int layer = LayerMask.NameToLayer("UI");
            var screenSo = new SerializedObject(screen);
            Transform root = screen.transform;
            bool screenWasActive = screen.gameObject.activeSelf;
            screen.gameObject.SetActive(true);

            DestroyChild(root, PageName);

            KingdomSelectPage page = BuildPage(root, roster, padlock, layer);

            screenSo.FindProperty("_kingdomPage").objectReferenceValue = page;
            screenSo.ApplyModifiedPropertiesWithoutUndo();

            page.gameObject.SetActive(false);
            screen.gameObject.SetActive(screenWasActive);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Home kingdom page: {roster.Kingdoms.Count} tiles, wired to the pages over the nest.");
        }

        // Frozen (12-08). Since the three-kingdom cut (12-09) Home.unity also holds pieces this method does not
        // make: the "Locked Shelf" (LockedKingdomShelf, one hidden LockedKingdomTile template), the "Hover Strip"
        // (KingdomHoverBox) and the page's _shelf reference, all added to the scene by hand. A rerun would lose them.
        private static KingdomSelectPage BuildPage(Transform root, KingdomRoster roster, Sprite padlock, int layer)
        {
            RectTransform pageRoot = B.EnsureStretchedChild(root, PageName, layer);

            // Everything sits in one 1920x1080 box that shrinks to fit narrower screens (4:3, 16:10).
            RectTransform page = NewRect(pageRoot, "Content", layer, Vector2.zero, B.ReferenceResolution);
            page.gameObject.AddComponent<UiFitBox>();

            TextMeshProUGUI heading = Text(page, "Heading", UiStrings.ChooseKingdom, 64, TextAlignmentOptions.Center,
                new Vector2(LeftColumnX, 430f), new Vector2(1100f, 90f), layer);
            heading.fontStyle = FontStyles.Bold;
            Text(page, "Starters Heading", UiStrings.StartersHeading, 32, TextAlignmentOptions.Center,
                new Vector2(LeftColumnX, 350f), new Vector2(1100f, 44f), layer).color = HintColor;
            TextMeshProUGUI othersHeading = Text(page, "Others Heading", UiStrings.OthersHeading, 32, TextAlignmentOptions.Center,
                new Vector2(LeftColumnX, 50f), new Vector2(1100f, 44f), layer);
            othersHeading.color = HintColor;

            // Five kingdoms (12-08): every tile is the same size, because a freed kingdom moves up into the
            // "Ready to lead" row (KingdomSelectPage.Arrange places the tiles each time the page is drawn).
            // Starters first, then the rest, in the roster's order; a row of five is 1164 wide.
            var tiles = new List<KingdomTile>();
            var ordered = new List<KingdomData>();
            foreach (KingdomData kingdom in roster.Kingdoms) if (kingdom.IsStarter) ordered.Add(kingdom);
            foreach (KingdomData kingdom in roster.Kingdoms) if (!kingdom.IsStarter) ordered.Add(kingdom);
            int startersCount = ordered.FindAll(k => k.IsStarter).Count;
            for (int i = 0; i < ordered.Count; i++)
            {
                bool starter = i < startersCount;
                int inRow = starter ? startersCount : ordered.Count - startersCount;
                int at = starter ? i : i - startersCount;
                var position = new Vector2(KingdomSelectPage.SlotX(at, inRow, LeftColumnX, TileStep), starter ? OpenRowY : LockedRowY);
                tiles.Add(MakeTile(page, ordered[i], padlock, position, big: true, layer));
            }

            // Detail panel on the right.
            Image panel = B.MakeImage(page, "Detail", PanelColor, layer);
            B.Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(620f, -20f), new Vector2(560f, 900f));
            Transform p = panel.transform;
            Image wordmark = Picture(p, "Wordmark", null, new Vector2(0f, 360f), new Vector2(416f, 96f), layer);
            Image crest = Picture(p, "Crest", null, new Vector2(0f, 215f), new Vector2(128f, 128f), layer);
            Image detailLock = Picture(p, "Lock", padlock, new Vector2(56f, 168f), new Vector2(72f, 69f), layer);
            TextMeshProUGUI name = Text(p, "Name", "", 40, TextAlignmentOptions.Center, new Vector2(0f, 110f), new Vector2(520f, 56f), layer);
            name.fontStyle = FontStyles.Bold;
            // One line in every kit: a wide pixel title ("Carpenter Ants") shrinks rather than wrapping onto the trait.
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 30;
            name.fontSizeMax = 40;
            TextMeshProUGUI trait = Text(p, "Trait", "", 28, TextAlignmentOptions.Top, new Vector2(0f, -30f), new Vector2(480f, 200f), layer);
            trait.textWrappingMode = TextWrappingModes.Normal;
            trait.color = HintColor;
            Button choose = B.MakeButton(p, "Choose", UiStrings.Choose, layer);
            B.Anchor((RectTransform)choose.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -236f), DetailButtonSize);
            Flat(choose, ButtonColor, ButtonTextColor);
            Button back = B.MakeButton(p, "Back", UiStrings.Back, layer);
            B.Anchor((RectTransform)back.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -346f), DetailButtonSize);
            Flat(back, ButtonColor, ButtonTextColor);

            // Above the detail panel: the amber to spend, which opens Amber Sky. In a kit it wears the kit's button
            // pieces: some kits' resource plates (Carpenter's plank) leave no room for a dark label.
            Button amber = B.MakeButton(page, "Amber", string.Format(UiStrings.AmberCountFormat, 0), layer);
            Flat(amber, AmberColor, AmberTextColor);
            B.Anchor((RectTransform)amber.transform, new Vector2(0.5f, 0.5f), new Vector2(620f, 480f), AmberButtonSize);
            TMP_Text amberLabel = amber.GetComponentInChildren<TMP_Text>(true);
            amberLabel.fontStyle = FontStyles.Bold;
            KitDressing.Button(amber);
            // The detail panel previews the selected kingdom's UI kit (KingdomSelectPage sets the scope).
            KitScope detailKit = panel.gameObject.AddComponent<KitScope>();
            KitDressing.Image(panel, KitSlot.Panel);
            KitDressing.Text(name, KitText.Role.Title, KitSlot.Panel);
            KitDressing.Text(trait, KitText.Role.Body, KitSlot.Panel);
            KitDressing.Button(choose);
            KitDressing.Button(back);
            FaceLabel(choose);
            FaceLabel(back);
            FaceLabel(amber);

            KingdomSelectPage component = pageRoot.gameObject.AddComponent<KingdomSelectPage>();
            var so = new SerializedObject(component);
            SerializedProperty list = so.FindProperty("_tiles");
            list.arraySize = tiles.Count;
            for (int i = 0; i < tiles.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = tiles[i];
            }

            so.FindProperty("_wordmark").objectReferenceValue = wordmark;
            so.FindProperty("_crest").objectReferenceValue = crest;
            so.FindProperty("_name").objectReferenceValue = name;
            so.FindProperty("_trait").objectReferenceValue = trait;
            so.FindProperty("_lock").objectReferenceValue = detailLock.gameObject;
            so.FindProperty("_choose").objectReferenceValue = choose;
            so.FindProperty("_chooseLabel").objectReferenceValue = choose.GetComponentInChildren<TMP_Text>(true);
            so.FindProperty("_back").objectReferenceValue = back;
            so.FindProperty("_amberButton").objectReferenceValue = amber;
            so.FindProperty("_amberLabel").objectReferenceValue = amberLabel;
            so.FindProperty("_detailKit").objectReferenceValue = detailKit;
            so.FindProperty("_roster").objectReferenceValue = roster;
            so.FindProperty("_lockedHeading").objectReferenceValue = othersHeading.gameObject;
            so.FindProperty("_rowCentreX").floatValue = LeftColumnX;
            so.FindProperty("_openRowY").floatValue = OpenRowY;
            so.FindProperty("_lockedRowY").floatValue = LockedRowY;
            so.FindProperty("_tileStep").floatValue = TileStep;
            so.ApplyModifiedPropertiesWithoutUndo();
            return component;
        }

        private static KingdomTile MakeTile(Transform page, KingdomData kingdom, Sprite padlock, Vector2 position, bool big, int layer)
        {
            Vector2 size = big ? StarterTileSize : SmallTileSize;
            RectTransform tile = NewRect(page, "Tile " + kingdom.Id, layer, position, size);

            // Behind the tile: a gold frame while selected, drawn first so the tile covers its middle.
            Image selected = B.MakeImage(tile, "Selected", SelectedColor, layer);
            B.Stretch(selected.rectTransform, new Vector2(-6f, -6f));
            selected.raycastTarget = false;

            Image background = B.MakeImage(tile, "Background", TileColor, layer);
            B.Stretch(background.rectTransform, Vector2.zero);
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            // The chosen kingdom's kit well behind each tile (the flat green with no kit).
            KitDressing.Image(background, KitSlot.Well, animate: false);

            // A green bar along the bottom while this is the chosen kingdom, with the word "Chosen".
            Image chosen = B.MakeImage(tile, "Chosen Bar", ChosenColor, layer);
            B.Anchor(chosen.rectTransform, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(size.x, 6f));
            chosen.raycastTarget = false;

            // No word under 21 px at 1080p (AX 5): a small tile's crest is a little smaller, so its name can take
            // two lines ("Yellow Goo / Ants") above the status.
            // The small tile's lock sits on the crest, clear of a two-line name.
            float crestSize = big ? 96f : 72f;
            Image crest = Picture(tile, "Crest", kingdom.Crest, new Vector2(0f, big ? 30f : 42f), new Vector2(crestSize, crestSize), layer);
            Image lockImage = Picture(tile, "Lock", padlock, new Vector2(big ? 44f : 34f, big ? -6f : 30f),
                big ? new Vector2(48f, 46f) : new Vector2(40f, 38f), layer);

            TextMeshProUGUI name = Text(tile, "Name", kingdom.DisplayName, big ? 30 : 22, TextAlignmentOptions.Center,
                new Vector2(0f, big ? -60f : -27f), new Vector2(size.x - 8f, big ? 40f : 50f), layer);
            name.textWrappingMode = big ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
            name.enableAutoSizing = true;
            name.fontSizeMin = big ? 24 : 21;
            name.fontSizeMax = big ? 30 : 22;
            name.lineSpacing = big ? 0f : -12f;
            TextMeshProUGUI status = Text(tile, "Status", UiStrings.Locked, big ? 24 : 22, TextAlignmentOptions.Center,
                new Vector2(0f, big ? -94f : -66f), new Vector2(size.x - 8f, 26f), layer);
            status.color = HintColor;

            Image newTag = B.MakeImage(tile, "New", NewTagColor, layer);
            Vector2 tagSize = big ? new Vector2(72f, 32f) : new Vector2(62f, 28f);
            B.Anchor(newTag.rectTransform, new Vector2(0f, 1f), new Vector2(4f, -4f), tagSize);
            newTag.raycastTarget = false;
            TextMeshProUGUI tagText = B.MakeText(newTag.transform, "Text", UiStrings.NewTag, big ? 24 : 21, TextAlignmentOptions.Center, layer);
            tagText.color = Color.black;
            tagText.fontStyle = FontStyles.Bold;
            B.Stretch(tagText.rectTransform, Vector2.zero);

            var component = tile.gameObject.AddComponent<KingdomTile>();
            var so = new SerializedObject(component);
            so.FindProperty("_kingdom").objectReferenceValue = kingdom;
            so.FindProperty("_button").objectReferenceValue = button;
            so.FindProperty("_crest").objectReferenceValue = crest;
            so.FindProperty("_name").objectReferenceValue = name;
            so.FindProperty("_lock").objectReferenceValue = lockImage.gameObject;
            so.FindProperty("_status").objectReferenceValue = status;
            so.FindProperty("_newTag").objectReferenceValue = newTag.gameObject;
            so.FindProperty("_selectedFrame").objectReferenceValue = selected.gameObject;
            so.FindProperty("_chosenMark").objectReferenceValue = chosen.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            selected.gameObject.SetActive(false);
            chosen.gameObject.SetActive(false);
            newTag.gameObject.SetActive(false);
            return component;
        }

        // ---- UI scene -------------------------------------------------------------------------

        /// <summary>Adds the HUD badge and the result panel's unlock line to the UI scene.</summary>
        internal static void WireUiScene()
        {
            Scene scene = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            int layer = LayerMask.NameToLayer("UI");

            Canvas canvas = B.FindInScene<Canvas>(scene);
            ResultPanel result = B.FindInScene<ResultPanel>(scene);
            if (canvas == null || result == null)
            {
                Debug.LogError("The UI scene has no canvas or result panel; run the Alpha run frame builder first.");
                return;
            }

            Transform hud = canvas.transform.Find("HUD");
            if (hud == null)
            {
                Debug.LogError("The UI scene's canvas has no HUD object.");
                return;
            }

            // HUD badge, top left under the Honeydew line: the 16 px crest at 3x and the kingdom's name.
            DestroyChild(hud, BadgeName);
            var badgeRoot = new GameObject(BadgeName, typeof(RectTransform)) { layer = layer };
            badgeRoot.transform.SetParent(hud, false);
            B.Anchor((RectTransform)badgeRoot.transform, new Vector2(0f, 1f), new Vector2(24f, -80f), new Vector2(480f, 48f));
            RectTransform badge = NewRect(badgeRoot.transform, "Badge", layer, Vector2.zero, Vector2.zero);
            B.Stretch(badge, Vector2.zero);
            Image crest = B.MakeImage(badge, "Crest", Color.white, layer);
            B.Anchor(crest.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
            crest.raycastTarget = false;
            crest.preserveAspect = true;
            TextMeshProUGUI name = B.MakeText(badge, "Name", "", 30, TextAlignmentOptions.MidlineLeft, layer);
            B.Anchor(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(420f, 44f));
            var badgeComponent = badgeRoot.AddComponent<ChosenKingdomBadge>();
            var badgeSo = new SerializedObject(badgeComponent);
            badgeSo.FindProperty("_roster").objectReferenceValue = roster;
            badgeSo.FindProperty("_badge").objectReferenceValue = badge.gameObject;
            badgeSo.FindProperty("_crest").objectReferenceValue = crest;
            badgeSo.FindProperty("_name").objectReferenceValue = name;
            badgeSo.ApplyModifiedPropertiesWithoutUndo();
            badge.gameObject.SetActive(false);

            // Result panel: one line between the title and Restart.
            var resultSo = new SerializedObject(result);
            var panel = (GameObject)resultSo.FindProperty("_panel").objectReferenceValue;
            DestroyChild(panel.transform, UnlockLineName);
            Object.DestroyImmediate(result.GetComponent<KingdomUnlockNotice>());
            TextMeshProUGUI line = Text(panel.transform, UnlockLineName, "", 36, TextAlignmentOptions.Center,
                new Vector2(0f, 66f), new Vector2(1400f, 48f), layer);
            line.color = NoticeColor;
            var notice = result.gameObject.AddComponent<KingdomUnlockNotice>();
            var noticeSo = new SerializedObject(notice);
            noticeSo.FindProperty("_line").objectReferenceValue = line;
            noticeSo.ApplyModifiedPropertiesWithoutUndo();
            line.gameObject.SetActive(false);

            KingdomThemeBuilder.DressUiScene(canvas, roster);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("UI scene: kingdom badge on the HUD, kingdom line on the result panel.");
        }

        // ---- Helpers --------------------------------------------------------------------------

        internal static void DestroyChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            while (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
                child = parent.Find(name);
            }
        }

        internal static RectTransform NewRect(Transform parent, string name, int layer, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = layer };
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            B.Anchor(rect, new Vector2(0.5f, 0.5f), position, size);
            return rect;
        }

        internal static Image Picture(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size, int layer)
        {
            Image image = B.MakeImage(parent, name, Color.white, layer);
            image.sprite = sprite;
            image.raycastTarget = false;
            image.preserveAspect = true;
            B.Anchor(image.rectTransform, new Vector2(0.5f, 0.5f), position, size);
            return image;
        }

        // A flat plate in its own colour (never Unity's default button sprite), lighter under the pointer and with
        // focus. A kit dressing added after it swaps in the kit's pieces.
        // The label inside the kit button's face: clear of the widest frame (42 units a side, 33 top and bottom),
        // on one line, shrinking to the smallest readable size before it would touch the frame.
        private static void FaceLabel(Button button)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            RectTransform rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(KitFrameSide, KitFrameTop);
            rect.offsetMax = new Vector2(-KitFrameSide, -KitFrameTop);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.enableAutoSizing = true;
            label.fontSizeMin = HudLayoutBuilder.MinReadable;
            label.fontSizeMax = KitButtonLabelSize;
            label.fontSize = KitButtonLabelSize;
            // SM (12-09): a kit with a heavy label font (Army) draws these three labels in it.
            if (label.TryGetComponent(out KitText kitText))
            {
                kitText.SetHeavyLabelForBuilder(true);
                EditorUtility.SetDirty(kitText);
            }
        }

        internal const float KitFrameSide = 42f;
        internal const float KitFrameTop = 33f;

        private static void Flat(Button button, Color fill, Color textColour)
        {
            var graphic = (Image)button.targetGraphic;
            graphic.sprite = null;
            graphic.type = Image.Type.Simple;
            graphic.color = fill;
            ColorBlock colours = button.colors;
            colours.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colours.highlightedColor = Color.white;
            colours.selectedColor = Color.white;
            colours.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
            colours.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.75f);
            button.colors = colours;
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = textColour;
            }
        }

        internal static TextMeshProUGUI Text(Transform parent, string name, string content, int size, TextAlignmentOptions alignment,
            Vector2 position, Vector2 box, int layer)
        {
            TextMeshProUGUI text = B.MakeText(parent, name, content, size, alignment, layer);
            B.Anchor(text.rectTransform, new Vector2(0.5f, 0.5f), position, box);
            return text;
        }
    }
}
