#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Every Beta enemy and boss walks a road, does its mechanic and dies with no error in the log.
    /// The game clock runs fast so a boss's 12-second cycle fits in a batch run.
    /// </summary>
    public class BetaEnemiesSmokeTests
    {
        private const float TimeScale = 8f;
        private const string TowerPrefab = "Assets/_Game/Features/Towers/Prefabs/Tower_Ant.prefab";

        private static readonly string[] Prefabs =
        {
            "Enemy_Tick", "Enemy_WolfSpider", "Enemy_Spiderling", "Enemy_PondSkater", "Enemy_Bombardier",
            "Enemy_MedicMite", "Enemy_MoonAnt", "Enemy_StagBeetle", "Enemy_MarshToad", "Enemy_Antlion", "Enemy_MoonQueen",
        };

        private readonly BetaEnemiesTestKit _kit = new BetaEnemiesTestKit();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return _kit.SetUp("BetaEnemiesSmokeTests", TimeScale);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return _kit.TearDown();
        }

        [UnityTest]
        public IEnumerator EachNewEnemy_WalksTheRoad_AndDiesCleanly([ValueSource(nameof(Prefabs))] string prefab)
        {
            BasicEnemy enemy = _kit.Spawn<BasicEnemy>(prefab, 1f);
            yield return null;
            Assert.That(EnemyRegistry.All, Has.Member(enemy), "It is not in the registry, so towers could not find it.");
            Assert.AreEqual(enemy.MaxHealth, enemy.CurrentHealth, 0.0001, "It starts at full health.");

            float startX = enemy.transform.position.x;
            yield return BetaEnemiesTestKit.WaitSeconds(1f);
            Assert.That(enemy != null && enemy.IsActive, "It was gone after a second on an empty road.");
            Assert.Greater(enemy.transform.position.x, startX + 0.2f, "It did not walk along the road.");

            yield return _kit.KillEverything();
            Assert.AreEqual(0, EnemyRegistry.All.Count, "Something was still alive after every hit.");
            yield return BetaEnemiesTestKit.WaitSeconds(1.5f);
        }

        [UnityTest]
        public IEnumerator WolfSpider_DiesIntoFourSpiderlings()
        {
            CentipedeEnemy spider = _kit.Spawn<CentipedeEnemy>("Enemy_WolfSpider", 2f);
            yield return null;

            spider.TakeDamage(100000.0);
            yield return null;

            Assert.AreEqual(4, EnemyRegistry.All.Count);
            for (int i = 0; i < EnemyRegistry.All.Count; i++)
            {
                BasicEnemy child = EnemyRegistry.All[i];
                Assert.AreEqual("Enemy_Spiderling(Clone)", child.name);
                Assert.AreEqual(8.0, child.MaxHealth, 0.0001);
                Assert.AreEqual(8.0, child.CurrentHealth, 0.0001);
                Assert.AreEqual(2.6f, child.MoveSpeed, 0.0001f);
            }

            yield return _kit.KillEverything();
            Assert.AreEqual(0, EnemyRegistry.All.Count, "A spiderling split again or would not die.");
        }

        [UnityTest]
        public IEnumerator MedicMite_HealsAHurtBugBesideIt()
        {
            BasicEnemy hurt = _kit.Spawn<BasicEnemy>("Enemy_MoonAnt", 2f);
            _kit.Spawn<BasicEnemy>("Enemy_MedicMite", 2.2f);
            yield return null;
            hurt.TakeDamage(20.0);
            double after = hurt.CurrentHealth;

            yield return BetaEnemiesTestKit.WaitUntil(() => hurt.CurrentHealth > after, 3f);

            Assert.Greater(hurt.CurrentHealth, after, "Three seconds beside a Medic Mite and it was not healed.");
            yield return _kit.KillEverything();
        }

        [UnityTest]
        public IEnumerator StagBeetle_WindsUp_Charges_AndIsWinded()
        {
            StagBeetleBoss stag = _kit.Spawn<StagBeetleBoss>("Enemy_StagBeetle", 1f);
            bool woundUp = false, charged = false, winded = false;
            float chargeFromX = 0f, windedAtX = 0f;
            stag.PhaseChanged += phase =>
            {
                woundUp |= phase == StagBeetlePhase.WindUp;
                if (phase == StagBeetlePhase.Charging)
                {
                    charged = true;
                    chargeFromX = stag.transform.position.x;
                }
                if (phase == StagBeetlePhase.Winded)
                {
                    winded = true;
                    windedAtX = stag.transform.position.x;
                }
            };
            yield return null;
            Assert.That(BossBars.Live, Has.Member((IBossBarSource)stag), "The boss bar does not know it.");

            yield return BetaEnemiesTestKit.WaitUntil(() => winded, 16f);

            Assert.IsTrue(woundUp, "No wind-up.");
            Assert.IsTrue(charged, "No charge.");
            Assert.IsTrue(winded, "Never winded.");
            Assert.AreEqual(4f, windedAtX - chargeFromX, 0.6f, "The charge covers 4 tiles of road.");
            float speedWinded = stag.MoveSpeed;
            yield return BetaEnemiesTestKit.WaitUntil(() => stag.Charge.Phase == StagBeetlePhase.Walking, 4f);
            Assert.AreEqual(StagBeetlePhase.Walking, stag.Charge.Phase);
            Assert.AreEqual(0.9f, stag.MoveSpeed, 0.0001f, "Its walking speed came back after the charge.");
            Assert.AreEqual(0.9f, speedWinded, 0.0001f);

            yield return _kit.KillEverything();
            Assert.That(BossBars.Live, Has.No.Member((IBossBarSource)stag), "It stayed on the boss bar after it died.");
        }

        [UnityTest]
        public IEnumerator StagBeetle_StunnedMidCharge_IsWindedAtOnce()
        {
            StagBeetleBoss stag = _kit.Spawn<StagBeetleBoss>("Enemy_StagBeetle", 1f);
            yield return null;

            yield return BetaEnemiesTestKit.WaitUntil(() => stag.Charge.Phase == StagBeetlePhase.Charging, 14f);
            Assert.AreEqual(StagBeetlePhase.Charging, stag.Charge.Phase, "It never charged.");
            Assert.Greater(stag.Charge.DistanceLeft, 1f, "The test must stun it early in the charge.");

            // What a Trap Jaw's snap puts on it.
            stag.ApplyStatusEffect(SnapKnockback.StunEffect(0.5f));
            yield return null;

            Assert.AreEqual(StagBeetlePhase.Winded, stag.Charge.Phase, "Stunned mid-charge, it should be winded at once.");
            double before = stag.CurrentHealth;
            stag.TakeDamage(10.0);
            Assert.AreEqual(before - 10.0, stag.CurrentHealth, 0.0001, "Winded, it takes the whole hit, not 40%.");
            Assert.AreEqual(0.9f, stag.MoveSpeed, 0.0001f, "The charge's speed was taken off again.");

            yield return _kit.KillEverything();
        }

        [UnityTest]
        public IEnumerator Antlion_Digs_DropsItsShield_AndLeavesASandPit()
        {
            AntlionBoss antlion = _kit.Spawn<AntlionBoss>("Enemy_Antlion", 1f);
            GameObject pit = null;
            bool ended = false;
            antlion.DigStarted += made => pit = made;
            antlion.DigEnded += () => ended = true;
            yield return null;
            Assert.IsTrue(antlion.Shield.IsUp, "It starts with its shield up.");

            yield return BetaEnemiesTestKit.WaitUntil(() => antlion.Dig.IsDigging, 12f);
            Assert.IsTrue(antlion.Dig.IsDigging, "It never dug.");
            yield return null;
            Assert.IsFalse(antlion.Shield.IsUp, "Its shield is up while it digs.");
            Assert.That(pit != null, "It left no sand pit.");
            float digX = antlion.transform.position.x;
            double before = antlion.CurrentHealth;
            antlion.TakeDamage(50.0);
            Assert.AreEqual(before - 50.0, antlion.CurrentHealth, 0.0001, "A hit during the dig must reach its health.");

            yield return BetaEnemiesTestKit.WaitUntil(() => ended, 4f);
            Assert.IsTrue(ended, "The dig never ended.");
            Assert.AreEqual(digX, antlion.transform.position.x, 0.05f, "It walked while digging.");

            yield return _kit.KillEverything();
            if (pit != null)
            {
                Object.Destroy(pit);
            }
        }

        [UnityTest]
        public IEnumerator MoonQueen_NewMoon_DropsHerShield_AndCallsFourMoonAnts()
        {
            MoonQueenBoss queen = _kit.Spawn<MoonQueenBoss>("Enemy_MoonQueen", 3f);
            int summoned = 0;
            queen.Summoned += count => summoned += count;
            yield return null;
            Assert.AreEqual(MoonPhase.FullMoon, queen.Phase);
            Assert.IsTrue(queen.Shield.IsUp);

            BasicEnemy follower = _kit.Spawn<BasicEnemy>("Enemy_MoonAnt", 2.5f);
            yield return BetaEnemiesTestKit.WaitSeconds(1f);
            Assert.AreEqual(1.8f * 1.3f, follower.MoveSpeed, 0.001f, "A bug beside her under the Full Moon moves 30% faster.");
            follower.TakeDamage(100000.0);

            yield return BetaEnemiesTestKit.WaitUntil(() => queen.Phase == MoonPhase.NewMoon, 14f);
            Assert.AreEqual(MoonPhase.NewMoon, queen.Phase, "No New Moon after 12 seconds.");
            yield return null;
            Assert.AreEqual(4, summoned, "She calls 4 Moon Ants.");
            Assert.AreEqual(5, EnemyRegistry.All.Count, "Her and her four.");
            Assert.IsFalse(queen.Shield.IsUp, "Her shield is up under the New Moon.");
            float stoodX = queen.transform.position.x;

            yield return BetaEnemiesTestKit.WaitUntil(() => queen.Phase == MoonPhase.FullMoon, 6f);
            Assert.AreEqual(MoonPhase.FullMoon, queen.Phase, "The Full Moon never came back.");
            Assert.AreEqual(stoodX, queen.transform.position.x, 0.05f, "She walked under the New Moon.");

            yield return _kit.KillEverything();
            Assert.AreEqual(0, EnemyRegistry.All.Count);
        }

        [UnityTest]
        public IEnumerator Spawner_GivesEachEnemyTheRoad_BeforeItsStart()
        {
            var spawner = new GameObject("Enemy Spawner").AddComponent<EnemySpawner>();
            yield return null;

            GameObject made = spawner.SpawnEnemy(BetaEnemiesTestKit.LoadPrefab(BetaEnemiesTestKit.EnemyFolder + "Enemy_MoonAnt.prefab"));
            BasicEnemy enemy = made.GetComponent<BasicEnemy>();
            Assert.AreEqual(_kit.Path.Waypoints.Count, enemy.PathCoordinates.Count, "The road came with the enemy, before its Start.");
            Assert.AreEqual(_kit.Path.Waypoints[1], enemy.PathCoordinates[1]);
            Assert.AreEqual(0, enemy.CurrentWaypointIndex, "It walks from where it spawned to the road's first waypoint, as before.");

            float startX = enemy.transform.position.x;
            yield return BetaEnemiesTestKit.WaitSeconds(1f);
            Assert.That(enemy != null && enemy.IsActive);
            Assert.AreNotEqual(startX, enemy.transform.position.x, "It did not walk.");
            yield return _kit.KillEverything();
        }

        [UnityTest]
        public IEnumerator MoonQueen_OnAMapFight_HerMoonAntsGetTheFightsHealth()
        {
            // A plain map fight 10 steps out: every enemy at 2x health.
            var waves = ScriptableObject.CreateInstance<MapWaveDataSO>();
            waves.waves = new List<Wave>();
            var region = ScriptableObject.CreateInstance<RegionData>();
            region.Id = "test";
            region.NormalWaves = waves;
            region.BossWaves = waves;
            region.HealthPerStep = 0.1f;
            region.ExtraEnemiesPerStep = 0;
            region.BossHealthFactor = 3f;
            MapBattle.Begin(new HexCoord(1, 0), region, false, 10, BuffTotals.None);
            try
            {
                var spawner = new GameObject("Enemy Spawner").AddComponent<EnemySpawner>();
                yield return null;
                Assert.AreEqual(2f, spawner.MapHealthFactor, 1e-5f, "The spawner did not take the map fight.");

                double antHealth = BetaEnemiesTestKit.LoadPrefab(BetaEnemiesTestKit.EnemyFolder + "Enemy_MoonAnt.prefab")
                    .GetComponent<BasicEnemy>().MaxHealth;
                MoonQueenBoss queen = _kit.Spawn<MoonQueenBoss>("Enemy_MoonQueen", 3f);
                yield return BetaEnemiesTestKit.WaitUntil(() => queen.Phase == MoonPhase.NewMoon, 14f);
                Assert.AreEqual(MoonPhase.NewMoon, queen.Phase, "No New Moon after 12 seconds.");
                yield return null;

                int ants = 0;
                for (int i = 0; i < EnemyRegistry.All.Count; i++)
                {
                    BasicEnemy ant = EnemyRegistry.All[i];
                    if (ant == queen)
                    {
                        continue;
                    }
                    ants++;
                    Assert.AreEqual(antHealth * 2.0, ant.MaxHealth, 0.0001, "A Moon Ant she called has the prefab's health, not the fight's.");
                    Assert.AreEqual(antHealth * 2.0, ant.CurrentHealth, 0.0001);
                }
                Assert.AreEqual(4, ants);
                Assert.GreaterOrEqual(spawner.LivingEnemyCount, 4, "The spawner does not count her summons.");

                yield return _kit.KillEverything();
            }
            finally
            {
                MapBattle.Clear();
                Object.Destroy(region);
                Object.Destroy(waves);
            }
        }

        [UnityTest]
        public IEnumerator MoonQueen_AHurriedCentipedeSplits_ItsPartsTakeItsOwnSpeed()
        {
            float centipedeSpeed = BetaEnemiesTestKit.LoadPrefab(BetaEnemiesTestKit.EnemyFolder + "Enemy_Centipede.prefab")
                .GetComponent<BasicEnemy>().MoveSpeed;
            MoonQueenBoss queen = _kit.Spawn<MoonQueenBoss>("Enemy_MoonQueen", 3f);
            CentipedeEnemy centipede = _kit.Spawn<CentipedeEnemy>("Enemy_Centipede", 2.5f);
            float speedUp = centipede.GetComponent<CentipedeSpeedUp>().ChildSpeedFactor;
            List<CentipedeEnemy> parts = null;
            centipede.OnSplit += (parent, children) => parts = new List<CentipedeEnemy>(children);
            yield return null;

            yield return BetaEnemiesTestKit.WaitUntil(() => System.Linq.Enumerable.Contains(queen.Hurried, (BasicEnemy)centipede), 2f);
            Assert.That(queen.Hurried, Has.Member((BasicEnemy)centipede), "The Full Moon never hurried the centipede beside her.");
            Assert.Greater(centipede.MoveSpeed, centipedeSpeed * 1.2f, "It is not hurried.");

            // Checked in the same frame as the split, before her next look around can hurry the parts.
            centipede.TakeDamage(100000.0);
            Assert.That(parts, Is.Not.Null, "It did not split.");
            Assert.AreEqual(2, parts.Count);
            foreach (CentipedeEnemy part in parts)
            {
                Assert.AreEqual(centipedeSpeed * speedUp, part.MoveSpeed, 0.0001f,
                    "A part is its parent's own speed times the speed-up, without the haste.");
            }

            yield return _kit.KillEverything();
        }

        [UnityTest]
        public IEnumerator Bombardier_StunsTheTowerBesideItWhenItDies_NotTheFarOne()
        {
            GameObject towerPrefab = BetaEnemiesTestKit.LoadPrefab(TowerPrefab);
            Tower near = Object.Instantiate(towerPrefab, new Vector3(5f, 1.2f, 0f), Quaternion.identity).GetComponent<Tower>();
            Tower far = Object.Instantiate(towerPrefab, new Vector3(5f, 6f, 0f), Quaternion.identity).GetComponent<Tower>();
            BombardierEnemy bombardier = _kit.Spawn<BombardierEnemy>("Enemy_Bombardier", 5f);
            int stunned = -1;
            bombardier.Burst += count => stunned = count;
            yield return null;

            for (int i = 0; i < 50 && bombardier != null && bombardier.IsActive; i++)
            {
                bombardier.TakeDamage(100000.0);
            }
            yield return null;

            Assert.AreEqual(1, stunned);
            Assert.IsTrue(near.IsStunned, "The tower inside 1.6 was not stunned.");
            Assert.IsFalse(far.IsStunned, "The tower far away was stunned.");
            yield return _kit.KillEverything();
        }

        [UnityTest]
        public IEnumerator MarshToad_MarksTheNearestTower_ThenSwallowsIt()
        {
            GameObject towerPrefab = BetaEnemiesTestKit.LoadPrefab(TowerPrefab);
            Tower tower = Object.Instantiate(towerPrefab, new Vector3(6f, 1.5f, 0f), Quaternion.identity).GetComponent<Tower>();
            MarshToadBoss toad = _kit.Spawn<MarshToadBoss>("Enemy_MarshToad", 1f);
            Tower marked = null, swallowed = null;
            toad.TowerMarked += found => marked = found;
            toad.TowerSwallowed += found => swallowed = found;
            yield return null;

            yield return BetaEnemiesTestKit.WaitUntil(() => swallowed != null, 14f);

            Assert.AreSame(tower, marked, "It did not mark the tower in its reach.");
            Assert.AreSame(tower, swallowed, "It did not swallow the tower it marked.");
            Assert.IsTrue(tower.IsStunned, "A swallowed tower is stunned.");
            yield return _kit.KillEverything();
        }
    }
}
#endif
