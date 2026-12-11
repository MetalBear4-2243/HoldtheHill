using System;
using System.Collections;
using System.IO;
using HoldTheHill.Core;
using Nilly.GameUiKit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// What the PlayMode tests that load the game's scenes share: setting the player's real settings file aside
    /// and putting it back, sweeping every game scene away afterwards, and waits with a frame cap.
    /// </summary>
    internal static class NestSceneTestKit
    {
        public const string BootstrapScene = "Bootstrap";
        public const string HomeScene = "Home";

        private const string BackupSuffix = ".nest-test-backup";

        // The loader falls back to .bak, so every sibling file is set aside, not just the main one.
        private static readonly string[] Suffixes = { "", ".bak", ".corrupt", ".tmp" };

        /// <summary>The player's settings file, where Bootstrap loads and saves.</summary>
        public static string SettingsPath => SettingsFile.DefaultPath;   // the run's temp folder (PlayModeSaveFolder)

        /// <summary>Moves the player's settings files aside (SetUp), so the test starts from none.</summary>
        public static void BackUpSettings() => BackUpSettings(SettingsPath);

        /// <summary>The same for any settings path (the kit's own test points it at a temp folder).</summary>
        public static void BackUpSettings(string path)
        {
            // A Unity that died between SetUp and [UnityTearDown] leaves the real file in a backup and a test's file
            // live. Put the real one back first, or the Move below throws and the real file is never restored.
            if (HasStaleBackup(path))
            {
                Debug.LogWarning("NestSceneTestKit: found a stale settings backup from an earlier run; restoring it first.");
                RestoreSettings(path);
            }

            foreach (string suffix in Suffixes)
            {
                string file = path + suffix;
                if (File.Exists(file))
                {
                    File.Move(file, file + BackupSuffix);
                }
            }
        }

        private static bool HasStaleBackup(string path)
        {
            foreach (string suffix in Suffixes)
            {
                if (File.Exists(path + suffix + BackupSuffix))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Deletes what the test wrote and puts the player's files back. Call it only once the game scenes are gone
        /// (use <see cref="UnloadGameScenesAndRestore"/> from [UnityTearDown]): Bootstrap's SettingsHost saves a
        /// changed model when it unloads, and [TearDown] runs before [UnityTearDown], so a restore from [TearDown]
        /// lets that save overwrite the player's real file.
        /// </summary>
        public static void RestoreSettings() => RestoreSettings(SettingsPath);

        /// <summary>The same for any settings path.</summary>
        public static void RestoreSettings(string path)
        {
            foreach (string suffix in Suffixes)
            {
                string file = path + suffix;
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

        /// <summary>
        /// Leaves one empty scene behind (UnityTearDown): Bootstrap and Home bring a camera, an AudioListener and
        /// a canvas, and later tests (the kit's) must not find them. Unloading Bootstrap stops its loader, but
        /// scene loads it already started still finish, so this sweeps until a pass finds nothing new (10 at most).
        /// </summary>
        public static IEnumerator UnloadGameScenes(string cleanSceneName)
        {
            Scene clean = SceneManager.CreateScene(cleanSceneName);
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

        /// <summary>
        /// The [UnityTearDown] of every test that sets the settings aside: unloads and sweeps the game scenes, then puts
        /// the player's settings back, even if the sweep fails.
        /// </summary>
        public static IEnumerator UnloadGameScenesAndRestore(string cleanSceneName)
        {
            try
            {
                yield return UnloadGameScenes(cleanSceneName);
            }
            finally
            {
                RestoreSettings();
            }
        }

        /// <summary>Waits until <paramref name="done"/> is true, failing with <paramref name="what"/> after <paramref name="frameCap"/> frames.</summary>
        public static IEnumerator WaitFor(Func<bool> done, int frameCap, string what)
        {
            int frames = 0;
            while (!done() && frames++ < frameCap)
            {
                yield return null;
            }
            Assert.IsTrue(done(), $"{what} (waited {frameCap} frames).");
        }

        /// <summary>Waits until a scene is loaded.</summary>
        public static IEnumerator WaitForScene(string sceneName, int frameCap)
        {
            return WaitFor(() => SceneManager.GetSceneByName(sceneName).isLoaded, frameCap, sceneName + " never loaded");
        }

        /// <summary>Waits until the SceneLoader is idle. Two frames first, so a switch that was just requested has set Busy.</summary>
        public static IEnumerator WaitForIdle(int frameCap)
        {
            yield return null;
            yield return null;
            yield return WaitFor(() => SceneLoader.Current == null || !SceneLoader.Current.Busy, frameCap, "SceneLoader stayed busy");
        }
    }
}
