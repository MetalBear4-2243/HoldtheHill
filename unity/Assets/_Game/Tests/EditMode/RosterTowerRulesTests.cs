using HoldTheHill.Features.Combat;
using HoldTheHill.Features.Kingdoms;
using HoldTheHill.Features.Towers;
using HoldTheHill.Features.Tutorial;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The rules of the kingdoms' own towers (rosters, 12-09) and the data that carries them: the burn,
    /// the Ember Guard's ignite, the Flare Stinger's burst, the Magma Major's pool, the Nail Lancer's
    /// pierce and the Bivouac's pack. Each new tower is a data asset, a prefab variant of an old tower
    /// and one small component or shot option.
    /// </summary>
    public class RosterTowerRulesTests
    {
        private const string Prefabs = "Assets/_Game/Features/Towers/Prefabs/";
        private const string Data = "Assets/_Game/Features/Towers/Data/";

        // ---- Rules ----------------------------------------------------------------------------------

        [Test]
        public void Burn_IsOneNamedEffect_ThatTicksEveryHalfSecond()
        {
            StatusEffectData burn = Burn.Effect(6f, 3f);
            Assert.That(burn.EffectName, Is.EqualTo("Burn"), "The same name as the Wildfire perk's burn, so the two never stack.");
            Assert.That(burn.DamagePerTick, Is.EqualTo(3f).Within(1e-5f));
            Assert.That(burn.TickInterval, Is.EqualTo(0.5f));
            Assert.That(burn.Duration, Is.EqualTo(3f));
            Assert.That(burn.SlowMultiplier, Is.EqualTo(1f), "A burn does not slow.");
            Assert.That(burn.IsValid, Is.True);
            Assert.That(Burn.TotalDamage(6f, 3f), Is.EqualTo(18f).Within(1e-4f));
            Assert.That(Burn.Effect(0f, 3f).IsValid, Is.False, "No damage, no burn.");
        }

        [Test]
        public void Ignite_BurnsForAShareOfTheBite()
        {
            Assert.That(IgniteOnHit.PerSecondFor(9f, 0.45f), Is.EqualTo(4.05f).Within(1e-4f));
            Assert.That(IgniteOnHit.PerSecondFor(19f, 0.45f), Is.GreaterThan(IgniteOnHit.PerSecondFor(9f, 0.45f)), "A stronger bite burns hotter.");
            Assert.That(IgniteOnHit.PerSecondFor(-1f, 0.45f), Is.EqualTo(0f));
        }

        [Test]
        public void Burst_GivesTheNeighboursAShare()
        {
            Assert.That(Projectile.BurstDamage(10.0, 0.5f), Is.EqualTo(5.0).Within(1e-9));
            Assert.That(Projectile.BurstDamage(10.0, 2f), Is.EqualTo(10.0).Within(1e-9), "Never more than the shot.");
            Assert.That(Projectile.BurstDamage(10.0, -1f), Is.EqualTo(0.0).Within(1e-9));
        }

        [Test]
        public void Pierce_HitsWhatLiesOnTheStretchFlown()
        {
            Vector3 from = Vector3.zero;
            Vector3 to = new Vector3(2f, 0f, 0f);
            Assert.That(Projectile.SqrDistanceToSegment(from, to, new Vector3(1f, 0f, 0f)), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(Projectile.SqrDistanceToSegment(from, to, new Vector3(1f, 0.3f, 0f)), Is.EqualTo(0.09f).Within(1e-5f));
            Assert.That(Projectile.SqrDistanceToSegment(from, to, new Vector3(3f, 0f, 0f)), Is.EqualTo(1f).Within(1e-5f), "Past the end: the distance to the end.");
            Assert.That(Projectile.SqrDistanceToSegment(from, to, new Vector3(-1f, 0f, 0f)), Is.EqualTo(1f).Within(1e-5f), "Behind the start: the shot does not hit backwards.");
            Assert.That(Projectile.SqrDistanceToSegment(from, to, new Vector3(1f, 0f, 9f)), Is.EqualTo(0f).Within(1e-6f), "On the map's plane: depth does not count.");
            Assert.That(Projectile.SqrDistanceToSegment(from, from, new Vector3(0f, 2f, 0f)), Is.EqualTo(4f).Within(1e-5f), "A shot that has not moved is a point.");
        }

        [Test]
        public void FirePool_BurnsForAShareOfItsTowersDamage_OrItsOwnNumber()
        {
            Assert.That(FirePool.PerSecondFor(true, 34f, 0.2f, 6f), Is.EqualTo(6.8f).Within(1e-4f));
            Assert.That(FirePool.PerSecondFor(true, 72f, 0.2f, 6f), Is.EqualTo(14.4f).Within(1e-4f), "The pool grows with the tower's levels.");
            Assert.That(FirePool.PerSecondFor(false, 0f, 0.2f, 6f), Is.EqualTo(6f), "A pool no tower fired uses its own number.");
        }

        [Test]
        public void Pack_IsFasterForEachNeighbour_UpToTheCap()
        {
            Assert.That(PackTempo.FactorFor(0, 0.12f, 3), Is.EqualTo(1f));
            Assert.That(PackTempo.FactorFor(1, 0.12f, 3), Is.EqualTo(1.12f).Within(1e-5f));
            Assert.That(PackTempo.FactorFor(3, 0.12f, 3), Is.EqualTo(1.36f).Within(1e-5f));
            Assert.That(PackTempo.FactorFor(8, 0.12f, 3), Is.EqualTo(1.36f).Within(1e-5f), "Capped.");
            Assert.That(PackTempo.FactorFor(-2, 0.12f, 3), Is.EqualTo(1f), "Never slower.");
            Assert.That(PackTempo.IsBeside(1f, 1.5f), Is.True, "The next cell.");
            Assert.That(PackTempo.IsBeside(2f, 1.5f), Is.True, "The diagonal cell (1.41 away).");
            Assert.That(PackTempo.IsBeside(4f, 1.5f), Is.False, "Two cells away.");
        }

        [Test]
        public void TraitTempo_MultipliesWithARally_AndNeverSlows()
        {
            var holder = new GameObject("Tower Test");
            try
            {
                holder.SetActive(false);
                Tower tower = holder.AddComponent<Tower>();
                float plain = tower.FireRateFactor;
                tower.TraitTempo = 1.24f;
                Assert.That(tower.FireRateFactor, Is.EqualTo(plain * 1.24f).Within(1e-5f));
                tower.Rally(1.25f, 5f);
                Assert.That(tower.FireRateFactor, Is.EqualTo(plain * 1.24f * 1.25f).Within(1e-5f), "The pack and the Bugler's rally stack.");
                tower.TraitTempo = 0.5f;
                Assert.That(tower.TraitTempo, Is.EqualTo(1f));
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        // ---- Data -----------------------------------------------------------------------------------

        private static readonly object[] NewTowers =
        {
            // id, base prefab, cost, range, damage, interval, upgrade costs, reaches flyers
            new object[] { "EmberGuard", "Tower_Ant", 85, 1.5f, 9f, 0.9f, 50, 80, false },
            new object[] { "FlareStinger", "Tower_BulletAnt", 120, 2.8f, 9f, 1.3f, 70, 100, true },
            new object[] { "MagmaMajor", "Tower_SapAnt", 185, 2.6f, 34f, 3.2f, 115, 170, false },
            new object[] { "NailLancer", "Tower_BulletAnt", 105, 3f, 13f, 1.4f, 70, 100, true },
            // The six that fill the rosters (12-10).
            new object[] { "AshRaider", "Tower_Ant", 135, 1.5f, 6f, 0.4f, 80, 120, false },
            new object[] { "HearthDrummer", "Tower_MatabeleAnt", 160, 2.4f, 90f, 2f, 110, 160, false },
            new object[] { "OakDoorkeeper", "Tower_CarpenterAnt", 140, 2.2f, 12f, 5f, 85, 125, false },
            new object[] { "MalletDrummer", "Tower_MatabeleAnt", 165, 2.4f, 15f, 2f, 115, 165, false },
            new object[] { "SabreSoldier", "Tower_CarpenterAnt", 160, 2f, 50f, 2.6f, 100, 150, false },
            new object[] { "GasSapper", "Tower_MatabeleAnt", 170, 2.6f, 40f, 1f, 115, 165, false },
        };

        [TestCaseSource(nameof(NewTowers))]
        public void ANewTower_IsData_APrefabVariant_AndItsNumbers(string id, string basePrefab, int cost, float range, float damage,
            float interval, int upgrade1, int upgrade2, bool reachesFlyers)
        {
            var data = AssetDatabase.LoadAssetAtPath<TowerData>(Data + id + ".asset");
            Assert.That(data, Is.Not.Null, $"{id}.asset is missing.");
            Assert.That(data.honeydewCost, Is.EqualTo(cost));
            Assert.That(data.towerName, Is.Not.Empty);
            Assert.That(data.towerDescription, Is.Not.Empty);
            Assert.That(data.towerIcon, Is.Not.Null, "The card and the Almanac need an icon.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Tower_" + id + ".prefab");
            Assert.That(prefab, Is.Not.Null, $"Tower_{id}.prefab is missing.");
            Assert.That(PrefabUtility.GetPrefabAssetType(prefab), Is.EqualTo(PrefabAssetType.Variant), "A new tower is a variant of the nearest old one.");
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(prefab).name, Is.EqualTo(basePrefab));

            Tower tower = prefab.GetComponent<Tower>();
            Assert.That(tower.BaseRange, Is.EqualTo(range).Within(1e-4f));
            var so = new SerializedObject(tower);
            Assert.That(so.FindProperty("_damage").floatValue, Is.EqualTo(damage).Within(1e-4f));
            Assert.That(tower.FireInterval, Is.EqualTo(interval).Within(1e-4f));
            Assert.That(tower.MaxLevel, Is.EqualTo(3), "Two upgrade steps.");
            Assert.That(tower.BaseUpgradeCost(0), Is.EqualTo(upgrade1));
            Assert.That(tower.BaseUpgradeCost(1), Is.EqualTo(upgrade2));
            Assert.That(tower.ReachesFlying, Is.EqualTo(reachesFlyers));
            Assert.That(LessonStrings.TowerRole(id), Is.Not.Empty, "The hover box needs the tower's role.");
            Assert.That(LessonStrings.TowerFlyers(id), Is.EqualTo(reachesFlyers ? LessonStrings.TowerFlyers("BulletAnt") : LessonStrings.TowerFlyers("Ant")));

            // Each level is at least as good as the one before, and costs more.
            SerializedProperty upgrades = so.FindProperty("_upgrades");
            float lastRange = range;
            float lastDamage = damage;
            float lastInterval = interval;
            for (int i = 0; i < upgrades.arraySize; i++)
            {
                SerializedProperty up = upgrades.GetArrayElementAtIndex(i);
                Assert.That(up.FindPropertyRelative("Range").floatValue, Is.GreaterThanOrEqualTo(lastRange));
                Assert.That(up.FindPropertyRelative("Damage").floatValue, Is.GreaterThan(lastDamage));
                Assert.That(up.FindPropertyRelative("FireInterval").floatValue, Is.LessThanOrEqualTo(lastInterval));
                lastRange = up.FindPropertyRelative("Range").floatValue;
                lastDamage = up.FindPropertyRelative("Damage").floatValue;
                lastInterval = up.FindPropertyRelative("FireInterval").floatValue;
            }

            // The skin and the effect are keyed to the new data, so the tower wears its own kingdom's art.
            var skin = new SerializedObject(prefab.GetComponent<KingdomTowerSkin>());
            Assert.That(skin.FindProperty("_tower").objectReferenceValue, Is.SameAs(data));
            var fx = new SerializedObject(prefab.GetComponent<KingdomTowerFx>());
            Assert.That(fx.FindProperty("_tower").objectReferenceValue, Is.SameAs(data));
        }

        [Test]
        public void EmberGuard_BitesInACone_AndIgnites_WithoutTheBivouacsPack()
        {
            GameObject prefab = Load("Tower_EmberGuard");
            Assert.That(prefab.GetComponent<Tower>().ConeDegrees, Is.EqualTo(70f), "A narrow bite.");
            IgniteOnHit ignite = prefab.GetComponent<IgniteOnHit>();
            Assert.That(ignite, Is.Not.Null);
            Assert.That(ignite.BurnShare, Is.EqualTo(0.45f).Within(1e-5f));
            Assert.That(ignite.Seconds, Is.EqualTo(3f));
            Assert.That(new SerializedObject(ignite).FindProperty("_overlayFrames").arraySize, Is.GreaterThan(0), "A burning bug shows flames.");
            Assert.That(prefab.GetComponent<PackTempo>(), Is.Null, "The pack is the Bivouac's alone.");
        }

        [Test]
        public void FlareStinger_FiresAStraightFlare_ThatBurstsDazzlesAndBurns()
        {
            Projectile flare = ShotOf("Tower_FlareStinger");
            Assert.That(flare.name, Is.EqualTo("Projectile_Flare"));
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(flare.gameObject).name, Is.EqualTo("Projectile_Bullet"));
            Assert.That(flare.IsLobbed, Is.False);
            Assert.That(flare.Pierces, Is.False);
            Assert.That(flare.BurstRadius, Is.EqualTo(0.6f).Within(1e-5f), "A small splash.");
            Assert.That(flare.BurstDamageShare, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(flare.DazzleSeconds, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(flare.BurnShare, Is.GreaterThan(0f));
            Assert.That(flare.BurnSeconds, Is.GreaterThan(0f));
        }

        [Test]
        public void MagmaMajor_LobsAShot_ThatLeavesABurningPool()
        {
            Projectile magma = ShotOf("Tower_MagmaMajor");
            Assert.That(magma.name, Is.EqualTo("Projectile_Magma"));
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(magma.gameObject).name, Is.EqualTo("Projectile_Lob"));
            Assert.That(magma.IsLobbed, Is.True);
            var effect = new SerializedObject(magma).FindProperty("_hitEffect").objectReferenceValue as GameObject;
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.name, Is.EqualTo("Fx_FirePool"));
            FirePool pool = effect.GetComponent<FirePool>();
            Assert.That(pool, Is.Not.Null);
            Assert.That(effect.GetComponents<SapPuddle>().Length, Is.EqualTo(1), "The pool is the only puddle on it: it burns, it does not slow.");
            Assert.That(pool.BurnShare, Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(new SerializedObject(pool).FindProperty("_splatFrames").arraySize, Is.GreaterThan(0));
        }

        [Test]
        public void NailLancer_FiresANail_ThatPierces()
        {
            Projectile nail = ShotOf("Tower_NailLancer");
            Assert.That(nail.name, Is.EqualTo("Projectile_Nail"));
            Assert.That(PrefabUtility.GetCorrespondingObjectFromSource(nail.gameObject).name, Is.EqualTo("Projectile_Bullet"));
            Assert.That(nail.Pierces, Is.True);
            Assert.That(nail.PierceLength, Is.EqualTo(4f).Within(1e-5f));
            Assert.That(nail.BurstRadius, Is.EqualTo(0f));
        }

        [Test]
        public void TheBivouac_IsTheOldAnt_WithThePack()
        {
            PackTempo pack = Load("Tower_Ant").GetComponent<PackTempo>();
            Assert.That(pack, Is.Not.Null);
            Assert.That(pack.Factor, Is.EqualTo(1f), "Alone, it bites at its own pace.");
        }

        [Test]
        public void TheOldShots_NeitherBurstNorPierceNorBurn()
        {
            foreach (string name in new[] { "Projectile_Bullet", "Projectile_Lob", "Projectile_Sap" })
            {
                Projectile shot = Load(name).GetComponent<Projectile>();
                Assert.That(shot.BurstRadius, Is.EqualTo(0f), name);
                Assert.That(shot.Pierces, Is.False, name);
                Assert.That(shot.DazzleSeconds, Is.EqualTo(0f), name);
                Assert.That(shot.BurnShare, Is.EqualTo(0f), name);
            }
        }

        private static GameObject Load(string prefab)
        {
            var loaded = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab");
            Assert.That(loaded, Is.Not.Null, prefab + ".prefab is missing.");
            return loaded;
        }

        private static Projectile ShotOf(string towerPrefab)
        {
            var shot = new SerializedObject(Load(towerPrefab).GetComponent<Tower>()).FindProperty("_projectilePrefab").objectReferenceValue as Projectile;
            Assert.That(shot, Is.Not.Null, towerPrefab + " fires nothing.");
            return shot;
        }
    }
}
