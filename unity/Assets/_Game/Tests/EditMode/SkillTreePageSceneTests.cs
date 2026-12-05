using System.Linq;
using HoldTheHill.Features.SkillTree;
using HoldTheHill.Features.UI;
using NUnit.Framework;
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
