using System.Collections;
using System.IO;
using HoldTheHill.Core.Settings;
using HoldTheHill.Features.Home;
using Nilly.GameUiKit;
using Nilly.GameUiKit.UGui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Home's kit UI links to the settings in Bootstrap late: Home alone has none, and once Bootstrap loads the
    /// Settings screen and the screen host get its SettingsHost and the canvas follows the UI-size setting.
    /// Backs up and restores the player's real settings file, as SettingsBootTests does. Any error or exception
    /// logged on the way fails the test (the test framework's default); plain logs such as Unity's two-listener
    /// notice (Home's camera and Bootstrap each carry an AudioListener) do not.
    /// </summary>
    public class NestSettingsLinkTests
    {
        private const string HomeScene = "Home";
        private const string BootstrapScene = "Bootstrap";
        private const string BackupSuffix = ".nest-test-backup";
        private const int FrameCap = 120;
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

        // Leaves one empty scene behind, so later tests do not find Home's or Bootstrap's objects.
        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            Scene clean = SceneManager.CreateScene("NestSettingsLinkTests_Clean");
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
        public IEnumerator HomeLinksToBootstrapSettings_AndFollowsUiSize()
        {
            yield return SceneManager.LoadSceneAsync(HomeScene, LoadSceneMode.Single);
            yield return null;
            yield return null;

            var link = Object.FindAnyObjectByType<NestSettingsLink>();
            var settingsScreen = Object.FindAnyObjectByType<SettingsScreen>(FindObjectsInactive.Include);
            var screenHost = Object.FindAnyObjectByType<UiScreenHost>();
            var scaler = Object.FindAnyObjectByType<UiPixelCanvasScaler>();
            Assert.IsNotNull(link, "Home has no NestSettingsLink.");
            Assert.IsNotNull(settingsScreen, "Home has no SettingsScreen.");
            Assert.IsNotNull(screenHost, "Home has no UiScreenHost.");
            Assert.IsNotNull(scaler, "Home has no UiPixelCanvasScaler.");
            Assert.IsNull(GameSettingsBridge.Current, "Bootstrap is loaded already; the test needs Home alone.");
            Assert.IsFalse(link.IsLinked, "Linked with no Bootstrap loaded.");

            yield return SceneManager.LoadSceneAsync(BootstrapScene, LoadSceneMode.Additive);
            for (int frame = 0; frame < FrameCap && !link.IsLinked; frame++)
            {
                yield return null;
            }

            GameSettingsBridge bridge = GameSettingsBridge.Current;
            Assert.IsNotNull(bridge, "Bootstrap has no GameSettingsBridge.");
            Assert.IsTrue(link.IsLinked, $"Not linked {FrameCap} frames after Bootstrap loaded.");
            Assert.AreSame(bridge.Host, settingsScreen.Host, "SettingsScreen.Host is not the Bootstrap host.");
            Assert.AreSame(bridge.Host, screenHost.Settings, "UiScreenHost.Settings is not the Bootstrap host.");

            SettingsModel model = bridge.Host.Model;
            Assert.AreEqual(model.UiScaleOffset, scaler.ScaleOffset, "The saved UI size was not applied at link.");
            try
            {
                int wanted = model.UiScaleOffset == 1 ? -1 : 1;
                model.UiScaleOffset = wanted;
                Assert.AreEqual(wanted, scaler.ScaleOffset, "The canvas scaler did not follow a UI-size change.");
            }
            finally
            {
                // Write now, to the test's own file, so Bootstrap's unload has nothing left to save.
                bridge.Host.Save();
            }
        }
    }
}
