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

        // Settings go back after the scenes are gone (Bootstrap saves a changed model as it unloads).
        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("SettingsBootTests_Clean");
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

        // The volumes live in the AudioManager's PlayerPrefs (the team's mixer work). The kit's settings file
        // has its own copy; at boot the PlayerPrefs values win and the kit's model is set from them.
        [UnityTest]
        public IEnumerator SavedVolume_ComesFromAudioManagerPrefs_InLevelStartedDirectly()
        {
            bool hadMaster = PlayerPrefs.HasKey(AudioManager.MasterVolumePrefKey);
            bool hadMusic = PlayerPrefs.HasKey(AudioManager.MusicVolumePrefKey);
            bool hadSfx = PlayerPrefs.HasKey(AudioManager.SfxVolumePrefKey);
            float oldSfx = PlayerPrefs.GetFloat(AudioManager.SfxVolumePrefKey, 1f);
            float oldMaster = PlayerPrefs.GetFloat(AudioManager.MasterVolumePrefKey, 1f);
            float oldMusic = PlayerPrefs.GetFloat(AudioManager.MusicVolumePrefKey, 1f);
            try
            {
                PlayerPrefs.SetFloat(AudioManager.MasterVolumePrefKey, 0.3f);
                PlayerPrefs.SetFloat(AudioManager.MusicVolumePrefKey, 0.4f);
                new SettingsFile(SettingsPath).Save(new SettingsData { masterVolume = 0.9f, musicVolume = 0.9f });

                yield return SceneManager.LoadSceneAsync("L01_Meadow_Gameplay", LoadSceneMode.Single);
                // A level opened first: SceneLoader adds Bootstrap after the first scene loads. This loads Bootstrap
                // by hand rather than via EnsureBootstrapLoaded, which only runs at player start.
                yield return SceneManager.LoadSceneAsync(BootstrapScene, LoadSceneMode.Additive);
                yield return null;
                yield return null;

                Assert.IsNotNull(GameSettingsBridge.Current, "Bootstrap has no GameSettingsBridge.");
                Assert.IsNotNull(AudioManager.Current, "No AudioManager after loading a level directly.");
                Assert.AreEqual(0.3f, AudioManager.Current.GetMasterVolume(), 0.0001f);
                Assert.AreEqual(0.4f, AudioManager.Current.GetMusicVolume(), 0.0001f);
                Assert.AreEqual(0.3f, GameSettingsBridge.Current.Host.Model.MasterVolume, 0.0001f);
                Assert.AreEqual(0.4f, GameSettingsBridge.Current.Host.Model.MusicVolume, 0.0001f);

                if (AudioManager.Current.Mixer != null)
                {
                    Assert.IsTrue(AudioManager.Current.Mixer.GetFloat(AudioManager.MasterVolumeParam, out float db));
                    Assert.AreEqual(Mathf.Log10(0.3f) * 20f, db, 0.05f);
                }

                // A change in the kit's Settings reaches the AudioManager, which saves it.
                GameSettingsBridge.Current.Host.Model.MasterVolume = 0.6f;
                Assert.AreEqual(0.6f, AudioManager.Current.GetMasterVolume(), 0.0001f);
                // A change from the pause menu's sliders reaches the kit's settings.
                AudioManager.Current.SetSfxVolume(0.25f);
                Assert.AreEqual(0.25f, GameSettingsBridge.Current.Host.Model.SfxVolume, 0.0001f);
            }
            finally
            {
                Restore(AudioManager.MasterVolumePrefKey, hadMaster, oldMaster);
                Restore(AudioManager.MusicVolumePrefKey, hadMusic, oldMusic);
                Restore(AudioManager.SfxVolumePrefKey, hadSfx, oldSfx);
            }
        }

        private static void Restore(string key, bool had, float value)
        {
            if (had)
            {
                PlayerPrefs.SetFloat(key, value);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        private const string BootstrapScene = NestSceneTestKit.BootstrapScene;

        private static string SettingsPath => NestSceneTestKit.SettingsPath;
    }
}
