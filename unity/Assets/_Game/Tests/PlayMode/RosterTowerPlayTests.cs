#if UNITY_EDITOR
using System.Collections;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The kingdoms' own towers at work on a bare road (rosters, 12-09): the Ember Guard's bite burns,
    /// the Flare Stinger's flare bursts on a flyer, the Magma Major leaves a burning pool, the Nail
    /// Lancer's nail goes through a line, and two Bivouacs side by side bite faster. Real prefabs, real
    /// enemies; waits are on the game clock.
    /// </summary>
    public class RosterTowerPlayTests
    {
        private const string Prefabs = "Assets/_Game/Features/Towers/Prefabs/";
        private const string Data = "Assets/_Game/Features/Towers/Data/";

        private readonly BetaEnemiesTestKit _kit = new BetaEnemiesTestKit();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return _kit.SetUp("RosterTowerPlayTests", 1f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return _kit.TearDown();
        }

        [UnityTest]
        public IEnumerator EmberGuard_EveryBiteSetsABurn_ThatGoesOnAfterTheBite()
        {
            BasicEnemy bug = Held("Enemy_Basic", 5f, 1000);
            Tower guard = Build("EmberGuard", new Vector2(5f, 1f));

            yield return BetaEnemiesTestKit.WaitUntil(() => bug.CurrentHealth < bug.MaxHealth, 3f);
            Assert.That(bug.CurrentHealth, Is.LessThan(bug.MaxHealth), "The Ember Guard never bit.");
            Assert.That(Overlay(bug, "Burn"), Is.True, "A bitten bug shows flames.");

            // The tower goes; the burn it set keeps ticking.
            Object.Destroy(guard.gameObject);
            yield return null;
            double afterBite = bug.CurrentHealth;
            yield return BetaEnemiesTestKit.WaitSeconds(1.3f);
            Assert.That(bug.CurrentHealth, Is.LessThan(afterBite), "The burn did no damage after the bite.");
        }

        [UnityTest]
        public IEnumerator EmberGuard_BitesOnlyWhatIsInFrontOfIt()
        {
            // Two bugs on opposite sides of the tower: the bite is a 70 degree cone at the target.
            BasicEnemy target = Held("Enemy_Basic", 6f, 1000);
            BasicEnemy behind = Held("Enemy_Basic", 4f, 1000);
            Build("EmberGuard", new Vector2(5f, 0f));

            yield return BetaEnemiesTestKit.WaitUntil(() => target.CurrentHealth < target.MaxHealth, 3f);
            Assert.That(target.CurrentHealth, Is.LessThan(target.MaxHealth));
            Assert.That(behind.CurrentHealth, Is.EqualTo(behind.MaxHealth), "The bug behind the tower was bitten too.");
        }

        [UnityTest]
        public IEnumerator FlareStinger_BurstsOnAFlyer_AndCatchesWhatIsNearIt()
        {
            // First along the road is the target; a second wasp and a ground bug are within the burst.
            BasicEnemy target = Held("Enemy_Wasp", 6f, 1000);
            BasicEnemy wasp = Held("Enemy_Wasp", 5.6f, 1000);
            BasicEnemy ground = Held("Enemy_Basic", 5.7f, 1000);
            BasicEnemy far = Held("Enemy_Basic", 4f, 1000);
            Assert.That(((IFlyingEnemy)target).IsFlying, Is.True);
            Build("FlareStinger", new Vector2(5.5f, 1.5f));

            yield return BetaEnemiesTestKit.WaitUntil(() => target.CurrentHealth < target.MaxHealth, 4f);
            yield return null;
            Assert.That(target.MaxHealth - target.CurrentHealth, Is.EqualTo(9.0).Within(4.0), "The flyer took the flare (a burn tick may have landed too).");
            Assert.That(wasp.CurrentHealth, Is.LessThan(wasp.MaxHealth), "The burst missed the second flyer.");
            Assert.That(ground.CurrentHealth, Is.LessThan(ground.MaxHealth), "The burst missed the ground bug beside it.");
            Assert.That(wasp.MaxHealth - wasp.CurrentHealth, Is.LessThan(target.MaxHealth - target.CurrentHealth + 0.01), "The burst is a share of the hit.");
            Assert.That(far.CurrentHealth, Is.EqualTo(far.MaxHealth), "A bug outside the burst was hit.");
            Assert.That(Overlay(target, "Burn"), Is.True, "The flare sets a burn.");
            Assert.That(Overlay(wasp, "Burn"), Is.True, "The burst sets a burn too.");
        }

        [UnityTest]
        public IEnumerator FlareStinger_DazzlesWhatItHits()
        {
            BasicEnemy walker = _kit.Spawn<BasicEnemy>("Enemy_Basic", 5f);
            walker.SetMaxHealth(1000);
            Build("FlareStinger", new Vector2(6f, 1.5f));

            bool stopped = false;
            yield return BetaEnemiesTestKit.WaitUntil(() =>
            {
                stopped |= walker.CurrentHealth < walker.MaxHealth && walker.SpeedMultiplier <= 0.001f;
                return stopped;
            }, 4f);
            Assert.That(stopped, Is.True, "The bug never stood still after the flare.");
            yield return BetaEnemiesTestKit.WaitSeconds(0.6f);
            Assert.That(walker.SpeedMultiplier, Is.GreaterThan(0.5f), "The dazzle wears off in a moment.");
        }

        [UnityTest]
        public IEnumerator MagmaMajor_LeavesAPool_ThatBurnsGroundBugs_NotFlyers()
        {
            BasicEnemy bug = Held("Enemy_Basic", 5f, 2000);
            BasicEnemy wasp = Held("Enemy_Wasp", 5.2f, 2000);
            Tower major = Build("MagmaMajor", new Vector2(5f, 2f));

            yield return BetaEnemiesTestKit.WaitUntil(() => Object.FindAnyObjectByType<FirePool>() != null, 6f);
            FirePool pool = Object.FindAnyObjectByType<FirePool>();
            Assert.That(pool, Is.Not.Null, "No pool was left where the shot landed.");
            Assert.That(bug.MaxHealth - bug.CurrentHealth, Is.GreaterThanOrEqualTo(34.0), "The big hit.");

            // The tower goes; the pool keeps burning what stands in it.
            Object.Destroy(major.gameObject);
            yield return null;
            double afterHit = bug.CurrentHealth;
            yield return BetaEnemiesTestKit.WaitSeconds(1.5f);
            Assert.That(bug.CurrentHealth, Is.LessThan(afterHit), "The pool did not burn the bug standing in it.");
            Assert.That(Overlay(bug, "Burn"), Is.True);
            Assert.That(wasp.CurrentHealth, Is.EqualTo(wasp.MaxHealth), "A flyer over the pool was hit: the lob and the pool are for the ground.");

            // And it goes out on its own.
            yield return BetaEnemiesTestKit.WaitUntil(() => pool == null, 6f);
            Assert.That(pool == null, Is.True, "The pool never went out.");
        }

        [UnityTest]
        public IEnumerator NailLancer_TheNailFliesOnThroughTheLine_FlyersToo()
        {
            BasicEnemy first = Held("Enemy_Basic", 5f, 1000);
            BasicEnemy second = Held("Enemy_Wasp", 4f, 1000);
            BasicEnemy third = Held("Enemy_Basic", 3.2f, 1000);
            BasicEnemy beside = Held("Enemy_Basic", 4f, 1000);
            beside.transform.position += new Vector3(0f, 1.2f, 0f);
            Build("NailLancer", new Vector2(2.2f, 0f));

            yield return BetaEnemiesTestKit.WaitUntil(() => first.CurrentHealth < first.MaxHealth, 4f);
            Assert.That(first.MaxHealth - first.CurrentHealth, Is.EqualTo(13.0).Within(0.01), "The target, at the far end of the line.");
            Assert.That(third.MaxHealth - third.CurrentHealth, Is.EqualTo(13.0).Within(0.01), "The nail went through the first bug in its way.");
            Assert.That(second.MaxHealth - second.CurrentHealth, Is.EqualTo(13.0).Within(0.01), "And through the flyer.");
            Assert.That(beside.CurrentHealth, Is.EqualTo(beside.MaxHealth), "A bug off the line was hit.");
        }

        [UnityTest]
        public IEnumerator TwoBivouacs_SideBySide_BiteFaster_AndAloneAgainTheyDoNot()
        {
            Tower left = Build("Ant", new Vector2(5.5f, 1.5f));
            Tower right = Build("Ant", new Vector2(6.5f, 1.5f));
            Tower apart = Build("Ant", new Vector2(12.5f, 1.5f));
            float plain = apart.FireRateFactor;

            yield return BetaEnemiesTestKit.WaitSeconds(0.6f);
            Assert.That(left.GetComponent<PackTempo>().Neighbours, Is.EqualTo(1));
            Assert.That(left.FireRateFactor, Is.EqualTo(plain * 1.12f).Within(1e-4f));
            Assert.That(right.FireRateFactor, Is.EqualTo(plain * 1.12f).Within(1e-4f));
            Assert.That(apart.FireRateFactor, Is.EqualTo(plain).Within(1e-4f), "A Bivouac on its own has no pack.");
            Assert.That(Pips(left), Is.EqualTo(1), "One pip over the tower for its one neighbour.");

            Object.Destroy(right.gameObject);
            yield return BetaEnemiesTestKit.WaitSeconds(0.6f);
            Assert.That(left.FireRateFactor, Is.EqualTo(plain).Within(1e-4f), "The neighbour is gone.");
            Assert.That(Pips(left), Is.EqualTo(0));
        }

        // ---- Helpers --------------------------------------------------------------------------

        // An enemy standing still on the road at x, with health to spare.
        private BasicEnemy Held(string prefab, float x, double health)
        {
            BasicEnemy enemy = _kit.Spawn<BasicEnemy>(prefab, x);
            enemy.SetMaxHealth(health);
            enemy.ApplyStatusEffect(SnapKnockback.StunEffect(120f));
            return enemy;
        }

        private static Tower Build(string id, Vector2 at)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<Tower>(Prefabs + "Tower_" + id + ".prefab");
            var data = AssetDatabase.LoadAssetAtPath<TowerData>(Data + id + ".asset");
            Assert.That(prefab, Is.Not.Null, $"Tower_{id}.prefab is missing.");
            Assert.That(data, Is.Not.Null, $"{id}.asset is missing.");
            Tower tower = Object.Instantiate(prefab, at, Quaternion.identity);
            tower.ShopData = data;
            return tower;
        }

        private static bool Overlay(BasicEnemy enemy, string kind)
        {
            Transform holder = enemy.transform.Find("Overlay " + kind);
            return holder != null && holder.gameObject.activeSelf;
        }

        private static int Pips(Tower tower)
        {
            int shown = 0;
            foreach (SpriteRenderer renderer in tower.GetComponentsInChildren<SpriteRenderer>())
            {
                if (renderer.name == "Pack Pip" && renderer.enabled)
                {
                    shown++;
                }
            }

            return shown;
        }
    }
}
#endif
