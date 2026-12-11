using System.Collections.Generic;
using System.IO;
using HoldTheHill.Core;
using HoldTheHill.Features.Almanac;
using HoldTheHill.Features.Home;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Levels;
using HoldTheHill.Features.PowerUps;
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
    /// The battle screen layout: a frame all the way round the map (12-08, on the 12-04 rework: most
    /// important info top left to right, tower picks along the bottom with every tower showing at once,
    /// a corner for an animated queen). The bars and rails are opaque and the level camera draws only into
    /// the window between them (<see cref="HudFrameMath"/>), so the map never shows past the UI.
    /// <list type="bullet">
    /// <item>Top bar, left to right: Queen health, Honeydew, wave, the chosen kingdom; speed, help and pause at the right.</item>
    /// <item>Bottom bar: the queen corner (portrait + speech box, which carries the wave descriptions) at the left,
    /// then Adam's shop with every card side by side (no scroll).</item>
    /// <item>Left rail, "what is coming": objective, wave tracker with the next wave's enemies, hazard forecast,
    /// triangle badge, and the power-up slot at its foot.</item>
    /// <item>Right rail, "what I command": colony buffs, the Almanac button, Burrow All, and Next Wave at its foot.</item>
    /// <item>Inside the window: the selected tower's card (just above the bottom bar on the side away from the
    /// tower, <see cref="TowerCardPanel"/>), the boss bar under the top bar, the controls help box and the Almanac window.</item>
    /// <item>The result panel's buttons sit in one row (Restart, Back to map, Home), so the amber lines have their own space.</item>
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

        internal const float TopBarHeight = HudFrameMath.TopBarHeight;
        internal const float BottomBarHeight = HudFrameMath.BottomBarHeight;
        internal const float RailWidth = HudFrameMath.RailWidth;
        internal const float RailPad = 8f;
        internal const float RailInner = RailWidth - 2f * RailPad;

        internal const string LeftRailName = "Left Rail";
        internal const string RightRailName = "Right Rail";
        internal const string InnerEdgeName = "Frame Inner Edge";

        // The rail blocks' names. The tutorial's pointer and the hover tips find them by these names
        // (BootCampPlan.TrackerBlock / ForecastBlock, BootCampBuilder.AttachTips), so they are one set.
        internal const string ObjectiveBlockName = "Objective Block";
        internal const string TrackerBlockName = "Enemy Tracker";
        internal const string ForecastBlockName = "Hazard Forecast";
        internal const string TriangleBlockName = "Counter Triangle";
        internal const string BuffsBlockName = "Buffs Block";
        private const string NextLevelName = "Next Level";
        internal const string BackdropCameraName = "Backdrop Camera";
        private const string TopBarName = "Top Bar";
        private const string BottomBarName = "Bottom Bar";
        private const string QueenCornerName = "Queen Corner";
        private const string RunButtonsName = "Run Buttons";

        internal const float Gap = 12f;
        private const float QueenBarScale = 1f;
        // Top bar text (Nilly 12-04: the first pass at 36 was too small to read). Kit labels round to 10 px steps.
        internal const float TopTextSize = 48f;
        private const float TopLabelSize = 40f;
        private const float QueenLabelSize = 30f;
        private const float BadgeCrestSize = 64f;
        internal const float QueenFrameSize = 208f;
        private const float QueenArtSize = 192f;
        internal const float SpeechWidth = 364f;
        internal const float ShopLeft = 4f + QueenFrameSize + 8f + SpeechWidth + Gap;
        internal const float ShopRight = Gap;
        private const float CardSpacing = 8f;
        private const float CardClusterScale = 0.6f;
        // Cards show the tower and its cost only since 12-06 (Nilly: the names were too hard to read);
        // the name and description open in the hover box. The 32 px card art is drawn at 3x.
        private const float CardIconPad = 112f;
        private const float CardIconSize = 96f;
        private const float CardCostSize = 30f;
        private static readonly Color CardIconWellColor = new Color(1f, 0.93f, 0.78f, 0.32f);
        private const float DescriptionTextSize = 24f;
        private static readonly Vector2 DescriptionSize = new Vector2(300f, 150f);
        private const int DescriptionSortingOrder = 20;
        // Keeps the cards clear of the bar's frame (some kits hang icicles or flames off it).
        internal const float ShopInset = 12f;
        private static readonly Vector2 TopButtonSize = new Vector2(104f, 80f);

        // Rail blocks, top to bottom (DESIGN 2.2). The slot and Next Wave are pinned to the rails' feet.
        private const float BlockGap = 8f;
        private const float ObjectiveHeight = 84f;
        private const float TrackerHeight = 240f;
        private const float ForecastHeight = 96f;
        private const float BadgeHeight = 128f;
        private const float SlotHeight = 152f;
        private const float BuffsHeight = 40f + BuffRows * 52f;
        // F6 (12-08): a kit button is at least 96 tall, or Unity shrinks its borders onto the label. Burrow All is
        // that floor (P1a-4): the docked tower card ends just above it, so every unit it gives is the card's.
        private const float BurrowAllHeight = 96f;
        // Clear of a kit button's side art (Carpenter's posts are the widest).
        private const float RailButtonInset = 26f;
        internal const float NextWaveHeight = 120f;
        private const float AlmanacButtonHeight = 96f;
        private const float RailTitleSize = 22f;
        private const float RailTextSize = 20f;
        private const int PipCount = 24;
        private const float PipSize = 20f;
        private const int NextKinds = 4;
        private const float NextIconSize = 40f;
        private const int BuffRows = 6;
        private const float InnerEdgeOverlap = 8f;

        // Opaque: nothing of the map may show through the frame.
        private static readonly Color BarColor = new Color(0.06f, 0.08f, 0.07f, 1f);
        internal static readonly Color FrameColor = new Color(0.14f, 0.18f, 0.15f, 1f);
        internal static readonly Color BlockColor = new Color(0.1f, 0.13f, 0.11f, 1f);
        private static readonly Color EdgeColor = new Color(0.27f, 0.33f, 0.28f, 1f);
        internal static readonly Color PlateTextColor = new Color(0.93f, 0.95f, 0.93f, 1f);
        private static readonly Color PipColor = new Color(0.02f, 0.03f, 0.02f, 1f);
        private static readonly Color PipFillColor = new Color(0.93f, 0.95f, 0.93f, 1f);
        private static readonly Color SpeechColor = new Color(0.1f, 0.12f, 0.11f, 0.95f);
        // The room between the speech box's kit frame and the Queen's words.
        private const float SpeechPad = 6f;

        private const string HexFillPath = "Assets/_Game/Features/WorldMap/Art/Hex_Fill.png";
        private const string HexOutlinePath = "Assets/_Game/Features/WorldMap/Art/Hex_Outline.png";
        private const string BuffIconFormat = "Assets/_Game/Features/WorldMap/Art/Icon_Buff_{0}.png";

        // Every battle scene's camera gets the window. A scene that is not there yet (another work package
        // makes L10_Field) is skipped; its own builder can call SetCameraWindow.
        private static readonly string[] LevelGameplayScenes =
        {
            "Assets/_Game/Scenes/Levels/L00_TutorialHill/L00_TutorialHill_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/L01_Meadow/L01_Meadow_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/L10_Field/L10_Field_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/B2_KnowYourAnts/B2_KnowYourAnts_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/B3_WeatherTheHill/B3_WeatherTheHill_Gameplay.unity",
            "Assets/_Game/Scenes/Levels/B4_RoyalDecree/B4_RoyalDecree_Gameplay.unity",
        };

        [MenuItem("Tools/Hold the Hill/Alpha/Lay Out Battle Screen (frame: bars, rails, queen corner)")]
        private static void BuildMenu()
        {
            if (!BuilderFreeze.Allow(nameof(HudLayoutBuilder)))
            {
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Build();
            }
        }

        /// <summary>Batch entry: <c>-executeMethod HoldTheHill.EditorTools.HudLayoutBuilder.BuildFromCommandLine</c>.</summary>
        public static void BuildFromCommandLine()
        {
            if (!BuilderFreeze.Allow(nameof(HudLayoutBuilder)))
            {
                return;
            }

            Build();
            AssetDatabase.SaveAssets();
        }

        internal static void Build()
        {
            LayOutShopPrefabs();
            LayOutUiScene();
            foreach (string path in LevelGameplayScenes)
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                Scene level = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                SetCameraWindow(level);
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

                    // Polish 12-09: the kingdom icons are dark (fire red, carpenter brown) on a dark card.
                    // A soft light disc behind the icon lifts them without touching the art.
                    const string wellName = "Icon Well";
                    Transform well = t.Find(wellName);
                    if (well == null)
                    {
                        var wellObject = new GameObject(wellName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)) { layer = icon.gameObject.layer };
                        wellObject.transform.SetParent(t, false);
                        well = wellObject.transform;
                    }

                    var wellImage = well.GetComponent<Image>();
                    wellImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
                    wellImage.color = CardIconWellColor;
                    wellImage.raycastTarget = false;
                    Place(well, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f - (CardIconPad - CardIconSize) / 2f + 4f), new Vector2(CardIconSize + 8f, CardIconSize + 8f));
                    // Behind the icon: only moved when it is in front, so a rerun leaves the order alone.
                    if (well.GetSiblingIndex() > icon.GetSiblingIndex())
                    {
                        well.SetSiblingIndex(icon.GetSiblingIndex());
                    }
                }

                if (t.Find("towerName") is Transform name)
                {
                    name.gameObject.SetActive(false);
                }

                // The cluster's three drops sit about (+48, -5) from its centre; this puts them left of the cost.
                // Eight towers share the bar (about 157 units a card since the frame, 118 before), so the
                // drops are drawn smaller and the cost sits close.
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

                // F6 (12-08): the card's own pad, icon well and price plate replace the general panel
                // and icon frame the theme builder put on it.
                if (root.TryGetComponent(out Image cardPad))
                {
                    KitDressing.Image(cardPad, KitSlot.CardPad);
                }

                if (t.Find("TowerIconPad") is Transform iconPad && iconPad.TryGetComponent(out Image iconPadImage))
                {
                    KitDressing.Image(iconPadImage, KitSlot.CardWell, animate: false);
                }

                AddPricePlate(root);
                if (t.Find("realcost") is Transform priced && priced.TryGetComponent(out TMP_Text pricedText))
                {
                    KitDressing.Text(pricedText, KitText.Role.Body, KitSlot.CardPricePlate);
                }

                AddTooDearMark(root);

                // AX 8 (12-08): the card's number key in its top-left corner; ShopPlacerBinding writes the number
                // (the card's place in the level's offers) and hides the tag between levels.
                TextMeshProUGUI cardKey = KeyTag(t, "1", new Vector2(0f, 1f), new Vector2(4f, -4f), root.layer);
                cardKey.transform.parent.gameObject.SetActive(false);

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
                                description.fontSizeMin = MinReadable;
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

            // FX3 (12-08), coordinator call for Nilly to overturn: with no kingdom chosen, every battle wears the plain
            // kit, as the World Map does (KingdomThemeBuilder sets the same on a Kingdom Select rerun).
            if (canvas.TryGetComponent(out KingdomThemeSource themeSource))
            {
                var themeSo = new SerializedObject(themeSource);
                themeSo.FindProperty("_plainWhenNone").boolValue = true;
                themeSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogError("The UI canvas has no KingdomThemeSource; run Build Kingdom Select.");
            }

            // The bars are laid out in 1920 canvas units; on a screen narrower than 16:9 a width-and-height
            // match left the eight cards about 79 units wide (unreadable at 5:4). Expand keeps the width.
            if (canvas.TryGetComponent(out CanvasScaler scaler))
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = B.ReferenceResolution;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }

            // AX 5 (12-08): the Settings UI size reaches the battle HUD the way it reaches the world map: the words
            // grow or shrink inside the same boxes (the frame has no room to grow).
            if (!canvas.TryGetComponent(out SettingsTextSize _))
            {
                canvas.gameObject.AddComponent<SettingsTextSize>();
            }

            // The wave line lives in the queen corner; bring it out before the corner is remade.
            WaveDescriptionLabel waveLine = B.FindInScene<WaveDescriptionLabel>(ui);
            if (waveLine != null)
            {
                waveLine.transform.SetParent(hud, false);
            }

            // The rails are remade each run and hold only their own blocks: the slot, Next Wave and the
            // Almanac button stay where their builders put them in the hierarchy and are placed over the rails.
            // The rail components sit on the HUD, above the blocks they show and hide.
            foreach (string name in new[] { TopBarName, BottomBarName, LeftRailName, RightRailName, InnerEdgeName, QueenCornerName, RunButtonsName })
            {
                for (Transform old = hud.Find(name); old != null; old = hud.Find(name))
                {
                    Object.DestroyImmediate(old.gameObject);
                }
            }

            foreach (var type in new[] { typeof(RailObjective), typeof(RailWaveTracker), typeof(RailHazardForecast), typeof(RailTriangleBadge), typeof(RailBuffList) })
            {
                foreach (Component old in hud.GetComponents(type))
                {
                    Object.DestroyImmediate(old);
                }
            }

            // Frame first, so everything else draws over it. It catches clicks, so no tower is built under it.
            Image bottomBar = Bar(hud, BottomBarName, new Vector2(0f, 0f), BottomBarHeight, layer);
            Image topBar = Bar(hud, TopBarName, new Vector2(0f, 1f), TopBarHeight, layer);
            Image leftRail = Rail(hud, LeftRailName, true, layer);
            Image rightRail = Rail(hud, RightRailName, false, layer);
            Image edge = InnerEdge(hud, layer);
            edge.transform.SetAsFirstSibling();
            rightRail.transform.SetAsFirstSibling();
            leftRail.transform.SetAsFirstSibling();
            bottomBar.transform.SetAsFirstSibling();
            topBar.transform.SetAsFirstSibling();

            LayOutLeftRail(ui, hud, leftRail.transform, layer);
            Button burrowAll = LayOutRightRail(ui, hud, rightRail.transform, layer);
            LayOutTopBar(ui, hud, burrowAll, layer);
            LayOutQueenCorner(hud, waveLine, roster, layer);
            LayOutShopInstance(ui);
            LayOutOverlays(ui, layer);
            LayOutResultPanel(ui, layer);
            EnsureBackdropCamera(ui);
            // The battle-feel pieces (Queen-hit vignette, wave banner, Honeydew coins) are made by the art builder.
            BetaArtBuilder.LayOutFeel(hud);
            // The siege's own pieces (muster bar, queue, Charge, banner) are made and placed by its builder.
            SiegeBuilder.LayOutHud(ui, hud, layer);
            // After the siege, so its Charge button is there to hide too.
            LayOutPauseMenu(ui);
            WireResultHides(ui, hud);

            // The rails and the top bar buttons were just remade, so their one-line tooltips are gone:
            // the tutorial builder puts them back by name (it only adds a component, it moves nothing).
            BootCampBuilder.AttachTips(ui);

            EditorSceneManager.MarkSceneDirty(ui);
            EditorSceneManager.SaveScene(ui);
        }

        // A side rail: against the screen's side, between the two bars. Opaque, like the bars.
        private static Image Rail(Transform hud, string name, bool left, int layer)
        {
            Image rail = B.MakeImage(hud, name, BarColor, layer);
            RectTransform rect = rail.rectTransform;
            float x = left ? 0f : 1f;
            rect.anchorMin = new Vector2(x, 0f);
            rect.anchorMax = new Vector2(x, 1f);
            rect.pivot = new Vector2(x, 0.5f);
            rect.offsetMin = new Vector2(left ? 0f : -RailWidth, BottomBarHeight);
            rect.offsetMax = new Vector2(left ? RailWidth : 0f, -TopBarHeight);
            // F6 (12-08): the rail's own text-safe column piece, drawn Tiled.
            KitDressing.Image(rail, KitSlot.RailPanel);
            return rail;
        }

        // The window's edge, drawn over the inner sides of the bars and rails so the frame reads as one
        // piece: thin flat strips (the look with no kit) under a kit border with its middle left open.
        private static Image InnerEdge(Transform hud, int layer)
        {
            Image edge = B.MakeImage(hud, InnerEdgeName, new Color(1f, 1f, 1f, 0f), layer);
            RectTransform rect = edge.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(RailWidth - InnerEdgeOverlap, BottomBarHeight - InnerEdgeOverlap);
            rect.offsetMax = new Vector2(-(RailWidth - InnerEdgeOverlap), -(TopBarHeight - InnerEdgeOverlap));
            edge.raycastTarget = false;
            edge.type = Image.Type.Sliced;
            edge.fillCenter = false;
            KitDressing.Image(edge, KitSlot.RailInnerEdge, animate: false);

            const float strip = 3f;
            float inset = InnerEdgeOverlap - strip;
            for (int i = 0; i < 4; i++)
            {
                bool horizontal = i < 2;
                bool far = i % 2 == 1;
                Image line = B.MakeImage(edge.transform, $"Strip {i}", EdgeColor, layer);
                line.raycastTarget = false;
                RectTransform r = line.rectTransform;
                if (horizontal)
                {
                    r.anchorMin = new Vector2(0f, far ? 1f : 0f);
                    r.anchorMax = new Vector2(1f, far ? 1f : 0f);
                    r.pivot = new Vector2(0.5f, far ? 1f : 0f);
                    r.offsetMin = new Vector2(inset, far ? -inset - strip : inset);
                    r.offsetMax = new Vector2(-inset, far ? -inset : inset + strip);
                }
                else
                {
                    r.anchorMin = new Vector2(far ? 1f : 0f, 0f);
                    r.anchorMax = new Vector2(far ? 1f : 0f, 1f);
                    r.pivot = new Vector2(far ? 1f : 0f, 0.5f);
                    r.offsetMin = new Vector2(far ? -inset - strip : inset, inset);
                    r.offsetMax = new Vector2(far ? -inset : inset + strip, -inset);
                }
            }

            return edge;
        }

        // ---- Rails ----------------------------------------------------------------------------

        // One opaque block in a rail, measured from the rail's top.
        internal static Image Block(Transform rail, string name, float top, float height, int layer)
        {
            Image block = B.MakeImage(rail, name, BlockColor, layer);
            B.Anchor(block.rectTransform, new Vector2(0f, 1f), new Vector2(RailPad, -top), new Vector2(RailInner, height));
            block.raycastTarget = false;
            KitDressing.Image(block, KitSlot.RailBlock, animate: false);
            return block;
        }

        // Rail text: the team font (the thin pixel fonts are too hard to read small), never pale yellow.
        internal static TextMeshProUGUI RailText(Transform parent, string name, string content, float size,
            TextAlignmentOptions alignment, int layer, KitSlot colourFrom = KitSlot.Well)
        {
            TextMeshProUGUI text = B.MakeText(parent, name, content, Mathf.RoundToInt(Mathf.Max(size, MinReadable)), alignment, layer);
            text.color = PlateTextColor;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            KitDressing.Text(text, KitText.Role.Small, colourFrom);
            return text;
        }

        private static void In(RectTransform rect, float x, float top, float width, float height)
        {
            B.Anchor(rect, new Vector2(0f, 1f), new Vector2(x, -top), new Vector2(width, height));
        }

        /// <summary>
        /// The smallest HUD text, in reference-canvas units: 21 is 14 px at 1280x720 (polish pass 12-09:
        /// lines of 7 to 10 px at 720p could not be read).
        /// </summary>
        internal const float MinReadable = 21f;

        internal static void Shrinks(TMP_Text text, float min, float max)
        {
            max = Mathf.Max(max, MinReadable);
            min = Mathf.Clamp(min, MinReadable, max);
            text.enableAutoSizing = true;
            text.fontSizeMin = min;
            text.fontSizeMax = max;
            text.fontSize = max;
        }

        // A button with no art of its own: a flat plate, so nothing in the frame wears Unity's default
        // button sprite when no kingdom kit is on. A kit still swaps in its own button pieces.
        // P1a-4: colourFrom is the piece the button's face shows. The rail buttons (Next Wave, Burrow All) wear their
        // own pieces, whose text is white; their words took the plain button's colour (dark in pharaoh, field, army).
        private static void Flat(Button button, KitSlot colourFrom = KitSlot.ButtonNormal)
        {
            if (button.targetGraphic is Image graphic)
            {
                graphic.sprite = null;
                graphic.type = Image.Type.Simple;
                graphic.color = FrameColor;
            }

            // Frame buttons are small: their words stay in the team font, in the kit's colour. A wide
            // pixel font (Carpenter's) does not fit a 184-unit rail button at its smallest whole size.
            // Run this builder after the kingdom theme builder, which dresses every HUD button as Body.
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = PlateTextColor;
                KitDressing.Text(label, KitText.Role.Small, colourFrom);
            }
        }

        /// <summary>
        /// A rail button's label and key hint in its own pieces' text colours, the disabled piece's while it cannot
        /// be pressed (P1a-4: a disabled Next Wave read dark grey on grey). Every kit's disabled text is 190 grey,
        /// at least 4.9:1 on its disabled face; the normal text is white.
        /// </summary>
        internal static void RailLabels(Button button, KitSlot normal, KitSlot disabled)
        {
            RailButtonLabels labels = button.GetComponent<RailButtonLabels>();
            if (labels == null)
            {
                labels = button.gameObject.AddComponent<RailButtonLabels>();
            }

            var texts = new List<TMP_Text>();
            foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.transform.parent == button.transform)
                {
                    texts.Add(text);
                }
            }

            labels.SetForBuilder(normal, disabled, texts.ToArray());
            EditorUtility.SetDirty(labels);
        }

        // Writes a piece's label from the strings tables, so a rerun picks up changed words for pieces made by an
        // older builder (Next wave, Next level, Target order) that only lay them out. The key hint is skipped.
        private static void SetLabel(Component piece, string text)
        {
            foreach (TMP_Text label in piece.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.gameObject.name != "Key Hint")
                {
                    if (label.text != text)
                    {
                        label.text = text;
                        EditorUtility.SetDirty(label);
                    }

                    return;
                }
            }
        }

        /// <summary>
        /// A rail button's label and its key ("Space", "B", for Next Wave, Burrow All and Charge).
        /// KC (12-08): the key is a tag at the button's corner, white on its own dark plate like every other key
        /// in the frame, and the label has the button's face to itself. The key used to be a second line under the
        /// label, in the kit's text colour: a rail button's face is 38 to 54 units high in the kits (the pieces are
        /// fixed 66 x 36 and 66 x 40 px pictures), so the key sat on the bottom frame, white on Sugar's stripes.
        /// </summary>
        internal static void KeyHint(Button button, string key, int layer, KitSlot colourFrom = KitSlot.ButtonNormal, Vector2? tagOffset = null)
        {
            Transform old = button.transform.Find("Key Hint");
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                B.Stretch(label.rectTransform, Vector2.zero);
                label.rectTransform.offsetMin = new Vector2(RailFaceInsetX, RailFaceInsetY);
                label.rectTransform.offsetMax = new Vector2(-RailFaceInsetX, -RailFaceInsetY);
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Overflow;
                // 22: "Burrow all" and "Next wave" are 100 units wide at it, inside the narrowest face (116).
                Shrinks(label, MinReadable, RailButtonLabelSize);
            }

            KeyTag(button.transform, key, new Vector2(1f, 0f), tagOffset ?? new Vector2(-2f, 2f), layer);
        }

        /// <summary>
        /// SM (12-09): where Charge's key tag sits, from the button's bottom right corner. The kit pieces are
        /// 66 x 40 px pictures drawn at their own shape on the 184 x 120 button, and the drawn part stops up to
        /// 4 px short of the picture's right side and foot (Fire's and plain's disabled piece), which is 11.2 and
        /// 15.4 units on the button. At (-2, 2) the tag hung in that empty strip, outside the drawn box. Here it
        /// lies on the frame's bottom right corner in all six kits, 7 units under the label's lowest letter.
        /// </summary>
        internal static readonly Vector2 KeyTagInsidePiece = new Vector2(-14f, 18f);

        /// <summary>
        /// The widest frame of a rail button's piece, in units, on a 184-wide button: 12 kit px of 66 at the sides
        /// (33.5) and 11 of 36 at the top and bottom of the shortest one (29.3 at 96 high). Measured from the six
        /// kits' next_wave, burrow_all and charge pictures.
        /// </summary>
        internal const float RailButtonLabelSize = 22f;
        internal const float RailFaceInsetX = 34f;
        internal const float RailFaceInsetY = 30f;
        /// <summary>The objective line's side margin on its block.</summary>
        internal const float ObjectiveInsetX = 12f;

        // AX 8 (12-08): the keys named on the controls they press. Key names are not words to translate, so they
        // live here, not in a strings file.
        private const string SpeedKey = "T";
        private const string HelpKey = "F1";
        private const string PauseKey = "Esc";
        private const string UpgradeKey = "U";
        private const string SellKey = "S";
        private const string CycleTargetKey = "R";
        private const float KeyTagHeight = 26f;
        private static readonly Color KeyTagColor = new Color(0.02f, 0.02f, 0.02f, 0.85f);

        // A key tag's width: square for one letter, wider for "F1" and "Esc".
        private static float KeyTagWidth(string key) => Mathf.Max(KeyTagHeight, 12f + 12f * key.Length);

        // The room between a word and the key tag beside it.
        private const float KeyTagGap = 4f;

        // A key's name in white on a small dark plate at one corner of a control (AX 8). Not kit-dressed, so it
        // reads the same on every kingdom's kit; drawn over the control, and never takes a click.
        private static TextMeshProUGUI KeyTag(Transform parent, string key, Vector2 corner, Vector2 offset, int layer)
        {
            // A rerun keeps the tag it made last time (made anew, every rerun rewrote TowerCardBase.prefab's ids).
            Transform old = parent.Find(ShopPlacerBinding.KeyTagName);
            Image plate = old != null ? old.GetComponent<Image>() : null;
            if (plate == null)
            {
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }

                plate = B.MakeImage(parent, ShopPlacerBinding.KeyTagName, KeyTagColor, layer);
            }

            plate.color = KeyTagColor;
            plate.raycastTarget = false;
            RectTransform rect = plate.rectTransform;
            rect.anchorMin = corner;
            rect.anchorMax = corner;
            rect.pivot = corner;
            rect.anchoredPosition = offset;
            rect.sizeDelta = new Vector2(KeyTagWidth(key), KeyTagHeight);
            plate.transform.SetAsLastSibling();

            Transform oldText = plate.transform.Find("Key");
            TextMeshProUGUI text = oldText != null ? oldText.GetComponent<TextMeshProUGUI>() : null;
            if (text == null)
            {
                text = B.MakeText(plate.transform, "Key", key, (int)MinReadable, TextAlignmentOptions.Center, layer);
            }

            // Flat and the theme builder dress every label under a button; the key's letter stays white on its dark tag.
            if (text.TryGetComponent(out KitText dressed))
            {
                Object.DestroyImmediate(dressed);
            }

            text.text = key;
            text.fontSize = MinReadable;
            text.alignment = TextAlignmentOptions.Center;
            B.Stretch(text.rectTransform, Vector2.zero);
            text.color = Color.white;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = false;
            text.raycastTarget = false;
            return text;
        }

        private static void LayOutLeftRail(Scene ui, Transform hud, Transform rail, int layer)
        {
            float top = RailPad;

            // Objective plate: one line.
            Image objective = Block(rail, ObjectiveBlockName, top, ObjectiveHeight, layer);
            // KC (12-08): the objective sits on the rail's plain block, like the blocks under it. It wore the
            // kit's plaque (KitSlot.RailPlaque, a fixed 66 x 40 px picture), whose face at this size is 118 x 38
            // units in the Army and Sugar kits: "Hold 3 waves" needs 127 at the smallest readable size, so the
            // words ran through the frame in every kit and off the rail in Sugar.
            TextMeshProUGUI objectiveLine = RailText(objective.transform, "Line", FrameStrings.ObjectiveDefend, 26f, TextAlignmentOptions.Center, layer);
            B.Stretch(objectiveLine.rectTransform, new Vector2(ObjectiveInsetX, 8f));
            objectiveLine.overflowMode = TextOverflowModes.Overflow;
            Shrinks(objectiveLine, MinReadable, 26f);
            var objectiveSo = new SerializedObject(hud.gameObject.AddComponent<RailObjective>());
            objectiveSo.FindProperty("_line").objectReferenceValue = objectiveLine;
            objectiveSo.ApplyModifiedPropertiesWithoutUndo();
            top += ObjectiveHeight + BlockGap;

            // Wave tracker: a pip per wave, then what the next wave brings.
            Image tracker = Block(rail, TrackerBlockName, top, TrackerHeight, layer);
            float inner = RailInner - 20f;
            TextMeshProUGUI wavesTitle = RailText(tracker.transform, "Title", FrameStrings.WavesTitle, RailTitleSize, TextAlignmentOptions.MidlineLeft, layer);
            In(wavesTitle.rectTransform, 10f, 8f, inner, 28f);

            const float pipGap = 4f;
            int perRow = Mathf.FloorToInt((inner + pipGap) / (PipSize + pipGap));
            int rows = Mathf.CeilToInt(PipCount / (float)perRow);
            float pipsHeight = rows * PipSize + (rows - 1) * pipGap;
            var pipsObject = new GameObject("Pips", typeof(RectTransform)) { layer = layer };
            pipsObject.transform.SetParent(tracker.transform, false);
            In((RectTransform)pipsObject.transform, 10f, 42f, inner, pipsHeight);
            var pips = new Image[PipCount];
            var fills = new Image[PipCount];
            for (int i = 0; i < PipCount; i++)
            {
                pips[i] = B.MakeImage(pipsObject.transform, $"Pip {i + 1}", PipColor, layer);
                pips[i].raycastTarget = false;
                // Each pip is placed by hand, centred on its cell, so it can pulse without a layout group fighting it.
                RectTransform pip = pips[i].rectTransform;
                pip.anchorMin = pip.anchorMax = new Vector2(0f, 1f);
                pip.pivot = new Vector2(0.5f, 0.5f);
                pip.sizeDelta = new Vector2(PipSize, PipSize);
                pip.anchoredPosition = new Vector2(
                    (i % perRow) * (PipSize + pipGap) + PipSize / 2f, -((i / perRow) * (PipSize + pipGap) + PipSize / 2f));
                KitDressing.Image(pips[i], KitSlot.ToggleBox, animate: false);

                fills[i] = B.MakeImage(pip, "Fill", PipFillColor, layer);
                fills[i].raycastTarget = false;
                B.Stretch(fills[i].rectTransform, new Vector2(4f, 4f));
                fills[i].enabled = false;
            }

            float nextTop = 42f + pipsHeight + 10f;
            TextMeshProUGUI nextTitle = RailText(tracker.transform, "Next Title", FrameStrings.NextTitle, RailTitleSize, TextAlignmentOptions.MidlineLeft, layer);
            In(nextTitle.rectTransform, 10f, nextTop, inner, 28f);
            nextTitle.textWrappingMode = TextWrappingModes.NoWrap;
            Shrinks(nextTitle, 14f, RailTitleSize);
            var nextIcons = new Image[NextKinds];
            var nextCounts = new TMP_Text[NextKinds];
            float cell = inner / NextKinds;
            for (int i = 0; i < NextKinds; i++)
            {
                nextIcons[i] = B.MakeImage(tracker.transform, $"Next Icon {i + 1}", Color.white, layer);
                nextIcons[i].raycastTarget = false;
                nextIcons[i].preserveAspect = true;
                In(nextIcons[i].rectTransform, 10f + i * cell + (cell - NextIconSize) / 2f, nextTop + 34f, NextIconSize, NextIconSize);
                nextIcons[i].gameObject.SetActive(false);

                TextMeshProUGUI count = RailText(tracker.transform, $"Next Count {i + 1}", string.Format(FrameStrings.EnemyCountFormat, 0), RailTextSize,
                    TextAlignmentOptions.Center, layer);
                count.textWrappingMode = TextWrappingModes.NoWrap;
                In(count.rectTransform, 10f + i * cell, nextTop + 34f + NextIconSize + 2f, cell, 26f);
                count.gameObject.SetActive(false);
                nextCounts[i] = count;
            }

            TextMeshProUGUI more = RailText(tracker.transform, "More", string.Empty, 18f, TextAlignmentOptions.MidlineLeft, layer);
            In(more.rectTransform, 10f, nextTop + 34f + NextIconSize + 30f, inner, 24f);
            more.gameObject.SetActive(false);

            var trackerSo = new SerializedObject(hud.gameObject.AddComponent<RailWaveTracker>());
            SetArray(trackerSo.FindProperty("_pips"), pips);
            SetArray(trackerSo.FindProperty("_pipFills"), fills);
            trackerSo.FindProperty("_nextTitle").objectReferenceValue = nextTitle;
            SetArray(trackerSo.FindProperty("_nextIcons"), nextIcons);
            SetArray(trackerSo.FindProperty("_nextCounts"), nextCounts);
            trackerSo.FindProperty("_more").objectReferenceValue = more;
            trackerSo.ApplyModifiedPropertiesWithoutUndo();
            top += TrackerHeight + BlockGap;

            // Hazard forecast: icon, then name and seconds. "Clear skies" when nothing is due.
            Image forecast = Block(rail, ForecastBlockName, top, ForecastHeight, layer);
            Image hazardFrame = B.MakeImage(forecast.transform, "Icon Frame", FrameColor, layer);
            hazardFrame.raycastTarget = false;
            // A smaller icon leaves the line room for a whole word ("Rotten Honeydew" broke mid-word).
            B.Anchor(hazardFrame.rectTransform, new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(48f, 48f));
            KitDressing.Image(hazardFrame, KitSlot.RailForecastSocket, animate: false);
            Image hazardIcon = B.MakeImage(hazardFrame.transform, "Icon", Color.white, layer);
            hazardIcon.raycastTarget = false;
            hazardIcon.preserveAspect = true;
            B.Anchor(hazardIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f));
            hazardIcon.enabled = false;
            TextMeshProUGUI hazardLine = RailText(forecast.transform, "Line", FrameStrings.HazardClear, RailTextSize, TextAlignmentOptions.MidlineLeft, layer);
            B.Stretch(hazardLine.rectTransform, Vector2.zero);
            hazardLine.rectTransform.offsetMin = new Vector2(58f, 6f);
            hazardLine.rectTransform.offsetMax = new Vector2(-6f, -6f);
            Shrinks(hazardLine, 14f, RailTextSize);
            var forecastSo = new SerializedObject(hud.gameObject.AddComponent<RailHazardForecast>());
            forecastSo.FindProperty("_icon").objectReferenceValue = hazardIcon;
            forecastSo.FindProperty("_line").objectReferenceValue = hazardLine;
            forecastSo.ApplyModifiedPropertiesWithoutUndo();
            top += ForecastHeight + BlockGap;

            // Triangle badge: a small hex of six wedges. The campaign feeds it; hidden outside map battles.
            Image badge = Block(rail, TriangleBlockName, top, BadgeHeight, layer);
            var hexFill = AssetDatabase.LoadAssetAtPath<Sprite>(HexFillPath);
            var hexOutline = AssetDatabase.LoadAssetAtPath<Sprite>(HexOutlinePath);
            if (hexFill == null)
            {
                Debug.LogError($"No hex sprite at {HexFillPath}; the triangle badge has no wedges.");
            }

            var hex = new GameObject("Hex", typeof(RectTransform)) { layer = layer };
            hex.transform.SetParent(badge.transform, false);
            B.Anchor((RectTransform)hex.transform, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(84f, 84f));
            var wedges = new Image[6];
            for (int i = 0; i < wedges.Length; i++)
            {
                // The same hex six times, each showing one sixth: wedge 1 is the upper right, then clockwise.
                Image wedge = B.MakeImage(hex.transform, $"Wedge {i + 1}", new Color(0.22f, 0.25f, 0.24f, 1f), layer);
                wedge.raycastTarget = false;
                wedge.sprite = hexFill;
                wedge.preserveAspect = true;
                wedge.type = Image.Type.Filled;
                wedge.fillMethod = Image.FillMethod.Radial360;
                wedge.fillOrigin = (int)Image.Origin360.Top;
                wedge.fillClockwise = true;
                wedge.fillAmount = 1f / 6f;
                B.Stretch(wedge.rectTransform, Vector2.zero);
                wedge.rectTransform.localEulerAngles = new Vector3(0f, 0f, -60f * i);
                wedges[i] = wedge;
            }

            if (hexOutline != null)
            {
                Image outline = B.MakeImage(hex.transform, "Outline", PlateTextColor, layer);
                outline.raycastTarget = false;
                outline.sprite = hexOutline;
                outline.preserveAspect = true;
                B.Stretch(outline.rectTransform, Vector2.zero);
            }

            TextMeshProUGUI badgeLine = RailText(badge.transform, "Line", string.Format(FrameStrings.TriangleFormat, 1, 6), 18f, TextAlignmentOptions.Center, layer);
            badgeLine.rectTransform.anchorMin = Vector2.zero;
            badgeLine.rectTransform.anchorMax = new Vector2(1f, 0f);
            badgeLine.rectTransform.pivot = new Vector2(0.5f, 0f);
            badgeLine.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            badgeLine.rectTransform.sizeDelta = new Vector2(-12f, 24f);
            badgeLine.textWrappingMode = TextWrappingModes.NoWrap;
            var badgeSo = new SerializedObject(hud.gameObject.AddComponent<RailTriangleBadge>());
            badgeSo.FindProperty("_block").objectReferenceValue = badge.gameObject;
            SetArray(badgeSo.FindProperty("_wedges"), wedges);
            badgeSo.FindProperty("_line").objectReferenceValue = badgeLine;
            badgeSo.ApplyModifiedPropertiesWithoutUndo();

            // The power-up slot, pinned to the rail's foot (it was at the bottom right).
            PowerUpSlotPanel slot = B.FindInScene<PowerUpSlotPanel>(ui);
            if (slot != null)
            {
                B.Anchor((RectTransform)slot.transform, Vector2.zero, new Vector2(RailPad, BottomBarHeight + RailPad), new Vector2(RailInner, SlotHeight));
                var slotSo = new SerializedObject(slot);
                if (slotSo.FindProperty("_button").objectReferenceValue is Button slotButton)
                {
                    Flat(slotButton);
                }

                if (slotSo.FindProperty("_icon").objectReferenceValue is Image icon)
                {
                    B.Anchor(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(40f, 40f));
                }

                if (slotSo.FindProperty("_label").objectReferenceValue is TMP_Text label)
                {
                    B.Stretch(label.rectTransform, Vector2.zero);
                    // I-D (12-08): the label ended 8 units in, under the kit button's frame, so "No power-up" ran into
                    // the frame art ("No power-u"). It now ends inside the widest frame of the slot's kit pieces and
                    // wraps a word to the next line when the row is full.
                    // FX3 (12-08): inside the frame at the top and bottom too (a used power-up's notice ran to four
                    // lines over the frame), and from the frame on the left; PowerUpSlotPanel moves the words right of
                    // the icon while it shows (_iconRoom).
                    KitSlot[] pieces = { KitSlot.ButtonNormal, KitSlot.ButtonHover, KitSlot.ButtonPressed, KitSlot.ButtonDisabled };
                    float frame = WidestKitBorder(pieces);
                    float frameY = WidestKitBorder(false, pieces);
                    label.rectTransform.offsetMin = new Vector2(frame, frameY);
                    label.rectTransform.offsetMax = new Vector2(-frame, -frameY);
                    label.margin = Vector4.zero;
                    label.alignment = TextAlignmentOptions.MidlineLeft;
                    label.textWrappingMode = TextWrappingModes.Normal;
                    Shrinks(label, 12f, 20f);
                    float iconRoom = Mathf.Max(0f, SlotLabelLeft - frame);
                    slotSo.FindProperty("_iconRoom").floatValue = iconRoom;
                    slotSo.ApplyModifiedPropertiesWithoutUndo();
                    CheckSlotLabel(label, RailInner - 2f * frame, SlotHeight - 2f * frameY, iconRoom);

                    // FX3 (12-08): a used power-up's notice shows on the disabled piece (the slot is empty), in the
                    // normal piece's text colour: black on 72 grey in the Army kit (2:1). The words now take the
                    // disabled piece's text colour while the slot cannot be clicked: 4.58:1 or better in every kit.
                    if (slotSo.FindProperty("_button").objectReferenceValue is Button stateButton)
                    {
                        RailButtonLabels colours = stateButton.GetComponent<RailButtonLabels>();
                        if (colours == null)
                        {
                            colours = stateButton.gameObject.AddComponent<RailButtonLabels>();
                        }

                        colours.SetForBuilder(KitSlot.ButtonNormal, KitSlot.ButtonDisabled, new[] { label });
                        EditorUtility.SetDirty(colours);
                    }
                }
            }
        }

        // The power-up slot's label starts at its 40-unit icon's right edge (the icon sits at 10). With the label ending
        // inside the kit frame, 4 more units are what let "power-up" fit its own line at 21.
        private const float SlotLabelLeft = 50f;

        // The widest left or right 9-slice border, in canvas units, that any UI kit gives these pieces: a kit draws its
        // borders at KingdomUiKit.PixelScale canvas units per kit pixel (KitImage).
        private static float WidestKitBorder(params KitSlot[] slots) => WidestKitBorder(true, slots);

        // The same for the left and right borders (sides) or the top and bottom ones.
        private static float WidestKitBorder(bool sides, params KitSlot[] slots)
        {
            float widest = 0f;
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(KingdomUiKit)))
            {
                var kit = AssetDatabase.LoadAssetAtPath<KingdomUiKit>(AssetDatabase.GUIDToAssetPath(guid));
                if (kit == null)
                {
                    continue;
                }

                foreach (KitSlot slot in slots)
                {
                    KitPiece piece = kit.Piece(slot);
                    if (piece != null && piece.HasFrames)
                    {
                        Vector4 border = piece.Frames[0].border;
                        float edge = sides ? Mathf.Max(border.x, border.z) : Mathf.Max(border.y, border.w);
                        widest = Mathf.Max(widest, edge * KingdomUiKit.PixelScale);
                    }
                }
            }

            return widest;
        }

        // The slot label's fit check (as the tower card's plates), for every text the slot can show, at the label's
        // smallest size: each word fits the row on its own (the label wraps between words; "power-up" never breaks),
        // and the whole text fits the label's height. FX3 (12-08): it measured words only, so a notice that wrapped to
        // four lines passed. Texts shown with the icon (a name, "Click a tower", "Slot full", "Already max level") get
        // the row right of the icon; the empty line and the countdowns get the whole row. A used power-up's notice is
        // checked on the narrow row too: a drop picked up while it shows brings the icon back.
        private static void CheckSlotLabel(TMP_Text label, float width, float height, float iconRoom)
        {
            PowerUpSettings settings = null;
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(PowerUpSettings)))
            {
                settings = AssetDatabase.LoadAssetAtPath<PowerUpSettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (settings != null)
                {
                    break;
                }
            }

            float frenzy = settings != null ? settings.FrenzyDuration : 6f;
            float shell = settings != null ? settings.ShellDuration : 10f;
            var narrow = new List<string> { PowerUpStrings.PickTower, UiStrings.SlotFull, UiStrings.GiftAtMaxLevel };
            var wide = new List<string>
            {
                UiStrings.PowerUpEmpty,
                PowerUpSlotPanel.RunningLabel(frenzy, 0f),
                PowerUpSlotPanel.RunningLabel(0f, shell),
                PowerUpSlotPanel.RunningLabel(frenzy, shell),
            };

            foreach (PowerUpKind kind in System.Enum.GetValues(typeof(PowerUpKind)))
            {
                narrow.Add(PowerUpSlotPanel.NameLabel(kind));
                narrow.Add(PowerUpStrings.Used(kind, settings));
            }

            float saved = label.fontSize;
            bool auto = label.enableAutoSizing;
            Vector4 margin = label.margin;
            label.enableAutoSizing = false;
            label.fontSize = auto ? label.fontSizeMin : label.fontSize;
            label.margin = Vector4.zero;
            float worstWidth = float.MaxValue;
            float worstHeight = float.MaxValue;
            string worstWord = string.Empty;
            string worstText = string.Empty;

            void Measure(string text, float room)
            {
                string plain = System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", string.Empty);
                foreach (string word in plain.Split(' ', '\n'))
                {
                    if (word.Length == 0)
                    {
                        continue;
                    }

                    float spare = room - label.GetPreferredValues(word, 9999f, 9999f).x;
                    if (spare < worstWidth)
                    {
                        worstWidth = spare;
                        worstWord = word;
                    }
                }

                float spareHeight = height - label.GetPreferredValues(text, room, 9999f).y;
                if (spareHeight < worstHeight)
                {
                    worstHeight = spareHeight;
                    worstText = text.Replace("\n", " / ");
                }
            }

            foreach (string text in narrow)
            {
                Measure(text, width - iconRoom);
            }

            foreach (string text in wide)
            {
                Measure(text, width);
            }

            label.fontSize = saved;
            label.enableAutoSizing = auto;
            label.margin = margin;
            string line = $"[HudLayoutBuilder] power-up slot label: {width - iconRoom:0} units wide with the icon, {width:0} without, "
                + $"{height:0} tall; smallest spare width {worstWidth:0} units (\"{worstWord}\"), smallest spare height {worstHeight:0} units (\"{worstText}\").";
            if (worstWidth < 0f || worstHeight < 0f)
            {
                Debug.LogWarning(line);
            }
            else
            {
                Debug.Log(line);
            }
        }

        private static Button LayOutRightRail(Scene ui, Transform hud, Transform rail, int layer)
        {
            // Colony buffs: icon and amount per row. Hidden when there are none.
            Image buffs = Block(rail, BuffsBlockName, RailPad, BuffsHeight, layer);
            float inner = RailInner - 20f;
            TextMeshProUGUI title = RailText(buffs.transform, "Title", FrameStrings.BuffsTitle, RailTitleSize, TextAlignmentOptions.MidlineLeft, layer);
            In(title.rectTransform, 10f, 8f, inner, 28f);
            var icons = new Image[BuffRows];
            var lines = new TMP_Text[BuffRows];
            // Two lines a row: at the readable size a line like "+50 Honeydew at start" wraps rather than cuts.
            const float rowHeight = 52f;
            for (int i = 0; i < BuffRows; i++)
            {
                float y = 40f + i * rowHeight;
                icons[i] = B.MakeImage(buffs.transform, $"Icon {i + 1}", Color.white, layer);
                icons[i].raycastTarget = false;
                icons[i].preserveAspect = true;
                In(icons[i].rectTransform, 8f, y + 13f, 24f, 24f);
                TextMeshProUGUI line = RailText(buffs.transform, $"Line {i + 1}", string.Empty, MinReadable, TextAlignmentOptions.MidlineLeft, layer);
                line.textWrappingMode = TextWrappingModes.Normal;
                // No ellipsis: the second line is room the row has, not overflow ("+50 Honey…" before).
                line.overflowMode = TextOverflowModes.Overflow;
                In(line.rectTransform, 36f, y, RailInner - 36f - 6f, rowHeight - 2f);
                Shrinks(line, MinReadable, MinReadable);
                lines[i] = line;
            }

            var buffSo = new SerializedObject(hud.gameObject.AddComponent<RailBuffList>());
            buffSo.FindProperty("_block").objectReferenceValue = buffs.gameObject;
            SetArray(buffSo.FindProperty("_icons"), icons);
            SetArray(buffSo.FindProperty("_lines"), lines);
            buffSo.FindProperty("_honeydew").objectReferenceValue = BuffIcon("Honeydew");
            buffSo.FindProperty("_damage").objectReferenceValue = BuffIcon("Damage");
            buffSo.FindProperty("_speed").objectReferenceValue = BuffIcon("Speed");
            buffSo.FindProperty("_queen").objectReferenceValue = BuffIcon("Queen");
            buffSo.ApplyModifiedPropertiesWithoutUndo();

            // From the rail's foot up: Next Wave, Burrow All, the Almanac button.
            float foot = RailPad;
            NextWaveButton next = B.FindInScene<NextWaveButton>(ui);
            if (next != null)
            {
                B.Anchor((RectTransform)next.transform, new Vector2(1f, 0f), new Vector2(-RailPad, BottomBarHeight + foot), new Vector2(RailInner, NextWaveHeight));
                KitDressing.Button(next.GetComponent<Button>(), KitSlot.NextWaveNormal, KitSlot.NextWaveHover, KitSlot.NextWavePressed, KitSlot.NextWaveDisabled);
                Flat(next.GetComponent<Button>(), KitSlot.NextWaveNormal);
                SetLabel(next, UiStrings.NextWave);
                KeyHint(next.GetComponent<Button>(), FrameStrings.NextWaveKey, layer, KitSlot.NextWaveNormal);
                RailLabels(next.GetComponent<Button>(), KitSlot.NextWaveNormal, KitSlot.NextWaveDisabled);
            }

            foot += NextWaveHeight + BlockGap;
            Button burrowAll = B.MakeButton(rail, "Burrow All Button", FrameStrings.BurrowAll, layer);
            B.Anchor((RectTransform)burrowAll.transform, new Vector2(1f, 0f), new Vector2(-RailPad, foot), new Vector2(RailInner, BurrowAllHeight));
            KitDressing.Button(burrowAll, KitSlot.BurrowAllNormal, KitSlot.BurrowAllHover, KitSlot.BurrowAllPressed, KitSlot.BurrowAllDisabled);
            Flat(burrowAll, KitSlot.BurrowAllNormal);
            KeyHint(burrowAll, FrameStrings.BurrowAllKey, layer, KitSlot.BurrowAllNormal);
            RailLabels(burrowAll, KitSlot.BurrowAllNormal, KitSlot.BurrowAllDisabled);

            foot += BurrowAllHeight + BlockGap;
            AlmanacPanel almanac = B.FindInScene<AlmanacPanel>(ui);
            if (almanac != null)
            {
                var almanacSo = new SerializedObject(almanac);
                if (almanacSo.FindProperty("_button").objectReferenceValue is Button open)
                {
                    B.Anchor((RectTransform)open.transform, new Vector2(1f, 0f), new Vector2(-RailPad, BottomBarHeight + foot),
                        new Vector2(RailInner, AlmanacButtonHeight));
                    KitDressing.Button(open);
                    Flat(open);
                    if (open.GetComponentInChildren<TMP_Text>(true) is TMP_Text openLabel)
                    {
                        B.Stretch(openLabel.rectTransform, Vector2.zero);
                        openLabel.rectTransform.offsetMin = new Vector2(RailButtonInset, 4f);
                        openLabel.rectTransform.offsetMax = new Vector2(-RailButtonInset, -4f);
                        openLabel.textWrappingMode = TextWrappingModes.NoWrap;
                        Shrinks(openLabel, 14f, 26f);
                    }
                }

                // The window opens inside the map window, on its left half, clear of the bars and rails.
                if (almanacSo.FindProperty("_window").objectReferenceValue is GameObject window)
                {
                    var rect = (RectTransform)window.transform;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = new Vector2(0.5f, 1f);
                    rect.pivot = new Vector2(0f, 0f);
                    rect.offsetMin = new Vector2(RailWidth + Gap, BottomBarHeight + Gap);
                    rect.offsetMax = new Vector2(-Gap, -(TopBarHeight + Gap));
                }

                // Its headings were pale yellow, which Nilly finds hard to read (12-06): the frame's text colour.
                almanacSo.FindProperty("_headerColor").colorValue = PlateTextColor;
                almanacSo.ApplyModifiedPropertiesWithoutUndo();
            }

            return burrowAll;
        }

        // The drawn 32 px buff icon; the world map's larger icon when the art is not in the project.
        private static Sprite BuffIcon(string buff)
        {
            Sprite drawn = BetaArtBuilder.BuffIcon(buff.ToLowerInvariant());
            return drawn != null ? drawn : AssetDatabase.LoadAssetAtPath<Sprite>(string.Format(BuffIconFormat, buff));
        }

        private static void SetArray(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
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

        private static void LayOutTopBar(Scene ui, Transform hud, Button burrowAll, int layer)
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
                        // Polish 12-09: the kit's pale text on the yellow fill could not be read ("Queen",
                        // "Enemy hill"). White on a dark plate reads on a full bar and an empty one.
                        text.color = Color.white;
                        if (label.TryGetComponent(out KitText kitText))
                        {
                            var kitSo = new SerializedObject(kitText);
                            kitSo.FindProperty("_useKitColour").boolValue = false;
                            kitSo.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }

                    const string plateName = "Label Plate";
                    Transform plate = rect.Find(plateName);
                    if (plate == null)
                    {
                        Image plateImage = B.MakeImage(rect, plateName, new Color(0.08f, 0.05f, 0.03f, 0.7f), layer);
                        plateImage.raycastTarget = false;
                        plate = plateImage.transform;
                    }

                    B.Anchor((RectTransform)plate, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(196f, QueenLabelSize + 6f));
                    plate.SetSiblingIndex(label.GetSiblingIndex());
                    label.SetAsLastSibling();

                    // AX 2 (12-08): the bar writes "Queen  14/20" on the label and sizes the plate to it.
                    var healthSo = new SerializedObject(health);
                    healthSo.FindProperty("_label").objectReferenceValue = label.GetComponent<TMP_Text>();
                    healthSo.FindProperty("_plate").objectReferenceValue = plate;
                    healthSo.ApplyModifiedPropertiesWithoutUndo();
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
                    name.fontSizeMin = MinReadable;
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
            KeyTag(speed.transform, SpeedKey, new Vector2(1f, 0f), new Vector2(-2f, 2f), layer);
            KeyTag(help.transform, HelpKey, new Vector2(1f, 0f), new Vector2(-2f, 2f), layer);
            KeyTag(pause.transform, PauseKey, new Vector2(1f, 0f), new Vector2(-2f, 2f), layer);

            var controls = group.AddComponent<RunControlButtons>();
            var so = new SerializedObject(controls);
            so.FindProperty("_speed").objectReferenceValue = speed;
            so.FindProperty("_speedLabel").objectReferenceValue = speed.GetComponentInChildren<TMP_Text>(true);
            so.FindProperty("_help").objectReferenceValue = help;
            so.FindProperty("_helpBox").objectReferenceValue = B.FindInScene<ControlsOverlay>(ui);
            so.FindProperty("_pause").objectReferenceValue = pause;
            so.FindProperty("_burrowAll").objectReferenceValue = burrowAll;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Button TopButton(Transform group, string name, string label, int index, int layer)
        {
            Button button = B.MakeButton(group, name, label, layer);
            B.Anchor((RectTransform)button.transform, new Vector2(0f, 0.5f), new Vector2(index * (TopButtonSize.x + 8f), 0f), TopButtonSize);
            button.GetComponentInChildren<TMP_Text>(true).fontSize = TopLabelSize;
            KitDressing.Button(button);
            Flat(button);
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
                // FX3 (12-08): the line sat 16 units in, but a kit's tooltip frame is 27 (9 kit px), so in the Army kit
                // the words ran to the edge of the box. The padding now starts inside the widest tooltip frame of any kit.
                Vector2 border = new Vector2(WidestKitBorder(KitSlot.Tooltip), WidestKitBorder(false, KitSlot.Tooltip));
                B.Stretch((RectTransform)waveLine.transform, Vector2.Max(new Vector2(16f, 14f), border + Vector2.one * SpeechPad));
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

        // Adam's list, stretched along the bar from the queen corner to the screen's right side. Its old scene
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

        private static void LayOutOverlays(Scene ui, int layer)
        {
            QueenMantisBossBar boss = B.FindInScene<QueenMantisBossBar>(ui);
            if (boss != null)
            {
                var rect = (RectTransform)boss.transform;
                B.Anchor(rect, new Vector2(0.5f, 1f), new Vector2(0f, -TopBarHeight - Gap), rect.sizeDelta);
            }

            // These float inside the window, so they are measured from the window's sides, not the screen's.
            ControlsOverlay overlay = B.FindInScene<ControlsOverlay>(ui);
            var box = overlay != null ? new SerializedObject(overlay).FindProperty("_panel").objectReferenceValue as GameObject : null;
            if (box != null)
            {
                var rect = (RectTransform)box.transform;
                // Polish 12-09: sized to its twelve lines at a readable size (the text ran out of the top
                // of the old box), and drawn above the objective banner, which crossed it.
                // VC 1 (P1a-3, 12-08): docked over the left rail, off the map; as tall as the rail, so the lines wrap
                // to its width and still fit.
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.offsetMin = new Vector2(RailPad, BottomBarHeight + RailPad);
                rect.offsetMax = new Vector2(RailPad + RailInner, -(TopBarHeight + RailPad));
                if (!box.TryGetComponent(out Canvas boxLayer))
                {
                    boxLayer = box.AddComponent<Canvas>();
                }

                boxLayer.overrideSorting = true;
                boxLayer.sortingOrder = DescriptionSortingOrder + 10;

                // The scene's copy of the text follows the strings (it still said "1-6" for eight cards).
                if (new SerializedObject(overlay).FindProperty("_text").objectReferenceValue is TMP_Text helpText)
                {
                    if (helpText.text != UiStrings.ControlsText)
                    {
                        helpText.text = UiStrings.ControlsText;
                    }

                    // 16 in from the sides: the kit tooltip frames (Winter's icicles, Carpenter's posts) are wider than 12.
                    if (helpText.transform.IsChildOf(box.transform))
                    {
                        B.Stretch(helpText.rectTransform, new Vector2(16f, 16f));
                    }

                    helpText.enableAutoSizing = false;
                    helpText.fontSize = MinReadable;
                    helpText.alignment = TextAlignmentOptions.TopLeft;
                    helpText.textWrappingMode = TextWrappingModes.Normal;
                    // At the rail's width most controls wrap onto a second line; a gap between controls (30 is in
                    // hundredths of an em, about 6 units at 21) keeps a wrapped line from reading as a control of its own.
                    helpText.paragraphSpacing = 30f;
                    EditorUtility.SetDirty(helpText);
                }
            }

            // The tower card's resting place (it moves left or right as towers are picked).
            TowerCardPanel card = B.FindInScene<TowerCardPanel>(ui);
            var panel = card != null ? new SerializedObject(card).FindProperty("_panel").objectReferenceValue as GameObject : null;
            if (panel != null)
            {
                var rect = (RectTransform)panel.transform;
                var so = new SerializedObject(card);
                // VC 1 (P1a-3, 12-08): docked on the right rail while a tower is picked, from under the top bar down
                // to Burrow All (P1a-4: it ended at Next Wave and covered Burrow All). Next Wave and Burrow All stay in
                // sight and clickable; the Colony list and the Almanac button are covered while a tower is picked.
                rect.anchorMin = new Vector2(1f, 0f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(1f, 1f);
                rect.offsetMin = new Vector2(-(RailPad + RailInner), DockedCardBottom);
                rect.offsetMax = new Vector2(-RailPad, -(TopBarHeight + RailPad));
                LayOutTowerCard(rect, so, layer);
                BackTowerCard(rect, layer);
                so.FindProperty("_sideOffset").vector2Value = new Vector2(RailWidth + Gap, BottomBarHeight + 4f);
                so.FindProperty("_docked").boolValue = true;
                so.FindProperty("_statsOneColumn").boolValue = true;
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
                    name.fontSizeMin = Mathf.Max(MinReadable, Mathf.Round(full * 0.6f));
                    // The level has its own line under the name on the docked card, so the name has the card's width.
                    EditorUtility.SetDirty(name);
                }
            }
        }

        // The selected tower's card, docked on the right rail (VC 1, P1a-3 12-08): one column as wide as the rail's
        // blocks, top to bottom: name, level, the four stat lines, Upgrade, Burrow, Sell, the "Target" heading and
        // the three orders stacked full width (AX 7: side by side they had 104 units each and the kit posts hid
        // their words). Every place is a fixed number, so a rerun changes nothing.
        // 22 in: the card is drawn with the rail block piece, whose frame is 5 kit px (15 units) on each side.
        // P1a-4 (12-08): the card ends above Burrow All, so it has 512 units, not 616. The rows are tighter to fit:
        // the plates keep 9 units of frame and a 21 px label inside, and the four stat lines are 24 apart (the
        // team font's line at 21 px is about 24.3, so the box only places them).
        private const float DockedCardBottom = BottomBarHeight + RailPad + NextWaveHeight + BlockGap + BurrowAllHeight + BlockGap;
        private const float DockedCardHeight = 1080f - (TopBarHeight + RailPad) - DockedCardBottom;
        private const float DockedCardInset = 22f;
        private const float DockedCardTop = 20f;
        private const float DockedNameHeight = 30f;
        private const float DockedLevelHeight = 24f;
        private const float DockedStatLine = 24f;
        private const float DockedButtonHeight = 48f;
        private const float DockedButtonStep = 52f;
        private const float DockedTitleHeight = 26f;
        private const float DockedOrderHeight = 42f;
        private const float DockedOrderStep = 46f;
        private const float DockedRowGap = 2f;

        private static void TopLeft(RectTransform rect, float x, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void TopCentre(RectTransform rect, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void LayOutTowerCard(RectTransform card, SerializedObject so, int layer)
        {
            const string statsName = "Stats";
            float width = RailInner;
            float inner = width - 2f * DockedCardInset;
            float buttonWidth = width - 16f;
            float top = DockedCardTop;

            if (so.FindProperty("_name").objectReferenceValue is TMP_Text name)
            {
                TopLeft(name.rectTransform, DockedCardInset, top, inner, DockedNameHeight);
                name.alignment = TextAlignmentOptions.MidlineLeft;
            }

            top += DockedNameHeight;
            if (so.FindProperty("_level").objectReferenceValue is TMP_Text level)
            {
                TopLeft(level.rectTransform, DockedCardInset, top, inner, DockedLevelHeight);
                level.alignment = TextAlignmentOptions.MidlineLeft;
                level.textWrappingMode = TextWrappingModes.NoWrap;
            }

            top += DockedLevelHeight + DockedRowGap;
            Transform old = card.Find(statsName);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            string preview = TowerCardPanel.OneColumn(TowerCardPanel.StatLines(12f, 0.8f, 1.5f, true));
            TextMeshProUGUI stats = B.MakeText(card, statsName, preview, (int)MinReadable, TextAlignmentOptions.TopLeft, layer);
            TopLeft(stats.rectTransform, DockedCardInset, top, inner, 4f * DockedStatLine);
            stats.color = PlateTextColor;
            stats.textWrappingMode = TextWrappingModes.NoWrap;
            Shrinks(stats, MinReadable, MinReadable);
            KitDressing.Text(stats, KitText.Role.Small, KitSlot.RailBlock);
            so.FindProperty("_stats").objectReferenceValue = stats;
            top += 4f * DockedStatLine + 3f * DockedRowGap;

            foreach (Button plain in card.GetComponentsInChildren<Button>(true))
            {
                Flat(plain);
            }

            foreach (string field in new[] { "_upgrade", "_burrow", "_sell" })
            {
                if (so.FindProperty(field).objectReferenceValue is Button button)
                {
                    TopCentre((RectTransform)button.transform, top, buttonWidth, DockedButtonHeight);
                    PlateButton(button);
                    if (button.GetComponentInChildren<TMP_Text>(true) is TMP_Text label)
                    {
                        Shrinks(label, MinReadable, 24f);
                        label.textWrappingMode = TextWrappingModes.NoWrap;
                    }

                    top += DockedButtonStep;
                }
            }

            top += DockedRowGap;
            if (so.FindProperty("_orderTitle").objectReferenceValue is GameObject title)
            {
                TopLeft((RectTransform)title.transform, DockedCardInset, top, inner, DockedTitleHeight);
                SetLabel(title.transform, UiStrings.StandingOrder);
            }

            top += DockedTitleHeight + DockedRowGap;
            SerializedProperty orders = so.FindProperty("_orderButtons");
            for (int i = 0; i < orders.arraySize; i++)
            {
                if (orders.GetArrayElementAtIndex(i).objectReferenceValue is Button order)
                {
                    TopCentre((RectTransform)order.transform, top, buttonWidth, DockedOrderHeight);
                    PlateButton(order);
                    if (order.GetComponentInChildren<TMP_Text>(true) is TMP_Text label)
                    {
                        Shrinks(label, MinReadable, 22f);
                        label.textWrappingMode = TextWrappingModes.NoWrap;
                    }

                    top += DockedOrderStep;
                }
            }

            // P1a-4: the chosen order wears the kit's selection ring (the shop card's), with the ">" mark.
            var rings = new Object[orders.arraySize];
            for (int i = 0; i < orders.arraySize; i++)
            {
                if (orders.GetArrayElementAtIndex(i).objectReferenceValue is Button order)
                {
                    rings[i] = ChosenRing(order.transform, layer).gameObject;
                }
            }

            SetArray(so.FindProperty("_orderChosen"), rings);

            // P1a-4: the rows must end inside the card, clear of the rail block's 15-unit frame.
            float end = top - (DockedOrderStep - DockedOrderHeight);
            string fit = $"[HudLayoutBuilder] docked tower card: rows end at {end:0} of {DockedCardHeight:0} units.";
            if (end > DockedCardHeight - 8f)
            {
                Debug.LogWarning(fit);
            }
            else
            {
                Debug.Log(fit);
            }

            // AX 8 (12-08): U and S on the buttons they press, R by the target order it cycles.
            if (so.FindProperty("_upgrade").objectReferenceValue is Button upgradeButton)
            {
                KeyTag(upgradeButton.transform, UpgradeKey, new Vector2(1f, 1f), new Vector2(0f, 4f), layer);
            }

            if (so.FindProperty("_sell").objectReferenceValue is Button sellButton)
            {
                KeyTag(sellButton.transform, SellKey, new Vector2(1f, 1f), new Vector2(0f, 4f), layer);
            }

            if (so.FindProperty("_orderTitle").objectReferenceValue is GameObject cycleTitle)
            {
                // FX3 (12-08): the R tag sat over the last letter of "Target order" in every kit. It now ends where the
                // U and S tags end (the buttons' right edge), and the title's words stop short of it: a right margin,
                // and the size shrinks from 24 to fit (21 at the least, AX 5). The title keeps the team font in every kit.
                float titleRight = DockedCardInset + inner;
                float buttonRight = (width + buttonWidth) / 2f;
                KeyTag(cycleTitle.transform, CycleTargetKey, new Vector2(1f, 0.5f), new Vector2(buttonRight - titleRight, 0f), layer);
                if (cycleTitle.GetComponent<TMP_Text>() is TMP_Text titleText)
                {
                    float clear = titleRight - (buttonRight - KeyTagWidth(CycleTargetKey) - KeyTagGap);
                    titleText.margin = new Vector4(0f, 0f, clear, 0f);
                    titleText.textWrappingMode = TextWrappingModes.NoWrap;
                    Shrinks(titleText, MinReadable, 24f);
                    EditorUtility.SetDirty(titleText);
                    CheckTitleFit(titleText, inner - clear);
                }
            }

            CheckPlateLabels(so, buttonWidth);
        }

        // The order title's fit check: at its smallest size its words end before the R tag.
        private static void CheckTitleFit(TMP_Text title, float room)
        {
            float saved = title.fontSize;
            bool auto = title.enableAutoSizing;
            Vector4 margin = title.margin;
            title.enableAutoSizing = false;
            title.margin = Vector4.zero;
            title.fontSize = title.fontSizeMin;
            float smallest = title.GetPreferredValues(title.text, 9999f, 9999f).x;
            title.fontSize = title.fontSizeMax;
            float largest = title.GetPreferredValues(title.text, 9999f, 9999f).x;
            title.fontSize = saved;
            title.enableAutoSizing = auto;
            title.margin = margin;
            string line = $"[HudLayoutBuilder] order title \"{title.text}\": {room:0} units before the R tag, {smallest:0} wide at "
                + $"{title.fontSizeMin:0}, {largest:0} at {title.fontSizeMax:0}.";
            if (smallest > room)
            {
                Debug.LogWarning(line);
            }
            else
            {
                Debug.Log(line);
            }
        }

        // ---- The docked card's short buttons on the kit's price plate (P1a-3, 12-08; PM-polish Job 4) ------------
        // The kit button pieces are 32 kit px tall with 11 px frames top and bottom: 33 units each at 3x, so on the
        // card's 56 and 48-unit buttons the frame motifs ran through the words in argentine, sugar, odorous, acrobat,
        // grease, turtle, pharaoh, field and army. 96-unit buttons (the map's fix) need about 850 units for the six
        // and the card has 512 above Burrow All. So these six use the kit's price plate instead: a dark face with a
        // 3 kit px frame (9 units, 12 at the sides) that keeps clear of the label, white words in every kit, and a
        // tint for hover, press and disabled (the plate has no state pieces of its own).
        private const float PlateFrameX = 12f;
        private const float PlateFrameY = 9f;
        private const float PlateLabelPad = 2f;

        private static readonly ColorBlock PlateColours = new ColorBlock
        {
            normalColor = new Color(0.85f, 0.85f, 0.85f, 1f),
            highlightedColor = Color.white,
            pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f),
            selectedColor = new Color(0.85f, 0.85f, 0.85f, 1f),
            disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.8f),
            colorMultiplier = 1.2f,
            fadeDuration = 0.08f,
        };

        private static void PlateButton(Button button)
        {
            if (button.TryGetComponent(out KitButton swap))
            {
                Object.DestroyImmediate(swap);
            }

            if (button.targetGraphic is Image face)
            {
                KitDressing.Image(face, KitSlot.CardPricePlate);
                EditorUtility.SetDirty(face);
            }

            button.transition = Selectable.Transition.ColorTint;
            button.colors = PlateColours;
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.transform.parent != button.transform)
                {
                    continue; // the U / S key tag's letter
                }

                KitDressing.Text(label, KitText.Role.Small, KitSlot.CardPricePlate);
                B.Stretch(label.rectTransform, new Vector2(PlateFrameX + PlateLabelPad, PlateFrameY - 3f));
                label.alignment = TextAlignmentOptions.Center;
                EditorUtility.SetDirty(label);
            }

            EditorUtility.SetDirty(button);
        }

        private const string ChosenRingName = "Chosen Ring";
        private const float ChosenRingOutset = 3f;

        // The kit's selection ring around a target order plate, over its words (the ring's middle is see-through).
        // Off until TowerCardPanel shows the order is the chosen one. Clear with no kit. A rerun keeps the ring it
        // made before, so the scene's ids stay put.
        private static Image ChosenRing(Transform order, int layer)
        {
            Transform found = order.Find(ChosenRingName);
            Image ring = found != null ? found.GetComponent<Image>() : null;
            if (ring == null)
            {
                if (found != null)
                {
                    Object.DestroyImmediate(found.gameObject);
                }

                ring = B.MakeImage(order, ChosenRingName, new Color(1f, 1f, 1f, 0f), layer);
            }

            ring.color = new Color(1f, 1f, 1f, 0f);
            ring.raycastTarget = false;
            B.Stretch(ring.rectTransform, new Vector2(-ChosenRingOutset, -ChosenRingOutset));
            ring.transform.SetAsLastSibling();
            KitDressing.Image(ring, KitSlot.CardSelectedRing, animate: false);
            ring.gameObject.SetActive(false);
            EditorUtility.SetDirty(ring);
            return ring;
        }

        // The label fit check (as PM's on the map): the longest words each button can show, at the label's smallest
        // size, against the plate's inside (the button less 3 x the plate's 9-slice border on each side).
        private static void CheckPlateLabels(SerializedObject so, float buttonWidth)
        {
            var words = new List<(string Field, string Text)>
            {
                ("_upgrade", string.Format(UiStrings.UpgradeFormat, 999)),
                ("_upgrade", UiStrings.MaxLevel),
                ("_burrow", UiStrings.Burrow),
                ("_burrow", UiStrings.Unburrow),
                ("_sell", string.Format(UiStrings.SellFormat, 999)),
            };

            float room = buttonWidth - 2f * PlateFrameX;
            float worst = float.MaxValue;
            string worstText = string.Empty;
            void Measure(Button button, string text)
            {
                if (button == null || !(button.GetComponentInChildren<TMP_Text>(true) is TMP_Text label))
                {
                    return;
                }

                float size = label.enableAutoSizing ? label.fontSizeMin : label.fontSize;
                float saved = label.fontSize;
                bool auto = label.enableAutoSizing;
                label.enableAutoSizing = false;
                label.fontSize = size;
                float spare = room - label.GetPreferredValues(text, 9999f, 9999f).x;
                label.fontSize = saved;
                label.enableAutoSizing = auto;
                if (spare < worst)
                {
                    worst = spare;
                    worstText = text;
                }
            }

            foreach ((string field, string text) in words)
            {
                Measure(so.FindProperty(field).objectReferenceValue as Button, text);
            }

            SerializedProperty orders = so.FindProperty("_orderButtons");
            string[] names = { UiStrings.OrderFirst, UiStrings.OrderLast, UiStrings.OrderClosest };
            for (int i = 0; i < orders.arraySize && i < names.Length; i++)
            {
                Measure(orders.GetArrayElementAtIndex(i).objectReferenceValue as Button, UiStrings.CurrentOrderMark + names[i]);
            }

            string line = $"[HudLayoutBuilder] tower card plate labels: smallest spare width {worst:0} units (\"{worstText}\").";
            if (worst < 0f)
            {
                Debug.LogWarning(line);
            }
            else
            {
                Debug.Log(line);
            }
        }

        private const string TowerCardFrameName = "Card Frame";
        private static readonly Color TowerCardBacking = new Color(0.08f, 0.08f, 0.1f, 1f);

        // The docked card lies on the rail's own blocks, and kit art has see-through rims: the Colony list's title,
        // icons and words showed through. So the card itself is a solid backing, and the kit piece is drawn by a child
        // on top of it. KingdomThemeBuilder dresses the card itself as a Panel, and it runs before this builder, so
        // its KitImage is taken off here every run.
        // The piece is the rail's block, not the panel: the panel's frame is 14 kit px (42 units at 3x) on each side,
        // and on a 184-wide card it ran through the name and the stat lines in argentine, sugar, pharaoh and field.
        // The block's is 5 (15 units), and its words are white in every kit, so the card's words take its colour.
        private static void BackTowerCard(RectTransform card, int layer)
        {
            if (card.TryGetComponent(out KitImage dressed))
            {
                Object.DestroyImmediate(dressed);
            }

            if (card.TryGetComponent(out Image backing))
            {
                backing.sprite = null;
                backing.type = Image.Type.Simple;
                backing.color = TowerCardBacking;
                EditorUtility.SetDirty(backing);
            }

            Transform found = card.Find(TowerCardFrameName);
            // With no kit the frame shows nothing (its own colour is clear), so the card is the plain backing.
            Image frame = found != null ? found.GetComponent<Image>() : B.MakeImage(card, TowerCardFrameName, new Color(1f, 1f, 1f, 0f), layer);
            frame.raycastTarget = false;
            frame.rectTransform.SetAsFirstSibling();
            B.Stretch(frame.rectTransform, Vector2.zero);
            KitDressing.Image(frame, KitSlot.RailBlock, animate: false);
            EditorUtility.SetDirty(frame);

            foreach (TMP_Text text in card.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.GetComponentInParent<Button>(true) != null || text.transform.parent.name == ShopPlacerBinding.KeyTagName)
                {
                    continue;
                }

                KitDressing.Text(text, KitText.Role.Small, KitSlot.RailBlock);
                EditorUtility.SetDirty(text);
            }
        }

        // The result panel: title, the kingdom line, one row of buttons (Restart, Back to map, Home; the
        // row centres itself when Back to map is hidden outside map battles), then the two amber lines.
        // Before this the amber line sat on the Back to map button.
        private static void LayOutResultPanel(Scene ui, int layer)
        {
            ResultPanel result = B.FindInScene<ResultPanel>(ui);
            if (result == null)
            {
                return;
            }

            var so = new SerializedObject(result);
            var panel = so.FindProperty("_panel").objectReferenceValue as GameObject;
            if (panel == null)
            {
                return;
            }

            Scrim(panel);
            const string rowName = "Button Row";
            Transform rowTransform = panel.transform.Find(rowName);
            if (rowTransform == null)
            {
                var made = new GameObject(rowName, typeof(RectTransform)) { layer = layer };
                made.transform.SetParent(panel.transform, false);
                rowTransform = made.transform;
            }

            B.Anchor((RectTransform)rowTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1240f, B.MenuButtonSize.y));
            if (!rowTransform.TryGetComponent(out HorizontalLayoutGroup row))
            {
                row = rowTransform.gameObject.AddComponent<HorizontalLayoutGroup>();
            }

            row.spacing = 24f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = false;
            row.childControlHeight = false;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            // Next Level (shown by the panel only after a win on a level with one after it): made here once.
            SerializedProperty nextLevel = so.FindProperty("_next");
            if (nextLevel.objectReferenceValue == null)
            {
                Transform old = panel.transform.Find(NextLevelName) ?? rowTransform.Find(NextLevelName);
                Button made = old != null ? old.GetComponent<Button>() : B.MakeButton(rowTransform, NextLevelName, FrameStrings.NextLevel, layer);
                KitDressing.Button(made);
                nextLevel.objectReferenceValue = made;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Its words are kept up to date on every run (the result panel reads them back as its label).
            if (nextLevel.objectReferenceValue is Button nextButton)
            {
                SetLabel(nextButton, FrameStrings.NextLevel);
            }

            foreach (string field in new[] { "_next", "_restart", "_backToMap", "_home" })
            {
                if (so.FindProperty(field).objectReferenceValue is Button button)
                {
                    button.transform.SetParent(rowTransform, false);
                    button.transform.SetAsLastSibling();
                    ((RectTransform)button.transform).sizeDelta = B.MenuButtonSize;
                }
            }

            PlaceMiddle(so.FindProperty("_title").objectReferenceValue as TMP_Text, 170f);
            PlaceMiddle(so.FindProperty("_amber").objectReferenceValue as TMP_Text, -80f);
            PlaceMiddle(so.FindProperty("_amberBreakdown").objectReferenceValue as TMP_Text, -130f);
            if (result.TryGetComponent(out KingdomUnlockNotice notice)
                && new SerializedObject(notice).FindProperty("_line").objectReferenceValue is TMP_Text joined)
            {
                PlaceMiddle(joined, 96f);
                // It was pale yellow; white reads on every kit (Nilly 12-06).
                joined.color = Color.white;
                EditorUtility.SetDirty(joined);
            }
        }

        // VC 9 (P1a-3, 12-08): the pause and result scrims were black at 0.6, which in linear blending dims the map
        // only about a third; 0.85 dims it about 60%, so the panel reads as the one thing on screen.
        internal const float ScrimAlpha = 0.85f;

        // The pause buttons sit inside the kit's dialog frame (Home sat on the frame's bottom edge): the frame grows
        // to 600 and the four buttons go one step apart under the title.
        private const string DialogFrameName = "Kit Frame"; // KingdomThemeBuilder's name for it
        private static readonly Vector2 PauseFrameSize = new Vector2(780f, 600f);
        private const float PauseTitleY = 200f;
        private const float PauseFirstButtonY = 90f;
        private const float PauseButtonStep = 92f;

        private static void Scrim(GameObject panel)
        {
            if (panel != null && panel.TryGetComponent(out Image image))
            {
                image.color = new Color(0f, 0f, 0f, ScrimAlpha);
                EditorUtility.SetDirty(image);
            }
        }

        private static void LayOutPauseMenu(Scene ui)
        {
            PauseMenu menu = B.FindInScene<PauseMenu>(ui);
            if (menu == null)
            {
                return;
            }

            var so = new SerializedObject(menu);
            if (!(so.FindProperty("_panel").objectReferenceValue is GameObject panel))
            {
                return;
            }

            Scrim(panel);
            Vector2 middle = new Vector2(0.5f, 0.5f);
            if (panel.transform.Find(DialogFrameName) is RectTransform frame)
            {
                B.Anchor(frame, middle, Vector2.zero, PauseFrameSize);
            }

            if (panel.transform.Find("Title") is RectTransform title)
            {
                title.anchoredPosition = new Vector2(0f, PauseTitleY);
            }

            int row = 0;
            foreach (string field in new[] { "_resume", "_restart", "_settings", "_home" })
            {
                if (so.FindProperty(field).objectReferenceValue is Button button)
                {
                    B.Anchor((RectTransform)button.transform, middle, new Vector2(0f, PauseFirstButtonY - row * PauseButtonStep), B.MenuButtonSize);
                    row++;
                }
            }
        }

        // The HUD pieces the result panel hides while it shows (VC 9): each gets a CanvasGroup the panel fades out.
        private static void WireResultHides(Scene ui, Transform hud)
        {
            ResultPanel result = B.FindInScene<ResultPanel>(ui);
            if (result == null)
            {
                return;
            }

            var groups = new List<Object>();
            void Add(GameObject piece)
            {
                if (piece == null)
                {
                    return;
                }

                if (!piece.TryGetComponent(out CanvasGroup group))
                {
                    group = piece.AddComponent<CanvasGroup>();
                }

                groups.Add(group);
            }

            NextWaveButton next = B.FindInScene<NextWaveButton>(ui);
            Add(next != null ? next.gameObject : null);
            Transform burrowAll = hud.Find(RightRailName + "/Burrow All Button");
            Add(burrowAll != null ? burrowAll.gameObject : null);
            Transform charge = hud.Find("Siege Charge Button");
            Add(charge != null ? charge.gameObject : null);
            ControlsOverlay overlay = B.FindInScene<ControlsOverlay>(ui);
            Add(overlay != null ? new SerializedObject(overlay).FindProperty("_panel").objectReferenceValue as GameObject : null);
            TowerCardPanel card = B.FindInScene<TowerCardPanel>(ui);
            Add(card != null ? new SerializedObject(card).FindProperty("_panel").objectReferenceValue as GameObject : null);

            var so = new SerializedObject(result);
            SerializedProperty list = so.FindProperty("_hiddenWhileShown");
            list.arraySize = groups.Count;
            for (int i = 0; i < groups.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = groups[i];
            }

            so.FindProperty("_buttonSize").vector2Value = B.MenuButtonSize;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PlaceMiddle(TMP_Text text, float y)
        {
            if (text != null)
            {
                RectTransform rect = text.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(0f, y);
                EditorUtility.SetDirty(rect);
            }
        }

        // Clears the whole screen to the frame's dark colour before any other camera draws. The level
        // camera draws only into the window, so without this the rest of the screen is never cleared
        // (it shows through any see-through pixel of a kit's bar art).
        private static void EnsureBackdropCamera(Scene ui)
        {
            Camera backdrop = null;
            foreach (GameObject root in ui.GetRootGameObjects())
            {
                if (root.name == BackdropCameraName)
                {
                    backdrop = root.GetComponent<Camera>();
                    if (backdrop == null)
                    {
                        backdrop = root.AddComponent<Camera>();
                    }
                }
            }

            if (backdrop == null)
            {
                var go = new GameObject(BackdropCameraName);
                SceneManager.MoveGameObjectToScene(go, ui);
                backdrop = go.AddComponent<Camera>();
            }

            backdrop.clearFlags = CameraClearFlags.SolidColor;
            backdrop.backgroundColor = BarColor;
            backdrop.cullingMask = 0;
            backdrop.depth = -100f;
            backdrop.orthographic = true;
            backdrop.useOcclusionCulling = false;
            backdrop.allowHDR = false;
            backdrop.allowMSAA = false;
            EditorUtility.SetDirty(backdrop);
        }

        // The shop card's "not enough Honeydew" look (P1a-3, 12-08). Round 1 took off the wash and X and left
        // TowerCardUI's dimmed icon and red cost, but the dim never showed: the kingdom icons are dark art on the
        // F6 card's light well, which was not dimmed. Now: a dark wash over the well, the kit's too-dear mark
        // (F6 card_too_dear: a red inner line and an X badge in the corner) and the cost struck through, plus the
        // red cost. The wash, X and strike are the cues that are not colour alone (AX 1).
        private const string PricePlateName = "Price Plate";
        private const string TooDearWashName = "Too Dear Wash";
        private const string TooDearMarkName = "Too Dear Mark";
        private static readonly Color TooDearWashColor = new Color(0.02f, 0.02f, 0.02f, 0.7f);
        private static readonly Vector2 PricePlatePosition = new Vector2(4f, 47f);
        private static readonly Vector2 PricePlateSize = new Vector2(120f, 42f);

        // F6 (12-08): a plate behind the drops and the cost, so the price reads on any card pad.
        private static void AddPricePlate(GameObject card)
        {
            Transform t = card.transform;
            Transform plate = t.Find(PricePlateName);
            if (plate == null)
            {
                var plateObject = new GameObject(PricePlateName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)) { layer = card.layer };
                plateObject.transform.SetParent(t, false);
                plate = plateObject.transform;
            }

            var image = plate.GetComponent<Image>();
            image.raycastTarget = false;
            Place(plate, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), PricePlatePosition, PricePlateSize);
            KitDressing.Image(image, KitSlot.CardPricePlate, animate: false);

            // Behind the drops and the cost: only moved when it is in front, so a rerun leaves the order alone.
            Transform cluster = t.Find("HoneydewCluster");
            Transform cost = t.Find("realcost");
            int behind = Mathf.Min(cluster != null ? cluster.GetSiblingIndex() : int.MaxValue, cost != null ? cost.GetSiblingIndex() : int.MaxValue);
            if (behind != int.MaxValue && plate.GetSiblingIndex() > behind)
            {
                plate.SetSiblingIndex(behind);
            }
        }

        private static void AddTooDearMark(GameObject card)
        {
            Transform t = card.transform;
            int layer = card.layer;

            // Over the well and the tower (they are dimmed together), under the price plate.
            Transform washT = t.Find(TooDearWashName);
            Image wash = washT != null ? washT.GetComponent<Image>() : B.MakeImage(t, TooDearWashName, TooDearWashColor, layer);
            wash.color = TooDearWashColor;
            wash.sprite = null;
            wash.raycastTarget = false;
            Place(wash.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(CardIconPad, CardIconPad));
            if (t.Find("TowerIconSprite") is Transform icon)
            {
                wash.transform.SetSiblingIndex(icon.GetSiblingIndex() + 1);
            }

            // The kit's mark over the whole card. Clear with no kit (KitImage then shows the original look).
            Transform markT = t.Find(TooDearMarkName);
            Image mark = markT != null ? markT.GetComponent<Image>() : B.MakeImage(t, TooDearMarkName, new Color(1f, 1f, 1f, 0f), layer);
            mark.color = new Color(1f, 1f, 1f, 0f);
            mark.raycastTarget = false;
            B.Stretch(mark.rectTransform, Vector2.zero);
            mark.transform.SetSiblingIndex(wash.transform.GetSiblingIndex() + 1);
            KitDressing.Image(mark, KitSlot.CardTooDear, animate: false);

            if (!card.TryGetComponent(out ShopCardTooDear tooDear))
            {
                tooDear = card.AddComponent<ShopCardTooDear>();
            }

            var dearSo = new SerializedObject(tooDear);
            dearSo.FindProperty("_card").objectReferenceValue = card.GetComponent<TowerCardUI>();
            dearSo.FindProperty("_dim").objectReferenceValue = wash.gameObject;
            dearSo.FindProperty("_mark").objectReferenceValue = mark.gameObject;
            dearSo.FindProperty("_cost").objectReferenceValue = t.Find("realcost") is Transform cost ? cost.GetComponent<TMP_Text>() : null;
            // TowerCardUI reddens the cost; this one only strikes it through.
            dearSo.FindProperty("_tooDearCost").colorValue = new Color(1f, 1f, 1f, 0f);
            dearSo.FindProperty("_strike").boolValue = true;
            dearSo.ApplyModifiedPropertiesWithoutUndo();
            wash.gameObject.SetActive(false);
            mark.gameObject.SetActive(false);

            if (card.TryGetComponent(out TowerCardUI ui))
            {
                var so = new SerializedObject(ui);
                // The wash dims the tower with its well; the icon's own tint stays light so the tower still reads.
                so.FindProperty("tooDearTint").colorValue = new Color(0.85f, 0.85f, 0.85f, 1f);
                so.FindProperty("tooDearMark").colorValue = new Color(1f, 0.31f, 0.31f, 1f);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ---- Levels ---------------------------------------------------------------------------

        /// <summary>
        /// Points a level's camera at the frame's window: it draws only between the bars and rails
        /// (<see cref="LevelCameraFit"/>), and what the map does not cover inside the window is the frame's
        /// dark colour. Every battle scene's builder may call this.
        /// </summary>
        internal static void SetCameraWindow(Scene level)
        {
            Camera camera = B.FindInScene<Camera>(level);
            if (camera == null)
            {
                Debug.LogError($"{level.name} has no camera to fit.");
                return;
            }

            AlphaPlaytestToolsBuilder.EnsureCameraFit(camera);
            var so = new SerializedObject(camera.GetComponent<LevelCameraFit>());
            so.FindProperty("_useFrameWindow").boolValue = true;
            so.FindProperty("_topBand").floatValue = 0f;
            so.FindProperty("_bottomBand").floatValue = 0f;
            so.FindProperty("_rightBand").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BarColor;
            EditorUtility.SetDirty(camera);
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
                // "Honeydew 1172" and "Wave 10 / 10" wrapped out of the bar: one line, shrinking to 16 px at 720p.
                text.textWrappingMode = TextWrappingModes.NoWrap;
                Shrinks(text, 24f, TopTextSize);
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
                + $"run buttons = {(B.FindInScene<RunControlButtons>(ui) != null ? "yes" : "MISSING")}, "
                + $"rails = {(B.FindInScene<RailWaveTracker>(ui) != null && B.FindInScene<RailBuffList>(ui) != null ? "yes" : "MISSING")}, "
                + $"backdrop camera = {(System.Array.Exists(ui.GetRootGameObjects(), go => go.name == BackdropCameraName) ? "yes" : "MISSING")}");
        }
    }
}
