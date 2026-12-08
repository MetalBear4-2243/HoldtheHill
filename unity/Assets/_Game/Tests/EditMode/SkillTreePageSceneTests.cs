using System.Collections.Generic;
using System.Linq;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.SkillTree;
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
    /// <summary>Checks what the Amber Sky builder wrote into the Home and UI scenes.</summary>
    public class SkillTreePageSceneTests
    {
        private const string HomeScenePath = "Assets/_Game/Scenes/Home.unity";
        private const string UiScenePath = "Assets/_Game/Scenes/UI.unity";
        private const string CataloguePath = "Assets/_Game/Features/SkillTree/Data/SkillTreeCatalogue.asset";
        private const string ArtFolder = "Assets/_Game/Features/SkillTree/Art";

        private SceneSetup[] _setup;

        [SetUp]
        public void SetUp()
        {
            _setup = EditorSceneManager.GetSceneManagerSetup();
        }

        [TearDown]
        public void TearDown()
        {
            // Put back whatever was open before, so a scene the user had open is never closed.
            if (_setup != null && _setup.Length > 0)
            {
                EditorSceneManager.RestoreSceneManagerSetup(_setup);
            }
        }

        private static T[] All<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<T>(true)).ToArray();
        }

        [Test]
        public void HomeSceneHasOneSkillTreePageWiredToTheHomeScreen()
        {
            bool wasLoaded = SceneManager.GetSceneByPath(HomeScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            try
            {
                SkillTreePage[] pages = All<SkillTreePage>(scene);
                Assert.AreEqual(1, pages.Length);
                Assert.AreEqual("Skill Tree Page", pages[0].gameObject.name);

                var catalogue = AssetDatabase.LoadAssetAtPath<SkillTreeCatalogue>(CataloguePath);
                var pageSo = new SerializedObject(pages[0]);
                Assert.IsNotNull(catalogue);
                Assert.AreEqual(catalogue, pageSo.FindProperty("_catalogue").objectReferenceValue);
                Assert.Greater(pageSo.FindProperty("_nodes").arraySize, 0);
                Assert.IsNotNull(pageSo.FindProperty("_card").objectReferenceValue);

                HomeScreen[] screens = All<HomeScreen>(scene);
                Assert.AreEqual(1, screens.Length);
                var screenSo = new SerializedObject(screens[0]);
                Assert.AreEqual(pages[0], screenSo.FindProperty("_skillTreePage").objectReferenceValue);
// Opened from the Queen's Chamber table in the nest home (the old title button is gone).
                HoldTheHill.Features.Home.QueensChamber[] chambers = All<HoldTheHill.Features.Home.QueensChamber>(scene);
                Assert.AreEqual(1, chambers.Length);
                Assert.AreEqual(screens[0], new SerializedObject(chambers[0]).FindProperty("_pages").objectReferenceValue);
                Assert.IsNotNull(new SerializedObject(chambers[0]).FindProperty("_pagesScreen").objectReferenceValue);

                KingdomSelectPage[] kingdomPages = All<KingdomSelectPage>(scene);
                Assert.AreEqual(1, kingdomPages.Length);
                Assert.IsNotNull(new SerializedObject(kingdomPages[0]).FindProperty("_amberButton").objectReferenceValue);
            }
            finally
            {
                // A scene the user already had open stays open.
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [Test]
        public void EveryNodeViewHasASpriteForEveryStateSlot()
        {
            bool wasLoaded = SceneManager.GetSceneByPath(HomeScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            try
            {
                SkillNodeView[] views = All<SkillNodeView>(scene);
                Assert.AreEqual(40, views.Length, "25 trunk nodes and 3 crowns of 5");
                foreach (SkillNodeView view in views)
                {
                    var so = new SerializedObject(view);
                    string id = view.Node != null ? view.Node.Id : view.name;
                    bool isRoot = view.Node != null && view.Node.Requires.Count == 0;
                    SerializedProperty frames = so.FindProperty("_frames");
                    foreach (string slot in new[] { "Locked", "Available", "Owned" })
                    {
                        Assert.IsNotNull(frames.FindPropertyRelative(slot).objectReferenceValue, $"{id} {slot}");
                    }

                    AssertSprites(frames.FindPropertyRelative("Pulse"), 4, id + " Pulse");
                    // The root gem goes straight to Owned when bought; every drop has the 6-frame fill.
                    AssertSprites(frames.FindPropertyRelative("Fill"), isRoot ? 0 : 6, id + " Fill");

                    foreach (string slot in new[] { "_frame", "_focus", "_lineLit", "_lineUnlit" })
                    {
                        Assert.IsNotNull(so.FindProperty(slot).objectReferenceValue, $"{id} {slot}");
                    }

                    if (!isRoot)
                    {
                        Assert.IsNotNull(so.FindProperty("_icon").objectReferenceValue, $"{id} _icon");
                        Assert.IsNotNull(so.FindProperty("_iconAvailable").objectReferenceValue, $"{id} _iconAvailable");
                        Assert.IsNotNull(so.FindProperty("_iconLocked").objectReferenceValue, $"{id} _iconLocked");
                    }

                    // Every state slot is the approved art, not a placeholder.
                    string frameFolder = isRoot ? ArtFolder + "/Root/" : ArtFolder + "/Nodes/";
                    foreach (string slot in new[] { "Locked", "Available", "Owned" })
                    {
                        StringAssert.StartsWith(frameFolder, PathOf(frames.FindPropertyRelative(slot)), $"{id} {slot}");
                    }

                    foreach (string list in new[] { "Pulse", "Fill" })
                    {
                        SerializedProperty sprites = frames.FindPropertyRelative(list);
                        for (int i = 0; i < sprites.arraySize; i++)
                        {
                            StringAssert.StartsWith(frameFolder, PathOf(sprites.GetArrayElementAtIndex(i)), $"{id} {list} {i}");
                        }
                    }

                    StringAssert.StartsWith(ArtFolder + "/Lines/", PathOf(so.FindProperty("_lineLit")), id + " _lineLit");
                    StringAssert.StartsWith(ArtFolder + "/Lines/", PathOf(so.FindProperty("_lineUnlit")), id + " _lineUnlit");
                    if (!isRoot)
                    {
                        Assert.AreEqual($"{ArtFolder}/Icons/Available/{id}.png", PathOf(so.FindProperty("_iconAvailable")), id);
                        Assert.AreEqual($"{ArtFolder}/Icons/Locked/{id}.png", PathOf(so.FindProperty("_iconLocked")), id);
                    }
                }

                // Royal Guard ends the Economy chain with the capstone look, though it has no perk.
                SerializedProperty royal = FramesOf(views, "economy.8");
                Assert.AreEqual(ArtFolder + "/Nodes/node_cap_owned.png", PathOf(royal.FindPropertyRelative("Owned")));
                Assert.AreEqual(ArtFolder + "/Nodes/node_cap_locked.png", PathOf(royal.FindPropertyRelative("Locked")));

                // Crown drops have no locked frame of their own: they use the shared trunk one.
                SerializedProperty fire = FramesOf(views, "fire.1");
                Assert.AreEqual(ArtFolder + "/Nodes/node_trunk_locked.png", PathOf(fire.FindPropertyRelative("Locked")));
                Assert.AreEqual(ArtFolder + "/Nodes/node_trunk_fire_available.png", PathOf(fire.FindPropertyRelative("Available")));
                SerializedProperty wildfire = FramesOf(views, "fire.5");
                Assert.AreEqual(ArtFolder + "/Nodes/node_cap_locked.png", PathOf(wildfire.FindPropertyRelative("Locked")));
                Assert.AreEqual(ArtFolder + "/Nodes/node_cap_fire_owned.png", PathOf(wildfire.FindPropertyRelative("Owned")));
            }
            finally
            {
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [Test]
        public void FreshSaveShowsNoCostTextOverAnyNode()
        {
            bool wasLoaded = SceneManager.GetSceneByPath(HomeScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            try
            {
                SaveData data = SaveData.CreateNew();
                SkillNodeView[] views = All<SkillNodeView>(scene);
                Assert.AreEqual(40, views.Length);
                foreach (SkillNodeView view in views)
                {
                    view.Show(NodeStates.StateOf(data, view.Node), data);
                    var cost = (Component)new SerializedObject(view).FindProperty("_cost").objectReferenceValue;
                    if (cost != null)
                    {
                        Assert.IsFalse(cost.gameObject.activeSelf, $"{view.Node.Id} shows its cost over its art");
                    }
                }

                // The root gem, the one node open on a fresh save, has no cost text at all.
                SkillNodeView root = views.Single(v => v.Node.Requires.Count == 0);
                Assert.AreNotEqual(NodeState.Locked, root.State);
                Assert.IsNull(root.GetComponentInChildren<TMP_Text>(true), "the root gem has no cost text");
            }
            finally
            {
                // Closed without saving, so the shown states never reach the scene file.
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static string PathOf(SerializedProperty property)
        {
            return AssetDatabase.GetAssetPath(property.objectReferenceValue);
        }

        private static SerializedProperty FramesOf(SkillNodeView[] views, string id)
        {
            SkillNodeView view = views.Single(v => v.Node != null && v.Node.Id == id);
            return new SerializedObject(view).FindProperty("_frames");
        }

        private static void AssertSprites(SerializedProperty list, int count, string label)
        {
            Assert.AreEqual(count, list.arraySize, label);
            for (int i = 0; i < list.arraySize; i++)
            {
                Assert.IsNotNull(list.GetArrayElementAtIndex(i).objectReferenceValue, $"{label} {i}");
            }
        }

        // ---- Layout at any ratio (task 12) ----------------------------------------------------

        private static RectTransform ContentOf(Scene scene)
        {
            SkillTreePage page = All<SkillTreePage>(scene).Single();
            var content = (RectTransform)page.transform.Find("Content");
            Assert.IsNotNull(content, "the page has its Content box");
            return content;
        }

        [Test]
        public void SkyNodesCardAndTopBarShareOneTopPinnedScaleBox()
        {
            bool wasLoaded = SceneManager.GetSceneByPath(HomeScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            try
            {
                RectTransform content = ContentOf(scene);
                SkillTreePage page = content.GetComponentInParent<SkillTreePage>(true);

                // The one scaling component on the page is the box's UiFitBox; nothing else resizes the sky.
                Assert.AreEqual(1, page.GetComponentsInChildren<UiFitBox>(true).Length);
                Assert.IsNotNull(content.GetComponent<UiFitBox>());
                Assert.AreEqual(0, page.GetComponentsInChildren<AspectRatioFitter>(true).Length, "no envelope fit on the sky");

                // Pinned to the top edge of the screen.
                Assert.AreEqual(new Vector2(0.5f, 1f), content.anchorMin);
                Assert.AreEqual(new Vector2(0.5f, 1f), content.anchorMax);
                Assert.AreEqual(new Vector2(0.5f, 1f), content.pivot);
                Assert.AreEqual(Vector2.zero, content.anchoredPosition);
                Assert.AreEqual(new Vector2(1920f, 1080f), content.sizeDelta);

                var sky = (RectTransform)content.Find("Sky");
                var bar = (RectTransform)content.Find("Top Bar");
                Assert.IsNotNull(sky, "the sky is a direct child of the box");
                Assert.IsNotNull(bar, "the top bar is a direct child of the box");
                Assert.IsNotNull(content.Find("Card"), "the card is a direct child of the box");
                // The sky is 2560 wide in box units (the 1280x540 art at 2x), centred on the box, so its
                // middle 1920 is the box exactly.
                Assert.AreEqual(new Vector2(2560f, 1080f), sky.rect.size);
                Assert.AreEqual(Vector2.zero, sky.anchoredPosition);
                Assert.AreEqual(new Vector2(0.5f, 0.5f), sky.pivot);
                Sprite skySprite = sky.GetComponent<Image>().sprite;
                Assert.IsNotNull(skySprite);
                Assert.AreEqual(new Rect(0f, 0f, 1280f, 540f), skySprite.rect, "one full sprite over the whole wide texture");
                Assert.AreEqual(1280, skySprite.texture.width);
                Assert.AreEqual(540, skySprite.texture.height);
                Assert.AreEqual(FilterMode.Point, skySprite.texture.filterMode);

                Assert.AreEqual(new Vector2(0.5f, 1f), bar.anchorMin);
                Assert.AreEqual(new Vector2(0.5f, 1f), bar.pivot);
                Assert.AreEqual(Vector2.zero, bar.anchoredPosition);
                Assert.GreaterOrEqual(bar.sizeDelta.x, 1920f * 2f, "the bar strip spans a 21:9 screen");

                // Every node sits under the box with nothing scaled in between.
                foreach (SkillNodeView view in page.GetComponentsInChildren<SkillNodeView>(true))
                {
                    for (Transform t = view.transform.parent; t != content; t = t.parent)
                    {
                        Assert.IsNotNull(t, $"{view.Node.Id} is not under the box");
                        Assert.AreEqual(Vector3.one, t.localScale, $"{t.name} scales {view.Node.Id} apart from the sky");
                    }
                }

                // Below the sky: its bottom row (plain black ground) stretched down, behind the sky.
                Transform bottom = content.Find("Edge Fill Bottom");
                Assert.IsNotNull(bottom);
                Assert.AreEqual(sky.GetComponent<Image>().sprite.texture, bottom.GetComponent<RawImage>().texture);
                Assert.Less(bottom.GetSiblingIndex(), sky.GetSiblingIndex(), "bottom fill is behind the sky");
            }
            finally
            {
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [Test]
        public void SideMarginsAreSolidBandsOfTheSkysFlatColoursLinedUpWithItsRows()
        {
            // A readable copy of the sky art, to compare against what the fills show.
            var art = new Texture2D(2, 2);
            Assert.IsTrue(art.LoadImage(System.IO.File.ReadAllBytes(ArtFolder + "/Sky/sky_full.png")));
            Assert.AreEqual(1280, art.width);
            Assert.AreEqual(540, art.height);

            bool wasLoaded = SceneManager.GetSceneByPath(HomeScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            try
            {
                RectTransform content = ContentOf(scene);
                Transform sky = content.Find("Sky");
                var colours = new[] { "Top", "Night", "Horizon", "Ground" };
                foreach ((string side, int edgeColumn) in new[] { ("Edge Fill Left", 0), ("Edge Fill Right", 1279) })
                {
                    Transform fill = content.Find(side);
                    Assert.IsNotNull(fill, side);
                    Assert.Less(fill.GetSiblingIndex(), sky.GetSiblingIndex(), side + " is behind the sky");
                    Assert.AreEqual(0, fill.GetComponentsInChildren<RawImage>(true).Length, side + " stretches no texture column");

                    // The bands start only past the 2560-wide sky (screens wider than 21.3:9).
                    var fillRect = (RectTransform)fill;
                    float skyHalf = ((RectTransform)sky).rect.width / 2f;
                    float inner = edgeColumn == 0 ? fillRect.anchoredPosition.x + fillRect.rect.width / 2f : fillRect.anchoredPosition.x - fillRect.rect.width / 2f;
                    Assert.AreEqual(edgeColumn == 0 ? -skyHalf : skyHalf, inner, 0.001f, side + " starts at the sky's edge");

                    Image[] bands = fill.GetComponentsInChildren<Image>(true);
                    Assert.AreEqual(colours.Length, bands.Length, side);
                    float expectedTop = 540f;
                    for (int i = 0; i < bands.Length; i++)
                    {
                        Image band = bands[i];
                        Assert.AreEqual(colours[i], band.name, side);
                        Assert.IsNull(band.sprite, $"{side} {band.name} is a solid colour");

                        // Bands stack edge to edge down the full 1080, on whole art rows (2 units each).
                        RectTransform rect = band.rectTransform;
                        float top = rect.anchoredPosition.y + rect.sizeDelta.y / 2f;
                        float bottomEdge = rect.anchoredPosition.y - rect.sizeDelta.y / 2f;
                        Assert.AreEqual(expectedTop, top, 0.001f, $"{side} {band.name} top");
                        Assert.AreEqual(0f, (540f - top) % 2f, 0.001f, $"{side} {band.name} on an art row");
                        expectedTop = bottomEdge;

                        // Its colour is the sky's most common pixel over the same rows in the 12 columns at that
                        // edge: the flat colour the dither there blends around.
                        int fromRow = Mathf.RoundToInt((540f - top) / 2f);
                        int toRow = Mathf.RoundToInt((540f - bottomEdge) / 2f);
                        Color32 painted = MostCommon(art, edgeColumn == 0 ? 0 : art.width - 12, 12, fromRow, toRow);
                        Assert.AreEqual(painted, (Color32)band.color, $"{side} {band.name} matches the sky in rows {fromRow}-{toRow}");
                    }

                    Assert.AreEqual(-540f, expectedTop, 0.001f, side + " reaches the bottom");

                    // The ground band starts where this edge's painted ground turns solid black, so there is
                    // no step at the seam: every row from there down is black in the outer columns.
                    RectTransform ground = bands[bands.Length - 1].rectTransform;
                    int groundRow = Mathf.RoundToInt((540f - (ground.anchoredPosition.y + ground.sizeDelta.y / 2f)) / 2f);
                    int innerColumn = edgeColumn == 0 ? 4 : art.width - 5;
                    for (int x = Mathf.Min(innerColumn, edgeColumn); x <= Mathf.Max(innerColumn, edgeColumn); x++)
                    {
                        Assert.AreEqual(new Color32(0, 0, 0, 255), (Color32)art.GetPixel(x, 539 - groundRow), $"{side} ground row {groundRow} column {x}");
                    }

                    bool skyAboveIsNotAllBlack = false;
                    for (int x = Mathf.Min(innerColumn, edgeColumn); x <= Mathf.Max(innerColumn, edgeColumn); x++)
                    {
                        skyAboveIsNotAllBlack |= !((Color32)art.GetPixel(x, 539 - (groundRow - 2))).Equals(new Color32(0, 0, 0, 255));
                    }

                    Assert.IsTrue(skyAboveIsNotAllBlack, $"{side} ground starts no higher than the painted ground");
                }

                // Both sides use the same colours.
                Image[] left = content.Find("Edge Fill Left").GetComponentsInChildren<Image>(true);
                Image[] right = content.Find("Edge Fill Right").GetComponentsInChildren<Image>(true);
                for (int i = 0; i < left.Length; i++)
                {
                    Assert.AreEqual(left[i].color, right[i].color, left[i].name);
                }
            }
            finally
            {
                Object.DestroyImmediate(art);
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        // The most common colour in a block of the art; rows count from the top.
        private static Color32 MostCommon(Texture2D art, int fromColumn, int columns, int fromRow, int toRow)
        {
            var counts = new System.Collections.Generic.Dictionary<Color32, int>();
            for (int row = fromRow; row < toRow; row++)
            {
                for (int x = fromColumn; x < fromColumn + columns; x++)
                {
                    Color32 c = art.GetPixel(x, art.height - 1 - row);
                    counts.TryGetValue(c, out int n);
                    counts[c] = n + 1;
                }
            }

            return counts.OrderByDescending(pair => pair.Value).First().Key;
        }

        // The canvas size for a screen under the page's CanvasScaler (1920x1080, match 0.5).
        private static Vector2 CanvasSize(float width, float height)
        {
            float scale = Mathf.Sqrt(width / 1920f * (height / 1080f));
            return new Vector2(width / scale, height / scale);
        }

        // Screen size, the box's expected scale in canvas units, and the expected screen-pixel size of the
        // sky's 1920x1080 middle (the box): the picture the nodes sit on.
        [TestCase(1920f, 1080f, 1f, 1920f, 1080f)]
        [TestCase(1440f, 1080f, 0.8660254f, 1440f, 810f)]
        [TestCase(2560f, 1080f, 0.8660254f, 1920f, 1080f)]
        [TestCase(1280f, 720f, 1f, 1280f, 720f)]
        public void SkyFitsUncroppedAtTheTopAndNodesKeepTheirPlaceOnIt(float width, float height, float boxScale, float skyWidthPx, float skyHeightPx)
        {
            bool wasLoaded = SceneManager.GetSceneByPath(HomeScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            var screen = new GameObject("Test Screen", typeof(RectTransform));
            try
            {
                Vector2 canvas = CanvasSize(width, height);
                float screenPerCanvas = width / canvas.x;
                var parent = (RectTransform)screen.transform;
                parent.sizeDelta = canvas;

                var copy = (RectTransform)Object.Instantiate(ContentOf(scene).gameObject, parent, false).transform;
                var fit = copy.GetComponent<UiFitBox>();
                fit.enabled = false;
                fit.enabled = true; // OnEnable fits

                Assert.AreEqual(boxScale, copy.localScale.x, 1e-4f);
                Assert.AreEqual(boxScale, copy.localScale.y, 1e-4f);

                Rect room = WorldRect(parent);
                Rect wide = WorldRect((RectTransform)copy.Find("Sky"));
                // The sky's middle three quarters (1920 of 2560) line up with the box.
                Rect sky = Rect.MinMaxRect(wide.xMin + wide.width / 8f, wide.yMin, wide.xMax - wide.width / 8f, wide.yMax);
                Assert.AreEqual(WorldRect(copy).xMin, sky.xMin, 0.01f, "the sky's centre section starts at the box");
                Assert.AreEqual(WorldRect(copy).xMax, sky.xMax, 0.01f, "the sky's centre section ends at the box");
                Rect bar = WorldRect((RectTransform)copy.Find("Top Bar"));
                const float eps = 0.01f;

                // Nothing of the sky's centre section is cut off, and it is pinned to the top.
                Assert.GreaterOrEqual(sky.xMin, room.xMin - eps);
                Assert.LessOrEqual(sky.xMax, room.xMax + eps);
                Assert.GreaterOrEqual(sky.yMin, room.yMin - eps);
                Assert.AreEqual(room.yMax, sky.yMax, eps, "sky top at the screen top");
                Assert.AreEqual(room.yMax, bar.yMax, eps, "top bar at the screen top");
                Assert.IsTrue(Mathf.Abs(sky.width - room.width) < eps || Mathf.Abs(sky.height - room.height) < eps, "fits one axis exactly");
                Assert.AreEqual(skyWidthPx, sky.width * screenPerCanvas, 0.5f);
                Assert.AreEqual(skyHeightPx, sky.height * screenPerCanvas, 0.5f);

                // Up to 21.3:9 the painted sky reaches both screen edges (no side bands show); at 21:9 it
                // just fills the width.
                Assert.LessOrEqual(wide.xMin, room.xMin + eps, "painted sky reaches the left edge");
                Assert.GreaterOrEqual(wide.xMax, room.xMax - eps, "painted sky reaches the right edge");
                if (Mathf.Approximately(width / height, 2560f / 1080f))
                {
                    Assert.AreEqual(room.width, wide.width, eps, "at 21:9 the 2560 sky is exactly the screen width");
                }

                // Each node keeps its spot on the sky picture: the same fraction of the centre section's size.
                foreach (SkillNodeView view in copy.GetComponentsInChildren<SkillNodeView>(true))
                {
                    Vector3 centre = view.transform.position;
                    float u = (centre.x - sky.xMin) / sky.width;
                    float v = (sky.yMax - centre.y) / sky.height;
                    Assert.AreEqual(view.Node.SkyPosition.x / 1920f, u, 1e-4f, view.Node.Id);
                    Assert.AreEqual(view.Node.SkyPosition.y / 1080f, v, 1e-4f, view.Node.Id);
                }
            }
            finally
            {
                Object.DestroyImmediate(screen);
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static Rect WorldRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        // ---- Card icon, buttons and crown label (task 12) -------------------------------------

        [Test]
        public void CardShowsTheSelectedNodesDropAndCreature()
        {
            bool wasLoaded = SceneManager.GetSceneByPath(HomeScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            try
            {
                SkillNodeCard card = All<SkillNodeCard>(scene).Single();
                var so = new SerializedObject(card);
                var frame = (Image)so.FindProperty("_nodeFrame").objectReferenceValue;
                var icon = (Image)so.FindProperty("_nodeIcon").objectReferenceValue;
                Assert.IsNotNull(frame, "card _nodeFrame");
                Assert.IsNotNull(icon, "card _nodeIcon");
                Assert.AreEqual(new Vector2(96f, 96f), frame.rectTransform.sizeDelta, "the drop at 2x");
                Assert.AreEqual(new Vector2(48f, 48f), icon.rectTransform.sizeDelta, "the creature at 2x");

                SkillTreePage page = All<SkillTreePage>(scene).Single();
                SkillNodeView[] views = All<SkillNodeView>(scene);
                SkillNodeView root = views.Single(v => v.IsRoot);
                SkillNodeView first = views.First(v => v.Node.Id == "ballistics.1");
                SkillNodeView other = views.First(v => v.Node.Id == "economy.1");

                // The page fills the card from a save: fresh (root open, the rest locked), then with the
                // root and ballistics.1 owned.
                SaveData fresh = SaveData.CreateNew();
                SaveData bought = SaveData.CreateNew();
                bought.amber = 100;
                Assert.IsTrue(SkillTreeRule.Buy(bought, root.Node));
                Assert.IsTrue(SkillTreeRule.Buy(bought, first.Node));

                foreach ((SkillNodeView view, SaveData data) in new[] { (first, fresh), (other, fresh), (first, bought), (other, bought) })
                {
                    NodeState state = NodeStates.StateOf(data, view.Node);
                    page.ShowCard(view, data);
                    string label = $"{view.Node.Id} {state}";
                    Assert.IsTrue(card.gameObject.activeSelf, label);
                    Assert.AreSame(view.StillFrame(state), frame.sprite, label + " frame");
                    Assert.IsNotNull(frame.sprite, label + " frame");
                    Assert.IsTrue(frame.enabled, label);
                    Assert.AreSame(view.StillIcon(state), icon.sprite, label + " icon");
                    Assert.IsNotNull(icon.sprite, label + " icon");
                    Assert.IsTrue(icon.enabled, label);
                }

                // Owning ballistics.1 changed what the card shows for it.
                Assert.AreEqual(NodeState.Locked, NodeStates.StateOf(fresh, first.Node));
                Assert.AreEqual(NodeState.Owned, NodeStates.StateOf(bought, first.Node));
                Assert.AreNotSame(first.StillIcon(NodeState.Locked), first.StillIcon(NodeState.Owned));
                Assert.AreNotSame(first.StillIcon(NodeState.Owned), other.StillIcon(NodeState.Owned), "different nodes, different creatures");

                // The root gem has its Queen painted in: the card shows the gem and no separate creature.
                page.ShowCard(root, bought);
                Assert.AreSame(root.StillFrame(NodeState.Owned), frame.sprite);
                Assert.IsNotNull(frame.sprite);
                Assert.IsFalse(icon.enabled, "no creature over the root gem");

                // Nothing selected hides the card.
                page.ShowCard(null, fresh);
                Assert.IsFalse(card.gameObject.activeSelf);
            }
            finally
            {
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        // ---- Card spacing (task 13) -------------------------------------------------------------

        [Test]
        public void CardKeepsOneHeightWithTheButtonPinnedAndStacksTheTextAboveItWithoutOverlap()
        {
            bool wasLoaded = SceneManager.GetSceneByPath(HomeScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            // The page sits inactive in the saved scene, so its text never wakes and lays nothing out. A copy
            // of the built card under an active canvas does (TMP runs in edit mode); the scene is untouched.
            var screen = new GameObject("Test Canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                // Loaded after the scene opens: opening it can unload node assets only this test holds,
                // and a destroyed node reads as null, so Show hides the card.
                var catalogue = AssetDatabase.LoadAssetAtPath<SkillTreeCatalogue>(CataloguePath);
                Assert.IsNotNull(catalogue);
                var nodes = catalogue.Trunk.Nodes.Concat(catalogue.Crowns.SelectMany(c => c.Nodes)).ToList();
                SkillNodeData longest = nodes.OrderByDescending(n => SkillNodeCard.FormatDescription(n).Length).First();
                SkillNodeData oneLine = nodes.First(n => n.Id == "economy.1");

                SkillNodeCard built = All<SkillNodeCard>(scene).Single();
                SkillNodeCard card = Object.Instantiate(built.gameObject, screen.transform, false).GetComponent<SkillNodeCard>();
                var so = new SerializedObject(card);
                var description = (TMP_Text)so.FindProperty("_description").objectReferenceValue;
                Assert.IsTrue(description.transform.IsChildOf(card.transform), "the copy's own text");
                var costRow = (RectTransform)so.FindProperty("_costRow").objectReferenceValue;
                var status = (TMP_Text)so.FindProperty("_status").objectReferenceValue;
                var action = (Button)so.FindProperty("_action").objectReferenceValue;
                Assert.IsNotNull(costRow, "card _costRow");
                var frame = (RectTransform)card.transform;

                // The card keeps its top where the 640-unit card's top was (box y 280), at one fixed height.
                Assert.AreEqual(new Vector2(0.5f, 1f), frame.pivot);
                Assert.AreEqual(280f, frame.anchoredPosition.y, 0.001f);
                Assert.AreEqual(SkillNodeCard.CardHeight, frame.sizeDelta.y, 0.001f, "built at the fixed height");
                var firstButton = (RectTransform)action.transform;
                Assert.AreEqual(new Vector2(0.5f, 0f), firstButton.anchorMin, "button pinned to the card's bottom");
                Assert.AreEqual(new Vector2(0.5f, 0f), firstButton.pivot, "button pivot on its bottom edge");
                float bodyHeight = frame.sizeDelta.y - 2f * SkillNodeCard.BodyInset;
                float buttonY = firstButton.anchoredPosition.y;
                Assert.AreEqual(SkillNodeCard.ButtonBottomInset, buttonY, 0.001f);

                float tallest = 0f;
                foreach (SkillNodeData node in nodes)
                {
                    string label = node.Id;
                    card.Show(node, "Tree", Color.white, NodeState.Available, true, node == oneLine ? "" : "Buy the one before it first",
                        null, null);
                    Render(description);

                    // Top edges and heights, in units below the body's top (everything is top-pinned).
                    float descTop = Top(description.rectTransform), descBottom = descTop + description.rectTransform.sizeDelta.y;
                    float costTop = Top(costRow), costBottom = costTop + costRow.sizeDelta.y;
                    float statusTop = Top(status.rectTransform), statusBottom = statusTop + status.rectTransform.sizeDelta.y;
                    var button = (RectTransform)action.transform;
                    float buttonBottom = bodyHeight - button.anchoredPosition.y;
                    float buttonTop = buttonBottom - button.sizeDelta.y;

                    Assert.AreEqual(SkillNodeCard.DescriptionTop, descTop, 0.001f, label);
                    Assert.LessOrEqual(description.rectTransform.sizeDelta.y, SkillNodeCard.MaxDescriptionHeight, label);
                    Assert.AreEqual(0f, description.rectTransform.sizeDelta.y % 2f, 0.001f, label + " whole art pixels");
                    Assert.IsFalse(description.isTextOverflowing, label + " text fits its box");
                    Assert.LessOrEqual(description.textBounds.size.y, description.rectTransform.sizeDelta.y + 0.5f, label + " text inside its box");
                    Assert.LessOrEqual(descBottom, costTop, label + " cost under the text");
                    Assert.LessOrEqual(costBottom, statusTop, label + " status under the cost");
                    Assert.LessOrEqual(statusBottom, buttonTop, label + " button under the status");
                    Assert.AreEqual(SkillNodeCard.CardHeight, frame.sizeDelta.y, 0.001f, label + " same frame height for every node");
                    Assert.AreEqual(buttonY, button.anchoredPosition.y, 0.001f, label + " same button y for every node");
                    Assert.AreEqual(280f, frame.anchoredPosition.y, 0.001f, label + " same card top");
                    Assert.GreaterOrEqual(buttonTop, 0f, label + " button inside the card");
                    tallest = Mathf.Max(tallest, description.rectTransform.sizeDelta.y);
                }

                // The longest description in the catalogue wraps to three lines or more and still fits.
                card.Show(longest, "Tree", Color.white, NodeState.Available, true, "Buy the one before it first", null, null);
                Render(description);
                Assert.GreaterOrEqual(description.textInfo.lineCount, 3, longest.Id + ": " + SkillNodeCard.FormatDescription(longest));
                // 12-08 text pass: the descriptions are shorter now, so the longest no longer needs the largest box
                // the card allows (MaxDescriptionHeight, still checked for every node above); it gets the tallest one used.
                Assert.AreEqual(tallest, description.rectTransform.sizeDelta.y, 0.001f, "the longest text gets the tallest box");
                Assert.IsFalse(description.isTextOverflowing, longest.Id);

                // A one-line effect: the cost sits just under it, with no big empty gap (it was about 120); the
                // spare room is between the status and the button, and the card does not shrink.
                card.Show(oneLine, "Tree", Color.white, NodeState.Owned, true, "", null, null);
                Render(description);
                Assert.AreEqual(1, description.textInfo.lineCount, "economy.1 is one line");
                Assert.AreEqual(SkillNodeCard.MinDescriptionHeight, description.rectTransform.sizeDelta.y, 0.001f);
                Assert.LessOrEqual(Top(costRow) - (SkillNodeCard.DescriptionTop + description.textBounds.size.y), 24f,
                    "cost close under a one-line effect");
                Assert.AreEqual(SkillNodeCard.CardHeight, frame.sizeDelta.y, 0.001f, "the card keeps its height");
                Assert.AreEqual(buttonY, ((RectTransform)action.transform).anchoredPosition.y, 0.001f, "the button stays put");
                Assert.Greater(bodyHeight - buttonY - ((RectTransform)action.transform).sizeDelta.y
                    - (Top(status.rectTransform) + status.rectTransform.sizeDelta.y), 20f, "spare room above the button");
            }
            finally
            {
                Object.DestroyImmediate(screen);
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [Test]
        public void NoCardDescriptionEndsOnALoneShortWord()
        {
            bool wasLoaded = SceneManager.GetSceneByPath(HomeScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            var screen = new GameObject("Test Canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                // After the scene opens, as in the spacing test above.
                var catalogue = AssetDatabase.LoadAssetAtPath<SkillTreeCatalogue>(CataloguePath);
                Assert.IsNotNull(catalogue);
                var nodes = catalogue.Trunk.Nodes.Concat(catalogue.Crowns.SelectMany(c => c.Nodes)).ToList();
                SkillNodeCard built = All<SkillNodeCard>(scene).Single();
                SkillNodeCard card = Object.Instantiate(built.gameObject, screen.transform, false).GetComponent<SkillNodeCard>();
                var description = (TMP_Text)new SerializedObject(card).FindProperty("_description").objectReferenceValue;
                var bad = new List<string>();
                var tooLong = new List<string>();
                foreach (SkillNodeData node in nodes)
                {
                    card.Show(node, "Tree", Color.white, NodeState.Available, true, "", null, null);
                    Render(description);
                    TMP_TextInfo info = description.textInfo;
                    int last = info.lineCount - 1;
                    if (last > 0 && info.lineInfo[last].visibleCharacterCount <= 3)
                    {
                        bad.Add(node.Id + " (" + info.lineCount + " lines): " + SkillNodeCard.FormatDescription(node));
                    }

                    if (node.DisplayName == "Founding Swarm")
                    {
                        if (info.lineCount > 3)
                        {
                            tooLong.Add(node.Id + " has " + info.lineCount + " lines");
                        }
                    }
                }

                Assert.IsEmpty(bad, "descriptions that end on a lone short word: " + string.Join(" | ", bad));
                Assert.IsEmpty(tooLong, "Founding Swarm reads in 3 lines or fewer: " + string.Join(" | ", tooLong));
            }
            finally
            {
                Object.DestroyImmediate(screen);
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        // Lays the text out as it would draw (auto size included).
        private static void Render(TMP_Text text)
        {
            text.ForceMeshUpdate(true, true);
            Assert.Greater(text.textInfo.characterCount, 0, text.name + " laid out");
        }

        // A top-pinned card child's top edge, in units below the card body's top.
        private static float Top(RectTransform rect)
        {
            Assert.AreEqual(new Vector2(0.5f, 1f), rect.anchorMin, rect.name + " pinned to the top");
            Assert.AreEqual(1f, rect.pivot.y, rect.name + " pivot on its top edge");
            return -rect.anchoredPosition.y;
        }

        [Test]
        public void PageButtonsAreDarkWithAnAmberOutlineAndCreamText()
        {
            bool wasLoaded = SceneManager.GetSceneByPath(HomeScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(HomeScenePath, OpenSceneMode.Additive);
            try
            {
                var pageSo = new SerializedObject(All<SkillTreePage>(scene).Single());
                foreach (string field in new[] { "_refundAll", "_back" })
                {
                    var button = (Button)pageSo.FindProperty(field).objectReferenceValue;
                    var outline = button.GetComponent<Image>();
                    var fill = (Image)button.targetGraphic;
                    Assert.AreNotSame(outline, fill, field + " tints its fill, not its outline");
                    Assert.Greater(outline.color.r, 0.8f, field + " outline is amber");
                    Assert.Less(button.colors.normalColor.grayscale, 0.15f, field + " fill is dark");
                    Assert.Greater(button.colors.highlightedColor.grayscale, button.colors.normalColor.grayscale, field + " hover is visible");
                    // Disabled: the fill stays opaque and goes darker, so the amber outline under it never shows.
                    Assert.AreEqual(1f, button.colors.disabledColor.a, field + " disabled fill is opaque");
                    Assert.AreEqual(1f, button.colors.normalColor.a, field + " normal fill is opaque");
                    Assert.LessOrEqual(button.colors.disabledColor.grayscale, button.colors.normalColor.grayscale, field + " disabled is no brighter than normal");
                    Assert.Less(button.colors.disabledColor.grayscale, button.colors.highlightedColor.grayscale, field + " disabled is darker than hover");
                    Assert.AreEqual(1f, fill.color.a, field + " fill base is opaque");

                    // The page fades the outline and the label while the button is off, and restores them.
                    TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
                    bool was = button.interactable;
                    button.interactable = false;
                    SkillTreePage.ShowButtonState(button);
                    Assert.Less(outline.color.a, 0.5f, field + " outline fades when disabled");
                    Assert.Less(text.color.a, 0.5f, field + " label fades when disabled");
                    button.interactable = true;
                    SkillTreePage.ShowButtonState(button);
                    Assert.AreEqual(1f, outline.color.a, field + " outline back");
                    Assert.AreEqual(1f, text.color.a, field + " label back");
                    button.interactable = was;
                    Assert.Greater(button.GetComponentInChildren<TMP_Text>(true).color.grayscale, 0.8f, field + " text is cream");
                    Assert.Less(fill.transform.GetSiblingIndex(), button.GetComponentInChildren<TMP_Text>(true).transform.GetSiblingIndex(), field + " text over its fill");
                }
            }
            finally
            {
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        [TestCase("Fire", "Fire Ants", "Fire Crown")]
        [TestCase(null, "Carpenter Ants", "Carpenter Crown")]
        [TestCase("", "Winter Ants", "Winter Crown")]
        public void CrownLabelUsesTheCrownFormat(string crownName, string kingdomName, string expected)
        {
            Assert.AreEqual("{0} Crown", UiStrings.CrownNameFormat);
            Assert.AreEqual(expected, SkillTreePage.CrownTitle(crownName, kingdomName));
        }

        [Test]
        public void EveryCrownLabelReadsShortNameCrown()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<SkillTreeCatalogue>(CataloguePath);
            var labels = catalogue.Crowns.Where(c => c != null)
                .Select(c => SkillTreePage.CrownTitle(c.DisplayName, KingdomCatalogueName(c.Id))).OrderBy(x => x).ToArray();
            CollectionAssert.AreEqual(new[] { "Carpenter Crown", "Fire Crown", "Winter Crown" }, labels);
        }

        private static string KingdomCatalogueName(string id)
        {
            return HoldTheHill.Features.Kingdoms.KingdomCatalogue.NameOf(id);
        }

        [Test]
        public void UiSceneHasOneRunPerksAndTheResultAmberLabels()
        {
            bool wasLoaded = SceneManager.GetSceneByPath(UiScenePath).isLoaded;
            Scene scene = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Additive);
            try
            {
                Assert.AreEqual(1, All<RunPerks>(scene).Length);

                ResultPanel[] results = All<ResultPanel>(scene);
                Assert.AreEqual(1, results.Length);
                var so = new SerializedObject(results[0]);
                Assert.IsNotNull(so.FindProperty("_amber").objectReferenceValue);
                Assert.IsNotNull(so.FindProperty("_amberBreakdown").objectReferenceValue);
            }
            finally
            {
                // A scene the user already had open stays open.
                if (!wasLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
