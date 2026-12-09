using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The kingdom page's rows (owner, 2026-12-08): a freed kingdom sits under "Ready to lead", and the
    /// "Waiting to be freed" heading hides when no kingdom is locked. And its three kit buttons: tall enough
    /// for a kit frame, with the label inside the face.
    /// </summary>
    public class KingdomPageLayoutTests
    {
        private const string HomeScene = "Assets/_Game/Scenes/Home.unity";
        private string _folder;
        private KingdomSelectPage _page;

        [SetUp]
        public void SetUp()
        {
            _folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hth-kingdom-page-" + System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(_folder);
            SaveStore.UseFolderForTests(_folder);
            Scene scene = EditorSceneManager.OpenScene(HomeScene, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                _page = _page != null ? _page : root.GetComponentInChildren<KingdomSelectPage>(true);
            }

            Assert.IsNotNull(_page, "the Home scene has the kingdom page");
        }

        [TearDown]
        public void TearDown()
        {
            SaveStore.UseFolderForTests(null);
            try { System.IO.Directory.Delete(_folder, true); } catch (System.Exception) { }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private Dictionary<string, Vector2> Places()
        {
            var places = new Dictionary<string, Vector2>();
            foreach (KingdomTile tile in _page.GetComponentsInChildren<KingdomTile>(true))
            {
                places[tile.Kingdom.Id] = ((RectTransform)tile.transform).anchoredPosition;
            }

            return places;
        }

        private GameObject LockedHeading()
        {
            foreach (TMP_Text text in _page.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.text == UiStrings.OthersHeading) return text.gameObject;
            }

            return null;
        }

        [Test]
        public void SlotX_CentresARow()
        {
            Assert.AreEqual(-330f, KingdomSelectPage.SlotX(0, 1, -330f, 236f));
            Assert.AreEqual(-330f - 236f, KingdomSelectPage.SlotX(0, 3, -330f, 236f));
            Assert.AreEqual(-330f + 236f, KingdomSelectPage.SlotX(2, 3, -330f, 236f));
            Assert.AreEqual(-330f + 2f * 236f, KingdomSelectPage.SlotX(4, 5, -330f, 236f));
        }

        [Test]
        public void StartersOpen_ArmyAndSugarWaitBelow_UnderTheHeading()
        {
            SaveStore.Data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter" };
            _page.Arrange();
            Dictionary<string, Vector2> at = Places();
            Assert.AreEqual(5, at.Count);
            Assert.AreEqual(at["fire"].y, at["winter"].y);
            Assert.Less(at["army"].y, at["fire"].y, "a locked kingdom sits in the lower row");
            Assert.AreEqual(at["army"].y, at["sugar"].y);
            Assert.IsTrue(LockedHeading().activeSelf);
        }

        [Test]
        public void AFreedKingdom_MovesUpToReadyToLead()
        {
            SaveStore.Data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter", "army" };
            _page.Arrange();
            Dictionary<string, Vector2> at = Places();
            Assert.AreEqual(at["fire"].y, at["army"].y, "Army is freed: it is ready to lead");
            Assert.Less(at["sugar"].y, at["fire"].y);
            Assert.IsTrue(LockedHeading().activeSelf, "Sugar still waits");
            var xs = new HashSet<float> { at["fire"].x, at["carpenter"].x, at["winter"].x, at["army"].x };
            Assert.AreEqual(4, xs.Count, "no two tiles of the row share a place");
        }

        [Test]
        public void AllFiveFreed_OneRow_AndNoWaitingHeading()
        {
            SaveStore.Data.unlockedKingdoms = new List<string> { "fire", "carpenter", "winter", "army", "sugar" };
            _page.Arrange();
            Dictionary<string, Vector2> at = Places();
            foreach (Vector2 place in at.Values)
            {
                Assert.AreEqual(at["fire"].y, place.y);
            }

            Assert.IsFalse(LockedHeading().activeSelf, "nothing waits: the heading is hidden");

            // The row of five stays on the page's left side, clear of the detail panel (its left edge is at 340).
            float width = ((RectTransform)_page.GetComponentInChildren<KingdomTile>(true).transform).rect.width;
            float left = float.MaxValue, right = float.MinValue;
            foreach (Vector2 place in at.Values)
            {
                left = Mathf.Min(left, place.x - width / 2f);
                right = Mathf.Max(right, place.x + width / 2f);
            }

            Assert.GreaterOrEqual(left, -960f);
            Assert.LessOrEqual(right, 340f);
        }

        // Rule (KC, 12-08): a kit button is 96 units tall and its label's box sits inside the widest kit frame
        // (42 units a side, 33 top and bottom), on one line, never under the smallest readable size (21).
        [TestCase("Choose")]
        [TestCase("Back")]
        [TestCase("Amber")]
        public void KitButtons_AreTallEnoughForAKitFrame_AndKeepTheLabelInsideTheFace(string name)
        {
            Button button = null;
            foreach (Button b in _page.GetComponentsInChildren<Button>(true))
            {
                if (b.name == name) button = b;
            }

            Assert.IsNotNull(button, name);
            var rect = (RectTransform)button.transform;
            Assert.AreEqual(96f, rect.sizeDelta.y, name + " height");
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            Assert.GreaterOrEqual(label.rectTransform.offsetMin.x, 42f);
            Assert.LessOrEqual(label.rectTransform.offsetMax.x, -42f);
            Assert.GreaterOrEqual(label.rectTransform.offsetMin.y, 33f);
            Assert.LessOrEqual(label.rectTransform.offsetMax.y, -33f);
            Assert.IsTrue(label.enableAutoSizing);
            Assert.GreaterOrEqual(label.fontSizeMin, 21f);
            Assert.AreEqual(TextWrappingModes.NoWrap, label.textWrappingMode);
            // SM (12-09): these labels take a kit's heavy label font when it has one (Army's title font).
            Assert.IsTrue(label.GetComponent<KitText>().HeavyLabel, name + " asks for the heavy label font");
        }
    }
}
