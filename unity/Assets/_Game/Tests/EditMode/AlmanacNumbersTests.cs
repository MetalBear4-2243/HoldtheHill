using System.Globalization;
using HoldTheHill.Features.Almanac;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.PowerUps;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Every number an Almanac page states is the game's own: the stats line reads the enemy prefab, and each
    /// number written into a page's words matches the field it describes (BAL2 left three pages stale).
    /// </summary>
    public class AlmanacNumbersTests
    {
        private const string Entries = "Assets/_Game/Features/Almanac/Data/Entries";
        private const string Enemies = "Assets/_Game/Features/Enemies/Prefabs";
        private const string Hazards = "Assets/_Game/Features/Hazards/Prefabs";
        private const string Towers = "Assets/_Game/Features/Towers/Prefabs";
        private const string PowerUpSettingsPath = "Assets/_Game/Features/PowerUps/Data/PowerUpSettings.asset";

        [Test]
        public void EveryEnemyPage_ShowsItsPrefabsHealthDamageAndSpeed()
        {
            int checkedPages = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AlmanacEntry", new[] { Entries }))
            {
                var entry = AssetDatabase.LoadAssetAtPath<AlmanacEntry>(AssetDatabase.GUIDToAssetPath(guid));
                if (entry == null || entry.Category != AlmanacCategory.Enemy)
                {
                    continue;
                }

                var prefab = new SerializedObject(entry).FindProperty("_enemyPrefab").objectReferenceValue as GameObject;
                BasicEnemy enemy = prefab != null ? prefab.GetComponent<BasicEnemy>() : null;
                Assert.IsNotNull(enemy, $"{entry.name} has no enemy prefab.");
                Assert.AreEqual(AlmanacText.EnemyStats(enemy.MaxHealth, enemy.Damage, enemy.MoveSpeed), entry.StatsLine, entry.name);
                checkedPages++;
            }

            Assert.Greater(checkedPages, 0, "No enemy pages found.");
        }

        // Page, the words with {0} where the number sits, the prefab that owns it, its serialized field.
        [TestCase("Enemy_Tick", "deals more than {0} damage", Enemies + "/Enemy_Tick.prefab", "_hitCap")]
        [TestCase("Enemy_WolfSpider", "Splits into {0} Spiderlings", Enemies + "/Enemy_WolfSpider.prefab", "_childrenPerSplit")]
        [TestCase("Enemy_StagBeetle", "charges {0} tiles", Enemies + "/Enemy_StagBeetle.prefab", "_chargeDistance")]
        [TestCase("Enemy_MarshToad", "swallows it for {0} s", Enemies + "/Enemy_MarshToad.prefab", "_swallowStunSeconds")]
        [TestCase("Hazard_WindGust", "miss for {0} s", Hazards + "/Hazard_WindGust.prefab", "_missSeconds")]
        [TestCase("Hazard_SapDrip", "close by for {0} s", Hazards + "/Hazard_SapDrip.prefab", "_gumSeconds")]
        [TestCase("Hazard_Eclipse", "shorter for {0} s", Hazards + "/Hazard_Eclipse.prefab", "_duration")]
        [TestCase("Tower_CarpenterAnt", "up to {0} mines", Towers + "/Tower_CarpenterAnt.prefab", "_maxMines")]
        [TestCase("Tower_OakDoorkeeper", "up to {0} barricades", Towers + "/Tower_OakDoorkeeper.prefab", "_maxBarricades")]
        [TestCase("Tower_OakDoorkeeper", "the first {0} bugs", Towers + "/Barricade_Oak.prefab", "_holds")]
        [TestCase("Tower_OakDoorkeeper", "for {0} s", Towers + "/Barricade_Oak.prefab", "_holdSeconds")]
        [TestCase("Tower_Ant", "beside it, up to {0}", Towers + "/Tower_Ant.prefab", "_maxNeighbours")]
        public void APagesWrittenNumber_IsTheFieldItDescribes(string page, string words, string prefabPath, string field)
        {
            AlmanacEntry entry = Entry(page);
            double value = Field(prefabPath, field);
            string expected = string.Format(CultureInfo.InvariantCulture, words, value.ToString("0.##", CultureInfo.InvariantCulture));
            StringAssert.Contains(expected, entry.Description, $"{page}: the page's words no longer match {field} in {prefabPath}.");
        }

        [Test]
        public void TheEclipsePage_SaysAQuarter_OnlyWhileReachIsThreeQuarters()
        {
            StringAssert.Contains("a quarter shorter", Entry("Hazard_Eclipse").Description);
            Assert.AreEqual(0.75, Field(Hazards + "/Hazard_Eclipse.prefab", "_rangeFactor"), 1e-4);
        }

        [TestCase("PowerUp_SwarmFrenzy", PowerUpKind.SwarmFrenzy)]
        [TestCase("PowerUp_RoyalJelly", PowerUpKind.RoyalJelly)]
        [TestCase("PowerUp_StickyFlood", PowerUpKind.StickyFlood)]
        [TestCase("PowerUp_AcidRain", PowerUpKind.AcidRain)]
        [TestCase("PowerUp_HardShell", PowerUpKind.HardShell)]
        public void APowerUpPage_StartsWithItsSlotLine_AtTodaysSettings(string page, PowerUpKind kind)
        {
            var settings = AssetDatabase.LoadAssetAtPath<PowerUpSettings>(PowerUpSettingsPath);
            Assert.IsNotNull(settings);
            StringAssert.StartsWith(PowerUpStrings.Description(kind, settings), Entry(page).Description,
                $"{page} is stale; rerun BetaBuildAll (its Almanac step writes it from PowerUpSettings).");
        }

        private static AlmanacEntry Entry(string page)
        {
            var entry = AssetDatabase.LoadAssetAtPath<AlmanacEntry>($"{Entries}/{page}.asset");
            Assert.IsNotNull(entry, $"No Almanac page {page}.");
            return entry;
        }

        // The first component on the prefab (or its children) that serializes the field.
        private static double Field(string prefabPath, string field)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.IsNotNull(prefab, $"No prefab at {prefabPath}.");
            foreach (MonoBehaviour behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                SerializedProperty property = behaviour != null ? new SerializedObject(behaviour).FindProperty(field) : null;
                if (property == null)
                {
                    continue;
                }

                switch (property.propertyType)
                {
                    case SerializedPropertyType.Integer: return property.intValue;
                    case SerializedPropertyType.Float: return property.doubleValue;
                }
            }

            throw new AssertionException($"{prefabPath} has no number field {field}.");
        }
    }
}
