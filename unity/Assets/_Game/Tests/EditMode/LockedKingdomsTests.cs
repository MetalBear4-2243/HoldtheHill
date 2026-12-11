using System.Collections.Generic;
using System.Linq;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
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
    /// The 16 kingdoms that are not in this build (owner, 2026-12-09) show on the kingdom page as locked icons.
    /// Each has only a crest and the data for its description box: name, one line, colours, and a price tag
    /// "$0.99" with "Coming soon" under it. The price is for show: a click or Submit changes nothing. The box
    /// opens for the mouse (pointer over the icon) and for keys or a gamepad (focus on the icon).
    /// </summary>
    public class LockedKingdomsTests
    {
        private const string DataPath = "Assets/_Game/Features/Kingdoms/Data/LockedKingdoms.asset";
        private const string HomeScene = "Assets/_Game/Scenes/Home.unity";

        private static readonly string[] Ids =
        {
            "crazy", "pharaoh", "grease", "argentine", "field", "odorous", "bull", "sugar", "acrobat", "bighead",
            "leafcutter", "trapjaw", "winter", "redwood", "turtle", "goo",
        };

        private static LockedKingdoms Data()
        {
            var data = AssetDatabase.LoadAssetAtPath<LockedKingdoms>(DataPath);
            Assert.IsNotNull(data, DataPath);
            return data;
        }

        // ---- The data ----

        [Test]
        public void TheSixteenLockedKingdoms_AreTheFourteenOfAllTwenty_PlusWinterAndSugar()
        {
            LockedKingdoms data = Data();
            CollectionAssert.AreEqual(Ids, data.Kingdoms.Select(k => k.Id).ToArray());
            Assert.AreEqual(16, data.Kingdoms.Count);
            foreach (LockedKingdom kingdom in data.Kingdoms)
            {
                Assert.IsFalse(KingdomCatalogue.TryFind(kingdom.Id, out _), kingdom.Id + " is locked, so it is not in the playable catalogue");
                Assert.AreSame(kingdom, data.Find(kingdom.Id));
            }

            Assert.AreEqual(19, data.Kingdoms.Count + KingdomCatalogue.All.Count, "3 playable + 16 locked");
            Assert.IsNull(data.Find("fire"));
            Assert.IsNull(data.Find(""));
        }

        [Test]
        public void EveryLockedKingdom_HasACrestANameAndOneLine()
        {
            foreach (LockedKingdom kingdom in Data().Kingdoms)
            {
                Assert.IsNotNull(kingdom.Icon, kingdom.Id + " crest");
                StringAssert.EndsWith($"Kingdoms/Art/{kingdom.Id}/crest_32.png", AssetDatabase.GetAssetPath(kingdom.Icon));
                StringAssert.EndsWith("Ants", kingdom.Name, kingdom.Id);
                Assert.That(kingdom.Blurb, Is.Not.Empty, kingdom.Id);
                Assert.That(kingdom.Blurb.Length, Is.LessThanOrEqualTo(70), kingdom.Id + ": one line");
                StringAssert.DoesNotContain("\n", kingdom.Blurb);
                StringAssert.DoesNotContain("crown", kingdom.Blurb.ToLowerInvariant(), kingdom.Id + ": a locked kingdom has no crown to talk about");
            }
        }

        [Test]
        public void ThePriceIsNinetyNineCents_WithComingSoonUnderIt()
        {
            LockedKingdoms data = Data();
            Assert.AreEqual("$0.99", data.PriceLabel);
            Assert.AreEqual("Coming soon", data.ComingSoon);
        }

        [Test]
        public void EveryBoxsText_ReadsAtFourPointFiveToOne_AndIsNeverPaleYellow()
        {
            foreach (LockedKingdom kingdom in Data().Kingdoms)
            {
                Assert.AreEqual(1f, kingdom.Fill.a, kingdom.Id + ": an opaque box");
                Assert.AreEqual(1f, kingdom.Ink.a, kingdom.Id);
                Assert.That(LockedKingdoms.Contrast(kingdom.Ink, kingdom.Fill), Is.GreaterThanOrEqualTo(LockedKingdoms.MinContrast), kingdom.Id);
                Assert.IsFalse(LockedKingdoms.IsPaleYellow(kingdom.Ink), kingdom.Id + ": no pale yellow text");
                Assert.AreNotEqual(kingdom.Accent, kingdom.Fill, kingdom.Id + ": the frame shows on the box");
            }

            HashSet<Color> accents = new HashSet<Color>(Data().Kingdoms.Select(k => k.Accent));
            Assert.AreEqual(16, accents.Count, "each kingdom its own colour");
        }

        [Test]
        public void Contrast_IsTheWcagRatio_AndPaleYellowIsCaught()
        {
            Assert.That(LockedKingdoms.Contrast(Color.white, Color.black), Is.EqualTo(21f).Within(0.01f));
            Assert.That(LockedKingdoms.Contrast(Color.black, Color.white), Is.EqualTo(21f).Within(0.01f));
            Assert.That(LockedKingdoms.Contrast(Color.grey, Color.grey), Is.EqualTo(1f).Within(0.001f));
            Assert.IsTrue(LockedKingdoms.IsPaleYellow(new Color32(0xff, 0xf2, 0xb0, 0xff)));
            Assert.IsTrue(LockedKingdoms.IsPaleYellow(new Color32(0xf5, 0xe6, 0xa8, 0xff)));
            Assert.IsFalse(LockedKingdoms.IsPaleYellow(new Color32(0xf4, 0xf4, 0xf6, 0xff)));
            Assert.IsFalse(LockedKingdoms.IsPaleYellow(Color.white));
        }

        // ---- The layout rules ----

        [Test]
        public void SlotAt_MakesTwoRowsOfEight_CentredOnTheShelf()
        {
            var step = new Vector2(140f, 150f);
            Assert.AreEqual(new Vector2(-490f, 0f), LockedKingdomShelf.SlotAt(0, 16, 8, step));
            Assert.AreEqual(new Vector2(490f, 0f), LockedKingdomShelf.SlotAt(7, 16, 8, step));
            Assert.AreEqual(new Vector2(-490f, -150f), LockedKingdomShelf.SlotAt(8, 16, 8, step));
            Assert.AreEqual(new Vector2(490f, -150f), LockedKingdomShelf.SlotAt(15, 16, 8, step));
            // A short last row is centred too.
            Assert.AreEqual(new Vector2(-70f, -150f), LockedKingdomShelf.SlotAt(8, 10, 8, step));
            Assert.AreEqual(new Vector2(70f, -150f), LockedKingdomShelf.SlotAt(9, 10, 8, step));
        }

        [Test]
        public void TheBox_StandsUnderItsIconsColumn_AndStaysInsideItsStrip()
        {
            Assert.AreEqual(0f, KingdomHoverBox.DockX(0f, 560f, -590f, 590f));
            Assert.AreEqual(140f, KingdomHoverBox.DockX(140f, 560f, -590f, 590f));
            Assert.AreEqual(-590f + 280f, KingdomHoverBox.DockX(-490f, 560f, -590f, 590f), "pushed back inside the left edge");
            Assert.AreEqual(590f - 280f, KingdomHoverBox.DockX(490f, 560f, -590f, 590f), "and the right edge");
            Assert.AreEqual(0f, KingdomHoverBox.DockX(300f, 2000f, -590f, 590f), "a box wider than the strip sits in its middle");
        }

        // ---- The page in the Home scene ----

        private string _folder;
        private string _folderBefore;
        private KingdomSelectPage _page;
        private LockedKingdomShelf _shelf;

        private void OpenPage()
        {
            _folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hth-locked-kingdoms-" + System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(_folder);
            // Back to the folder the run was in (the fixture's temp folder), never the player's own (12-10).
            _folderBefore = SaveStore.Folder;
            SaveStore.UseFolderForTests(_folder);
            Scene scene = EditorSceneManager.OpenScene(HomeScene, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                _page = _page != null ? _page : root.GetComponentInChildren<KingdomSelectPage>(true);
            }

            Assert.IsNotNull(_page, "the Home scene has the kingdom page");
            _shelf = _page.GetComponentInChildren<LockedKingdomShelf>(true);
            Assert.IsNotNull(_shelf, "the kingdom page has the locked shelf");
            _shelf.Build();
        }

        [TearDown]
        public void TearDown()
        {
            if (_folder == null) return;
            SaveStore.UseFolderForTests(_folderBefore == UnityEngine.Application.persistentDataPath ? null : _folderBefore);
            try { System.IO.Directory.Delete(_folder, true); } catch (System.Exception) { }
            _folder = null;
            _page = null;
            _shelf = null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void ThePage_ShowsThreePlayableTiles_AndSixteenLockedIcons()
        {
            OpenPage();

            KingdomTile[] playable = _page.GetComponentsInChildren<KingdomTile>(true);
            CollectionAssert.AreEquivalent(new[] { "fire", "carpenter", "army" }, playable.Select(t => t.Kingdom.Id).ToArray());

            Assert.AreSame(Data(), _shelf.Data);
            Assert.AreEqual(16, _shelf.Tiles.Count);
            CollectionAssert.AreEqual(Ids, _shelf.Tiles.Select(t => t.Kingdom.Id).ToArray());
            var places = new HashSet<Vector2>();
            foreach (LockedKingdomTile tile in _shelf.Tiles)
            {
                Assert.IsTrue(tile.gameObject.activeSelf, tile.name);
                Assert.IsNotNull(tile.Button, tile.name + " can take focus");
                Assert.AreNotEqual(Navigation.Mode.None, tile.Button.navigation.mode, tile.name + " is reachable with keys and a gamepad");
                Image crest = tile.GetComponentsInChildren<Image>(true).First(i => i.sprite == tile.Kingdom.Icon);
                Assert.IsNotNull(crest, tile.name + " shows its crest");
                places.Add(((RectTransform)tile.transform).anchoredPosition);
            }

            Assert.AreEqual(16, places.Count, "no two icons share a place");
            Assert.AreEqual(2, places.Select(p => p.y).Distinct().Count(), "two rows");

            // Every icon is under the playable row and left of the detail panel (its left edge is at 340).
            SaveStore.Data.unlockedKingdoms = new List<string> { "fire", "carpenter", "army" };
            _page.Arrange();
            var pageRect = (RectTransform)_page.transform;
            float playableBottom = playable.Min(t => Corners((RectTransform)t.transform, pageRect).yMin);
            foreach (LockedKingdomTile tile in _shelf.Tiles)
            {
                Rect r = Corners((RectTransform)tile.transform, pageRect);
                Assert.Less(r.yMax, playableBottom + 0.5f, tile.name + " sits under the playable row");
                Assert.LessOrEqual(r.xMax, 340f, tile.name + " stays clear of the detail panel");
                Assert.GreaterOrEqual(r.xMin, pageRect.rect.xMin, tile.name);
                Assert.GreaterOrEqual(r.yMin, pageRect.rect.yMin, tile.name);
            }
        }

        [Test]
        public void TheLowerHeading_ShowsWhileTheShelfHasIcons_AndAllThreePlayableTilesShareTheTopRow()
        {
            OpenPage();
            SaveStore.Data.unlockedKingdoms = new List<string> { "fire", "carpenter", "army" };
            _page.Arrange();

            float y = float.NaN;
            foreach (KingdomTile tile in _page.GetComponentsInChildren<KingdomTile>(true))
            {
                float tileY = ((RectTransform)tile.transform).anchoredPosition.y;
                if (float.IsNaN(y)) y = tileY;
                Assert.AreEqual(y, tileY, tile.Kingdom.Id);
            }

            TMP_Text heading = _page.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.text == UiStrings.OthersHeading);
            Assert.IsNotNull(heading, "the lower heading says '" + UiStrings.OthersHeading + "'");
            Assert.IsTrue(heading.gameObject.activeSelf);
            StringAssert.DoesNotContain("freed", UiStrings.OthersHeading);
        }

        [Test]
        public void TheBox_OpensOnMouseHover_AndCloses_WithThatKingdomsWordsAndColours()
        {
            OpenPage();
            KingdomHoverBox box = _shelf.Box;
            Assert.IsNotNull(box);
            box.Hide();
            Assert.IsFalse(box.Shown);

            LockedKingdomTile bull = _shelf.Tiles.First(t => t.Kingdom.Id == "bull");
            LockedKingdomTile winter = _shelf.Tiles.First(t => t.Kingdom.Id == "winter");

            bull.OnPointerEnter(null);
            Assert.IsTrue(box.Shown);
            Assert.AreSame(bull.Kingdom, box.Showing);
            Assert.AreEqual("Bull Ants", box.NameText);
            Assert.AreEqual(bull.Kingdom.Blurb, box.BlurbText);
            Assert.AreEqual("$0.99", box.PriceText);
            Assert.AreEqual("Coming soon", box.SoonText);
            Assert.AreEqual(bull.Kingdom.Ink, box.InkColour);
            Assert.AreEqual(bull.Kingdom.Fill, box.FillColour);
            foreach (TMP_Text text in box.GetComponentsInChildren<TMP_Text>(true))
            {
                Assert.That(LockedKingdoms.Contrast(text.color, box.FillColour), Is.GreaterThanOrEqualTo(4.5f), text.name);
                Assert.IsFalse(LockedKingdoms.IsPaleYellow(text.color), text.name);
            }

            foreach (Graphic graphic in box.GetComponentsInChildren<Graphic>(true))
            {
                Assert.IsFalse(graphic.raycastTarget, graphic.name + ": the box must not take the pointer from the icon under it");
            }

            // The box is under the rows, inside the page and clear of the detail panel, and covers no icon.
            var pageRect = (RectTransform)_page.transform;
            Rect boxRect = Corners(box.BoxRect, pageRect);
            Assert.LessOrEqual(boxRect.xMax, 340f);
            Assert.GreaterOrEqual(boxRect.xMin, pageRect.rect.xMin);
            Assert.GreaterOrEqual(boxRect.yMin, pageRect.rect.yMin);
            foreach (LockedKingdomTile tile in _shelf.Tiles)
            {
                Assert.IsFalse(boxRect.Overlaps(Corners((RectTransform)tile.transform, pageRect)), tile.name + " is covered by the box");
            }

            bull.OnPointerExit(null);
            Assert.IsFalse(box.Shown);

            // From one icon straight to another: the box follows.
            bull.OnPointerEnter(null);
            bull.OnPointerExit(null);
            winter.OnPointerEnter(null);
            Assert.AreEqual("Winter Ants", box.NameText);
            Assert.AreEqual(winter.Kingdom.Fill, box.FillColour);
        }

        [Test]
        public void TheBox_OpensOnKeyboardOrControllerFocus_AndCloses()
        {
            OpenPage();
            KingdomHoverBox box = _shelf.Box;
            box.Hide();
            LockedKingdomTile goo = _shelf.Tiles.First(t => t.Kingdom.Id == "goo");
            LockedKingdomTile turtle = _shelf.Tiles.First(t => t.Kingdom.Id == "turtle");

            goo.OnSelect(null);
            Assert.IsTrue(box.Shown, "focus alone opens the box: no pointer is needed");
            Assert.AreEqual("Yellow Goo Ants", box.NameText);

            // Focus moves on: deselect of the old, select of the new.
            goo.OnDeselect(null);
            turtle.OnSelect(null);
            Assert.AreEqual("Turtle Ants", box.NameText);

            turtle.OnDeselect(null);
            Assert.IsFalse(box.Shown);

            // The pointer rests on one icon while focus leaves another: the box goes to the pointed one.
            goo.OnPointerEnter(null);
            turtle.OnSelect(null);
            Assert.AreEqual("Turtle Ants", box.NameText);
            turtle.OnDeselect(null);
            Assert.IsTrue(box.Shown);
            Assert.AreEqual("Yellow Goo Ants", box.NameText);
        }

        [Test]
        public void ClickAndSubmit_BuyNothing_ChooseNothing_AndOnlySayNo()
        {
            OpenPage();
            SaveData data = SaveStore.Data;
            data.unlockedKingdoms = new List<string> { "fire", "carpenter", "army" };
            data.chosenKingdom = "fire";
            data.amber = 7;
            string before = JsonUtility.ToJson(data);
            int refusedSounds = 0;
            System.Action heard = () => refusedSounds++;
            LockedKingdomTile.AnyRefused += heard;
            try
            {
                foreach (LockedKingdomTile tile in _shelf.Tiles)
                {
                    tile.Press();
                }
            }
            finally
            {
                LockedKingdomTile.AnyRefused -= heard;
            }

            Assert.AreEqual(16, _shelf.Refusals);
            Assert.AreEqual(16, refusedSounds, "each press asks for the soft refusal sound");
            Assert.AreEqual(before, JsonUtility.ToJson(SaveStore.Data), "the save is untouched: nothing bought, opened or chosen");
            foreach (LockedKingdomTile tile in _shelf.Tiles)
            {
                Assert.IsFalse(ColonyGrowth.IsUnlocked(tile.Kingdom.Id));
                Assert.IsFalse(ColonyGrowth.Choose(tile.Kingdom.Id));
            }
        }

        // A rect's corners in another rect's space (the page's by default: the tile's own parent chain).
        private static Rect Corners(RectTransform rect, RectTransform space = null)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector2 min = space != null ? (Vector2)space.InverseTransformPoint(corners[0]) : (Vector2)corners[0];
            Vector2 max = space != null ? (Vector2)space.InverseTransformPoint(corners[2]) : (Vector2)corners[2];
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
