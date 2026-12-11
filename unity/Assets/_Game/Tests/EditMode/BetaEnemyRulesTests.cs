using System.Collections.Generic;
using System.Reflection;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>The rules of the Beta enemies and bosses (DESIGN 7.1 and 7.2), with no scene.</summary>
    public class BetaEnemyRulesTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<Object> _assets = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            MapBattle.Clear();
            foreach (GameObject go in _made)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }
            _made.Clear();
            foreach (Object asset in _assets)
            {
                if (asset != null)
                {
                    Object.DestroyImmediate(asset);
                }
            }
            _assets.Clear();
        }

        // Starts a World Map fight 10 steps out: every enemy 2x health, a champion (boss) 3x on top.
        // A boss fight's one wave holds only the champion; a plain fight has no waves at all.
        private void BeginMapFight(bool boss, GameObject champion = null)
        {
            var waves = ScriptableObject.CreateInstance<MapWaveDataSO>();
            waves.waves = new List<Wave>();
            if (champion != null)
            {
                waves.waves.Add(new Wave { enemies = { new EnemySpawnEntry { enemyPrefab = champion } } });
            }
            var region = ScriptableObject.CreateInstance<RegionData>();
            region.Id = "test";
            region.NormalWaves = waves;
            region.BossWaves = waves;
            region.HealthPerStep = 0.1f;
            region.ExtraEnemiesPerStep = 0;
            region.BossHealthFactor = 3f;
            _assets.Add(waves);
            _assets.Add(region);
            MapBattle.Begin(new HexCoord(1, 0), region, boss, 10, BuffTotals.None);
        }

        private T Make<T>(string name, Vector3 at = default) where T : Component
        {
            var go = new GameObject(name);
            go.transform.position = at;
            _made.Add(go);
            return go.AddComponent<T>();
        }

        // ---- Tick: hit cap ----------------------------------------------------------------------

        [Test]
        public void HitCap_ThrowsAwayWhatIsOverTheCap()
        {
            Assert.AreEqual(6.0, HitCap.Apply(100.0, 6.0, out bool capped));
            Assert.IsTrue(capped);
            Assert.AreEqual(4.0, HitCap.Apply(4.0, 6.0, out capped));
            Assert.IsFalse(capped);
            Assert.AreEqual(6.0, HitCap.Apply(6.0, 6.0, out capped), "A hit of exactly the cap lands whole.");
            Assert.IsFalse(capped);
            Assert.AreEqual(50.0, HitCap.Apply(50.0, 0.0, out capped), "No cap.");
            Assert.AreEqual(0.0, HitCap.Apply(-3.0, 6.0, out capped));
        }

        [Test]
        public void Tick_TakesAtMostSixFromOneHit_AndSaysSo()
        {
            var tick = Make<TickEnemy>("Tick");
            tick.SetMaxHealth(48.0, resetCurrentHealth: true);
            double asked = 0.0, landed = 0.0;
            tick.HitCapped += (a, l) => { asked = a; landed = l; };

            tick.TakeDamage(100.0);

            Assert.AreEqual(42.0, tick.CurrentHealth, 0.0001);
            Assert.AreEqual(100.0, asked, 0.0001);
            Assert.AreEqual(6.0, landed, 0.0001);

            tick.TakeDamage(2.0);
            Assert.AreEqual(40.0, tick.CurrentHealth, 0.0001, "A small hit lands whole.");
        }

        // ---- Pond Skater: slow immunity ---------------------------------------------------------

        [Test]
        public void SlowImmunity_StripsTheSlowAndKeepsThePoison()
        {
            var both = new StatusEffectData { EffectName = "Sap", Duration = 3f, SlowMultiplier = 0.5f, DamagePerTick = 2f, TickInterval = 1f };
            Assert.IsTrue(SlowImmunity.Strip(both, out StatusEffectData kept));
            Assert.AreEqual(1f, kept.SlowMultiplier);
            Assert.AreEqual(2f, kept.DamagePerTick);
            Assert.IsTrue(kept.IsValid);

            var slowOnly = new StatusEffectData { EffectName = "Sap", Duration = 3f, SlowMultiplier = 0.5f };
            Assert.IsTrue(SlowImmunity.Strip(slowOnly, out kept));
            Assert.IsFalse(kept.IsValid, "A slow with nothing else has nothing left.");

            var poison = new StatusEffectData { EffectName = "Poison", Duration = 3f, SlowMultiplier = 1f, DamagePerTick = 2f, TickInterval = 1f };
            Assert.IsFalse(SlowImmunity.Strip(poison, out kept));
        }

        [Test]
        public void PondSkater_IsNeverSlowed()
        {
            var skater = Make<PondSkaterEnemy>("Skater");
            skater.SetMaxHealth(26.0, resetCurrentHealth: true);
            int shrugged = 0;
            skater.SlowShrugged += count => shrugged = count;
            float before = skater.SpeedMultiplier;

            skater.ApplyStatusEffect(new StatusEffectData { EffectName = "Sap", Duration = 3f, SlowMultiplier = 0.4f });
            skater.UpdateStatusEffects(0.1f);

            Assert.AreEqual(before, skater.SpeedMultiplier, 0.0001f, "The slow never took hold.");
            Assert.AreEqual(1, shrugged);
            Assert.AreEqual(1, skater.SlowsShrugged);
        }

        // ---- Wolf Spider: split into four -------------------------------------------------------

        [Test]
        public void Centipede_SplitsIntoTwoByDefault()
        {
            var centipede = Make<CentipedeEnemy>("Centipede");
            Assert.AreEqual(2, centipede.ChildrenPerSplit);
            Assert.IsFalse(centipede.ChildrenKeepPrefabStats);
        }

        [Test]
        public void WolfSpider_SplitsIntoFour_EachWithTheSpiderlingsOwnNumbers()
        {
            var spiderling = Make<CentipedeEnemy>("Spiderling");
            spiderling.SetMaxHealth(8.0, resetCurrentHealth: true);
            spiderling.Damage = 3;
            spiderling.MoveSpeed = 2.6f;
            spiderling.transform.localScale = Vector3.one * 0.4f;

            var spider = Make<CentipedeEnemy>("Wolf Spider");
            spider.SetMaxHealth(70.0, resetCurrentHealth: true);
            spider.Damage = 15;
            spider.MoveSpeed = 1.2f;
            spider.SplitsRemaining = 1;
            spider.ChildrenPerSplit = 4;
            spider.ChildrenKeepPrefabStats = true;
            spider.SplitPrefab = spiderling.gameObject;
            spider.SetPath(new List<Vector3> { Vector3.zero, new Vector3(10f, 0f, 0f) });
            spider.CurrentWaypointIndex = 1;

            List<CentipedeEnemy> children = spider.Split();

            Assert.AreEqual(4, children.Count);
            float lastX = -1f;
            foreach (CentipedeEnemy child in children)
            {
                _made.Add(child.gameObject);
                Assert.AreEqual(8.0, child.MaxHealth, 0.0001);
                Assert.AreEqual(3, child.Damage);
                Assert.AreEqual(2.6f, child.MoveSpeed, 0.0001f);
                Assert.AreEqual(0.4f, child.transform.localScale.x, 0.0001f);
                Assert.AreEqual(0, child.SplitsRemaining, "A spiderling does not split again.");
                Assert.IsFalse(child.CanSplit());
                Assert.Greater(child.transform.position.x, lastX, "The four are spread along the road.");
                lastX = child.transform.position.x;
            }
            Assert.AreEqual(spider.SplitForwardDistance, lastX, 0.001f, "The last one is the split distance ahead.");
        }

        [Test]
        public void WolfSpider_AChampionsSpiderlings_GetTheFightsHealthScaling_NotTheChampions()
        {
            BeginMapFight(boss: false);
            Assert.AreEqual(2f, MapBattle.HealthFactor, 1e-5f);

            var spiderling = Make<CentipedeEnemy>("Spiderling");
            spiderling.SetMaxHealth(8.0, resetCurrentHealth: true);

            var spider = Make<CentipedeEnemy>("Wolf Spider");
            spider.SetMaxHealth(70.0, resetCurrentHealth: true);
            spider.SplitsRemaining = 1;
            spider.ChildrenPerSplit = 4;
            spider.ChildrenKeepPrefabStats = true;
            spider.SplitPrefab = spiderling.gameObject;
            // As the spawner scales the fight's champion: the fight's 2x, then the champion's 3x.
            spider.ScaleMaxHealth(2.0 * 3.0);

            List<CentipedeEnemy> children = spider.Split();
            foreach (CentipedeEnemy child in children)
            {
                _made.Add(child.gameObject);
            }

            Assert.AreEqual(4, children.Count);
            foreach (CentipedeEnemy child in children)
            {
                // Only the maximum: with no Awake in Edit Mode a copy's current health starts at 0.
                Assert.AreEqual(16.0, child.MaxHealth, 0.0001, "A Spiderling at the fight's 2x, not the champion's 6x.");
            }
        }

        [Test]
        public void Centipede_SplitIntoFour_WithoutOwnStats_StillHalves()
        {
            var centipede = Make<CentipedeEnemy>("Centipede");
            centipede.SetMaxHealth(20.0, resetCurrentHealth: true);
            centipede.SplitsRemaining = 1;
            centipede.ChildrenPerSplit = 4;

            List<CentipedeEnemy> children = centipede.Split();

            Assert.AreEqual(4, children.Count);
            foreach (CentipedeEnemy child in children)
            {
                _made.Add(child.gameObject);
                Assert.AreEqual(10.0, child.MaxHealth, 0.0001);
            }
        }

        [Test]
        public void CentipedeBossBar_CountsSevenParts()
        {
            Assert.AreEqual(7, CentipedeBossBar.PartsInAll(2, 2));
            Assert.AreEqual(5, CentipedeBossBar.PartsInAll(1, 4));
            Assert.AreEqual(1, CentipedeBossBar.PartsInAll(0, 2));
            Assert.AreEqual(0, CentipedeBossBar.PartsInAll(-1, 2), "Unlimited splits cannot be counted.");
        }

        // ---- Bombardier: death stun radius ------------------------------------------------------

        [Test]
        public void BombardierBlast_CatchesTowersInsideTheRadius_NotBurrowedOnes()
        {
            const float Radius = 1.6f;
            Assert.IsTrue(BombardierBlast.Catches(false, 1.0f, 1.0f, Radius));
            Assert.IsTrue(BombardierBlast.Catches(false, Radius, 0f, Radius), "The edge counts.");
            Assert.IsFalse(BombardierBlast.Catches(false, 1.2f, 1.2f, Radius));
            Assert.IsFalse(BombardierBlast.Catches(true, 0.1f, 0f, Radius), "A burrowed tower is safe.");
        }

        [Test]
        public void Bombardier_ShowsItsBlastRingBelowFortyPercent()
        {
            Assert.IsFalse(BombardierBlast.Primed(55.0, 55.0, 0.4f));
            Assert.IsFalse(BombardierBlast.Primed(23.0, 55.0, 0.4f));
            Assert.IsTrue(BombardierBlast.Primed(21.0, 55.0, 0.4f));
            Assert.IsFalse(BombardierBlast.Primed(0.0, 55.0, 0.4f), "A dead one has burst already.");
        }

        // ---- Medic Mite: heal aura --------------------------------------------------------------

        [Test]
        public void HealAura_HealsHurtBugsInReach_NotItselfNorFarOnes()
        {
            var mite = Make<BasicEnemy>("Mite");
            mite.SetMaxHealth(35.0, resetCurrentHealth: true);
            mite.TakeDamage(10.0);
            var aura = mite.gameObject.AddComponent<EnemyHealAura>();

            var near = Make<BasicEnemy>("Near", new Vector3(1.5f, 0f, 0f));
            near.SetMaxHealth(20.0, resetCurrentHealth: true);
            near.TakeDamage(10.0);
            var whole = Make<BasicEnemy>("Whole", new Vector3(0.5f, 0f, 0f));
            whole.SetMaxHealth(20.0, resetCurrentHealth: true);
            var far = Make<BasicEnemy>("Far", new Vector3(2.5f, 0f, 0f));
            far.SetMaxHealth(20.0, resetCurrentHealth: true);
            far.TakeDamage(10.0);

            int healed = aura.HealAround(new List<BasicEnemy> { mite, near, whole, far });

            Assert.AreEqual(1, healed);
            Assert.AreEqual(15.0, near.CurrentHealth, 0.0001, "5 health per pulse.");
            Assert.AreEqual(25.0, mite.CurrentHealth, 0.0001, "It never heals itself.");
            Assert.AreEqual(10.0, far.CurrentHealth, 0.0001, "Out of its 2-tile reach.");
            Assert.AreEqual(2f, aura.Radius);
            Assert.AreEqual(5f, aura.HealAmount);
            Assert.AreEqual(1f, aura.Interval);
        }

        // ---- Stag Beetle: wind-up, charge, winded -----------------------------------------------

        [Test]
        public void StagBeetle_WalksWindsUpChargesAndIsWinded()
        {
            var charge = new StagBeetleCharge(9f, 1.2f, 4f, 3f, 0.4, 2.5f);
            Assert.AreEqual(StagBeetlePhase.Walking, charge.Phase);
            Assert.AreEqual(1f, charge.SpeedFactor);
            Assert.AreEqual(10.0, charge.Hit(10.0));

            Assert.IsFalse(charge.Tick(8.9f));
            Assert.IsTrue(charge.Tick(0.2f));
            Assert.AreEqual(StagBeetlePhase.WindUp, charge.Phase);
            Assert.AreEqual(0f, charge.SpeedFactor, "It stands still to wind up.");
            Assert.AreEqual(10.0, charge.Hit(10.0), "The wind-up is the time to hit it.");

            Assert.IsTrue(charge.Tick(1.2f));
            Assert.AreEqual(StagBeetlePhase.Charging, charge.Phase);
            Assert.AreEqual(3f, charge.SpeedFactor);
            Assert.AreEqual(4.0, charge.Hit(10.0), 0.0001, "40% damage while charging.");
            Assert.IsFalse(charge.Tick(100f), "A charge ends by distance, not time.");

            Assert.IsFalse(charge.Advance(3.9f));
            Assert.IsTrue(charge.Advance(0.2f));
            Assert.AreEqual(StagBeetlePhase.Winded, charge.Phase);
            Assert.AreEqual(0f, charge.SpeedFactor);
            Assert.AreEqual(10.0, charge.Hit(10.0));

            Assert.IsFalse(charge.Tick(2.4f));
            Assert.IsTrue(charge.Tick(0.2f));
            Assert.AreEqual(StagBeetlePhase.Walking, charge.Phase);
        }

        [Test]
        public void StagBeetle_AChargeCutShort_LeavesItWinded()
        {
            var charge = new StagBeetleCharge(1f, 0f, 4f, 3f, 0.4, 2.5f);
            charge.Tick(1f);
            charge.Tick(0.01f);
            Assert.AreEqual(StagBeetlePhase.Charging, charge.Phase);
            Assert.IsTrue(charge.StopCharge());
            Assert.AreEqual(StagBeetlePhase.Winded, charge.Phase);
            Assert.IsFalse(charge.StopCharge());
        }

        [Test]
        public void StagBeetle_HeldStillMidCharge_IsWindedAtOnce_ASlowDoesNotStopIt()
        {
            var charge = new StagBeetleCharge(1f, 0f, 4f, 3f, 0.4, 2.5f);
            Assert.IsFalse(charge.Hold(0f), "Walking: there is no charge to end.");
            charge.Tick(1f);
            Assert.AreEqual(StagBeetlePhase.WindUp, charge.Phase);
            Assert.IsFalse(charge.Hold(0f), "Winding up: there is no charge to end.");
            Assert.AreEqual(StagBeetlePhase.WindUp, charge.Phase);
            charge.Tick(0.01f);
            Assert.AreEqual(StagBeetlePhase.Charging, charge.Phase);

            Assert.IsFalse(charge.Hold(0.5f), "A slow does not stop a charge.");
            Assert.AreEqual(StagBeetlePhase.Charging, charge.Phase);

            Assert.IsTrue(charge.Hold(0f), "A stun or a freeze ends it.");
            Assert.AreEqual(StagBeetlePhase.Winded, charge.Phase);
            Assert.AreEqual(2.5f, charge.TimeLeft, 0.0001f, "The whole winded time, from now.");
            Assert.AreEqual(10.0, charge.Hit(10.0), "Winded, it takes full damage.");
            Assert.IsFalse(charge.Hold(0f), "Ended once.");
        }

        [Test]
        public void PathAhead_FollowsTheRoadRoundACorner()
        {
            var path = new List<Vector3> { Vector3.zero, new Vector3(3f, 0f, 0f), new Vector3(3f, 5f, 0f) };
            var points = new List<Vector3>();

            float covered = PathAhead.Points(path, new Vector3(1f, 0f, 0f), 1, 4f, points);

            Assert.AreEqual(4f, covered, 0.0001f);
            Assert.AreEqual(3, points.Count);
            Assert.AreEqual(new Vector3(3f, 0f, 0f), points[1]);
            Assert.AreEqual(2f, points[2].y, 0.0001f);

            covered = PathAhead.Points(path, new Vector3(3f, 4f, 0f), 2, 4f, points);
            Assert.AreEqual(1f, covered, 0.0001f, "The road ends first.");
        }

        // ---- Marsh Toad: mark, then swallow -----------------------------------------------------

        [Test]
        public void MarshToad_MarksEveryEightSeconds_ThenSwallows()
        {
            var tongue = new MarshToadTongue(8f, 1.5f);
            Assert.AreEqual(MarshToadTongueStep.None, tongue.Tick(7.9f));
            Assert.AreEqual(MarshToadTongueStep.Mark, tongue.Tick(0.2f));
            tongue.Marked(foundTower: true);
            Assert.IsTrue(tongue.IsMarking);

            Assert.AreEqual(MarshToadTongueStep.None, tongue.Tick(1.4f));
            Assert.Greater(tongue.MarkProgress, 0.9f);
            Assert.AreEqual(MarshToadTongueStep.Swallow, tongue.Tick(0.2f));
            Assert.IsFalse(tongue.IsMarking);
            Assert.AreEqual(8f, tongue.TimeLeft, 0.0001f);
        }

        [Test]
        public void MarshToad_WithNoTowerInReach_LooksAgainSoon()
        {
            var tongue = new MarshToadTongue(8f, 1.5f, retrySeconds: 1f);
            tongue.Tick(8f);
            tongue.Marked(foundTower: false);
            Assert.IsFalse(tongue.IsMarking);
            Assert.AreEqual(MarshToadTongueStep.None, tongue.Tick(0.9f));
            Assert.AreEqual(MarshToadTongueStep.Mark, tongue.Tick(0.2f));

            tongue.Marked(foundTower: true);
            tongue.LoseMark();
            Assert.IsFalse(tongue.IsMarking);
            Assert.AreEqual(8f, tongue.TimeLeft, 0.0001f);
        }

        [Test]
        public void MarshToad_ABurrowedTowerIsSafe()
        {
            Assert.IsTrue(MarshToadTongue.CanMark(false, 3f, 0f, 3f), "The edge counts.");
            Assert.IsFalse(MarshToadTongue.CanMark(false, 3.1f, 0f, 3f));
            Assert.IsFalse(MarshToadTongue.CanMark(true, 1f, 0f, 3f));
            Assert.IsTrue(MarshToadTongue.SwallowLands(towerGone: false, burrowed: false));
            Assert.IsFalse(MarshToadTongue.SwallowLands(towerGone: false, burrowed: true), "Burrowing during the mark dodges it.");
            Assert.IsFalse(MarshToadTongue.SwallowLands(towerGone: true, burrowed: false));
        }

        // ---- Antlion: dig, shield down ----------------------------------------------------------

        [Test]
        public void Antlion_DigsEveryTenSeconds_ForTwoAndAHalf()
        {
            var dig = new AntlionDig(10f, 2.5f);
            Assert.IsFalse(dig.IsDigging);
            Assert.IsFalse(dig.Tick(9.9f));
            Assert.IsTrue(dig.Tick(0.2f));
            Assert.IsTrue(dig.IsDigging);
            Assert.AreEqual(1, dig.Digs);
            Assert.IsFalse(dig.Tick(2.4f));
            Assert.IsTrue(dig.Tick(0.2f));
            Assert.IsFalse(dig.IsDigging);
            Assert.AreEqual(10f, dig.TimeLeft, 0.0001f);
        }

        [Test]
        public void Antlion_ItsShieldStaysDownWhileItIsHeldDown()
        {
            var shield = new EnemyShield(250.0, 3f, 40.0);
            Assert.IsTrue(shield.IsUp);

            AntlionDig.HoldDown(shield);
            Assert.IsFalse(shield.IsUp);
            Assert.AreEqual(100.0, shield.Soak(100.0), 0.0001, "A hit during the dig is not soaked.");

            shield.Tick(2.9f);
            AntlionDig.HoldDown(shield);
            shield.Tick(2.9f);
            Assert.IsFalse(shield.IsUp, "Holding it down restarts the regrow wait.");

            shield.Tick(3.5f);
            Assert.IsTrue(shield.IsUp, "Left alone it grows back.");
            AntlionDig.HoldDown(null);
        }

        // ---- Moon Queen: Full Moon and New Moon -------------------------------------------------

        [Test]
        public void MoonQueen_SwapsPhase_TwelveSecondsFull_FourNew()
        {
            var cycle = new MoonPhaseCycle(12f, 4f);
            Assert.AreEqual(MoonPhase.FullMoon, cycle.Phase);
            Assert.IsFalse(cycle.Tick(6f));
            Assert.AreEqual(0.5f, cycle.Progress, 0.0001f);
            Assert.IsTrue(cycle.Tick(6f));
            Assert.AreEqual(MoonPhase.NewMoon, cycle.Phase);
            Assert.AreEqual(1, cycle.NewMoons);
            Assert.IsFalse(cycle.Tick(3.9f));
            Assert.IsTrue(cycle.Tick(0.2f));
            Assert.AreEqual(MoonPhase.FullMoon, cycle.Phase);
            Assert.AreEqual(1, cycle.NewMoons);
        }

        [Test]
        public void MoonQueen_FullMoonHurriesBugsNearHer_OnceEach_AndLetsThemGo()
        {
            Assert.IsTrue(MoonPhaseCycle.Hastens(false, true, 3f, 0f, 3f));
            Assert.IsFalse(MoonPhaseCycle.Hastens(true, true, 0f, 0f, 3f), "Never herself.");
            Assert.IsFalse(MoonPhaseCycle.Hastens(false, false, 1f, 0f, 3f));
            Assert.IsFalse(MoonPhaseCycle.Hastens(false, true, 3.1f, 0f, 3f));

            var queen = Make<MoonQueenBoss>("Moon Queen");
            var near = Make<BasicEnemy>("Near", new Vector3(2f, 0f, 0f));
            var far = Make<BasicEnemy>("Far", new Vector3(5f, 0f, 0f));
            near.MoveSpeed = 2f;
            far.MoveSpeed = 2f;
            float queenSpeed = queen.MoveSpeed;
            var all = new List<BasicEnemy> { queen, near, far };

            queen.RefreshHurried(all);
            queen.RefreshHurried(all);

            Assert.AreEqual(2.6f, near.MoveSpeed, 0.0001f, "30% faster, once.");
            Assert.AreEqual(2f, far.MoveSpeed, 0.0001f);
            Assert.AreEqual(queenSpeed, queen.MoveSpeed, 0.0001f);

            near.transform.position = new Vector3(6f, 0f, 0f);
            far.transform.position = new Vector3(1f, 0f, 0f);
            queen.RefreshHurried(all);
            Assert.AreEqual(2f, near.MoveSpeed, 0.0001f, "It left her reach.");
            Assert.AreEqual(2.6f, far.MoveSpeed, 0.0001f);

            queen.ReleaseHurried();
            Assert.AreEqual(2f, far.MoveSpeed, 0.0001f);
            Assert.AreEqual(0, queen.Hurried.Count);
        }

        [Test]
        public void RhinoShield_PoisonGetsPast_DirectHitsAreSoaked([Values(typeof(RhinoBeetleEnemy), typeof(AntlionBoss), typeof(MoonQueenBoss))] System.Type type)
        {
            var go = new GameObject(type.Name);
            _made.Add(go);
            var rhino = (RhinoBeetleEnemy)go.AddComponent(type);
            rhino.SetMaxHealth(200.0, resetCurrentHealth: true);
            // Awake does not run in EditMode: build the shield as it would (40 by default).
            typeof(RhinoBeetleEnemy).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(rhino, null);
            rhino.SetMaxHealth(200.0, resetCurrentHealth: true);
            Assert.IsTrue(rhino.Shield.IsUp);
            double shield = rhino.Shield.Current;

            rhino.TakeDamage(new DamageInfo(10f, null, Vector2.zero, DamageType.Poison));
            Assert.AreEqual(190.0, rhino.CurrentHealth, 0.0001, "A poison tick reaches its health.");
            Assert.AreEqual(shield, rhino.Shield.Current, 0.0001, "and leaves the shield as it was.");

            // The way every damage-over-time tick arrives.
            rhino.ApplyStatusEffect(new StatusEffectData { EffectName = "Venom", Duration = 3f, DamagePerTick = 5f, TickInterval = 1f });
            rhino.UpdateStatusEffects(1.01f);
            Assert.AreEqual(185.0, rhino.CurrentHealth, 0.0001, "A status effect's tick gets past too.");

            rhino.TakeDamage(new DamageInfo(10f, null, Vector2.zero, DamageType.Physical));
            Assert.AreEqual(185.0, rhino.CurrentHealth, 0.0001, "A direct hit is soaked.");
            Assert.AreEqual(shield - 10.0, rhino.Shield.Current, 0.0001);
            rhino.TakeDamage(10.0);
            Assert.AreEqual(shield - 20.0, rhino.Shield.Current, 0.0001, "A plain-number hit is soaked too.");
        }

        [Test]
        public void SpeedBoost_KeepsTheSpeedUnderneath()
        {
            var bug = Make<BasicEnemy>("Bug");
            bug.MoveSpeed = 2f;
            Assert.AreEqual(2f, SpeedBoost.BaseSpeed(bug), 0.0001f, "No boost yet.");

            SpeedBoost.Apply(bug, 1.3f);
            SpeedBoost.Apply(bug, 2f);
            Assert.AreEqual(5.2f, bug.MoveSpeed, 0.0001f);
            Assert.AreEqual(2f, SpeedBoost.BaseSpeed(bug), 0.0001f);

            SpeedBoost.Remove(bug, 2f);
            Assert.AreEqual(2.6f, bug.MoveSpeed, 0.0001f);
            Assert.AreEqual(2f, SpeedBoost.BaseSpeed(bug), 0.0001f);
            SpeedBoost.Remove(bug, 1.3f);
            Assert.AreEqual(2f, bug.MoveSpeed, 0.0001f);
            Assert.AreEqual(1f, bug.GetComponent<SpeedBoost>().Factor, 0.0001f);
            Assert.AreEqual(0f, SpeedBoost.BaseSpeed(null));
        }

        [Test]
        public void MoonQueen_ACentipedeSplittingWhileHurried_GivesItsChildrenItsOwnSpeed()
        {
            var queen = Make<MoonQueenBoss>("Moon Queen");
            var centipede = Make<CentipedeEnemy>("Centipede", new Vector3(1f, 0f, 0f));
            centipede.SetMaxHealth(20.0, resetCurrentHealth: true);
            centipede.MoveSpeed = 2f;
            centipede.SplitsRemaining = 1;

            queen.RefreshHurried(new List<BasicEnemy> { queen, centipede });
            Assert.AreEqual(2.6f, centipede.MoveSpeed, 0.0001f, "Hurried.");

            List<CentipedeEnemy> children = centipede.Split();
            foreach (CentipedeEnemy child in children)
            {
                _made.Add(child.gameObject);
            }

            Assert.AreEqual(2, children.Count);
            foreach (CentipedeEnemy child in children)
            {
                Assert.AreEqual(2f, child.MoveSpeed, 0.0001f, "A child walks at its parent's own speed, without the haste.");
                Assert.AreEqual(2f, SpeedBoost.BaseSpeed(child), 0.0001f, "A copy carries no boost of its own.");
            }

            queen.ReleaseHurried();
            Assert.AreEqual(2f, centipede.MoveSpeed, 0.0001f);
        }

        [Test]
        public void Spawner_SummonsGetTheFightsHealthFactor_AndTheChampionStaysLast()
        {
            var champion = Make<BasicEnemy>("Champion prefab");
            champion.SetMaxHealth(10.0, resetCurrentHealth: true);
            BeginMapFight(boss: true, champion: champion.gameObject);

            var spawner = Make<EnemySpawner>("Spawner");
            // Its Start takes the fight's waves and health factor, as in a level.
            typeof(EnemySpawner).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(spawner, null);
            Assert.AreEqual(2f, spawner.MapHealthFactor, 1e-5f);

            var summon = Make<BasicEnemy>("Moon Ant");
            summon.SetMaxHealth(10.0, resetCurrentHealth: true);
            spawner.TrackSummonedEnemy(summon.gameObject);
            Assert.AreEqual(20.0, summon.MaxHealth, 0.0001, "The fight's 2x, not the champion's 6x.");
            Assert.AreEqual(20.0, summon.CurrentHealth, 0.0001);
            Assert.AreEqual(1, spawner.LivingEnemyCount, "It is counted.");

            spawner.TrackSummonedEnemy(summon.gameObject);
            Assert.AreEqual(20.0, summon.MaxHealth, 0.0001, "Tracked twice, scaled once.");
            Assert.AreEqual(1, spawner.LivingEnemyCount);

            GameObject spawned = spawner.SpawnEnemy(champion.gameObject);
            _made.Add(spawned);
            Assert.AreEqual(60.0, spawned.GetComponent<BasicEnemy>().MaxHealth, 0.0001,
                "The summon took no spawn slot: the wave's last enemy is still the champion, at 2x then 3x.");
        }

        // ---- The boss bar -----------------------------------------------------------------------

        [Test]
        public void EveryBossNamesItselfForTheBar()
        {
            IBossBarSource stag = Make<StagBeetleBoss>("Stag");
            IBossBarSource toad = Make<MarshToadBoss>("Toad");
            IBossBarSource antlion = Make<AntlionBoss>("Antlion");
            IBossBarSource moon = Make<MoonQueenBoss>("Moon");
            IBossBarSource mantis = Make<QueenMantisBoss>("Mantis");

            Assert.AreEqual(BossStrings.StagBeetle, stag.BossName);
            Assert.AreEqual(BossStrings.MarshToad, toad.BossName);
            Assert.AreEqual(BossStrings.Antlion, antlion.BossName);
            Assert.AreEqual(BossStrings.MoonQueen, moon.BossName);
            Assert.AreEqual(BossStrings.QueenMantis, mantis.BossName);
            foreach (IBossBarSource boss in new[] { stag, toad, antlion, moon })
            {
                Assert.IsNotEmpty(boss.PhaseText);
            }
        }

        [Test]
        public void BossBars_TellsTheBarWhoAppearedAndLeft()
        {
            IBossBarSource stag = Make<StagBeetleBoss>("Stag");
            IBossBarSource seen = null, left = null;
            System.Action<IBossBarSource> onAppeared = boss => seen = boss;
            System.Action<IBossBarSource> onGone = boss => left = boss;
            BossBars.Appeared += onAppeared;
            BossBars.Gone += onGone;
            try
            {
                BossBars.Add(stag);
                BossBars.Add(stag);
                Assert.AreSame(stag, seen);
                Assert.AreEqual(1, BossBars.Live.Count, "Added once.");

                BossBars.Remove(stag);
                Assert.AreSame(stag, left);
                Assert.AreEqual(0, BossBars.Live.Count);
            }
            finally
            {
                BossBars.Appeared -= onAppeared;
                BossBars.Gone -= onGone;
                BossBars.Remove(stag);
            }
        }
    }
}
