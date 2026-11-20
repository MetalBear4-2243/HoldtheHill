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
        private static readonly string[] Suffixes = { "", ".bak", ".corrupt", ".tmp" };

        private string _path;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Application.persistentDataPath, SettingsFile.FileName);
            // The loader falls back to .bak, so every sibling file is set aside, not just the main one.
            foreach (string suffix in Suffixes)
            {
                string file = _path + suffix;
                if (File.Exists(file))
                {
                    File.Move(file, file + BackupSuffix);
                }
            }
        }

        // Leaves one empty scene behind: Bootstrap and Home bring a camera, an AudioListener and a
        // canvas, and tests that run after this one (the kit's) must not find them.
        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            Scene clean = SceneManager.CreateScene("SettingsBootTests_Clean");
            SceneManager.SetActiveScene(clean);

            // Unloading Bootstrap stops its loader, but scene loads it already started still finish and
            // would land after this loop, so keep sweeping until a pass finds nothing new.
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
        public IEnumerator CorruptSettingsFile_StartsWithDefaults()
        {
            File.WriteAllText(_path, "{not json");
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
            new SettingsFile(_path).Save(new SettingsData { masterVolume = 0.3f, musicVolume = 0.3f });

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

        private const string BootstrapScene = "Bootstrap";
        private const string BackupSuffix = ".nest-test-backup";
    }
}
