using System.Collections;
using HoldTheHill.Core.Settings;
using HoldTheHill.Features.Home;
using Nilly.GameUiKit;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Life in the nest: the ants walk while the game is paused (unscaled time), Reduced motion stills every ant,
    /// lantern and breath, and the ants keep to their tunnels. Boots the game from Bootstrap, as the player does,
    /// with the player's settings file set aside (the Reduced motion toggle is saved into the test's file only).
    /// </summary>
    public class NestAmbienceTests
    {
        private const int FrameCap = 600;

        // How far an ant's feet may stray from its tunnel path, in nest pixels.
        private const float PathTolerance = 2f;

        private NestAmbience _ambience;
        private float _timeScale;

        [SetUp]
        public void SetUp()
        {
            NestSceneTestKit.BackUpSettings();
            _timeScale = Time.timeScale;
        }

        // Settings go back after the scenes are gone (Bootstrap saves a changed model as it unloads).
        [UnityTearDown]
        public IEnumerator UnloadGameScenes()
        {
            Time.timeScale = _timeScale;
            yield return NestSceneTestKit.UnloadGameScenesAndRestore("NestAmbienceTests_Clean");
        }

        [UnityTest]
        public IEnumerator Ants_MoveWhileTimeScaleZero()
        {
            yield return BootToHome();
            Vector3[] before = AntPositions();

            Time.timeScale = 0f;
            yield return WaitRealSeconds(1f);

            Vector3[] after = AntPositions();
            int moved = 0;
            for (int i = 0; i < before.Length; i++)
            {
                if (before[i] != after[i])
                {
                    moved++;
                }
            }
            Assert.Greater(moved, 0, "No ant moved in 1 s with Time.timeScale 0: the ants must walk on unscaled time.");
        }

        [UnityTest]
        public IEnumerator ReducedMotion_FreezesEverything()
        {
            yield return BootToHome();
            SettingsModel model = GameSettingsBridge.Current.Host.Model;

            model.ReducedMotion = true;
            yield return null;
            yield return null;
            Assert.IsTrue(_ambience.IsStill, "The nest did not notice Reduced motion.");

            Vector3[] positions = AntPositions();
            Sprite[] antFrames = AntSprites();
            Sprite[] flipFrames = FlipbookSprites();
            yield return WaitRealSeconds(1f);

            CollectionAssert.AreEqual(positions, AntPositions(), "An ant moved with Reduced motion on.");
            CollectionAssert.AreEqual(antFrames, AntSprites(), "An ant's frame changed with Reduced motion on.");
            CollectionAssert.AreEqual(flipFrames, FlipbookSprites(), "A lantern or the Queen changed frame with Reduced motion on.");

            // Turned off again, the nest lives on from where it stopped.
            model.ReducedMotion = false;
            yield return null;
            Assert.IsFalse(_ambience.IsStill, "The nest stayed still after Reduced motion was turned off.");
            yield return WaitRealSeconds(1f);
            CollectionAssert.AreNotEqual(positions, AntPositions(), "The ants did not walk on after Reduced motion was turned off.");
        }

        [UnityTest]
        public IEnumerator Ants_StayOnTunnels()
        {
            yield return BootToHome();

            float worst = 0f;
            int worstAnt = -1;
            float end = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < end)
            {
                for (int i = 0; i < _ambience.Ants; i++)
                {
                    float distance = _ambience.GetAnt(i).DistanceFromPath();
                    if (distance > worst)
                    {
                        worst = distance;
                        worstAnt = i;
                    }
                }
                yield return null;
            }
            Assert.LessOrEqual(worst, PathTolerance, $"Ant {worstAnt} strayed {worst:0.00} px from its tunnel path.");
        }

        private IEnumerator BootToHome()
        {
            yield return SceneManager.LoadSceneAsync(NestSceneTestKit.BootstrapScene, LoadSceneMode.Single);
            yield return NestSceneTestKit.WaitForScene(NestSceneTestKit.HomeScene, FrameCap);
            yield return NestSceneTestKit.WaitForIdle(FrameCap);

            _ambience = Object.FindAnyObjectByType<NestAmbience>();
            Assert.IsNotNull(_ambience, "Home has no NestAmbience: rerun Tools > Hold the Hill > Build Nest Home.");
            Assert.AreEqual(NestAmbience.AntCount, _ambience.Ants, "The nest should have 8 ants.");
            yield return NestSceneTestKit.WaitFor(() => _ambience.IsLinked, FrameCap, "The nest never linked to Bootstrap's settings");
            Assert.IsFalse(_ambience.IsStill, "Reduced motion is off by default.");
        }

        private static IEnumerator WaitRealSeconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        private Vector3[] AntPositions()
        {
            var positions = new Vector3[_ambience.Ants];
            for (int i = 0; i < positions.Length; i++)
            {
                positions[i] = _ambience.GetAnt(i).transform.position;
            }
            return positions;
        }

        private Sprite[] AntSprites()
        {
            var sprites = new Sprite[_ambience.Ants];
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i] = _ambience.GetAnt(i).CurrentSprite;
            }
            return sprites;
        }

        private Sprite[] FlipbookSprites()
        {
            var sprites = new Sprite[_ambience.Flipbooks];
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i] = _ambience.GetFlipbook(i).CurrentSprite;
            }
            return sprites;
        }
    }
}
