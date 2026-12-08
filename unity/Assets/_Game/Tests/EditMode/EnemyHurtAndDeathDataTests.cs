using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// Checks the enemy prefabs, not code: each one plays its own sheet's Hurt and Death rows on its
    /// Body, holding its walk (Build Beta Art sets this, from the 64 px creature sheets).
    /// </summary>
    public class EnemyHurtAndDeathDataTests
    {
        private const string Folder = "Assets/_Game/Features/Enemies/Prefabs";

        [TestCase("Enemy_Basic", "EnemyGrunt", 5)]
        [TestCase("Enemy_Scarab", "EnemyRunner", 5)]
        [TestCase("Enemy_MantisSpawn", "EnemyHealer", 5)]
        [TestCase("Enemy_RhinoBeetle", "EnemyShielded", 5)]
        [TestCase("Enemy_Wasp", "EnemyWasp", 5)]
        [TestCase("Enemy_Silverfish", "EnemySilverfish", 5)]
        [TestCase("Enemy_Centipede", "EnemyCentipede", 6)]
        [TestCase("Enemy_RollyPolly", "CritterPillbug", 5)]
        [TestCase("Enemy_Tick", "EnemyTick", 5)]
        [TestCase("Enemy_WolfSpider", "EnemyWolfSpider", 5)]
        [TestCase("Enemy_Spiderling", "EnemySpiderling", 4)]
        [TestCase("Enemy_PondSkater", "EnemyPondSkater", 5)]
        [TestCase("Enemy_Bombardier", "EnemyBombardier", 5)]
        [TestCase("Enemy_MedicMite", "EnemyMedicMite", 5)]
        [TestCase("Enemy_MoonAnt", "EnemyMoonAnt", 5)]
        [TestCase("Enemy_StagBeetle", "BossStagBeetle", 8)]
        [TestCase("Enemy_MarshToad", "BossMarshToad", 8)]
        [TestCase("Enemy_Antlion", "BossAntlion", 8)]
        [TestCase("Enemy_MoonQueen", "BossMoonQueen", 8)]
        public void EachEnemy_FlinchesAndDiesWithItsOwnArt(string prefabName, string sheet, int deathFrames)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{prefabName}.prefab");
            Assert.That(prefab, Is.Not.Null);

            var hurtAndDeath = prefab.GetComponent<EnemyHurtAndDeath>();
            Assert.That(hurtAndDeath, Is.Not.Null, $"{prefabName} has no hurt and death animation.");

            var so = new SerializedObject(hurtAndDeath);
            var body = so.FindProperty("_body").objectReferenceValue as SpriteRenderer;
            Assert.That(body, Is.Not.Null);
            Assert.That(body.name, Is.EqualTo("Body"));
            Assert.That(so.FindProperty("_walk").objectReferenceValue, Is.SameAs(body.GetComponent<SpriteFlipbook>()));

            AssertRow(so.FindProperty("_hurtFrames"), sheet, "Hurt", 2);
            AssertRow(so.FindProperty("_deathFrames"), sheet, "Death", deathFrames);
        }

        private static void AssertRow(SerializedProperty frames, string sheet, string row, int count)
        {
            Assert.That(frames.arraySize, Is.EqualTo(count), $"{sheet} {row} should have {count} frames.");
            for (int i = 0; i < frames.arraySize; i++)
            {
                Object frame = frames.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.That(frame, Is.Not.Null);
                // F7 / P1a-2: the builder draws the outlined (or outlined and rimmed) copy of the sheet when it has one.
                Assert.That(frame.name, Is.EqualTo($"{sheet} {row} {i}").Or.EqualTo($"{sheet}_Outline {row} {i}").Or.EqualTo($"{sheet}_Rim {row} {i}"));
            }
        }
    }
}
