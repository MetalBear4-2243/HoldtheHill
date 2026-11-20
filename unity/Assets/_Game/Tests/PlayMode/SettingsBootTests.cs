using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using HoldTheHill.Core.Audio;
using HoldTheHill.Core.Settings;
using Nilly.GameUiKit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Boot-time settings: a corrupt file starts with defaults, a saved volume reaches the mixer
    /// even when a level scene is opened directly. Backs up and restores the player's real file.
    /// </summary>
    public class SettingsBootTests
    {
        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
        }

        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            yield return NestSceneTestKit.UnloadGameScenes("SettingsBootTests_Clean");
        }

        [TearDown]
        public void TearDown()
        {
            NestSceneTestKit.RestoreSettings();
        }

        [UnityTest]
        public IEnumerator CorruptSettingsFile_StartsWithDefaults()
        {
            File.WriteAllText(SettingsPath, "{not json");
            // The kit logs a warning and keeps the bad file as .corrupt; that is the expected path.
            LogAssert.Expect(LogType.Warning, new Regex("could not be read"));

            yield return SceneManager.LoadSceneAsync(BootstrapScene, LoadSceneMode.Single);
            yield return null;

            GameSettingsBridge bridge = GameSettingsBridge.Current;
            Assert.IsNotNull(bridge, "Bootstrap has no GameSettingsBridge.");
            Assert.AreEqual(1f, bridge.Host.Model.MasterVolume);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SavedVolume_AppliesInLevelStartedDirectly()
        {
            new SettingsFile(SettingsPath).Save(new SettingsData { masterVolume = 0.3f, musicVolume = 0.3f });

            yield return SceneManager.LoadSceneAsync("L01_Meadow_Gameplay", LoadSceneMode.Single);
            // A level opened first: SceneLoader adds Bootstrap after the first scene loads. This loads Bootstrap
            // by hand rather than via EnsureBootstrapLoaded, which only runs at player start.
            yield return SceneManager.LoadSceneAsync(BootstrapScene, LoadSceneMode.Additive);
            yield return null;
            yield return null;

            Assert.IsNotNull(GameSettingsBridge.Current, "Bootstrap has no GameSettingsBridge.");
            Assert.AreEqual(0.3f, GameSettingsBridge.Current.Host.Model.MasterVolume, 0.0001f);
            Assert.IsNotNull(AudioManager.Current, "No AudioManager after loading a level directly.");
            // Music volume is kept on the AudioManager itself, so it shows the bridge ran
            // (Bootstrap serializes 0.34; the settings default is 0.8).
            Assert.AreEqual(0.3f, AudioManager.Current.MusicVolume, 0.0001f);

            // Indev has no AudioMixer asset yet, so master has nowhere to land. When one is wired,
            // check it is set the way AudioManager.SetVolume converts it.
            if (AudioManager.Current.Mixer != null)
            {
                Assert.IsTrue(AudioManager.Current.Mixer.GetFloat(AudioManager.MasterVolumeParam, out float db));
                Assert.AreEqual(Mathf.Log10(0.3f) * 20f, db, 0.05f);
            }
        }

        private const string BootstrapScene = NestSceneTestKit.BootstrapScene;

        private static string SettingsPath => NestSceneTestKit.SettingsPath;
    }
}
