using System.Collections;
using System.Reflection;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// A tower burrowed while its mound goes up (RV M2): when the build ends under the closed cap the ant
    /// must stay hidden, and the unburrow must show it again. A bare tower with an ant renderer and a
    /// mound child; the test plays KingdomTowerMound's part (ant off while building, on when built).
    /// Batch-mode frames are tiny, so every wait is on the clock.
    /// </summary>
    public class TowerBurrowCapsPlayTests
    {
        private Scene _scene;
        private Texture2D _texture;
        private Sprite _sprite;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _scene = SceneManager.CreateScene("TowerBurrowCapsPlayTests");
            SceneManager.SetActiveScene(_scene);
            _texture = new Texture2D(1, 1);
            _sprite = Sprite.Create(_texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.UnloadSceneAsync(_scene);
            Object.Destroy(_sprite);
            Object.Destroy(_texture);
        }

        [UnityTest]
        public IEnumerator ABuildThatEndsUnderTheCap_KeepsTheAntHidden_UntilTheUnburrow()
        {
            var capsObject = new GameObject("Burrow Caps");
            capsObject.SetActive(false);
            var caps = capsObject.AddComponent<TowerBurrowCaps>();
            Set(caps, "_in", new[] { _sprite });
            Set(caps, "_idle", new[] { _sprite });
            Set(caps, "_out", new[] { _sprite });
            Set(caps, "_inOutFrameSeconds", 0.01f);
            capsObject.SetActive(true);

            var towerObject = new GameObject("Tower");
            var ant = towerObject.AddComponent<SpriteRenderer>();
            ant.sprite = _sprite;
            var mound = new GameObject("Mound").AddComponent<SpriteRenderer>();
            mound.sprite = _sprite;
            mound.transform.SetParent(towerObject.transform, false);
            var tower = towerObject.AddComponent<Tower>();

            // KingdomTowerMound's part: the ant is off while the mound goes up and on once it is built.
            tower.BuildStarted += _ => ant.enabled = false;
            tower.BuildFinished += () => ant.enabled = true;
            tower.BeginBuild(0.5f);
            tower.Burrowed = true;

            // The cap closes (and hides the mound) well before the build ends.
            float until = Time.time + 3f;
            while (mound.enabled && Time.time < until)
            {
                yield return null;
            }

            Assert.IsFalse(mound.enabled, "The closed cap should hide the tower's mound.");
            Assert.IsTrue(tower.IsBuilding, "The cap should close before the build ends.");

            until = Time.time + 3f;
            while (tower.IsBuilding && Time.time < until)
            {
                yield return null;
            }

            Assert.IsFalse(tower.IsBuilding, "The build should end while the tower is burrowed.");

            // The frame the build ended has had its LateUpdate once this frame starts.
            yield return null;
            Assert.IsFalse(ant.enabled, "The ant came back on over the closed cap when the build ended.");
            Assert.AreEqual(1, caps.Showing);

            tower.Burrowed = false;
            yield return null;
            Assert.IsTrue(ant.enabled, "The unburrow should show the ant again.");
            Assert.IsTrue(mound.enabled, "The unburrow should show the mound again.");
        }

        private static void Set(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(info, Is.Not.Null, $"{target.GetType().Name} has no field {field}.");
            info.SetValue(target, value);
        }
    }
}
