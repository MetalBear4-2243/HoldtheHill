using System.Collections.Generic;
using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The rules of the six towers that fill the Fire, Carpenter and Army rosters (12-10): the Ash
    /// Raider's burst, the Hearth Drummer's kindling, the Oak Doorkeeper's barricade, the Mallet Drummer's
    /// scaffold, the Sabre Soldier's march and the Gas Sapper's mark; the road geometry two of them walk;
    /// and the free build keyed to a kingdom's first tower. Their numbers are checked with the other
    /// roster towers in <see cref="RosterTowerRulesTests"/>.
    /// </summary>
    public class SixTowerRulesTests
    {
        private const string Prefabs = "Assets/_Game/Features/Towers/Prefabs/";
        private const string Data = "Assets/_Game/Features/Towers/Data/";
        private const string RosterPath = "Assets/_Game/Features/Kingdoms/Data/KingdomRoster.asset";

        // ---- Rules ----------------------------------------------------------------------------------

        [Test]
        public void AshBurst_GoesOffOnlyOnABurningDeath_TheRaiderBitOrSaw()
        {
            Assert.That(AshBurst.ShouldBurst(burning: true, bittenInTime: true, inReach: false), Is.True);
            Assert.That(AshBurst.ShouldBurst(burning: true, bittenInTime: false, inReach: true), Is.True);
            Assert.That(AshBurst.ShouldBurst(burning: false, bittenInTime: true, inReach: true), Is.False, "No burn, no burst.");
            Assert.That(AshBurst.ShouldBurst(burning: true, bittenInTime: false, inReach: false), Is.False);
            Assert.That(AshBurst.DamageFor(6f, 2.5f), Is.EqualTo(15f).Within(1e-5f));
            Assert.That(AshBurst.DamageFor(11f, 2.5f), Is.GreaterThan(AshBurst.DamageFor(6f, 2.5f)), "The burst grows with the tower's levels.");
            Assert.That(AshBurst.DamageFor(-1f, 2.5f), Is.EqualTo(0f));
        }

        [Test]
        public void ABurn_IsNeverPutOutByACoolerOne()
        {
            Assert.That(Burn.Hotter(2f, 6f), Is.EqualTo(6f));
            Assert.That(Burn.Hotter(6f, 2f), Is.EqualTo(6f));
        }

        [Test]
        public void TheHearth_BurnsForAShareOfTheHittingTowersDamage()
        {
            Assert.That(HearthDrum.ShareFor(30f), Is.EqualTo(0.3f).Within(1e-6f));
            Assert.That(HearthDrum.ShareFor(50f), Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(HearthDrum.ShareFor(-5f), Is.EqualTo(0f));
        }

        [Test]
        public void ABarricade_StopsGroundBugs_NotBosses_NotFlyers_AndOnlyAFew()
        {
            Assert.That(Barricade.Stops(alive: true, flying: false, boss: false, held: 0, holds: 3), Is.True);
            Assert.That(Barricade.Stops(alive: true, flying: false, boss: false, held: 2, holds: 3), Is.True);
            Assert.That(Barricade.Stops(alive: true, flying: false, boss: false, held: 3, holds: 3), Is.False, "The fourth bug walks past.");
            Assert.That(Barricade.Stops(alive: true, flying: true, boss: false, held: 0, holds: 3), Is.False, "Flyers pass over.");
            Assert.That(Barricade.Stops(alive: true, flying: false, boss: true, held: 0, holds: 3), Is.False, "Bosses walk through.");
            Assert.That(Barricade.Stops(alive: false, flying: false, boss: false, held: 0, holds: 3), Is.False);

            StatusEffectData hold = Barricade.HoldEffect(2.5f);
            Assert.That(hold.EffectName, Is.EqualTo("Barricade"));
            Assert.That(hold.SlowMultiplier, Is.EqualTo(0f), "A held bug stands still.");
            Assert.That(hold.DamagePerTick, Is.EqualTo(0f), "The hold itself does no damage.");
            Assert.That(hold.Duration, Is.EqualTo(2.5f));
            Assert.That(hold.IsValid, Is.True);
        }

        [Test]
        public void AScaffold_LengthensReach_AndNeverShortensIt()
        {
            Assert.That(ScaffoldAura.FactorFor(15f), Is.EqualTo(1.15f).Within(1e-6f));
            Assert.That(ScaffoldAura.FactorFor(25f), Is.EqualTo(1.25f).Within(1e-6f));
            Assert.That(ScaffoldAura.FactorFor(-10f), Is.EqualTo(1f));
        }

        [Test]
        public void AScaffoldedTower_ReachesFurther_UntilTheScaffoldRunsOut()
        {
            var holder = new GameObject("Tower Test");
            try
            {
                Tower tower = holder.AddComponent<Tower>();
                float plain = tower.Range;
                Assert.That(tower.IsScaffolded, Is.False);
                tower.Scaffold(1.2f, 5f);
                Assert.That(tower.IsScaffolded, Is.True);
                Assert.That(tower.Range, Is.EqualTo(plain * 1.2f).Within(1e-4f));
                tower.Scaffold(1.1f, 5f);
                Assert.That(tower.Range, Is.EqualTo(plain * 1.2f).Within(1e-4f), "Scaffolds do not stack; the better one stays.");
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        [Test]
        public void TheMark_PicksTheToughestBug_AndKeepsTheOneItHas()
        {
            var health = new List<double> { 40, 300, 120 };
            Assert.That(GasMark.Toughest(health, -1), Is.EqualTo(1));
            Assert.That(GasMark.Toughest(health, 2), Is.EqualTo(2), "A marked bug stays marked while it is in range.");
            Assert.That(GasMark.Toughest(new List<double> { 50, 50 }, -1), Is.EqualTo(0), "A tie goes to the earlier bug.");
            Assert.That(GasMark.Toughest(new List<double>(), -1), Is.EqualTo(-1));
            Assert.That(GasMark.Toughest(health, 7), Is.EqualTo(1), "An index that is not a candidate keeps nothing.");
            Assert.That(GasMark.FactorFor(25f), Is.EqualTo(1.25f).Within(1e-6f));
            Assert.That(GasMark.FactorFor(-5f), Is.EqualTo(1f));
        }

        [Test]
        public void ATowerToldToTurnOnABug_TakesIt_WhenItIsInReach()
        {
            var candidates = new List<TargetPicker.Candidate>
            {
                new TargetPicker.Candidate { PathProgress = 9f, SqrDistance = 1f },
                new TargetPicker.Candidate { PathProgress = 2f, SqrDistance = 4f },
            };
            Assert.That(TargetPicker.Pick(candidates, TargetingPriority.First), Is.EqualTo(0));
            Assert.That(TargetPicker.PickWithFocus(candidates, TargetingPriority.First, 1), Is.EqualTo(1));
            Assert.That(TargetPicker.PickWithFocus(candidates, TargetingPriority.First, -1), Is.EqualTo(0), "No mark in reach: the tower's own order.");
            Assert.That(TargetPicker.PickWithFocus(candidates, TargetingPriority.First, 5), Is.EqualTo(0));
        }

        [Test]
        public void ASoldierMarches_WhenThePostIsReady_NoneIsOut_BugsAreAbout_AndTheRoadIsInReach()
        {
            Assert.That(SoldierPost.Sends(ready: true, soldierOut: false, bugsOnMap: 1, roadDistance: 1.2f, range: 2f), Is.True);
            Assert.That(SoldierPost.Sends(ready: false, soldierOut: false, bugsOnMap: 1, roadDistance: 1.2f, range: 2f), Is.False);
            Assert.That(SoldierPost.Sends(ready: true, soldierOut: true, bugsOnMap: 1, roadDistance: 1.2f, range: 2f), Is.False, "One soldier at a time.");
            Assert.That(SoldierPost.Sends(ready: true, soldierOut: false, bugsOnMap: 0, roadDistance: 1.2f, range: 2f), Is.False, "Nobody marches at an empty road.");
            Assert.That(SoldierPost.Sends(ready: true, soldierOut: false, bugsOnMap: 1, roadDistance: 2.5f, range: 2f), Is.False, "The road is out of reach.");
        }

        [Test]
        public void TheRoad_GivesItsNearestPoint_AndAWalkBackToItsStart()
        {
            // An L: right along y = 0, then up.
            var road = new List<Vector3> { new Vector3(0f, 0f), new Vector3(4f, 0f), new Vector3(4f, 3f) };

            Assert.That(RoadSpots.Nearest(road, new Vector3(1.5f, 1f), out Vector3 point, out int next, out float distance), Is.True);
            Assert.That(point.x, Is.EqualTo(1.5f).Within(1e-4f));
            Assert.That(point.y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(next, Is.EqualTo(1));
            Assert.That(distance, Is.EqualTo(1f).Within(1e-4f));

            Assert.That(RoadSpots.Nearest(road, new Vector3(5f, 2f), out point, out next, out _), Is.True);
            Assert.That(next, Is.EqualTo(2), "On the second stretch.");
            Assert.That(RoadSpots.Direction(road, next), Is.EqualTo(Vector3.up));

            // From (4, 2) back 3 units: 2 down to the corner, 1 along the first stretch.
            Vector3 at = RoadSpots.StepBack(road, new Vector3(4f, 2f), ref next, 3f, out bool atStart);
            Assert.That(at.x, Is.EqualTo(3f).Within(1e-4f));
            Assert.That(at.y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(next, Is.EqualTo(1));
            Assert.That(atStart, Is.False);

            at = RoadSpots.StepBack(road, at, ref next, 10f, out atStart);
            Assert.That(at, Is.EqualTo(road[0]), "The walk ends at the road's first point.");
            Assert.That(atStart, Is.True);

            Assert.That(RoadSpots.Nearest(new List<Vector3> { Vector3.zero }, Vector3.zero, out _, out _, out _), Is.False);

            var spots = new List<Vector3>();
            RoadSpots.Collect(road, new Vector3(2f, 0f), 1f, 0.5f, spots);
            Assert.That(spots.Count, Is.EqualTo(5), "x = 1, 1.5, 2, 2.5, 3.");
            RoadSpots.Collect(road, new Vector3(2f, 0f), 2f, 0.5f, spots);
            Assert.That(spots.Count, Is.GreaterThan(5), "A longer reach takes in more road.");
        }

        [Test]
        public void TheFreeBuild_PaysForTheNamedTower_TheAntByDefault()
        {
            var ant = Named("Ant");
            var guard = Named("EmberGuard");
            try
            {
                Assert.That(TowerPlacer.UsesFreeToken(ant, 1), Is.True, "With no kingdom leading the free build is the old Ant.");
                Assert.That(TowerPlacer.UsesFreeToken(guard, 1), Is.False);
                Assert.That(TowerPlacer.UsesFreeToken(guard, 1, "EmberGuard"), Is.True);
                Assert.That(TowerPlacer.UsesFreeToken(ant, 1, "EmberGuard"), Is.False);
                Assert.That(TowerPlacer.UsesFreeToken(guard, 0, "EmberGuard"), Is.False, "No token, no free build.");
                Assert.That(TowerPlacer.PlacementCost(guard, 1, "EmberGuard"), Is.EqualTo(0));

                int tokens = 1;
                TowerPlacer.RecordPlacement(guard, ref tokens, 0, "EmberGuard");
                Assert.That(tokens, Is.EqualTo(0), "The token is spent.");
            }
            finally
            {
                Object.DestroyImmediate(ant);
                Object.DestroyImmediate(guard);
            }
        }

        [TestCase("fire", "EmberGuard")]
        [TestCase("carpenter", "TrapJawAnt")]
        [TestCase("army", "Ant")]
        public void TheFreeBuild_IsTheLeadingKingdomsFirstTower(string kingdomId, string expected)
        {
            KingdomData kingdom = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath).Find(kingdomId);
            Assert.That(KingdomOffers.FreeBuildTower(kingdom.TowerRoster), Is.EqualTo(expected));
            Assert.That(KingdomOffers.FreeBuildTower(null), Is.EqualTo("Ant"));
            Assert.That(KingdomOffers.FreeBuildTower(new List<KingdomData.TowerRow>()), Is.EqualTo("Ant"));
        }

        // ---- Prefabs --------------------------------------------------------------------------------

        [Test]
        public void TheAshRaider_BitesFast_AndBursts_WithoutTheBivouacsPackOrABurnOfItsOwn()
        {
            GameObject prefab = Load("Tower_AshRaider");
            AshBurst burst = prefab.GetComponent<AshBurst>();
            Assert.That(burst, Is.Not.Null);
            Assert.That(prefab.GetComponent<PackTempo>(), Is.Null);
            Assert.That(prefab.GetComponent<IgniteOnHit>(), Is.Null, "The raider sets no burn: the kingdom's other towers do.");
            Assert.That(burst.Radius, Is.EqualTo(1f));
            Assert.That(burst.DamageShare, Is.EqualTo(2.5f));
            Assert.That(new SerializedObject(burst).FindProperty("_burstEffect").objectReferenceValue, Is.Not.Null, "A burst must be seen.");
            Assert.That(prefab.GetComponent<Tower>().UsesTargeting, Is.True);
        }

        [Test]
        public void TheSupportTowers_DoNotAttack_AndHelpOnlyTheirOwnKingdom()
        {
            KingdomRoster roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);

            HearthDrum hearth = Load("Tower_HearthDrummer").GetComponent<HearthDrum>();
            Assert.That(hearth, Is.Not.Null);
            AssertKin(hearth.Kin, roster.Find("fire"));

            GasMark mark = Load("Tower_GasSapper").GetComponent<GasMark>();
            Assert.That(mark, Is.Not.Null);
            AssertKin(mark.Kin, roster.Find("army"));
            Assert.That(new SerializedObject(mark).FindProperty("_markFrames").arraySize, Is.GreaterThan(0), "The mark must be seen on the bug.");

            Assert.That(Load("Tower_MalletDrummer").GetComponent<ScaffoldAura>(), Is.Not.Null);

            foreach (string name in new[] { "Tower_HearthDrummer", "Tower_GasSapper", "Tower_MalletDrummer" })
            {
                GameObject prefab = Load(name);
                Assert.That(prefab.GetComponent<ITowerSupport>(), Is.Not.Null, name);
                Assert.That(prefab.GetComponent<RallyAura>(), Is.Null, name + " keeps the Raid Bugler's rally: no mechanic is shared.");
                Assert.That(prefab.GetComponents<ITowerAbility>().Length, Is.EqualTo(1), name);
            }
        }

        [Test]
        public void TheDoorkeeperAndTheSabreSoldier_WorkOnTheRoad_WithoutTheTimberMajorsMines()
        {
            GameObject oak = Load("Tower_OakDoorkeeper");
            BarricadeLayer layer = oak.GetComponent<BarricadeLayer>();
            Assert.That(layer, Is.Not.Null);
            Assert.That(oak.GetComponent<MineLayer>(), Is.Null);
            Assert.That(layer.MaxBarricades, Is.EqualTo(2));
            var barricade = new SerializedObject(layer).FindProperty("_barricadePrefab").objectReferenceValue as Barricade;
            Assert.That(barricade, Is.Not.Null);
            Assert.That(barricade.Holds, Is.EqualTo(3));
            Assert.That(barricade.HoldSeconds, Is.EqualTo(2.5f));

            GameObject sabre = Load("Tower_SabreSoldier");
            SoldierPost post = sabre.GetComponent<SoldierPost>();
            Assert.That(post, Is.Not.Null);
            Assert.That(sabre.GetComponent<MineLayer>(), Is.Null);
            Assert.That(post.MarchDistance, Is.EqualTo(7f));
            var soldier = new SerializedObject(post).FindProperty("_soldierPrefab").objectReferenceValue as MarchingSoldier;
            Assert.That(soldier, Is.Not.Null);
            Assert.That(soldier.Speed, Is.EqualTo(2.2f).Within(1e-5f));
            Assert.That(new SerializedObject(soldier).FindProperty("_walkFrames").arraySize, Is.GreaterThan(1), "The soldier walks.");
        }

        [Test]
        public void NoMechanicComponent_IsOnTowersOfTwoKingdoms()
        {
            // The owner's rule (12-10): no tower or mechanic is shared between kingdoms.
            KingdomRoster roster = AssetDatabase.LoadAssetAtPath<KingdomRoster>(RosterPath);
            var owner = new Dictionary<System.Type, string>();
            foreach (string id in new[] { "fire", "carpenter", "army" })
            {
                foreach (KingdomData.TowerRow row in roster.Find(id).TowerRoster)
                {
                    foreach (MonoBehaviour part in row.Prefab.GetComponents<MonoBehaviour>())
                    {
                        if (!(part is ITowerAbility) && !(part is TowerTrait))
                        {
                            continue;
                        }

                        System.Type type = part.GetType();
                        if (owner.TryGetValue(type, out string first))
                        {
                            Assert.That(first, Is.EqualTo(id), $"{type.Name} is on towers of {first} and {id}.");
                        }
                        else
                        {
                            owner[type] = id;
                        }
                    }
                }
            }
        }

        [Test]
        public void TheNail_IsSeenInFlight_AndThePoolLiesUnderTheBugs()
        {
            GameObject nail = Load("Projectile_Nail");
            Assert.That(nail.GetComponent<ShotStreak>(), Is.Not.Null, "A streak follows the nail.");
            Assert.That(nail.transform.localScale.x, Is.GreaterThan(1.2f), "The nail is drawn larger than a bullet.");

            GameObject pool = Load("Fx_FirePool");
            GameObject enemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Features/Enemies/Prefabs/Enemy_Basic.prefab");
            int bugOrder = enemy.GetComponentInChildren<SpriteRenderer>().sortingOrder;
            foreach (SpriteRenderer renderer in pool.GetComponentsInChildren<SpriteRenderer>())
            {
                Assert.That(renderer.sortingOrder, Is.LessThan(bugOrder), renderer.name + " is drawn over the bugs.");
            }

            var so = new SerializedObject(pool.GetComponent<FirePool>());
            Assert.That(so.FindProperty("_flames").objectReferenceValue, Is.Not.Null);
            Assert.That(so.FindProperty("_flameFrames").arraySize, Is.GreaterThan(1));
        }

        private static void AssertKin(IReadOnlyList<TowerData> kin, KingdomData kingdom)
        {
            Assert.That(kin.Count, Is.EqualTo(kingdom.TowerRoster.Count));
            foreach (KingdomData.TowerRow row in kingdom.TowerRoster)
            {
                Assert.That(kin, Does.Contain(row.Data), row.DisplayName + " is not among the kin.");
            }
        }

        private static TowerData Named(string id)
        {
            var data = ScriptableObject.CreateInstance<TowerData>();
            data.name = id;
            return data;
        }

        private static GameObject Load(string prefab)
        {
            var loaded = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab");
            Assert.That(loaded, Is.Not.Null, prefab + ".prefab is missing.");
            return loaded;
        }
    }
}
