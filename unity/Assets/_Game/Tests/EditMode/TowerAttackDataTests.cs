using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Checks the tower prefabs, not code: each one carries the plain brown set's attack row for its
    /// art class (Build Tower Art sets this; the old tower sheets were retired 12-06), wired to its own
    /// renderer and idle loop, with the blow on the row's shortest frame.
    /// </summary>
    public class TowerAttackDataTests
    {
        [TestCase("Ant", "plain_tank")]
        [TestCase("BulletAnt", "plain_sniper")]
        [TestCase("CrazyAnt", "plain_assassin")]
        [TestCase("FireAnt", "plain_alchemist")]
        [TestCase("SapAnt", "plain_artificer")]
        [TestCase("CarpenterAnt", "plain_knight")]
        [TestCase("TrapJawAnt", "plain_monk")]
        [TestCase("MatabeleAnt", "plain_cleric")]
        public void EachTower_PlaysItsOwnAttackRow(string tower, string sheet)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Game/Features/Towers/Prefabs/Tower_{tower}.prefab");
            Assert.That(prefab, Is.Not.Null);

            var attack = prefab.GetComponent<TowerAttackAnimation>();
            Assert.That(attack, Is.Not.Null, $"Tower_{tower} has no attack animation.");

            var so = new SerializedObject(attack);
            Assert.That(so.FindProperty("_renderer").objectReferenceValue, Is.SameAs(prefab.GetComponent<SpriteRenderer>()));
            Assert.That(so.FindProperty("_idle").objectReferenceValue, Is.SameAs(prefab.GetComponent<SpriteFlipbook>()));
            Assert.That(so.FindProperty("_hitFrame").intValue, Is.InRange(0, 5));

            SerializedProperty frames = so.FindProperty("_frames");
            Assert.That(frames.arraySize, Is.EqualTo(6));
            for (int i = 0; i < frames.arraySize; i++)
            {
                Object frame = frames.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(frame, Is.Not.Null);
                // The sheet's attack tag is frames 4-9, after the four idle frames.
                Assert.That(frame.name, Does.StartWith($"{sheet} {i + 4}"));
            }
        }
    }
}
