using HoldTheHill.Core.Stats;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.SkillTree;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The five fixes from the 12-11 audit of the three-kingdom build: the throne before any map fight with no
    /// kingdom, one burn rule for every burn, support strength free of global damage effects, a nail that
    /// reaches as far as its tower, and no second first-win amber by changing start.
    /// </summary>
    public class AuditFixesTests
    {
        private GameObject _enemyObject;
        private BasicEnemy _enemy;

        [SetUp]
        public void SetUp()
        {
            _enemyObject = new GameObject("AuditEnemy");
            _enemy = _enemyObject.AddComponent<BasicEnemy>();
            _enemy.SetMaxHealth(_enemy.MaxHealth, resetCurrentHealth: true); // EditMode runs no Awake
        }

        [TearDown]
        public void TearDown()
        {
            Stats.Remove("audit-test");
            if (_enemyObject != null)
            {
                Object.DestroyImmediate(_enemyObject);
            }
        }

        private float BurnPerSecond()
        {
            Assert.IsTrue(_enemy.TryGetStatusEffect(Burn.EffectName, out var burn, out _), "the bug burns");
            return burn.DamagePerTick / burn.SafeTickInterval;
        }

        // ---- 1: the throne before a map fight -----------------------------------------------------

        [Test]
        public void AMapFightPastBootCamp_NeedsAKingdom_BootCampDoesNot()
        {
            Assert.IsTrue(CampaignSession.NeedsKingdom(kingdomChosen: false, bootCampFight: false), "wedge 5 with no kingdom: the throne first");
            Assert.IsFalse(CampaignSession.NeedsKingdom(kingdomChosen: false, bootCampFight: true), "Boot Camp's lessons need no kingdom");
            Assert.IsFalse(CampaignSession.NeedsKingdom(kingdomChosen: true, bootCampFight: false), "a chosen kingdom fights on");
        }

        // ---- 2: one burn rule --------------------------------------------------------------------

        [Test]
        public void Wildfire_NeverCoolsAHotterBurn()
        {
            Burn.Set(_enemy, 20f, 3f);
            BurnOnHit.Ignite(_enemy);
            Assert.That(BurnPerSecond(), Is.EqualTo(20f).Within(1e-4f));
        }

        [Test]
        public void Wildfire_StillLightsABugThatIsNotBurning()
        {
            BurnOnHit.Ignite(_enemy);
            Assert.That(BurnPerSecond(), Is.EqualTo(BurnOnHit.DamagePerSecond).Within(1e-4f));
        }

        [Test]
        public void MagmaPool_NeverCoolsAHotterBurn_ButLightsACoolOne()
        {
            var poolObject = new GameObject("AuditPool");
            var coolObject = new GameObject("AuditCoolEnemy");
            try
            {
                PoolProbe pool = poolObject.AddComponent<PoolProbe>();
                Burn.Set(_enemy, 20f, 3f);
                pool.TickOn(_enemy);
                Assert.That(BurnPerSecond(), Is.EqualTo(20f).Within(1e-4f), "a hot tower burn stays hot in the pool");

                BasicEnemy cool = coolObject.AddComponent<BasicEnemy>();
                cool.SetMaxHealth(cool.MaxHealth, resetCurrentHealth: true);
                pool.TickOn(cool);
                Assert.IsTrue(cool.TryGetStatusEffect(Burn.EffectName, out var burn, out _), "the pool lights a bug that is not burning");
                Assert.That(burn.DamagePerTick / burn.SafeTickInterval, Is.EqualTo(pool.BurnPerSecond).Within(1e-4f));
            }
            finally
            {
                Object.DestroyImmediate(poolObject);
                Object.DestroyImmediate(coolObject);
            }
        }

        private class PoolProbe : FirePool
        {
            public void TickOn(BasicEnemy enemy) => ApplyTick(enemy, TickEffect());
        }

        // ---- 3: support strength -----------------------------------------------------------------

        [Test]
        public void GetForTower_LeavesOutEffectsOnEveryTower()
        {
            var book = new StatBook();
            book.Set("a", new[]
            {
                new StatModifier(StatId.TowerDamage, ModOp.Percent, 20f),               // every tower
                new StatModifier(StatId.TowerDamage, ModOp.Add, 5f, "MatabeleAnt"),     // War Drum style
                new StatModifier(StatId.TowerDamage, ModOp.Add, 7f, "FireAnt"),         // another tower's
            });
            Assert.That(book.GetForTower(StatId.TowerDamage, 20f, "MatabeleAnt"), Is.EqualTo(25f).Within(1e-4f));
            Assert.That(book.Get(StatId.TowerDamage, 20f, "MatabeleAnt"), Is.EqualTo(30f).Within(1e-4f), "attacks still get everything");
        }

        [Test]
        public void SupportStrength_IgnoresAGlobalDamageBonus()
        {
            var towerObject = new GameObject("AuditTower");
            try
            {
                Tower tower = towerObject.AddComponent<Tower>();
                float before = tower.SupportStrength;
                Stats.Set("audit-test", new[] { new StatModifier(StatId.TowerDamage, ModOp.Percent, 20f) });
                Assert.That(tower.Damage, Is.EqualTo(before * 1.2f).Within(1e-3f), "the bonus makes attacks hit harder");
                Assert.That(tower.SupportStrength, Is.EqualTo(before).Within(1e-4f), "and leaves a helper's strength alone");
            }
            finally
            {
                Object.DestroyImmediate(towerObject);
            }
        }

        // ---- 4: the nail's reach ------------------------------------------------------------------

        [Test]
        public void PierceReach_FollowsTheTowersRange_NeverShorterThanAuthored()
        {
            Assert.That(Projectile.PierceReach(4f, 3f, 0.2f), Is.EqualTo(4f), "a plain Lancer: the authored length");
            Assert.That(Projectile.PierceReach(4f, 4.5f, 0.2f), Is.EqualTo(4.7f).Within(1e-4f), "a scaffolded level 3 Lancer: past its reach");
        }

        // ---- The player opens full screen ----------------------------------------------------------

        [Test]
        public void ScreenStart_ForcesFullScreen_OnlyInAPlayerWithNoSizeAsked()
        {
            Assert.IsTrue(HoldTheHill.Core.ScreenStart.ShouldForce(false, false, new[] { "HoldTheHill.exe" }), "a plain launch: full screen, native size");
            Assert.IsFalse(HoldTheHill.Core.ScreenStart.ShouldForce(false, false, new[] { "HoldTheHill.exe", "-screen-fullscreen", "0" }), "a windowed capture run keeps its window");
            Assert.IsFalse(HoldTheHill.Core.ScreenStart.ShouldForce(true, false, new string[0]), "the Editor is left alone");
            Assert.IsFalse(HoldTheHill.Core.ScreenStart.ShouldForce(false, true, new string[0]), "batch runs are left alone");
        }

        // ---- 5: Change start ----------------------------------------------------------------------

        [Test]
        public void ChangeStart_OnlyUntilAFightPastBootCampIsWon()
        {
            var start = new HexCoord(0, 0);
            var state = new CampaignState { Version = CampaignState.CurrentVersion };
            Assert.IsFalse(CampaignRules.CanChangeStart(state), "no start yet");

            state.ChooseStart(start);
            Assert.IsTrue(CampaignRules.CanChangeStart(state));
            state.RecordWedge(start, CampaignRules.BootCampLevels.Length);
            Assert.IsTrue(CampaignRules.CanChangeStart(state), "all of Boot Camp won: still free to move");
            state.RecordWedge(start, CampaignRules.BootCampLevels.Length + 1);
            Assert.IsFalse(CampaignRules.CanChangeStart(state), "wedge 5 won and paid: the start is fixed");
        }
    }
}
