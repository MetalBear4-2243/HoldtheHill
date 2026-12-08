using HoldTheHill.Core.Animation;
using HoldTheHill.Features.Economy;
using HoldTheHill.Features.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>
    /// The Beta enemy prefabs carry the numbers of DESIGN 7.1, 7.2 and 9.2 and the parts the art is
    /// wired to. Build Beta Enemies writes them; this fails when a prefab drifts from the design.
    /// </summary>
    public class BetaEnemyPrefabTests
    {
        private const string Folder = "Assets/_Game/Features/Enemies/Prefabs/";

        private static GameObject Load(string prefab)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + prefab + ".prefab");
            Assert.That(asset, Is.Not.Null, prefab + ".prefab is missing; run Tools > Hold the Hill > Beta > Build Beta Enemies.");
            return asset;
        }

        [TestCase("Enemy_Tick", typeof(TickEnemy), 48.0, 10, 1.2f, 9)]
        [TestCase("Enemy_WolfSpider", typeof(CentipedeEnemy), 70.0, 15, 1.2f, 6)]
        [TestCase("Enemy_Spiderling", typeof(CentipedeEnemy), 8.0, 3, 2.6f, 1)]
        [TestCase("Enemy_PondSkater", typeof(PondSkaterEnemy), 26.0, 5, 2.5f, 5)]
        [TestCase("Enemy_Bombardier", typeof(BombardierEnemy), 55.0, 10, 1.3f, 10)]
        [TestCase("Enemy_MedicMite", typeof(BasicEnemy), 35.0, 5, 1.5f, 12)]
        [TestCase("Enemy_MoonAnt", typeof(BasicEnemy), 40.0, 8, 1.8f, 3)]
        [TestCase("Enemy_StagBeetle", typeof(StagBeetleBoss), 700.0, 40, 0.9f, 60)]
        [TestCase("Enemy_MarshToad", typeof(MarshToadBoss), 850.0, 40, 0.6f, 70)]
        [TestCase("Enemy_Antlion", typeof(AntlionBoss), 600.0, 40, 0.7f, 70)]
        [TestCase("Enemy_MoonQueen", typeof(MoonQueenBoss), 1400.0, 100, 0.5f, 150)]
        public void Prefab_CarriesTheDesignNumbers(string prefab, System.Type type, double health, int damage, float speed, int honeydew)
        {
            GameObject asset = Load(prefab);
            var enemy = asset.GetComponent<BasicEnemy>();
            Assert.That(enemy, Is.Not.Null);
            Assert.AreEqual(type, enemy.GetType());
            Assert.AreEqual(health, enemy.MaxHealth, 0.0001);
            Assert.AreEqual(damage, enemy.Damage);
            Assert.AreEqual(speed, enemy.MoveSpeed, 0.0001f);

            var bounty = asset.GetComponent<Bounty>();
            Assert.That(bounty, Is.Not.Null, "No Bounty: it would pay nothing.");
            Assert.AreEqual(honeydew, new SerializedObject(bounty).FindProperty("_honeydew").intValue);

            Assert.That(asset.GetComponent<RegisteredEnemy>(), Is.Not.Null, "Not registered: towers could not find it.");

            Transform body = asset.transform.Find("Body");
            Assert.That(body, Is.Not.Null, "No Body: the art has nothing to be wired to.");
            Assert.AreEqual(0, body.GetSiblingIndex(), "Body must be the first child.");
            var renderer = body.GetComponent<SpriteRenderer>();
            Assert.That(renderer, Is.Not.Null);
            Assert.That(renderer.sprite, Is.Not.Null, "The Body has no sprite.");
            Assert.That(asset.GetComponent<FaceTravel>(), Is.Not.Null);
        }

        [TestCase("Enemy_Tick", "Clink")]
        [TestCase("Enemy_PondSkater", "NoGrip")]
        [TestCase("Enemy_Bombardier", "WalkHot")]
        [TestCase("Enemy_Bombardier", "Swell")]
        [TestCase("Enemy_MedicMite", "Heal")]
        [TestCase("Enemy_StagBeetle", "Windup")]
        [TestCase("Enemy_StagBeetle", "Charge")]
        [TestCase("Enemy_StagBeetle", "Winded")]
        [TestCase("Enemy_MarshToad", "Tongue")]
        [TestCase("Enemy_MarshToad", "Swallow")]
        [TestCase("Enemy_Antlion", "Dig")]
        [TestCase("Enemy_MoonQueen", "FullMoon")]
        [TestCase("Enemy_MoonQueen", "NewMoon")]
        public void Prefab_HasTheSpriteStateItsCodePlays(string prefab, string state)
        {
            var states = Load(prefab).GetComponent<EnemySpriteStates>();
            Assert.That(states, Is.Not.Null, "No EnemySpriteStates.");
            Assert.IsTrue(states.Has(state), $"No state named {state}.");
            Assert.That(states.Body, Is.Not.Null, "The states have no Body to show on.");
        }

        [Test]
        public void WolfSpider_SplitsOnceIntoFourSpiderlings()
        {
            var spider = Load("Enemy_WolfSpider").GetComponent<CentipedeEnemy>();
            Assert.AreEqual(1, spider.SplitsRemaining);
            Assert.AreEqual(4, spider.ChildrenPerSplit);
            Assert.IsTrue(spider.ChildrenKeepPrefabStats);
            Assert.AreSame(Load("Enemy_Spiderling"), spider.SplitPrefab);
            Assert.AreEqual(0, Load("Enemy_Spiderling").GetComponent<CentipedeEnemy>().SplitsRemaining);
        }

        [Test]
        public void MedicMite_HealsFiveEverySecondWithinTwo()
        {
            var aura = Load("Enemy_MedicMite").GetComponent<EnemyHealAura>();
            Assert.That(aura, Is.Not.Null);
            Assert.AreEqual(2f, aura.Radius);
            Assert.AreEqual(5f, aura.HealAmount);
            Assert.AreEqual(1f, aura.Interval);
        }

        [Test]
        public void Bosses_CarryTheirMechanicNumbers()
        {
            StagBeetleCharge charge = Load("Enemy_StagBeetle").GetComponent<StagBeetleBoss>().Charge;
            Assert.AreEqual(9f, charge.WalkSeconds);
            Assert.AreEqual(1.2f, charge.WindUpSeconds);
            Assert.AreEqual(4f, charge.ChargeDistance);
            Assert.AreEqual(3f, charge.ChargeSpeedFactor);
            Assert.AreEqual(0.4, charge.ChargeDamageShare, 0.0001);
            Assert.AreEqual(2.5f, charge.WindedSeconds);

            MarshToadTongue tongue = Load("Enemy_MarshToad").GetComponent<MarshToadBoss>().Tongue;
            Assert.AreEqual(8f, tongue.Interval);
            Assert.AreEqual(1.5f, tongue.MarkSeconds);

            AntlionDig dig = Load("Enemy_Antlion").GetComponent<AntlionBoss>().Dig;
            Assert.AreEqual(10f, dig.WalkSeconds);
            Assert.AreEqual(2.5f, dig.DigSeconds);
            var antlion = new SerializedObject(Load("Enemy_Antlion").GetComponent<AntlionBoss>());
            Assert.AreEqual(250f, antlion.FindProperty("_shieldCapacity").floatValue);
            Assert.That(antlion.FindProperty("_sandPitPrefab").objectReferenceValue, Is.Not.Null, "The Antlion has no sand pit to leave.");

            MoonPhaseCycle cycle = Load("Enemy_MoonQueen").GetComponent<MoonQueenBoss>().Cycle;
            Assert.AreEqual(12f, cycle.FullSeconds);
            Assert.AreEqual(4f, cycle.NewSeconds);
            var moon = new SerializedObject(Load("Enemy_MoonQueen").GetComponent<MoonQueenBoss>());
            Assert.AreEqual(300f, moon.FindProperty("_shieldCapacity").floatValue);
            Assert.AreEqual(4, moon.FindProperty("_summonCount").intValue);
            Assert.AreSame(Load("Enemy_MoonAnt").GetComponent<BasicEnemy>(), moon.FindProperty("_summonPrefab").objectReferenceValue);
        }

        [Test]
        public void AlphaBosses_CarryTheBetaHealth()
        {
            Assert.AreEqual(120.0, Load("Enemy_Centipede").GetComponent<BasicEnemy>().MaxHealth, 0.0001, "Centipede (DESIGN 9.2, BAL2 pass).");
            Assert.AreEqual(750.0, Load("Enemy_QueenMantis").GetComponent<BasicEnemy>().MaxHealth, 0.0001, "Queen Mantis (DESIGN 9.2, BAL2 pass).");
            Assert.That(Load("Enemy_Centipede").GetComponent<CentipedeBossBar>(), Is.Not.Null, "The Centipede is not on the boss bar.");
        }
    }
}
