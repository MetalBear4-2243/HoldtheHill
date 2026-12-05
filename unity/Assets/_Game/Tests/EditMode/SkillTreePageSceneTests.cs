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
                Assert.IsNotNull(screenSo.FindProperty("_skillTreeButton").objectReferenceValue);
                Assert.IsNotNull(screenSo.FindProperty("_amberCounter").objectReferenceValue);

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
