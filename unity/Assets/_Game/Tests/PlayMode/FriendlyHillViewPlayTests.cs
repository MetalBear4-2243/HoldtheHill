using System.Collections;
using System.Reflection;
using HoldTheHill.Features.GameFeel;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The hill's fall when the Queen is lost (RV M1): the lost run stops time at once, so the fall must
    /// play on the real clock and end on the ruin; with Reduce Motion the ruin shows at once. A bare hill
    /// and Queen in a scene of their own, with drawn-in-code frames.
    /// </summary>
    public class FriendlyHillViewPlayTests
    {
        private Scene _scene;
        private Texture2D _texture;
        private Sprite _idle;
        private Sprite _ruined;
        private Sprite[] _fallen;
        private HillArt _art;
        private float _timeScale;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _timeScale = Time.timeScale;
            _scene = SceneManager.CreateScene("FriendlyHillViewPlayTests");
            SceneManager.SetActiveScene(_scene);
            _texture = new Texture2D(5, 1);
            _idle = Frame(0);
            _ruined = Frame(1);
            _fallen = new[] { Frame(2), Frame(3), Frame(4) };
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = _timeScale;
            MotionSetting.Forced = null;
            yield return SceneManager.UnloadSceneAsync(_scene);
            Object.Destroy(_art);
            Object.Destroy(_idle);
            Object.Destroy(_ruined);
            for (int i = 0; i < _fallen.Length; i++)
            {
                Object.Destroy(_fallen[i]);
            }
            Object.Destroy(_texture);
        }

        [UnityTest]
        public IEnumerator TheFall_EndsOnTheRuin_WhileTimeIsStopped()
        {
            MotionSetting.Forced = false;
            (FriendlyHillView view, SpriteRenderer renderer, Queen queen) = MakeHill();
            yield return null;
            Assert.AreSame(_idle, renderer.sprite, "The hill should start on its idle loop.");

            queen.TakeDamage(queen.MaxHealth);
            Assert.AreSame(_fallen[0], renderer.sprite, "The fall should start when the Queen is lost.");

            // What LevelRun does when the run is lost.
            Time.timeScale = 0f;
            float until = Time.realtimeSinceStartup + 2f;
            while (renderer.sprite != _ruined && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.AreSame(_ruined, renderer.sprite, "With time stopped the fall froze instead of ending on the ruin.");
            Assert.IsFalse(view.PlayingOneShot);
            Assert.AreEqual(FriendlyHillView.HillState.Ruined, view.State);
        }

        [UnityTest]
        public IEnumerator ReduceMotion_ShowsTheRuinAtOnce()
        {
            MotionSetting.Forced = true;
            (FriendlyHillView view, SpriteRenderer renderer, Queen queen) = MakeHill();
            yield return null;

            queen.TakeDamage(queen.MaxHealth);
            Assert.AreSame(_ruined, renderer.sprite, "Reduce Motion should skip the fall and show the ruin at once.");
            Assert.IsFalse(view.PlayingOneShot);

            yield return null;
            Assert.AreSame(_ruined, renderer.sprite);
        }

        private (FriendlyHillView, SpriteRenderer, Queen) MakeHill()
        {
            Queen queen = new GameObject("Queen").AddComponent<Queen>();

            var art = _art = ScriptableObject.CreateInstance<HillArt>();
            art.Plain = new HillArt.Hill
            {
                Idle = new[] { _idle },
                Ruined = _ruined,
                Fallen = _fallen,
                FallenFrameSeconds = 0.05f,
            };

            // Wired while inactive, so OnEnable finds the Queen to listen to.
            var go = new GameObject("Friendly Hill");
            go.SetActive(false);
            var renderer = go.AddComponent<SpriteRenderer>();
            var view = go.AddComponent<FriendlyHillView>();
            Set(view, "_queen", queen);
            Set(view, "_renderer", renderer);
            Set(view, "_art", art);
            Set(view, "_playBuild", false);
            go.SetActive(true);

            // The plain hill, kept whatever kingdom the save holds.
            view.ShowFixed(string.Empty);
            return (view, renderer, queen);
        }

        private Sprite Frame(int x)
        {
            return Sprite.Create(_texture, new Rect(x, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }

        private static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(info, Is.Not.Null, $"{target.GetType().Name} has no field {field}.");
            info.SetValue(target, value);
        }
    }
}
