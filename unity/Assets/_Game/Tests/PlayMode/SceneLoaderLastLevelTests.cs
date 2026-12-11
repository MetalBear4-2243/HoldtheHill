using System.Collections;
using HoldTheHill.Core;
using HoldTheHill.Core.Settings;
using Nilly.GameUiKit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// SceneLoader.LastLevelId: set by LoadLevel, kept by GoHome, null when a level was opened by
    /// pressing Play in its scene. Backs up and restores the player's real settings file, because
    /// Bootstrap loads and saves it.
    /// </summary>
    public class SceneLoaderLastLevelTests
    {
        private const string BootstrapScene = NestSceneTestKit.BootstrapScene;
        private const string HomeScene = NestSceneTestKit.HomeScene;
        private const int FrameCap = 600;

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
        }

        // Settings go back after the scenes are gone (Bootstrap saves a changed model as it unloads).
        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("SceneLoaderLastLevelTests_Clean");
        }

        [UnityTest]
        public IEnumerator LoadLevelThenHome_KeepsLastLevel()
        {
            yield return SceneManager.LoadSceneAsync(BootstrapScene, LoadSceneMode.Single);
            yield return WaitForScene(HomeScene);
            yield return WaitForIdle();

            Assert.IsNotNull(SceneLoader.Current, "Bootstrap has no SceneLoader.");
            Assert.IsNull(SceneLoader.Current.LastLevelId, "No level was loaded yet.");

            SceneLoader.Current.LoadLevel("L01_Meadow");
            yield return WaitForIdle();
            SceneLoader.Current.GoHome();
            yield return WaitForIdle();

            Assert.AreEqual("L01_Meadow", SceneLoader.Current.LastLevelId);
            Assert.IsNull(SceneLoader.Current.OpenLevelId, "GoHome should have left the level.");
        }

        [UnityTest]
        public IEnumerator DirectPlayInLevel_HasNoLastLevel()
        {
            // Errors only: opening a level beside Bootstrap logs an info line about two audio listeners,
            // which is not what this test is about.
            var errors = new System.Collections.Generic.List<string>();
            Application.LogCallback onLog = (text, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    errors.Add(text);
                }
            };
            Application.logMessageReceived += onLog;
            try
            {
                yield return SceneManager.LoadSceneAsync("L00_TutorialHill_Gameplay", LoadSceneMode.Single);
                // Pressing Play in a level scene: SceneLoader adds Bootstrap after the first scene loads and
                // opens the rest of the level from Start, not through LoadLevel. This loads Bootstrap by hand
                // because EnsureBootstrapLoaded only runs at player start.
                yield return SceneManager.LoadSceneAsync(BootstrapScene, LoadSceneMode.Additive);
                yield return WaitForScene("L00_TutorialHill_Terrain");
                yield return WaitForIdle();

                Assert.IsNotNull(SceneLoader.Current, "Bootstrap has no SceneLoader.");
                SceneLoader.Current.GoHome();
                yield return WaitForIdle();
                yield return WaitForScene(HomeScene);
            }
            finally
            {
                Application.logMessageReceived -= onLog;
            }

            Assert.IsNull(SceneLoader.Current.LastLevelId);
            Assert.IsEmpty(errors, "Errors were logged: " + string.Join(" | ", errors));
        }

        private static IEnumerator WaitForScene(string sceneName) => NestSceneTestKit.WaitForScene(sceneName, FrameCap);

        private static IEnumerator WaitForIdle() => NestSceneTestKit.WaitForIdle(FrameCap);
    }
}
