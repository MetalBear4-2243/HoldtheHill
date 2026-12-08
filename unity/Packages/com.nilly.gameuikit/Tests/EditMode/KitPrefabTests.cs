using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Nilly.GameUiKit.Tests
{
    /// <summary>
    /// The kit's prefabs as the builders write them (milestone 2, step 5): every widget is a prefab, the
    /// popup and the Settings screen nest them, and each bake-off scene holds the kit root with
    /// one instance of each screen and no screen objects of its own.
    /// </summary>
    /// <remarks>
    /// The prefabs and the builders that write them live in the package (task 9). The scene test reads this
    /// repo's own bake-off scenes, so it skips itself in a project without them.
    /// </remarks>
    public class KitPrefabTests
    {
        private const string Folder = "Packages/com.nilly.gameuikit/Prefabs";

        // The objects a scene makes itself; everything else comes from a prefab instance.
        private static readonly string[] SceneObjects = { "Main Camera", "EventSystem", "Settings", "Canvas", "Bakeoff Harness" };
        private static readonly string[] GameObjects = { "Game Canvas", "GameButton" }; // the stand-in game, mixed scene only

        private static readonly object[] Scenes =
        {
            new object[] { "Assets/Bakeoff/UGui.unity", false },
            new object[] { "Assets/Bakeoff/UGuiPlain.unity", false },
            new object[] { "Assets/Bakeoff/UGuiMixed.unity", true },
        };

        // Task 9: the package folder is self-contained, so copying it into a game takes the prefabs, the skins and
        // the builders with it. Nothing of the kit's stays in the project's own Assets.
        private const string PackageFolder = "Packages/com.nilly.gameuikit";

        [Test]
        public void EveryPrefabAndSkinLivesInThePackage()
        {
            string[] inPackage = { PackageFolder };
            string[] inProject = { "Assets/Kit", "Assets/Skins" };

            string[] prefabs = Paths(AssetDatabase.FindAssets("t:Prefab", inPackage));
            string[] skins = Paths(AssetDatabase.FindAssets("t:UiSkin", inPackage));
            Assert.AreEqual(8, prefabs.Length, "the kit's prefabs in the package: " + string.Join(", ", prefabs));
            Assert.AreEqual(2, skins.Length, "the skin assets in the package: " + string.Join(", ", skins));

            foreach (string folder in inProject)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                string[] strays = Paths(AssetDatabase.FindAssets("t:Prefab t:UiSkin", new[] { folder }));
                Assert.IsEmpty(strays, "kit assets left under " + folder);
            }
        }

        // A missing reference is an object property that is empty while its stored id is not: the target is gone.
        // The id is read through the entity id: GetInstanceID is a compile error in 6.6 (ruling R3).
        [Test]
        public void EveryPrefabInThePackage_HasNoMissingReferences()
        {
            string[] paths = Paths(AssetDatabase.FindAssets("t:Prefab", new[] { PackageFolder }));
            Assert.IsNotEmpty(paths, "no prefabs in the package");

            var missing = new List<string>();
            foreach (string path in paths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                {
                    foreach (Component component in t.GetComponents<Component>())
                    {
                        if (component == null) { missing.Add(path + ": " + t.name + " has a missing script"); continue; }

                        SerializedProperty property = new SerializedObject(component).GetIterator();
                        while (property.Next(true))
                        {
                            if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                            if (property.objectReferenceValue == null && property.objectReferenceEntityIdValue != EntityId.None)
                            {
                                missing.Add(path + ": " + t.name + "/" + component.GetType().Name + "." + property.propertyPath);
                            }
                        }
                    }
                }
            }

            Assert.IsEmpty(missing, "missing references: " + string.Join("; ", missing));
        }

        private static string[] Paths(string[] guids) => guids.Select(AssetDatabase.GUIDToAssetPath).ToArray();

        [TestCase("Button")]
        [TestCase("Tab")]
        [TestCase("SliderRow")]
        [TestCase("ToggleRow")]
        [TestCase("StepperRow")]
        [TestCase("Popup")]
        [TestCase("Toasts")]
        [TestCase("SettingsScreen")]
        public void Prefab_Exists_WithItsRootNamedAfterIt(string name)
        {
            GameObject prefab = Load(name);
            Assert.IsNotNull(prefab, Folder + "/" + name + ".prefab");
            Assert.AreEqual(name, prefab.name);
        }

        [Test]
        public void Popup_NestsTwoButtons()
        {
            CollectionAssert.AreEquivalent(new[] { "Button", "Button" }, NestedPrefabs("Popup"));
        }

        // Ruling 100: toasts take no focus and no click. The layer has its own canvas that overrides sorting
        // (set when it is enabled, so it draws over every popup copy, made as a later sibling), no raycaster, nothing selectable,
        // and no graphic that a pointer can hit.
        [Test]
        public void Toasts_AreTheirOwnLayer_WithNoRaycaster_NoSelectable_AndNothingToHit()
        {
            GameObject toasts = Load("Toasts");

            Canvas canvas = toasts.GetComponent<Canvas>();
            Assert.IsNotNull(canvas, "its own canvas");
            var toastLayer = new SerializedObject(toasts.GetComponent<Nilly.GameUiKit.UGui.UiToasts>());
            Assert.Greater(toastLayer.FindProperty("_sortingOrder").intValue, 0,
                "it sorts by its own order (set on its canvas when it is enabled), above the kit canvas's own content");
            Assert.IsNull(toasts.GetComponent<UnityEngine.UI.GraphicRaycaster>(), "no raycaster");
            CanvasGroup group = toasts.GetComponent<CanvasGroup>();
            Assert.IsFalse(group.blocksRaycasts);
            Assert.IsFalse(group.interactable);
            CollectionAssert.IsEmpty(toasts.GetComponentsInChildren<UnityEngine.UI.Selectable>(true), "nothing to focus");
            foreach (UnityEngine.UI.Graphic graphic in toasts.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            {
                Assert.IsFalse(graphic.raycastTarget, graphic.name + " takes clicks");
            }
        }

        // Ruling 30, changed (step 14): each stepper arrow's hit area draws the arrow's hover sprite.
        [Test]
        public void StepperRow_GivesEachArrowItsHoverSprite()
        {
            GameObject row = Load("StepperRow");
            var arrows = row.GetComponentsInChildren<Nilly.GameUiKit.UGui.UiStepperArrow>(true);
            Assert.AreEqual(2, arrows.Length, "one per arrow");
            foreach (var arrow in arrows)
            {
                var serialized = new SerializedObject(arrow);
                Assert.IsNotNull(serialized.FindProperty("_arrow").objectReferenceValue, arrow.name + " has no arrow image");
                var hover = serialized.FindProperty("_hoverSprite").objectReferenceValue as Sprite;
                Assert.IsNotNull(hover, arrow.name + " has no hover sprite");
                Assert.AreEqual("ArrowHover", hover.name);
            }
        }

        [Test]
        public void SettingsScreen_NestsEveryWidget()
        {
            var expected = new List<string>();
            expected.AddRange(Enumerable.Repeat("Tab", 4));
            expected.AddRange(Enumerable.Repeat("SliderRow", 3));
            expected.AddRange(Enumerable.Repeat("ToggleRow", 7));
            expected.Add("StepperRow");
            expected.AddRange(new[] { "Button", "Button" }); // Reset and Back

            CollectionAssert.AreEquivalent(expected, NestedPrefabs("SettingsScreen"));
        }

        [TestCaseSource(nameof(Scenes))]
        public void Scene_HoldsTheRootAndOneInstanceOfEachScreen(string scenePath, bool overGame)
        {
            if (!File.Exists(scenePath)) Assert.Ignore("No " + scenePath + " in this project.");
            string yaml = File.ReadAllText(scenePath);

            var expectedObjects = new List<string>(SceneObjects);
            if (overGame) expectedObjects.AddRange(GameObjects);
            CollectionAssert.AreEquivalent(expectedObjects, OwnGameObjects(yaml), "the scene's own objects");

            CollectionAssert.AreEquivalent(new[] { "SettingsScreen", "Popup", "Toasts" }, InstanceSources(yaml),
                "the prefab instances in the scene");
        }

        private static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + name + ".prefab");

        // The prefab each outermost nested instance inside a prefab comes from, by file name.
        private static List<string> NestedPrefabs(string name)
        {
            GameObject prefab = Load(name);
            Assert.IsNotNull(prefab, Folder + "/" + name + ".prefab");

            var found = new List<string>();
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (t == prefab.transform || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
                found.Add(Path.GetFileNameWithoutExtension(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)));
            }

            return found;
        }

        // The GameObjects written out in full in a scene file. Objects of a prefab instance are not: the
        // scene keeps only the instance and its overrides, plus a "stripped" stub where something points in.
        private static List<string> OwnGameObjects(string yaml)
        {
            var names = new List<string>();
            foreach (string document in Documents(yaml))
            {
                if (!Regex.IsMatch(document, @"\A--- !u!1 &-?\d+\s*\n")) continue;
                Match name = Regex.Match(document, @"^  m_Name: (.*)$", RegexOptions.Multiline);
                names.Add(name.Success ? name.Groups[1].Value.Trim() : "?");
            }

            return names;
        }

        // The prefab each prefab instance in a scene file comes from, by file name.
        private static List<string> InstanceSources(string yaml)
        {
            var sources = new List<string>();
            foreach (string document in Documents(yaml))
            {
                if (!document.StartsWith("--- !u!1001 ")) continue;
                Match source = Regex.Match(document, @"m_SourcePrefab: \{fileID: \d+, guid: ([0-9a-f]+)");
                sources.Add(source.Success ? Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(source.Groups[1].Value)) : "?");
            }

            return sources;
        }

        private static IEnumerable<string> Documents(string yaml)
        {
            return Regex.Split(yaml.Replace("\r\n", "\n"), @"(?m)^(?=--- !u!)").Where(part => part.StartsWith("--- !u!"));
        }
    }
}
