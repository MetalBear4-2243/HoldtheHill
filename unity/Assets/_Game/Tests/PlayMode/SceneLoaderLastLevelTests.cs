using System.Collections;
using System.IO;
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
        private const string BootstrapScene = "Bootstrap";
        private const string HomeScene = "Home";
        private const string BackupSuffix = ".nest-test-backup";
        private const int FrameCap = 600;
        private static readonly string[] Suffixes = { "", ".bak", ".corrupt", ".tmp" };

        private string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Application.persistentDataPath, SettingsFile.FileName);
            foreach (string suffix in Suffixes)
            {
                string file = _path + suffix;
                if (File.Exists(file))
                {
                    File.Move(file, file + BackupSuffix);
                }
            }
        }

        // Bootstrap's loader brings in UI and Home a few frames late, so sweep until a pass finds nothing new.
        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            Scene clean = SceneManager.CreateScene("SceneLoaderLastLevelTests_Clean");
            SceneManager.SetActiveScene(clean);

            for (int pass = 0; pass < 10; pass++)
            {
                for (int frame = 0; frame < 15; frame++)
                {
                    yield return null;
                }

                bool unloadedAny = false;
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (scene != clean && scene.isLoaded)
                    {
                        unloadedAny = true;
                        yield return SceneManager.UnloadSceneAsync(scene);
                    }
                }

                if (!unloadedAny)
                {
                    break;
                }
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string suffix in Suffixes)
            {
                string file = _path + suffix;
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
                if (File.Exists(file + BackupSuffix))
                {
                    File.Move(file + BackupSuffix, file);
                }
            }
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

            Application.logMessageReceived -= onLog;
            Assert.IsNull(SceneLoader.Current.LastLevelId);
            Assert.IsEmpty(errors, "Errors were logged: " + string.Join(" | ", errors));
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            int frames = 0;
            while (!SceneManager.GetSceneByName(sceneName).isLoaded && frames++ < FrameCap)
            {
                yield return null;
            }
            Assert.IsTrue(SceneManager.GetSceneByName(sceneName).isLoaded, sceneName + " never loaded.");
        }

        // Two frames first so a switch that was just requested has set Busy.
        private static IEnumerator WaitForIdle()
        {
            yield return null;
            yield return null;
            int frames = 0;
            while (SceneLoader.Current != null && SceneLoader.Current.Busy && frames++ < FrameCap)
            {
                yield return null;
            }
            Assert.Less(frames, FrameCap, "SceneLoader stayed busy.");
        }
    }
}
