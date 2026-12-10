using System.Collections.Generic;
using HoldTheHill.Core;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Checks what the battle layout builder wrote into the UI scene: the frame's bars and rails stay
    /// out of the map window, and the eight tower cards fit the bottom bar with nothing to scroll.
    /// The canvas is copied into a preview scene and sized as the scaler would size it, so the saved
    /// scene is never touched.
    /// </summary>
    public class FrameHudLayoutSceneTests
    {
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";
        private const float Slack = 0.5f;

        private static readonly int[][] Screens =
        {
            new[] { 1920, 1080 },
            new[] { 1280, 720 },
            new[] { 1920, 1200 },
            new[] { 2560, 1080 },
            new[] { 1280, 1024 },
        };

        // The frame: everything under these stays outside the window.
        private static readonly string[] FramePieces = { "Top Bar", "Bottom Bar", "Left Rail", "Right Rail", "Queen Corner", "Run Buttons" };

        private SceneSetup[] _setup;
        private Scene _preview;
        private bool _openedUi;
        private Canvas _canvas;

        [SetUp]
        public void SetUp()
        {
            _setup = EditorSceneManager.GetSceneManagerSetup();
            _openedUi = !SceneManager.GetSceneByPath(UiScenePath).isLoaded;
            Scene ui = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Additive);
            Canvas saved = null;
            foreach (GameObject root in ui.GetRootGameObjects())
            {
                Canvas found = root.GetComponentInChildren<Canvas>(true);
                if (found != null && found.transform.Find("HUD") != null)
                {
                    saved = found;
                    break;
                }
            }

            Assert.IsNotNull(saved, "the UI scene has a canvas with a HUD");
            _preview = EditorSceneManager.NewPreviewScene();
            var copy = (GameObject)Object.Instantiate((Object)saved.gameObject, _preview);
            _canvas = copy.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            copy.transform.localScale = Vector3.one;
            _canvas.transform.Find("HUD").gameObject.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            if (_preview.IsValid())
            {
                EditorSceneManager.ClosePreviewScene(_preview);
            }

            if (_setup != null && _setup.Length > 0)
            {
                EditorSceneManager.RestoreSceneManagerSetup(_setup);
            }
            else if (_openedUi)
            {
                EditorSceneManager.CloseScene(SceneManager.GetSceneByPath(UiScenePath), true);
            }
        }

        // KC (12-08), rule changed: a rail button's key ("Space", "B") is a tag at its corner on its own dark
        // plate, and the label's box sits inside the face of the kit's picture (34 units a side, 30 top and
        // bottom), on one line, never under the smallest readable size. The key used to be a second line.
        [Test]
        public void RailButtons_KeepTheLabelInsideTheFace_AndCarryTheirKeyAsATag()
        {
            var next = _canvas.GetComponentInChildren<NextWaveButton>(true);
            Assert.IsNotNull(next);
            Transform burrow = null;
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Burrow All Button") burrow = t;
            }

            Assert.IsNotNull(burrow, "Burrow All Button");
            foreach (Transform button in new[] { next.transform, burrow })
            {
                Assert.IsNull(button.Find("Key Hint"), button.name + ": the key is no longer a line under the label");
                Transform tag = button.Find(ShopPlacerBinding.KeyTagName);
                Assert.IsNotNull(tag, button.name + " has a key tag");
                Assert.IsNotNull(tag.GetComponent<Image>(), "the tag has its own plate");
                Assert.IsFalse(string.IsNullOrEmpty(tag.GetComponentInChildren<TMP_Text>(true).text));

                TMP_Text label = null;
                foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.transform.parent == button) label = text;
                }

                Assert.IsNotNull(label, button.name + " label");
                Assert.GreaterOrEqual(label.rectTransform.offsetMin.x, 34f, button.name);
                Assert.LessOrEqual(label.rectTransform.offsetMax.x, -34f, button.name);
                Assert.GreaterOrEqual(label.rectTransform.offsetMin.y, 30f, button.name);
                Assert.LessOrEqual(label.rectTransform.offsetMax.y, -30f, button.name);
                Assert.IsTrue(label.enableAutoSizing, button.name);
                Assert.GreaterOrEqual(label.fontSizeMin, 21f, button.name);
                Assert.AreEqual(TextWrappingModes.NoWrap, label.textWrappingMode, button.name);
            }
        }

        // SM (12-09): Charge's key tag lies inside the kit piece's drawn box. The drawn part stops up to 11.2 units
        // short of the button's right side and 15.4 short of its foot (4 kit px of a 66 x 40 picture on 184 x 120),
        // and the tag used to hang in that empty strip. It also stays under the label's letters (lowest at 51).
        [Test]
        public void ChargeKeyTag_LiesInsideTheDrawnPiece_UnderTheLabel()
        {
            Transform charge = null;
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Siege Charge Button") charge = t;
            }

            Assert.IsNotNull(charge, "Siege Charge Button");
            var tag = charge.Find(ShopPlacerBinding.KeyTagName) as RectTransform;
            Assert.IsNotNull(tag, "Charge has a key tag");
            Assert.AreEqual(new Vector2(1f, 0f), tag.pivot);
            Assert.AreEqual(new Vector2(1f, 0f), tag.anchorMin);
            Assert.LessOrEqual(tag.anchoredPosition.x, -12f, "inside the piece's right side");
            Assert.GreaterOrEqual(tag.anchoredPosition.y, 16f, "inside the piece's foot");
            Assert.LessOrEqual(tag.anchoredPosition.y + tag.sizeDelta.y, 48f, "under the label's letters");
        }

        // KC (12-08): the objective line shrinks to fit its block and is never cut off with dots.
        [Test]
        public void ObjectiveLine_ShrinksToFit_AndIsNeverCutOff()
        {
            Transform block = _canvas.transform.Find("HUD/Left Rail/Objective Block");
            Assert.IsNotNull(block, "Objective Block");
            TMP_Text line = block.GetComponentInChildren<TMP_Text>(true);
            Assert.IsTrue(line.enableAutoSizing);
            Assert.GreaterOrEqual(line.fontSizeMin, 21f);
            Assert.AreNotEqual(TextOverflowModes.Ellipsis, line.overflowMode);
            Assert.AreNotEqual(TextOverflowModes.Truncate, line.overflowMode);
            // "Break their hill" is the longest objective's longest line: it fits the block at the smallest size.
            line.enableAutoSizing = false;
            line.fontSize = line.fontSizeMin;
            float width = line.GetPreferredValues("Break their hill").x;
            Assert.LessOrEqual(width, ((RectTransform)block).rect.width - 2f * 12f, "the longest objective line fits");
        }

        [Test]
        public void TheFramePieces_SitWhereTheFrameMathSaysTheyDo()
        {
            foreach (int[] screen in Screens)
            {
                Vector2 canvas = SizeCanvas(screen[0], screen[1]);
                string at = $"at {screen[0]}x{screen[1]}";
                Transform hud = _canvas.transform.Find("HUD");

                AssertRect(new Rect(0f, canvas.y - HudFrameMath.TopBarHeight, canvas.x, HudFrameMath.TopBarHeight), RectOf(hud.Find("Top Bar")), "Top Bar " + at);
                AssertRect(new Rect(0f, 0f, canvas.x, HudFrameMath.BottomBarHeight), RectOf(hud.Find("Bottom Bar")), "Bottom Bar " + at);
                float railHeight = canvas.y - HudFrameMath.TopBarHeight - HudFrameMath.BottomBarHeight;
                AssertRect(new Rect(0f, HudFrameMath.BottomBarHeight, HudFrameMath.RailWidth, railHeight), RectOf(hud.Find("Left Rail")), "Left Rail " + at);
                AssertRect(new Rect(canvas.x - HudFrameMath.RailWidth, HudFrameMath.BottomBarHeight, HudFrameMath.RailWidth, railHeight),
                    RectOf(hud.Find("Right Rail")), "Right Rail " + at);
            }
        }

        [Test]
        public void TheFrameIsOpaque()
        {
            Transform hud = _canvas.transform.Find("HUD");
            foreach (string name in new[] { "Top Bar", "Bottom Bar", "Left Rail", "Right Rail" })
            {
                var image = hud.Find(name).GetComponent<Image>();
                Assert.IsNotNull(image, name);
                Assert.AreEqual(1f, image.color.a, 1e-4f, name + " hides the world behind it");
            }
        }

        [Test]
        public void NoHudRect_OverlapsTheMapWindow()
        {
            foreach (int[] screen in Screens)
            {
                Vector2 canvas = SizeCanvas(screen[0], screen[1]);
                Rect window = WindowOf(canvas);
                string at = $"at {screen[0]}x{screen[1]}";

                int seen = 0;
                foreach (RectTransform rect in FrameRects())
                {
                    seen++;
                    Rect r = RectOf(rect);
                    bool overlaps = r.xMin < window.xMax - Slack && r.xMax > window.xMin + Slack
                        && r.yMin < window.yMax - Slack && r.yMax > window.yMin + Slack;
                    Assert.IsFalse(overlaps, $"{Path(rect)} {r} overlaps the map window {window} {at}");
                }

                Assert.Greater(seen, 40, "the frame's pieces were found " + at);
            }
        }

        [Test]
        public void EveryFrameRect_StaysOnTheScreen()
        {
            foreach (int[] screen in Screens)
            {
                Vector2 canvas = SizeCanvas(screen[0], screen[1]);
                string at = $"at {screen[0]}x{screen[1]}";
                foreach (RectTransform rect in FrameRects())
                {
                    Rect r = RectOf(rect);
                    Assert.IsTrue(r.xMin >= -Slack && r.yMin >= -Slack && r.xMax <= canvas.x + Slack && r.yMax <= canvas.y + Slack,
                        $"{Path(rect)} {r} leaves the {canvas} canvas {at}");
                }
            }
        }

        [Test]
        public void EightTowerCards_FitTheBottomBar_WithNothingToScroll()
        {
            TowerShopManager shop = _canvas.GetComponentInChildren<TowerShopManager>(true);
            Assert.IsNotNull(shop);
            Assert.IsNotNull(shop.towerCardPrefab);
            // The list holds a card for every tower of every roster (12-09); a level shows only the towers it
            // sells, never more than the eight number keys: eight cards are the most on screen at once.
            const int MostShown = 8;
            Assert.GreaterOrEqual(shop.availableTowers.Count, MostShown, "the shop lists at least the eight old towers");
            Assert.IsNull(shop.shopScrollRect, "the shop has no scroll view");
            Assert.IsNull(shop.shopContainer.GetComponentInParent<ScrollRect>(true), "nothing above the cards scrolls");

            var container = (RectTransform)shop.shopContainer;
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(container.GetChild(i).gameObject);
            }

            var cards = new List<RectTransform>();
            for (int i = 0; i < MostShown; i++)
            {
                GameObject card = Object.Instantiate(shop.towerCardPrefab, container);
                cards.Add((RectTransform)card.transform);
            }

            foreach (int[] screen in Screens)
            {
                Vector2 canvas = SizeCanvas(screen[0], screen[1]);
                LayoutRebuilder.ForceRebuildLayoutImmediate(container);
                string at = $"at {screen[0]}x{screen[1]}";
                Rect shopRect = RectOf(container);
                Assert.LessOrEqual(shopRect.yMax, HudFrameMath.BottomBarHeight + Slack, "the shop stays in the bottom bar " + at);
                Assert.LessOrEqual(shopRect.xMax, canvas.x + Slack, "the shop stays on the screen " + at);

                float lastRight = float.NegativeInfinity;
                for (int i = 0; i < cards.Count; i++)
                {
                    Rect r = RectOf(cards[i]);
                    Assert.GreaterOrEqual(r.width, 120f, $"card {i + 1} is wide enough to read {at}");
                    Assert.GreaterOrEqual(r.xMin, shopRect.xMin - Slack, $"card {i + 1} starts inside the shop {at}");
                    Assert.LessOrEqual(r.xMax, shopRect.xMax + Slack, $"card {i + 1} ends inside the shop {at}");
                    Assert.GreaterOrEqual(r.yMin, -Slack, $"card {i + 1} stays on the screen {at}");
                    Assert.LessOrEqual(r.yMax, HudFrameMath.BottomBarHeight + Slack, $"card {i + 1} stays in the bottom bar {at}");
                    Assert.GreaterOrEqual(r.xMin, lastRight - Slack, $"card {i + 1} does not cover card {i} {at}");
                    lastRight = r.xMax;
                }
            }
        }

        [Test]
        public void TheTowerCard_ShowsItsStatLines()
        {
            TowerCardPanel card = _canvas.GetComponentInChildren<TowerCardPanel>(true);
            Assert.IsNotNull(card);
            var so = new SerializedObject(card);
            Assert.IsNotNull(so.FindProperty("_stats").objectReferenceValue, "the tower card has its stats text");

            RunControlButtons buttons = _canvas.GetComponentInChildren<RunControlButtons>(true);
            Assert.IsNotNull(buttons);
            Assert.IsNotNull(new SerializedObject(buttons).FindProperty("_burrowAll").objectReferenceValue, "Burrow All is wired");
        }

        [Test]
        public void TheRails_HaveTheirBlocks()
        {
            Assert.IsNotNull(_canvas.GetComponentInChildren<RailObjective>(true), "objective plate");
            Assert.IsNotNull(_canvas.GetComponentInChildren<RailWaveTracker>(true), "wave tracker");
            Assert.IsNotNull(_canvas.GetComponentInChildren<RailHazardForecast>(true), "hazard forecast");
            Assert.IsNotNull(_canvas.GetComponentInChildren<RailTriangleBadge>(true), "triangle badge");
            Assert.IsNotNull(_canvas.GetComponentInChildren<RailBuffList>(true), "colony buffs");

            // Pieces other builders make, which the frame pins over its rails.
            foreach (Component pinned in new Component[]
            {
                _canvas.GetComponentInChildren<NextWaveButton>(true), _canvas.GetComponentInChildren<PowerUpSlotPanel>(true),
            })
            {
                Assert.IsNotNull(pinned);
            }
        }

        // ---- Helpers --------------------------------------------------------------------------

        // Every rect of the frame: the bars and rails with all they hold, and what is pinned over the rails.
        private IEnumerable<RectTransform> FrameRects()
        {
            Transform hud = _canvas.transform.Find("HUD");
            var roots = new List<Transform>();
            foreach (string name in FramePieces)
            {
                Transform piece = hud.Find(name);
                if (piece != null)
                {
                    roots.Add(piece);
                }
            }

            foreach (Component pinned in new Component[]
            {
                _canvas.GetComponentInChildren<NextWaveButton>(true), _canvas.GetComponentInChildren<PowerUpSlotPanel>(true),
            })
            {
                if (pinned != null)
                {
                    roots.Add(pinned.transform);
                }
            }

            TowerShopManager shop = _canvas.GetComponentInChildren<TowerShopManager>(true);
            if (shop != null && shop.shopContainer != null)
            {
                roots.Add(shop.shopContainer);
            }

            foreach (Transform found in _canvas.GetComponentsInChildren<Transform>(true))
            {
                if (found.name == "Almanac Button")
                {
                    roots.Add(found);
                }
            }

            foreach (Transform root in roots)
            {
                foreach (RectTransform rect in root.GetComponentsInChildren<RectTransform>(true))
                {
                    // Only what draws: an empty holder may span the screen. The old list's own
                    // background and balance boxes are switched off, not laid out.
                    if (rect.gameObject.activeSelf && (rect.GetComponent<Graphic>() != null || rect == root))
                    {
                        yield return rect;
                    }
                }
            }
        }

        // The canvas as CanvasScaler (1920 x 1080, Expand) sizes it on this screen, in canvas units.
        private Vector2 SizeCanvas(int width, int height)
        {
            Vector2 size = HudFrameMath.CanvasSize(width, height);
            var rect = (RectTransform)_canvas.transform;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            return size;
        }

        private static Rect WindowOf(Vector2 canvas)
        {
            return new Rect(HudFrameMath.RailWidth, HudFrameMath.BottomBarHeight, canvas.x - 2f * HudFrameMath.RailWidth,
                canvas.y - HudFrameMath.TopBarHeight - HudFrameMath.BottomBarHeight);
        }

        // A rect in canvas units, from the canvas's bottom left.
        private Rect RectOf(Transform transform)
        {
            Assert.IsNotNull(transform, "a frame piece is missing");
            var rect = (RectTransform)transform;
            var canvasRect = (RectTransform)_canvas.transform;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (Vector3 corner in corners)
            {
                Vector2 local = canvasRect.InverseTransformPoint(corner);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }

            Vector2 origin = canvasRect.rect.min;
            return Rect.MinMaxRect(min.x - origin.x, min.y - origin.y, max.x - origin.x, max.y - origin.y);
        }

        private static void AssertRect(Rect expected, Rect actual, string what)
        {
            Assert.AreEqual(expected.xMin, actual.xMin, Slack, what + " left");
            Assert.AreEqual(expected.yMin, actual.yMin, Slack, what + " bottom");
            Assert.AreEqual(expected.xMax, actual.xMax, Slack, what + " right");
            Assert.AreEqual(expected.yMax, actual.yMax, Slack, what + " top");
        }

        private static string Path(Transform transform)
        {
            string path = transform.name;
            for (Transform up = transform.parent; up != null && up.GetComponent<Canvas>() == null; up = up.parent)
            {
                path = up.name + "/" + path;
            }

            return path;
        }
    }
}
