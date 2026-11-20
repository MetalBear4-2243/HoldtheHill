using System.Collections;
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
    /// Backs up and restores the player's real settings file (NestSceneTestKit). Nothing unexpected may be
    /// logged: Home's camera has no AudioListener of its own any more, so there is no two-listener notice.
    /// </summary>
    public class NestSettingsLinkTests
    {
        private const string HomeScene = NestSceneTestKit.HomeScene;
        private const string BootstrapScene = NestSceneTestKit.BootstrapScene;
        private const int FrameCap = 120;

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
        }

        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            yield return NestSceneTestKit.UnloadGameScenes("NestSettingsLinkTests_Clean");
        }

        [TearDown]
        public void TearDown()
        {
            NestSceneTestKit.RestoreSettings();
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

            LogAssert.NoUnexpectedReceived();
        }
    }
}
