#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.SkillTree;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The skill tree in a running scene: tree modifiers reaching a tower, the on-hit plumbing, the
    /// freeze next to the Sap Ant's slow, the boss exemption and the mine chain. Batch-mode frames
    /// are tiny, so every wait is on the clock. Editor only: prefabs load through the AssetDatabase.
    /// </summary>
    public class SkillTreePlayModeTests
    {
        private const string Towers = "Assets/_Game/Features/Towers/Prefabs/";
        private const string Enemies = "Assets/_Game/Features/Enemies/Prefabs/";

        private Scene _scene;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _scene = SceneManager.CreateScene("SkillTreePlayModeTests");
            SceneManager.SetActiveScene(_scene);
            Stats.Remove(Stats.SourceTree);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Stats.Remove(Stats.SourceTree);
            yield return SceneManager.UnloadSceneAsync(_scene);
        }

        private static GameObject Prefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path + " is missing.");
            return prefab;
        }

        private static float SerializedFloat(string prefabPath, string field)
        {
            var tower = Prefab(prefabPath).GetComponent<Tower>();
            return new SerializedObject(tower).FindProperty(field).floatValue;
        }

        private static IEnumerator WaitSeconds(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until)
            {
                yield return null;
            }
        }

        [Test]
        public void EditorPlay_CatalogueIsLoadedBeforeAnyScene()
        {
            // No test scene holds a SkillTreeBootstrap: the editor-only BeforeSceneLoad hook set it, so
            // a level opened straight in the Editor gets its Queen health and starting honeydew bonuses.
            var asset = AssetDatabase.LoadAssetAtPath<SkillTreeCatalogue>(SkillTreeCatalogue.EditorAssetPath);
            Assert.IsNotNull(asset);
            Assert.AreSame(asset, SkillTreeCatalogue.Current);
        }

        [UnityTest]
        public IEnumerator SharpMandibles_RaisesDamageFivePercent()
        {
            float raw = SerializedFloat(Towers + "Tower_Ant.prefab", "_damage");
            Tower tower = Object.Instantiate(Prefab(Towers + "Tower_Ant.prefab")).GetComponent<Tower>();
            yield return null;
            Assert.AreEqual(raw, tower.Damage, 1e-4f);

            Stats.Set(Stats.SourceTree, new[] { new StatModifier(StatId.TowerDamage, ModOp.Percent, 5f) });

            Assert.AreEqual(raw * 1.05f, tower.Damage, 1e-3f);
        }

        [UnityTest]
        public IEnumerator EmptyTree_TowerNumbersEqualPrefab()
        {
            foreach (string name in new[] { "Tower_Ant", "Tower_FireAnt", "Tower_CarpenterAnt" })
            {
                string path = Towers + name + ".prefab";
                Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(path), Is.Not.Null, path + " is missing.");
                Tower tower = Object.Instantiate(Prefab(path)).GetComponent<Tower>();
                yield return null;

                Assert.AreEqual(SerializedFloat(path, "_damage"), tower.Damage, name);
                Assert.AreEqual(SerializedFloat(path, "_range"), tower.Range, name);
            }
        }

        [UnityTest]
        public IEnumerator Projectile_ReportsItsHitToTheTowerThatFiredIt()
        {
            // Far from the enemy, so the tower never shoots on its own.
            Tower tower = Object.Instantiate(Prefab(Towers + "Tower_Ant.prefab"), new Vector3(100f, 0f), Quaternion.identity).GetComponent<Tower>();
            BasicEnemy enemy = Object.Instantiate(Prefab(Enemies + "Enemy_Basic.prefab"), Vector3.zero, Quaternion.identity).GetComponent<BasicEnemy>();
            int hits = 0;
            BasicEnemy hit = null;
            tower.HitAny += e => { hits++; hit = e; };
            yield return null;

            Projectile shot = Object.Instantiate(Prefab(Towers + "Projectile_Bullet.prefab"), Vector3.zero, Quaternion.identity).GetComponent<Projectile>();
            shot.Launch(enemy, 1.0, tower);
            yield return WaitSeconds(0.5f);

            Assert.AreEqual(1, hits);
            Assert.AreSame(enemy, hit);
        }

        [UnityTest]
        public IEnumerator Projectile_OldLaunch_ReportsNothing()
        {
            // Far from the enemy, so the tower never shoots on its own.
            Tower tower = Object.Instantiate(Prefab(Towers + "Tower_Ant.prefab"), new Vector3(100f, 0f), Quaternion.identity).GetComponent<Tower>();
            BasicEnemy enemy = Object.Instantiate(Prefab(Enemies + "Enemy_Basic.prefab"), Vector3.zero, Quaternion.identity).GetComponent<BasicEnemy>();
            int hits = 0;
            tower.HitAny += e => hits++;
            yield return null;

            Projectile shot = Object.Instantiate(Prefab(Towers + "Projectile_Bullet.prefab"), Vector3.zero, Quaternion.identity).GetComponent<Projectile>();
            shot.Launch(enemy, 1.0);
            yield return WaitSeconds(0.5f);

            Assert.AreEqual(0, hits);
        }

        [UnityTest]
        public IEnumerator Freeze_EndsAndSpeedReturnsToTheAura()
        {
            BasicEnemy enemy = Object.Instantiate(Prefab(Enemies + "Enemy_Basic.prefab"), Vector3.zero, Quaternion.identity).GetComponent<BasicEnemy>();
            yield return null;

            // A Sap-style slow that outlives the freeze.
            enemy.ApplyStatusEffect(new StatusEffectData { EffectName = "Sap", Duration = 30f, SlowMultiplier = 0.5f });
            for (int i = 0; i < ChillStacks.MaxStacks; i++)
            {
                ChillStacks.AddStack(enemy);
            }

            Assert.AreEqual(0f, enemy.SpeedMultiplier, "Frozen.");

            yield return WaitSeconds(ChillStacks.FreezeSeconds + 0.4f);

            Assert.AreEqual(0.5f, enemy.SpeedMultiplier, 1e-5f, "Back to what the aura says.");
            Assert.AreEqual(0, enemy.GetComponent<ChillStacks>().Stacks);
        }

        [UnityTest]
        public IEnumerator Freeze_BossKeepsTheSlowButNeverFreezes()
        {
            BasicEnemy boss = Object.Instantiate(Prefab(Enemies + "Enemy_QueenMantis.prefab"), Vector3.zero, Quaternion.identity).GetComponent<BasicEnemy>();
            Assert.IsNotNull(boss.GetComponent<QueenMantisBoss>());
            yield return null;

            for (int i = 0; i < ChillStacks.MaxStacks + 2; i++)
            {
                ChillStacks.AddStack(boss);
            }

            ChillStacks chill = boss.GetComponent<ChillStacks>();
            Assert.IsFalse(chill.IsFrozen);
            Assert.AreEqual(ChillStacks.MaxStacks, chill.Stacks);
            Assert.AreEqual(ChillStacks.SlowFor(ChillStacks.MaxStacks), boss.SpeedMultiplier, 1e-5f);
        }

        [UnityTest]
        public IEnumerator Burn_DamagesOverTime()
        {
            BasicEnemy enemy = Object.Instantiate(Prefab(Enemies + "Enemy_Basic.prefab"), Vector3.zero, Quaternion.identity).GetComponent<BasicEnemy>();
            yield return null;
            double before = enemy.CurrentHealth;
            Assert.Greater(before, 10.0);

            BurnOnHit.Ignite(enemy);
            yield return WaitSeconds(1.2f);

            Assert.Less(enemy.CurrentHealth, before);
        }

        [UnityTest]
        public IEnumerator RunPerks_DeepFrost_HooksStandingTowersAndUnhooksOnDeactivate()
        {
            Tower tower = Object.Instantiate(Prefab(Towers + "Tower_Ant.prefab")).GetComponent<Tower>();
            BasicEnemy enemy = Object.Instantiate(Prefab(Enemies + "Enemy_Basic.prefab"), new Vector3(50f, 0f), Quaternion.identity).GetComponent<BasicEnemy>();
            RunPerks perks = new GameObject("Perks").AddComponent<RunPerks>();
            yield return null;

            try
            {
                perks.Activate(new[] { RunPerk.DeepFrost }, null, null);
                Assert.AreEqual(1, perks.HookedTowers);

                tower.RaiseHitAny(enemy);
                Assert.AreEqual(1, enemy.GetComponent<ChillStacks>().Stacks);

                perks.Deactivate();
                Assert.AreEqual(0, perks.HookedTowers);

                BasicEnemy other = Object.Instantiate(Prefab(Enemies + "Enemy_Basic.prefab"), new Vector3(50f, 2f), Quaternion.identity).GetComponent<BasicEnemy>();
                tower.RaiseHitAny(other);
                Assert.IsNull(other.GetComponent<ChillStacks>(), "No hook after Deactivate.");
            }
            finally
            {
                perks.Deactivate();
            }
        }

        [UnityTest]
        public IEnumerator RunPerks_NoPerks_LeavesARegisteredTowerUnhooked()
        {
            Tower tower = Object.Instantiate(Prefab(Towers + "Tower_Ant.prefab")).GetComponent<Tower>();
            BasicEnemy enemy = Object.Instantiate(Prefab(Enemies + "Enemy_Basic.prefab"), new Vector3(50f, 0f), Quaternion.identity).GetComponent<BasicEnemy>();
            RunPerks perks = new GameObject("Perks").AddComponent<RunPerks>();
            yield return null;
            Assert.IsTrue(TowerRegistry.All.Contains(tower), "The tower is registered.");

            perks.Activate(new RunPerk[0], null, null);
            tower.RaiseHitAny(enemy);

            Assert.AreEqual(0, perks.HookedTowers);
            Assert.IsNull(enemy.GetComponent<ChillStacks>());
        }

        [UnityTest]
        public IEnumerator SoldTower_IsUnhooked()
        {
            Tower tower = Object.Instantiate(Prefab(Towers + "Tower_Ant.prefab")).GetComponent<Tower>();
            RunPerks perks = new GameObject("Perks").AddComponent<RunPerks>();
            yield return null;

            try
            {
                perks.Activate(new[] { RunPerk.Wildfire }, null, null);
                Assert.AreEqual(1, perks.HookedTowers);

                tower.Remove();
                yield return null;

                Assert.AreEqual(0, perks.HookedTowers);
            }
            finally
            {
                perks.Deactivate();
            }
        }

        [UnityTest]
        public IEnumerator Mine_DelayedDetonate_ExplodesOnceAndSecondCallIsIgnored()
        {
            Mine mine = Object.Instantiate(Prefab(Towers + "Mine_Carpenter.prefab"), Vector3.zero, Quaternion.identity).GetComponent<Mine>();
            int exploded = 0;
            mine.Exploded += m => exploded++;
            yield return null;

            mine.Detonate(0.2f);
            mine.Detonate(0.1f);
            Assert.AreEqual(0, exploded, "Not before the delay.");

            yield return WaitSeconds(0.6f);

            Assert.AreEqual(1, exploded);
            Assert.IsTrue(mine == null, "The mine is gone.");
        }

        [UnityTest]
        public IEnumerator ChainReaction_RingOfMines_EachGoesOffOnceAndItEnds()
        {
            var points = new[] { new Vector3(0f, 0f), new Vector3(1f, 0f), new Vector3(1f, 1f), new Vector3(0f, 1f), new Vector3(0.5f, 0.5f) };
            var counts = new int[points.Length];
            var mines = new Mine[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                int index = i;
                mines[i] = Object.Instantiate(Prefab(Towers + "Mine_Carpenter.prefab"), points[i], Quaternion.identity).GetComponent<Mine>();
                mines[i].Exploded += m => counts[index]++;
            }

            // A far mine stays out of it.
            Mine far = Object.Instantiate(Prefab(Towers + "Mine_Carpenter.prefab"), new Vector3(5f, 0f), Quaternion.identity).GetComponent<Mine>();
            RunPerks perks = new GameObject("Perks").AddComponent<RunPerks>();
            yield return null;
            try
            {
                perks.Activate(new[] { RunPerk.ChainReaction }, null, null);

                mines[0].Detonate(0f);
                yield return WaitSeconds(1.0f);

                for (int i = 0; i < counts.Length; i++)
                {
                    Assert.AreEqual(1, counts[i], "Mine " + i + " should go off exactly once.");
                }

                Assert.IsTrue(far != null, "A mine more than a cell away is left alone.");
            }
            finally
            {
                perks.Deactivate();
            }
        }

        [UnityTest]
        public IEnumerator ChainReaction_NotActive_MinesDoNotChain()
        {
            Mine first = Object.Instantiate(Prefab(Towers + "Mine_Carpenter.prefab"), Vector3.zero, Quaternion.identity).GetComponent<Mine>();
            Mine second = Object.Instantiate(Prefab(Towers + "Mine_Carpenter.prefab"), new Vector3(1f, 0f), Quaternion.identity).GetComponent<Mine>();
            yield return null;

            first.Detonate(0f);
            yield return WaitSeconds(0.5f);

            Assert.IsTrue(second != null);
        }
    }
}
#endif
