using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The Sap Ant's slow lives on the puddle its glob leaves (Fx_SapPuddle), so the slow strength and
    /// slow duration nodes must scale the puddle's slow, and leave it exactly as authored without them.
    /// </summary>
    public class SapPuddleStatTests
    {
        private const string PuddlePrefabPath = "Assets/_Game/Features/Towers/Prefabs/Fx_SapPuddle.prefab";

        private GameObject _made;

        [TearDown]
        public void Clean()
        {
            Stats.Remove(Stats.SourceTree);
            if (_made != null)
            {
                Object.DestroyImmediate(_made);
                _made = null;
            }
        }

        private SapPuddle MakePuddle()
        {
            _made = new GameObject("Sap Puddle");
            return _made.AddComponent<SapPuddle>();
        }

        private static SapPuddle LoadShippedPuddle()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PuddlePrefabPath);
            Assert.That(prefab, Is.Not.Null, PuddlePrefabPath);
            var puddle = prefab.GetComponent<SapPuddle>();
            Assert.That(puddle, Is.Not.Null);
            return puddle;
        }

        [Test]
        public void ShippedPuddle_NoModifiers_AppliesTheAuthoredSlowExactly()
        {
            SapPuddle puddle = LoadShippedPuddle();
            var so = new SerializedObject(puddle);
            float authoredSlow = so.FindProperty("_slowMultiplier").floatValue;
            float tick = so.FindProperty("_tickInterval").floatValue;

            StatusEffectData effect = puddle.SlowEffect();
            Assert.AreEqual(authoredSlow, effect.SlowMultiplier, 0f);
            Assert.AreEqual(tick * 2f, effect.Duration, 0f);
            Assert.AreEqual(authoredSlow, puddle.SlowMultiplier, 0f);
        }

        [Test]
        public void SlowStrength_TenPercent_MakesThePuddleSlowHarder()
        {
            SapPuddle puddle = MakePuddle(); // defaults: half speed, 0.2 s tick
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.SlowStrength, ModOp.Percent, 10f) });

            StatusEffectData effect = puddle.SlowEffect();
            Assert.AreEqual(0.45f, effect.SlowMultiplier, 1e-5f);
            Assert.AreEqual(0.4f, effect.Duration, 0f, "strength leaves the duration alone");
        }

        [Test]
        public void SlowDuration_TwentyPercent_MakesThePuddleSlowLast()
        {
            SapPuddle puddle = MakePuddle();
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.SlowDuration, ModOp.Percent, 20f) });

            StatusEffectData effect = puddle.SlowEffect();
            Assert.AreEqual(0.48f, effect.Duration, 1e-5f);
            Assert.AreEqual(0.5f, effect.SlowMultiplier, 0f, "duration leaves the strength alone");
        }

        [Test]
        public void TowerScopedSlowModifier_DoesNotReachThePuddle()
        {
            // The puddle reads with no tower id; tree slow nodes are global, so a scoped one is ignored.
            SapPuddle puddle = MakePuddle();
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.SlowStrength, ModOp.Percent, 50f, "SapAnt") });

            Assert.AreEqual(0.5f, puddle.SlowEffect().SlowMultiplier, 0f);
        }
    }
}
