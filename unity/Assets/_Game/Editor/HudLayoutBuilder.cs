using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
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
    /// The battle screen layout (12-04 rework, Nilly's brief: most important info top left to right,
    /// tower picks along the bottom with every tower showing at once, a corner for an animated queen).
    /// <list type="bullet">
    /// <item>Top bar, left to right: Queen health, Honeydew, wave, the chosen kingdom; speed, help and pause at the right.</item>
    /// <item>Bottom bar: the queen corner (portrait + speech box, which now carries the wave descriptions) at the left,
    /// Adam's shop in the middle with every card side by side (no scroll), the power-up slot and Next Wave at the right.</item>
    /// <item>The selected tower's card opens just above the bottom bar on the side away from the tower (<see cref="TowerCardPanel"/>).</item>
    /// <item>The boss bar sits under the top bar in the middle; the controls help box under the "?" button.</item>
    /// <item>Both levels' camera fit keeps the map between the two bars (no right band any more).</item>
    /// </list>
    /// </summary>
    /// <remarks>
    /// Runs last in <see cref="KingdomSelectBuilder"/>, after every builder that adds HUD pieces, and only moves and
    /// sizes what they made (plus the bars, the queen corner and the top buttons, which it owns and remakes each run).
    /// Changes Adam's TowerList and TowerCardBase prefabs (teammate rule lifted 11-19; name them in the PR).
    /// Sizes are for the 1920x1080 reference canvas; the queen art is 96 px shown at 2x.
    /// </remarks>
    internal static class HudLayoutBuilder
    {
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";
        private const string TowerListPrefabPath = "Assets/_Game/Features/UI/TowerListPrefab/TowerList.prefab";
        private const string TowerCardPrefabPath = "Assets/_Game/Features/UI/TowerCardAssets/TowerCardBase.prefab";

        internal const float TopBarHeight = 104f;
        internal const float BottomBarHeight = 216f;

        // The camera fit's bands, as parts of the screen height: the bars plus a little air.
        internal const float CameraTopBand = 0.105f;
        internal const float CameraBottomBand = 0.21f;
        internal const float CameraRightBand = 0f;

        private const string TopBarName = "Top Bar";
        private const string BottomBarName = "Bottom Bar";
        private const string QueenCornerName = "Queen Corner";
        private const string RunButtonsName = "Run Buttons";

        private const float Gap = 12f;
        private const float QueenBarScale = 1f;
        // Top bar text (Nilly 12-04: the first pass at 36 was too small to read). Kit labels round to 10 px steps.
        private const float TopTextSize = 48f;
        private const float TopLabelSize = 40f;
        private const float QueenLabelSize = 30f;
        private const float BadgeCrestSize = 64f;
        private const float QueenFrameSize = 208f;
        private const float QueenArtSize = 192f;
        private const float SpeechWidth = 364f;
        private const float RightColumnWidth = 300f;
        private const float ShopLeft = 4f + QueenFrameSize + 8f + SpeechWidth + Gap;
        private const float ShopRight = RightColumnWidth + 2f * Gap;
        private const float CardSpacing = 8f;
        private const float CardClusterScale = 0.6f;
        // Cards show the tower and its cost only since 12-06 (Nilly: the names were too hard to read);
        // the name and description open in the hover box. The 32 px card art is drawn at 3x.
        private const float CardIconPad = 112f;
        private const float CardIconSize = 96f;
        private const float CardCostSize = 30f;
        private const float DescriptionTextSize = 24f;
        private static readonly Vector2 DescriptionSize = new Vector2(300f, 150f);
        private const int DescriptionSortingOrder = 20;
        // Keeps the cards clear of the bar's frame (some kits hang icicles or flames off it).
        private const float ShopInset = 12f;
        private static readonly Vector2 TopButtonSize = new Vector2(104f, 80f);

        private static readonly Color BarColor = new Color(0.06f, 0.08f, 0.07f, 0.88f);
        private static readonly Color FrameColor = new Color(0.14f, 0.18f, 0.15f, 1f);
        private static readonly Color SpeechColor = new Color(0.1f, 0.12f, 0.11f, 0.95f);

        private static readonly string[] LevelGameplayScenes =
        {
            "Assets/_Game/Scenes/Levels/L00_TutorialHill/L00_TutorialHill_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/L01_Meadow/L01_Meadow_Gameplay.unity",
        };

        [MenuItem("Tools/Hold the Hill/Alpha/Lay Out Battle Screen (top bar, bottom bar, queen corner)")]
        private static void BuildMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Build();
            }
        }

        internal static void Build()
        {
            LayOutShopPrefabs();
            LayOutUiScene();
            foreach (string path in LevelGameplayScenes)
            {
                Scene level = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                SetCameraBands(level);
                EditorSceneManager.MarkSceneDirty(level);
                EditorSceneManager.SaveScene(level);
            }

            Report();
        }

        // ---- Shop prefabs (Adam's) ------------------------------------------------------------

        private static void LayOutShopPrefabs()
        {
            EditPrefab(TowerListPrefabPath, root =>
            {
                var shop = root.GetComponent<TowerShopManager>();
                Transform container = shop != null ? shop.shopContainer : null;
                if (container == null)
                {
                    Debug.LogError("TowerList has no shop container; shop not laid out.");
                    return;
                }

                // The cards sit straight in the list, side by side; the scroll view goes.
                container.SetParent(root.transform, false);
                Transform scroll = root.transform.Find("Scroll");
                if (scroll != null)
                {
                    Object.DestroyImmediate(scroll.gameObject);
                }

                shop.shopScrollRect = null;
                EditorUtility.SetDirty(shop);
                B.Stretch((RectTransform)container, Vector2.zero);
                foreach (LayoutGroup group in container.GetComponents<LayoutGroup>())
                {
                    if (!(group is HorizontalLayoutGroup))
                    {
                        Object.DestroyImmediate(group);
                    }
                }

                if (container.TryGetComponent(out ContentSizeFitter fitter))
                {
                    Object.DestroyImmediate(fitter);
                }

                if (!container.TryGetComponent(out HorizontalLayoutGroup row))
                {
                    row = container.gameObject.AddComponent<HorizontalLayoutGroup>();
                }
                row.spacing = CardSpacing;
                row.padding = new RectOffset(0, 0, 0, 0);
                row.childAlignment = TextAnchor.MiddleCenter;
                row.childControlWidth = true;
                row.childControlHeight = true;
                row.childForceExpandWidth = true;
                row.childForceExpandHeight = true;
                if (container.TryGetComponent(out Image containerImage))
                {
                    containerImage.color = new Color(1f, 1f, 1f, 0f);
                }

                // The Honeydew count moved to the top bar, and the bottom bar is the list's frame.
                foreach (string name in new[] { "TowerListBackground", "BalanceBox", "BalanceAmount", "HoneydewCluster" })
                {
                    Transform part = root.transform.Find(name);
                    if (part != null)
                    {
                        part.gameObject.SetActive(false);
                    }
                }

                B.Stretch((RectTransform)root.transform, Vector2.zero);
            });

            EditPrefab(TowerCardPrefabPath, root =>
            {
                // A tall card: a big icon on top, the cost below it. No name on the card since 12-06 (Nilly:
                // the names were too hard to read); TowerCardUI puts the name and description in the hover
                // box. The click Button covers the card; the hover box pops up above it.
                Transform t = root.transform;
                Place(t.Find("TowerIconPad"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(CardIconPad, CardIconPad));
                Place(t.Find("TowerIconSprite"), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f - (CardIconPad - CardIconSize) / 2f), new Vector2(CardIconSize, CardIconSize));
                if (t.Find("TowerIconSprite") is Transform icon && icon.TryGetComponent(out Image iconImage))
                {
                    iconImage.preserveAspect = true;
                }

                if (t.Find("towerName") is Transform name)
                {
                    name.gameObject.SetActive(false);
                }

                // The cluster's three drops sit about (+48, -5) from its centre; this puts them left of the cost.
                // Eight towers share the bar since 12-06 (about 118 units a card), so the drops are drawn
                // smaller and the cost sits closer.
                Place(t.Find("HoneydewCluster"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-50f, 48f), new Vector2(100f, 100f));
                if (t.Find("HoneydewCluster") is Transform cluster)
                {
                    cluster.localScale = Vector3.one * CardClusterScale;
                }

                Place(t.Find("realcost"), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(22f, 47f), new Vector2(68f, 40f));
                if (t.Find("realcost") is Transform cost && cost.TryGetComponent(out TMP_Text costText))
                {
                    costText.alignment = TextAlignmentOptions.MidlineLeft;
                    costText.enableAutoSizing = false;
                    costText.fontSize = CardCostSize;
                }

                if (t.Find("Button") is RectTransform button)
                {
                    B.Stretch(button, Vector2.zero);
                    button.SetAsLastSibling();
                }

                if (t.Find("DescriptionBox") is RectTransform box)
                {
                    Place(box, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(DescriptionSize.x, DescriptionSize.y));
                    box.SetAsLastSibling();

                    // Wider than a card, so it needs its own draw order or the next card covers it.
                    if (!box.TryGetComponent(out Canvas layer))
                    {
                        layer = box.gameObject.AddComponent<Canvas>();
                    }

                    layer.overrideSorting = true;
                    layer.sortingOrder = DescriptionSortingOrder;
                    foreach (Transform child in box)
                    {
                        if (child.name == "descriptionText")
                        {
                            B.Stretch((RectTransform)child, new Vector2(16f, 12f));
                            // The tower's name (a bigger first line) and its description, in the team font.
                            if (child.TryGetComponent(out TMP_Text description))
                            {
                                description.richText = true;
                                description.enableAutoSizing = true;
                                description.fontSizeMin = 16f;
                                description.fontSizeMax = DescriptionTextSize;
                                description.fontSize = DescriptionTextSize;
                                description.alignment = TextAlignmentOptions.TopLeft;
                                description.textWrappingMode = TextWrappingModes.Normal;
                            }
                        }
                    }
                }
            });
        }

        // ---- UI scene -------------------------------------------------------------------------

        private static void LayOutUiScene()
        {
            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            var roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(KingdomDataBuilder.RosterPath);
            Canvas canvas = B.FindInScene<Canvas>(ui);
            Transform hud = canvas != null ? canvas.transform.Find("HUD") : null;
            if (hud == null)
            {
                Debug.LogError("The UI scene has no canvas with a HUD; run the Alpha run frame builder first.");
                return;
            }

            int layer = LayerMask.NameToLayer("UI");

            // The bars are laid out in 1920 canvas units; on a screen narrower than 16:9 a width-and-height
            // match left the eight cards about 79 units wide (unreadable at 5:4). Expand keeps the width.
            if (canvas.TryGetComponent(out CanvasScaler scaler))
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = B.ReferenceResolution;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }

            // The wave line lives in the queen corner; bring it out before the corner is remade.
            WaveDescriptionLabel waveLine = B.FindInScene<WaveDescriptionLabel>(ui);
            if (waveLine != null)
            {
                waveLine.transform.SetParent(hud, false);
            }

            foreach (string name in new[] { TopBarName, BottomBarName, QueenCornerName, RunButtonsName })
            {
                for (Transform old = hud.Find(name); old != null; old = hud.Find(name))
                {
                    Object.DestroyImmediate(old.gameObject);
                }
            }

            // Bars first, so everything else draws over them. They catch clicks, so no tower is built under them.
            Image bottomBar = Bar(hud, BottomBarName, new Vector2(0f, 0f), BottomBarHeight, layer);
            Image topBar = Bar(hud, TopBarName, new Vector2(0f, 1f), TopBarHeight, layer);
            bottomBar.transform.SetAsFirstSibling();
            topBar.transform.SetAsFirstSibling();

            LayOutTopBar(ui, hud, layer);
            LayOutQueenCorner(hud, waveLine, roster, layer);
            LayOutBottomRight(ui);
            LayOutShopInstance(ui);
            LayOutOverlays(ui);

            EditorSceneManager.MarkSceneDirty(ui);
            EditorSceneManager.SaveScene(ui);
        }

        private static Image Bar(Transform hud, string name, Vector2 edge, float height, int layer)
        {
            Image bar = B.MakeImage(hud, name, BarColor, layer);
            RectTransform rect = bar.rectTransform;
            rect.anchorMin = new Vector2(0f, edge.y);
            rect.anchorMax = new Vector2(1f, edge.y);
            rect.pivot = new Vector2(0.5f, edge.y);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, height);
            KitDressing.Image(bar, KitSlot.Panel);
            return bar;
        }

        private static void LayOutTopBar(Scene ui, Transform hud, int layer)
        {
            // Left to right, each centred in the bar's height.
            QueenHealthBar health = B.FindInScene<QueenHealthBar>(ui);
            if (health != null)
            {
                // The team's bar art is 480x40, shown at its own size.
                var rect = (RectTransform)health.transform;
                rect.localScale = new Vector3(QueenBarScale, QueenBarScale, 1f);
                B.Anchor(rect, new Vector2(0f, 1f), new Vector2(16f, -(TopBarHeight - rect.sizeDelta.y * QueenBarScale) / 2f), rect.sizeDelta);
                if (rect.Find("Label") is RectTransform label)
                {
                    // It sat above the bar; in the top bar it goes on it, drawn after the fill.
                    B.Stretch(label, Vector2.zero);
                    label.SetAsLastSibling();
                    if (label.TryGetComponent(out TMP_Text text))
                    {
                        text.alignment = TextAlignmentOptions.Center;
                        text.enableAutoSizing = false;
                        text.fontSize = QueenLabelSize;
                    }
                }
            }

            TopLeftText(B.FindInScene<HoneydewLabel>(ui), 528f, new Vector2(340f, 64f));
            TopLeftText(B.FindInScene<WaveLabel>(ui), 884f, new Vector2(280f, 64f));

            // The kingdom takes what is left before the buttons; on a narrow screen its name shrinks, then cuts.
            float buttonsWidth = 3f * TopButtonSize.x + 2f * 8f + 2f * Gap;
            ChosenKingdomBadge badge = B.FindInScene<ChosenKingdomBadge>(ui);
            if (badge != null)
            {
                var rect = (RectTransform)badge.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.offsetMin = new Vector2(1180f, -(TopBarHeight + BadgeCrestSize) / 2f);
                rect.offsetMax = new Vector2(-buttonsWidth, -(TopBarHeight - BadgeCrestSize) / 2f);
                var badgeSo = new SerializedObject(badge);
                if (badgeSo.FindProperty("_crest").objectReferenceValue is Image crest)
                {
                    B.Anchor(crest.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(BadgeCrestSize, BadgeCrestSize));
                }

                if (badgeSo.FindProperty("_name").objectReferenceValue is TMP_Text name)
                {
                    name.rectTransform.anchorMin = Vector2.zero;
                    name.rectTransform.anchorMax = Vector2.one;
                    name.rectTransform.pivot = new Vector2(0f, 0.5f);
                    name.rectTransform.offsetMin = new Vector2(BadgeCrestSize + 12f, 0f);
                    name.rectTransform.offsetMax = Vector2.zero;
                    name.enableAutoSizing = true;
                    name.fontSizeMin = 20f;
                    name.fontSizeMax = TopLabelSize;
                    name.textWrappingMode = TextWrappingModes.NoWrap;
                    name.overflowMode = TextOverflowModes.Ellipsis;
                }
            }

            // Right end: speed, help, pause (pause in the corner, where players look for it).
            var group = new GameObject(RunButtonsName, typeof(RectTransform)) { layer = layer };
            group.transform.SetParent(hud, false);
            float width = 3f * TopButtonSize.x + 2f * 8f;
            B.Anchor((RectTransform)group.transform, new Vector2(1f, 1f), new Vector2(-Gap, -(TopBarHeight - TopButtonSize.y) / 2f),
                new Vector2(width, TopButtonSize.y));

            Button speed = TopButton(group.transform, "Speed Button", string.Format(UiStrings.SpeedFormat, "1"), 0, layer);
            Button help = TopButton(group.transform, "Help Button", UiStrings.HelpButton, 1, layer);
            Button pause = TopButton(group.transform, "Pause Button", UiStrings.PauseButton, 2, layer);

            var controls = group.AddComponent<RunControlButtons>();
            var so = new SerializedObject(controls);
            so.FindProperty("_speed").objectReferenceValue = speed;
            so.FindProperty("_speedLabel").objectReferenceValue = speed.GetComponentInChildren<TMP_Text>(true);
            so.FindProperty("_help").objectReferenceValue = help;
            so.FindProperty("_helpBox").objectReferenceValue = B.FindInScene<ControlsOverlay>(ui);
            so.FindProperty("_pause").objectReferenceValue = pause;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Button TopButton(Transform group, string name, string label, int index, int layer)
        {
            Button button = B.MakeButton(group, name, label, layer);
            B.Anchor((RectTransform)button.transform, new Vector2(0f, 0.5f), new Vector2(index * (TopButtonSize.x + 8f), 0f), TopButtonSize);
            button.GetComponentInChildren<TMP_Text>(true).fontSize = TopLabelSize;
            KitDressing.Button(button);
            return button;
        }

        private static void LayOutQueenCorner(Transform hud, WaveDescriptionLabel waveLine, KingdomRoster roster, int layer)
        {
            var corner = new GameObject(QueenCornerName, typeof(RectTransform)) { layer = layer };
            corner.transform.SetParent(hud, false);
            B.Anchor((RectTransform)corner.transform, Vector2.zero, new Vector2(4f, 4f),
                new Vector2(QueenFrameSize + 8f + SpeechWidth, QueenFrameSize));

            Image frame = B.MakeImage(corner.transform, "Portrait Frame", FrameColor, layer);
            B.Anchor(frame.rectTransform, Vector2.zero, Vector2.zero, new Vector2(QueenFrameSize, QueenFrameSize));
            frame.raycastTarget = false;
            KitDressing.Image(frame, KitSlot.IconFrame);

            // 96 px art at exactly 2x, so the pixels stay square.
            Image portrait = B.MakeImage(frame.transform, "Queen", Color.white, layer);
            B.Anchor(portrait.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(QueenArtSize, QueenArtSize));
            portrait.raycastTarget = false;
            portrait.preserveAspect = true;
            // The queen art faces right (east); a quarter turn counter-clockwise points her head north.
            portrait.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);

            Image speech = B.MakeImage(corner.transform, "Speech Box", SpeechColor, layer);
            B.Anchor(speech.rectTransform, Vector2.zero, new Vector2(QueenFrameSize + 8f, 0f), new Vector2(SpeechWidth, QueenFrameSize));
            speech.raycastTarget = false;
            KitDressing.Image(speech, KitSlot.Tooltip);

            TMP_Text line = null;
            if (waveLine != null)
            {
                waveLine.transform.SetParent(speech.transform, false);
                B.Stretch((RectTransform)waveLine.transform, new Vector2(16f, 14f));
                line = waveLine.GetComponent<TMP_Text>();
                line.alignment = TextAlignmentOptions.TopLeft;
                line.textWrappingMode = TextWrappingModes.Normal;
                line.overflowMode = TextOverflowModes.Ellipsis;
                KitDressing.Text(line, KitText.Role.Small, KitSlot.Tooltip);
            }
            else
            {
                Debug.LogError("The UI scene has no wave description line for the queen to speak.");
            }

            var queen = corner.AddComponent<QueenPortrait>();
            var so = new SerializedObject(queen);
            so.FindProperty("_roster").objectReferenceValue = roster;
            so.FindProperty("_portrait").objectReferenceValue = portrait;
            so.FindProperty("_speech").objectReferenceValue = line;
            so.FindProperty("_speechBox").objectReferenceValue = speech.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            speech.gameObject.SetActive(false);
        }

        private static void LayOutBottomRight(Scene ui)
        {
            NextWaveButton next = B.FindInScene<NextWaveButton>(ui);
            if (next != null)
            {
                B.Anchor((RectTransform)next.transform, new Vector2(1f, 0f), new Vector2(-Gap, Gap), new Vector2(RightColumnWidth, 92f));
            }

            PowerUpSlotPanel slot = B.FindInScene<PowerUpSlotPanel>(ui);
            if (slot != null)
            {
                B.Anchor((RectTransform)slot.transform, new Vector2(1f, 0f), new Vector2(-Gap, Gap + 92f + 8f), new Vector2(RightColumnWidth, 92f));
            }
        }

        // Adam's list, stretched along the bar between the queen corner and the right column. Its old scene
        // overrides (the scroll view's place, a grid layout added on the container) are dropped first.
        private static void LayOutShopInstance(Scene ui)
        {
            TowerShopManager shop = B.FindInScene<TowerShopManager>(ui);
            if (shop == null)
            {
                Debug.LogError("The UI scene has no TowerList (Adam's shop).");
                return;
            }

            GameObject instance = PrefabUtility.GetOutermostPrefabInstanceRoot(shop.gameObject);
            if (instance != null)
            {
                foreach (var added in PrefabUtility.GetAddedComponents(instance))
                {
                    if (added.instanceComponent is LayoutGroup || added.instanceComponent is ContentSizeFitter)
                    {
                        added.Revert(InteractionMode.AutomatedAction);
                    }
                }

                foreach (RectTransform rect in instance.GetComponentsInChildren<RectTransform>(true))
                {
                    if (rect.gameObject != instance)
                    {
                        PrefabUtility.RevertObjectOverride(rect, InteractionMode.AutomatedAction);
                        PrefabUtility.RevertObjectOverride(rect.gameObject, InteractionMode.AutomatedAction);
                    }
                }
            }

            var root = (RectTransform)shop.transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = new Vector2(1f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.offsetMin = new Vector2(ShopLeft, ShopInset);
            root.offsetMax = new Vector2(-ShopRight, BottomBarHeight - ShopInset);

            var so = new SerializedObject(shop);
            so.FindProperty("shopScrollRect").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void LayOutOverlays(Scene ui)
        {
            QueenMantisBossBar boss = B.FindInScene<QueenMantisBossBar>(ui);
            if (boss != null)
            {
                var rect = (RectTransform)boss.transform;
                B.Anchor(rect, new Vector2(0.5f, 1f), new Vector2(0f, -TopBarHeight - Gap), rect.sizeDelta);
            }

            ControlsOverlay overlay = B.FindInScene<ControlsOverlay>(ui);
            var box = overlay != null ? new SerializedObject(overlay).FindProperty("_panel").objectReferenceValue as GameObject : null;
            if (box != null)
            {
                var rect = (RectTransform)box.transform;
                B.Anchor(rect, new Vector2(1f, 1f), new Vector2(-Gap, -TopBarHeight - Gap), rect.sizeDelta);
            }

            // The tower card's resting place (it moves left or right as towers are picked).
            TowerCardPanel card = B.FindInScene<TowerCardPanel>(ui);
            var panel = card != null ? new SerializedObject(card).FindProperty("_panel").objectReferenceValue as GameObject : null;
            if (panel != null)
            {
                var rect = (RectTransform)panel.transform;
                B.Anchor(rect, new Vector2(1f, 0f), new Vector2(-Gap, BottomBarHeight + 4f), rect.sizeDelta);
                var so = new SerializedObject(card);
                so.FindProperty("_sideOffset").vector2Value = new Vector2(Gap, BottomBarHeight + 4f);
                so.ApplyModifiedPropertiesWithoutUndo();

                // Kingdom tower names run up to two words (Nilly 12-07): keep the name on one line and
                // shrink a long one rather than wrap it into the card's frame.
                if (so.FindProperty("_name").objectReferenceValue is TMP_Text name)
                {
                    float full = name.enableAutoSizing ? name.fontSizeMax : name.fontSize;
                    name.textWrappingMode = TextWrappingModes.NoWrap;
                    name.overflowMode = TextOverflowModes.Ellipsis;
                    name.enableAutoSizing = true;
                    name.fontSizeMax = full;
                    name.fontSizeMin = Mathf.Round(full * 0.6f);
                    // End the name's box where the level label's begins, so the two never overlap.
                    if (so.FindProperty("_level").objectReferenceValue is TMP_Text level)
                    {
                        RectTransform n = name.rectTransform;
                        float levelLeft = rect.sizeDelta.x + level.rectTransform.anchoredPosition.x - level.rectTransform.sizeDelta.x;
                        n.sizeDelta = new Vector2(levelLeft - 8f - n.anchoredPosition.x, n.sizeDelta.y);
                    }

                    EditorUtility.SetDirty(name);
                }
            }
        }

        // ---- Levels ---------------------------------------------------------------------------

        internal static void SetCameraBands(Scene level)
        {
            Camera camera = B.FindInScene<Camera>(level);
            if (camera == null)
            {
                Debug.LogError($"{level.name} has no camera to fit.");
                return;
            }

            AlphaPlaytestToolsBuilder.EnsureCameraFit(camera);
            var so = new SerializedObject(camera.GetComponent<LevelCameraFit>());
            so.FindProperty("_topBand").floatValue = CameraTopBand;
            so.FindProperty("_bottomBand").floatValue = CameraBottomBand;
            so.FindProperty("_rightBand").floatValue = CameraRightBand;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- Helpers --------------------------------------------------------------------------

        private static void TopLeft(RectTransform rect, float x, Vector2 size)
        {
            B.Anchor(rect, new Vector2(0f, 1f), new Vector2(x, -(TopBarHeight - size.y) / 2f), size);
        }

        private static void TopLeftText(Component label, float x, Vector2 size)
        {
            if (label == null)
            {
                return;
            }

            TopLeft((RectTransform)label.transform, x, size);
            if (label.TryGetComponent(out TMP_Text text))
            {
                text.alignment = TextAlignmentOptions.MidlineLeft;
                text.enableAutoSizing = false;
                text.fontSize = TopTextSize;
            }
        }

        private static void Place(Transform target, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            if (!(target is RectTransform rect))
            {
                Debug.LogWarning($"Shop card part missing: {(target != null ? target.name : "(null)")}.");
                return;
            }

            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void EditPrefab(string path, System.Action<GameObject> edit)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogError($"No prefab at {path}.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Opens the saved UI scene again and says where things ended up, so a batch log shows the truth.
        private static void Report()
        {
            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            TowerShopManager shop = B.FindInScene<TowerShopManager>(ui);
            int towers = shop != null && shop.availableTowers != null ? shop.availableTowers.Count : -1;
            bool scroll = shop != null && shop.GetComponentInChildren<ScrollRect>(true) != null;
            int groups = shop != null && shop.shopContainer != null ? shop.shopContainer.GetComponents<LayoutGroup>().Length : -1;
            QueenPortrait queen = B.FindInScene<QueenPortrait>(ui);
            string speech = queen != null ? B.Name(new SerializedObject(queen), "_speech") : "MISSING";
            Debug.Log($"Battle layout: shop towers = {towers}, scroll view = {(scroll ? "STILL THERE" : "gone")}, "
                + $"layout groups on the container = {groups}, queen speech line = {speech}, "
                + $"run buttons = {(B.FindInScene<RunControlButtons>(ui) != null ? "yes" : "MISSING")}");
        }
    }
}
