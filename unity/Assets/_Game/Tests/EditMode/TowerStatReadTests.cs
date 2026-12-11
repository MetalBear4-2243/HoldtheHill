using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>Towers read their numbers through the stat book; Swarm Frenzy is one source in it.</summary>
    public class TowerStatReadTests
    {
        [TearDown]
        public void ClearSources()
        {
            Stats.Remove(Stats.SourceFrenzy);
            Stats.Remove(Stats.SourceTree);
        }

        [Test]
        public void TowerTempo_FrenzySetThenReset_LeavesTreeFireRate()
        {
            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.TowerFireRate, ModOp.Percent, 10f) });

            TowerTempo.FireRateFactor = 2f;
            Assert.AreEqual(2.2f, TowerTempo.FireRateFactor, 1e-4f);

            TowerTempo.FireRateFactor = 1f;
            Assert.AreEqual(1.1f, TowerTempo.FireRateFactor, 1e-4f);
        }

        [Test]
        public void TowerTempo_SetBelowOne_ClampsToOne()
        {
            TowerTempo.FireRateFactor = 0.5f;
            Assert.AreEqual(1f, TowerTempo.FireRateFactor);
        }

        [Test]
        public void RangeFor_TowerScopedRange_MatchesThePlacedTower()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Features/Towers/Prefabs/Tower_FireAnt.prefab")
                .GetComponent<Tower>();
            var data = AssetDatabase.LoadAssetAtPath<TowerData>("Assets/_Game/Features/Towers/Data/FireAnt.asset");
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(data);
            float unmodified = prefab.Range;
            Assert.AreEqual(unmodified, prefab.RangeFor(data.name), 0f, "no modifier: the preview is the prefab's range");

            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.TowerRange, ModOp.Percent, 20f, data.name) });
            Tower placed = Object.Instantiate(prefab);
            try
            {
                placed.ShopData = data;
                Assert.AreEqual(placed.Range, prefab.RangeFor(data.name), 0f);
                Assert.Greater(prefab.RangeFor(data.name), unmodified);
                Assert.AreEqual(unmodified, prefab.Range, 0f, "the prefab alone has no tower id");
            }
            finally
            {
                Object.DestroyImmediate(placed.gameObject);
            }
        }

        [Test]
        public void TowerTempo_NoModifiers_IsOne()
        {
            Assert.AreEqual(1f, TowerTempo.FireRateFactor);
        }
    }
}
