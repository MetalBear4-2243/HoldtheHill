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

        // Mines go off by themselves when an enemy is within 0.35, so the test enemies stand 0.6 away: inside the 0.9 blast, outside the trigger.
        private static Tower FarTower()
        {
            // Far from every enemy, so the tower never acts on its own.
            return Object.Instantiate(Prefab(Towers + "Tower_CarpenterAnt.prefab"), new Vector3(100f, 0f), Quaternion.identity).GetComponent<Tower>();
        }

        private static BasicEnemy Basic(Vector3 at)
        {
            return Object.Instantiate(Prefab(Enemies + "Enemy_Basic.prefab"), at, Quaternion.identity).GetComponent<BasicEnemy>();
        }

        [UnityTest]
        public IEnumerator Mine_Blast_RaisesHitAnyOncePerVictimOnItsSourceTower()
        {
            Tower tower = FarTower();
            BasicEnemy a = Basic(new Vector3(0.6f, 0f));
            BasicEnemy b = Basic(new Vector3(-0.6f, 0f));
            BasicEnemy far = Basic(new Vector3(20f, 0f));
            var hit = new System.Collections.Generic.List<BasicEnemy>();
            tower.HitAny += e => hit.Add(e);
            Mine mine = Object.Instantiate(Prefab(Towers + "Mine_Carpenter.prefab"), Vector3.zero, Quaternion.identity).GetComponent<Mine>();
            mine.Arm(1.0, "CarpenterAnt", tower);
            yield return null;

            mine.Detonate(0f);

            Assert.AreEqual(2, hit.Count);
            CollectionAssert.Contains(hit, a);
            CollectionAssert.Contains(hit, b);
            CollectionAssert.DoesNotContain(hit, far);
        }

        [UnityTest]
        public IEnumerator Mine_SourceDestroyed_RaisesNothingAndDoesNotThrow()
        {
            Tower tower = FarTower();
            Basic(new Vector3(0.6f, 0f));
            int hits = 0;
            tower.HitAny += e => hits++;
            Mine mine = Object.Instantiate(Prefab(Towers + "Mine_Carpenter.prefab"), Vector3.zero, Quaternion.identity).GetComponent<Mine>();
            mine.Arm(1.0, "CarpenterAnt", tower);
            yield return null;

            Object.Destroy(tower.gameObject);
            yield return null;
            Assert.DoesNotThrow(() => mine.Detonate(0f));

            Assert.AreEqual(0, hits);
        }

        [UnityTest]
        public IEnumerator Mine_OldArm_RaisesNothing()
        {
            Tower tower = FarTower();
            Basic(new Vector3(0.6f, 0f));
            int hits = 0;
            tower.HitAny += e => hits++;
            Mine mine = Object.Instantiate(Prefab(Towers + "Mine_Carpenter.prefab"), Vector3.zero, Quaternion.identity).GetComponent<Mine>();
            mine.Arm(1.0, "CarpenterAnt");
            yield return null;

            mine.Detonate(0f);

            Assert.AreEqual(0, hits);
        }

        [UnityTest]
        public IEnumerator ChainReaction_EachMinesVictimsAreHitsForThatMinesOwnTower()
        {
            Tower towerA = FarTower();
            Tower towerB = FarTower();
            BasicEnemy nearA = Basic(new Vector3(-0.6f, 0f));
            BasicEnemy nearB = Basic(new Vector3(1.6f, 0f));
            var hitsA = new System.Collections.Generic.List<BasicEnemy>();
            var hitsB = new System.Collections.Generic.List<BasicEnemy>();
            towerA.HitAny += e => hitsA.Add(e);
            towerB.HitAny += e => hitsB.Add(e);
            Mine first = Object.Instantiate(Prefab(Towers + "Mine_Carpenter.prefab"), Vector3.zero, Quaternion.identity).GetComponent<Mine>();
            Mine second = Object.Instantiate(Prefab(Towers + "Mine_Carpenter.prefab"), new Vector3(1f, 0f), Quaternion.identity).GetComponent<Mine>();
            first.Arm(1.0, "CarpenterAnt", towerA);
            second.Arm(1.0, "CarpenterAnt", towerB);
            RunPerks perks = new GameObject("Perks").AddComponent<RunPerks>();
            yield return null;
            try
            {
                perks.Activate(new[] { RunPerk.ChainReaction }, null, null);
                first.Detonate(0f);
                yield return WaitSeconds(1.0f);

                Assert.AreEqual(1, hitsA.Count);
                Assert.AreEqual(1, hitsB.Count);
                CollectionAssert.Contains(hitsA, nearA);
                CollectionAssert.DoesNotContain(hitsA, nearB);
                CollectionAssert.Contains(hitsB, nearB);
                CollectionAssert.DoesNotContain(hitsB, nearA);
                Assert.IsTrue(second == null, "The second mine was set off.");
            }
            finally
            {
                perks.Deactivate();
            }
        }

        [UnityTest]
        public IEnumerator SapPuddle_EnemyInside_CountsOncePerSecond()
        {
            Tower tower = FarTower();
            BasicEnemy enemy = Basic(Vector3.zero);
            var times = new System.Collections.Generic.List<float>();
            tower.HitAny += e => { if (e == enemy) { times.Add(Time.time); } };
            SapPuddle puddle = Object.Instantiate(Prefab(Towers + "Fx_SapPuddle.prefab"), Vector3.zero, Quaternion.identity).GetComponent<SapPuddle>();
            puddle.SetSource(tower);
            float start = Time.time;

            yield return WaitSeconds(2.7f);

            // Hits at about 0, 1 and 2 s: one per second, never one per 0.2 s tick.
            Assert.AreEqual(3, times.Count);
            Assert.AreEqual(0f, times[0] - start, 0.3f);
            Assert.GreaterOrEqual(times[1] - times[0], 0.99f);
            Assert.GreaterOrEqual(times[2] - times[1], 0.99f);
        }

        [UnityTest]
        public IEnumerator SapPuddle_NoSource_RaisesNothing()
        {
            Tower tower = FarTower();
            BasicEnemy enemy = Basic(Vector3.zero);
            int hits = 0;
            tower.HitAny += e => hits++;
            Object.Instantiate(Prefab(Towers + "Fx_SapPuddle.prefab"), Vector3.zero, Quaternion.identity);

            yield return WaitSeconds(1.3f);

            Assert.AreEqual(0, hits);
            Assert.IsTrue(enemy != null);
        }

        [UnityTest]
        public IEnumerator SapPuddle_SourceDestroyed_RaisesNothingAndDoesNotThrow()
        {
            Tower tower = FarTower();
            Basic(Vector3.zero);
            int hits = 0;
            tower.HitAny += e => hits++;
            SapPuddle puddle = Object.Instantiate(Prefab(Towers + "Fx_SapPuddle.prefab"), Vector3.zero, Quaternion.identity).GetComponent<SapPuddle>();
            puddle.SetSource(tower);
            Object.Destroy(tower.gameObject);

            yield return WaitSeconds(1.3f);

            Assert.AreEqual(0, hits);
        }

        [UnityTest]
        public IEnumerator SapPuddle_WithDeepFrost_ChillsAnEnemyInside()
        {
            Tower tower = FarTower();
            BasicEnemy enemy = Basic(Vector3.zero);
            RunPerks perks = new GameObject("Perks").AddComponent<RunPerks>();
            yield return null;
            try
            {
                perks.Activate(new[] { RunPerk.DeepFrost }, null, null);
                SapPuddle puddle = Object.Instantiate(Prefab(Towers + "Fx_SapPuddle.prefab"), Vector3.zero, Quaternion.identity).GetComponent<SapPuddle>();
                puddle.SetSource(tower);

                yield return WaitSeconds(1.5f);

                ChillStacks chill = enemy.GetComponent<ChillStacks>();
                Assert.IsNotNull(chill);
                Assert.GreaterOrEqual(chill.Stacks, 1);
                Assert.LessOrEqual(chill.Stacks, 2, "one stack a second, not one per tick");
            }
            finally
            {
                perks.Deactivate();
            }
        }

        [UnityTest]
        public IEnumerator SapGlob_PuddleItLeavesCountsForTheTowerThatFiredIt()
        {
            Tower tower = FarTower();
            BasicEnemy enemy = Basic(Vector3.zero);
            int hits = 0;
            tower.HitAny += e => hits++;
            yield return null;

            Projectile glob = Object.Instantiate(Prefab(Towers + "Projectile_Sap.prefab"), new Vector3(-1f, 0f), Quaternion.identity).GetComponent<Projectile>();
            glob.Launch(enemy, 0.0, tower);
            yield return WaitSeconds(1.5f);

            Assert.GreaterOrEqual(hits, 1, "the glob does 0 damage, so the puddle is the hit");
        }
    }
}
#endif
