#if UNITY_EDITOR
using System.Collections;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The six towers that fill the rosters (12-10) at work on a bare road, and the small hooks they
    /// use: a burning death bursts beside an Ash Raider, a Hearth Drummer makes a Fire tower's hits burn,
    /// an Oak Doorkeeper's barricade holds three bugs and lets a flyer by, a Mallet Drummer lengthens a
    /// reach, a Sabre Soldier's soldier marches down the road and bites, and a Gas Sapper's mark turns
    /// an Army tower on the toughest bug. Real prefabs, real enemies; waits are on the game clock.
    /// </summary>
    public class SixTowerPlayTests
    {
        private const string Prefabs = "Assets/_Game/Features/Towers/Prefabs/";
        private const string Data = "Assets/_Game/Features/Towers/Data/";

        private readonly BetaEnemiesTestKit _kit = new BetaEnemiesTestKit();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return _kit.SetUp("SixTowerPlayTests", 1f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return _kit.TearDown();
        }

        // ---- Hooks ----------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator AMarkedBug_TakesMoreFromEveryHit_UntilTheMarkRunsOut()
        {
            BasicEnemy bug = Held("Enemy_Basic", 5f, 1000);
            yield return null;
            Assert.That(bug.IsMarked, Is.False);
            bug.Mark(1.5f, 1f);
            Assert.That(bug.IsMarked, Is.True);
            Assert.That(bug.MarkFactor, Is.EqualTo(1.5f));
            bug.TakeDamage(10.0);
            Assert.That(bug.MaxHealth - bug.CurrentHealth, Is.EqualTo(15.0).Within(1e-6));

            yield return BetaEnemiesTestKit.WaitSeconds(1.2f);
            Assert.That(bug.IsMarked, Is.False);
            double before = bug.CurrentHealth;
            bug.TakeDamage(10.0);
            Assert.That(before - bug.CurrentHealth, Is.EqualTo(10.0).Within(1e-6), "The mark ran out.");
        }

        [UnityTest]
        public IEnumerator ADyingBug_IsAnnounced_WhileItsStatusCanStillBeRead()
        {
            BasicEnemy bug = Held("Enemy_Basic", 5f, 50);
            yield return null;
            Burn.Ignite(bug, 2f, 10f, null, 0.1f);
            int heard = 0;
            bool burning = false;
            System.Action<BasicEnemy> onDying = dying =>
            {
                heard++;
                burning = dying == bug && Burn.IsBurning(dying);
            };
            BasicEnemy.OnAnyDying += onDying;
            try
            {
                bug.TakeDamage(1000.0);
            }
            finally
            {
                BasicEnemy.OnAnyDying -= onDying;
            }

            Assert.That(heard, Is.EqualTo(1));
            Assert.That(burning, Is.True, "The burn was already cleared when the death was announced.");
        }

        [UnityTest]
        public IEnumerator ACoolerBurn_DoesNotPutOutAHotterOne()
        {
            BasicEnemy bug = Held("Enemy_Basic", 5f, 1000);
            yield return null;
            Burn.Ignite(bug, 10f, 3f, null, 0.1f);
            Burn.Ignite(bug, 2f, 1f, null, 0.1f);
            Assert.That(bug.TryGetStatusEffect(Burn.EffectName, out StatusEffectData burn, out float left), Is.True);
            Assert.That(burn.DamagePerTick / burn.SafeTickInterval, Is.EqualTo(10f).Within(1e-4f));
            Assert.That(left, Is.GreaterThan(2f));
        }

        // ---- Fire -----------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator AshRaider_ABurningBugItBites_BurstsWhenItDies_AndLightsItsNeighbour()
        {
            // First along the road is the raider's target; the neighbour is within the burst.
            BasicEnemy doomed = Held("Enemy_Basic", 5f, 20);
            BasicEnemy neighbour = Held("Enemy_Basic", 4.4f, 1000);
            yield return null;
            Burn.Ignite(doomed, 0.5f, 30f, null, 0.1f);
            Tower raider = Build("AshRaider", new Vector2(5f, 1f));
            AshBurst burst = raider.GetComponent<AshBurst>();

            yield return BetaEnemiesTestKit.WaitUntil(() => burst.Bursts > 0, 6f);
            Assert.That(burst.Bursts, Is.EqualTo(1), "The burning bug died without a burst.");
            Assert.That(doomed == null || doomed.IsDead, Is.True);
            Assert.That(neighbour.MaxHealth - neighbour.CurrentHealth, Is.GreaterThanOrEqualTo(burst.BurstDamage - 1e-4), "The burst missed the bug beside it.");
            Assert.That(Burn.IsBurning(neighbour), Is.True, "The burst set nothing burning.");
        }

        [UnityTest]
        public IEnumerator AshRaider_ABugThatDoesNotBurn_DiesQuietly()
        {
            BasicEnemy doomed = Held("Enemy_Basic", 5f, 12);
            BasicEnemy neighbour = Held("Enemy_Basic", 4.4f, 1000);
            Tower raider = Build("AshRaider", new Vector2(5f, 1f));
            AshBurst burst = raider.GetComponent<AshBurst>();

            yield return BetaEnemiesTestKit.WaitUntil(() => doomed == null || doomed.IsDead, 6f);
            yield return null;
            yield return null;
            Assert.That(burst.Bursts, Is.EqualTo(0));
            Assert.That(Burn.IsBurning(neighbour), Is.False);
        }

        [UnityTest]
        public IEnumerator HearthDrummer_MakesAFireTowersHitsBurn_AndLeavesOtherKingdomsAlone()
        {
            BasicEnemy bug = Held("Enemy_Basic", 5f, 5000);
            Tower brewer = Build("FireAnt", new Vector2(5f, 1f));
            Tower stranger = Build("Ant", new Vector2(5f, -1f));

            // Alone, neither sets a burn.
            yield return BetaEnemiesTestKit.WaitUntil(() => bug.CurrentHealth < bug.MaxHealth, 3f);
            yield return BetaEnemiesTestKit.WaitSeconds(0.6f);
            Assert.That(Burn.IsBurning(bug), Is.False, "The test needs towers that do not burn on their own.");

            Tower drummer = Build("HearthDrummer", new Vector2(5f, 2.5f));
            HearthDrum drum = drummer.GetComponent<HearthDrum>();
            yield return BetaEnemiesTestKit.WaitUntil(() => Burn.IsBurning(bug), 3f);

            Assert.That(drum.KindledCount, Is.EqualTo(1), "Only the Fire tower is kindled.");
            Assert.That(Burn.IsBurning(bug), Is.True, "The kindled tower's hits set no burn.");
            Assert.That(TowerBadge.IsShown(brewer, HearthDrum.BadgeKind), Is.True, "The kindled tower shows it.");
            Assert.That(TowerBadge.IsShown(stranger, HearthDrum.BadgeKind), Is.False);
            Assert.That(bug.TryGetStatusEffect(Burn.EffectName, out StatusEffectData burn, out _), Is.True);
            Assert.That(burn.DamagePerTick / burn.SafeTickInterval, Is.EqualTo(brewer.Damage * drum.Share).Within(1e-3f));

            // The drummer goes; the tower's hits stop kindling.
            Object.Destroy(drummer.gameObject);
            yield return BetaEnemiesTestKit.WaitSeconds(3.2f);
            Assert.That(Burn.IsBurning(bug), Is.False, "The burn went on after the drummer left.");
        }

        // ---- Carpenter ------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator OakDoorkeeper_ABarricadeHoldsThreeBugs_ThenBreaks_AndAFlyerPasses()
        {
            Tower oak = Build("OakDoorkeeper", new Vector2(8f, 1f));
            BarricadeLayer layer = oak.GetComponent<BarricadeLayer>();
            yield return BetaEnemiesTestKit.WaitUntil(() => layer.Standing.Count > 0, 2f);
            Assert.That(layer.Standing.Count, Is.EqualTo(1), "The Doorkeeper laid no barricade.");
            Barricade barricade = layer.Standing[0];
            Assert.That(Mathf.Abs(barricade.transform.position.y), Is.LessThan(0.01f), "The barricade is not on the road.");
            // Since FX4 (12-10) it is one picture (three stakes across the road), not code-drawn timbers.
            SpriteRenderer wall = barricade.GetComponent<SpriteRenderer>();
            Assert.That(wall != null && wall.sprite != null, Is.True, "The barricade must be seen.");
            Sprite whole = wall.sprite;

            // Three walkers and a flyer set off just short of it.
            float x = barricade.transform.position.x;
            var walkers = new BasicEnemy[3];
            for (int i = 0; i < walkers.Length; i++)
            {
                walkers[i] = _kit.Spawn<BasicEnemy>("Enemy_Basic", x - 1f);
                walkers[i].SetMaxHealth(1000);
            }

            BasicEnemy wasp = _kit.Spawn<BasicEnemy>("Enemy_Wasp", x - 1f);
            wasp.SetMaxHealth(1000);

            yield return BetaEnemiesTestKit.WaitUntil(() => barricade != null && barricade.HeldCount == 3, 8f);
            Assert.That(barricade != null && barricade.HeldCount == 3, Is.True, "The barricade did not hold three bugs.");
            Assert.That(wall.sprite, Is.Not.SameAs(whole), "Its picture shows the places taken.");
            foreach (BasicEnemy walker in walkers)
            {
                Assert.That(walker.SpeedMultiplier, Is.EqualTo(0f).Within(1e-4f), "A held bug stands still.");
            }

            BasicEnemy late = _kit.Spawn<BasicEnemy>("Enemy_Basic", x - 0.5f);
            late.SetMaxHealth(1000);
            yield return BetaEnemiesTestKit.WaitUntil(() => barricade == null, 4f);
            Assert.That(barricade == null, Is.True, "The barricade never broke.");
            Assert.That(wasp.SpeedMultiplier, Is.GreaterThan(0.5f), "The flyer was held.");
            Assert.That(wasp.transform.position.x, Is.GreaterThan(x), "The flyer did not pass.");
            Assert.That(late.CurrentHealth, Is.EqualTo(late.MaxHealth), "The fourth bug walks past a full barricade.");
            Assert.That(late.transform.position.x, Is.GreaterThan(x));
            foreach (BasicEnemy walker in walkers)
            {
                Assert.That(walker.MaxHealth - walker.CurrentHealth, Is.EqualTo((double)oak.Damage).Within(1e-4), "The splinters carry the tower's damage.");
            }

            yield return BetaEnemiesTestKit.WaitSeconds(0.3f);
            Assert.That(walkers[0].SpeedMultiplier, Is.GreaterThan(0.5f), "The bugs walk on once it breaks.");
        }

        [UnityTest]
        public IEnumerator MalletDrummer_TowersInItsRingReachFurther_ButNotAnotherDrummer()
        {
            Tower ant = Build("TrapJawAnt", new Vector2(5f, 1f));
            float plain = ant.Range;
            Tower far = Build("TrapJawAnt", new Vector2(15f, 1f));
            Tower drummer = Build("MalletDrummer", new Vector2(5f, 2.5f));
            Tower second = Build("MalletDrummer", new Vector2(6f, 2.5f));
            float drummerRange = drummer.Range;

            yield return BetaEnemiesTestKit.WaitUntil(() => ant.IsScaffolded, 1f);
            Assert.That(ant.IsScaffolded, Is.True, "The drum reached nothing.");
            Assert.That(ant.Range, Is.EqualTo(plain * 1.15f).Within(1e-3f));
            Assert.That(TowerBadge.IsShown(ant, ScaffoldAura.BadgeKind), Is.True, "The scaffolded tower shows it.");
            Assert.That(far.IsScaffolded, Is.False, "A tower outside the ring was scaffolded.");
            Assert.That(second.IsScaffolded, Is.False, "One drummer lengthened another's reach.");
            Assert.That(drummer.Range, Is.EqualTo(drummerRange).Within(1e-4f));

            // It lasts across the beats, and ends when the drummers go.
            yield return BetaEnemiesTestKit.WaitSeconds(4.5f);
            Assert.That(ant.IsScaffolded, Is.True, "The scaffold dropped between two beats.");
            Object.Destroy(drummer.gameObject);
            Object.Destroy(second.gameObject);
            yield return BetaEnemiesTestKit.WaitSeconds(3f);
            Assert.That(ant.IsScaffolded, Is.False);
            Assert.That(ant.Range, Is.EqualTo(plain).Within(1e-4f));
        }

        // ---- Army -----------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator SabreSoldier_ASoldierMarchesDownTheRoad_BitesTheFirstBug_ThenTheNextMarches()
        {
            Tower sabre = Build("SabreSoldier", new Vector2(10f, 1f));
            SoldierPost post = sabre.GetComponent<SoldierPost>();
            yield return BetaEnemiesTestKit.WaitSeconds(0.5f);
            Assert.That(post.Sent, Is.EqualTo(0), "Nobody marches at an empty road.");

            // Out of the tower's own reach, down the road toward where the bugs come from.
            BasicEnemy bug = Held("Enemy_Basic", 6f, 1000);
            BasicEnemy wasp = Held("Enemy_Wasp", 8f, 1000);
            yield return BetaEnemiesTestKit.WaitUntil(() => post.Sent == 1, 1f);
            Assert.That(post.Sent, Is.EqualTo(1));
            MarchingSoldier soldier = post.Soldier;
            Assert.That(soldier, Is.Not.Null);
            Assert.That(soldier.transform.position.x, Is.EqualTo(10f).Within(0.2f), "The soldier starts at the road beside its post.");
            Assert.That(Mathf.Abs(soldier.transform.position.y), Is.LessThan(0.01f));

            yield return BetaEnemiesTestKit.WaitUntil(() => bug.CurrentHealth < bug.MaxHealth, 4f);
            Assert.That(bug.MaxHealth - bug.CurrentHealth, Is.EqualTo(50.0).Within(1e-4), "The soldier bites with the tower's damage.");
            Assert.That(wasp.CurrentHealth, Is.EqualTo(wasp.MaxHealth), "The soldier bit a flyer.");
            yield return null;
            Assert.That(soldier == null, Is.True, "A soldier is spent with its bite.");
            Assert.That(post.Sent, Is.EqualTo(1), "The next soldier waits for the cooldown.");

            yield return BetaEnemiesTestKit.WaitUntil(() => post.Sent == 2, 4.5f);
            Assert.That(post.Sent, Is.EqualTo(2), "No second soldier marched.");
        }

        [UnityTest]
        public IEnumerator GasSapper_MarksTheToughestBug_AndArmyTowersTurnOnIt()
        {
            // The rifle's own order (First) would take the weak bug: it is further along the road.
            BasicEnemy weak = Held("Enemy_Basic", 6f, 200);
            BasicEnemy tough = Held("Enemy_Basic", 5f, 5000);
            Tower sapper = Build("GasSapper", new Vector2(5.5f, 2f));
            GasMark mark = sapper.GetComponent<GasMark>();
            yield return BetaEnemiesTestKit.WaitUntil(() => mark.Marked != null, 1.5f);
            Assert.That(mark.Marked, Is.SameAs(tough), "The sapper marked the wrong bug.");
            Assert.That(tough.IsMarked, Is.True);
            Assert.That(tough.MarkFactor, Is.EqualTo(1.4f).Within(1e-5f));
            Assert.That(Overlay(tough, GasMark.OverlayKind), Is.True, "The marked bug shows it.");
            Assert.That(weak.IsMarked, Is.False);

            Tower rifle = Build("BulletAnt", new Vector2(5.5f, 1.5f));
            Tower stranger = Build("EmberGuard", new Vector2(4.5f, -1f));
            // The order reaches a new tower with the sapper's next beat; a shot already in the air still lands.
            yield return BetaEnemiesTestKit.WaitUntil(() => rifle.FocusTarget == tough, 1.5f);
            yield return BetaEnemiesTestKit.WaitSeconds(0.6f);
            double weakBefore = weak.CurrentHealth;
            yield return BetaEnemiesTestKit.WaitUntil(() => tough.CurrentHealth < tough.MaxHealth, 4f);
            yield return BetaEnemiesTestKit.WaitSeconds(2.5f);

            Assert.That(rifle.FocusTarget, Is.SameAs(tough), "The Army tower was not told of the mark.");
            Assert.That(stranger.FocusTarget, Is.Null, "A tower of another kingdom follows the mark.");
            Assert.That(TowerBadge.IsShown(rifle, GasMark.BadgeKind), Is.True, "The tower following the mark shows it.");
            Assert.That(weak.CurrentHealth, Is.EqualTo(weakBefore), "The rifle kept to its own order.");
            double lost = tough.MaxHealth - tough.CurrentHealth;
            Assert.That(lost, Is.GreaterThanOrEqualTo(rifle.Damage * 1.4 - 1e-4), "A hit on the marked bug does two fifths more.");

            // The sapper goes: the mark and the order run out.
            Object.Destroy(sapper.gameObject);
            yield return BetaEnemiesTestKit.WaitSeconds(2f);
            Assert.That(tough.IsMarked, Is.False);
            Assert.That(rifle.FocusTarget, Is.Null);
        }

        // ---- Helpers --------------------------------------------------------------------------------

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
    }
}
#endif
