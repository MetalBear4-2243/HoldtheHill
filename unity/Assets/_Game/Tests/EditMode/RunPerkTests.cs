using System.Collections.Generic;
using HoldTheHill.Core.Save;
using HoldTheHill.Features.Enemies;
using HoldTheHill.Features.GameFlow;
using HoldTheHill.Features.SkillTree;
using HoldTheHill.Features.Towers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HoldTheHill.Tests
{
    /// <summary>The skill tree's run perks: the free Ant token, Second Chance, burn, chill and the mine chain.</summary>
    public class RunPerkTests
    {
        private const string DataFolder = "Assets/_Game/Features/Towers/Data/";

        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void Clean()
        {
            foreach (GameObject go in _made)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }

            _made.Clear();
        }

        private T Make<T>(string name, Vector3 at = default) where T : Component
        {
            var go = new GameObject(name);
            go.transform.position = at;
            _made.Add(go);
            return go.AddComponent<T>();
        }

        private static TowerData Load(string name)
        {
            var data = AssetDatabase.LoadAssetAtPath<TowerData>(DataFolder + name + ".asset");
            Assert.That(data, Is.Not.Null, name + " asset is missing.");
            return data;
        }

        [Test]
        public void FoundingSwarm_TokenMakesAntFreeAndRefundZero()
        {
            TowerData ant = Load("Ant");
            int tokens = 1;
            float fraction = TowerPlacer.RefundFraction(0.75f);
            Assert.AreEqual(0, TowerPlacer.PlacementCost(ant, tokens));
            Assert.Greater(TowerPlacer.BuildCost(ant), 0);

            // Place the free Ant: the token is used and the spent record is 0.
            int paid = TowerPlacer.PlacementCost(ant, tokens);
            int spent = TowerPlacer.RecordPlacement(ant, ref tokens, paid);

            Assert.AreEqual(0, tokens);
            Assert.AreEqual(0, spent);
            Assert.AreEqual(0, TowerSellRule.Refund(spent, fraction), "Selling the free Ant refunds nothing.");

            // The token stays spent: the next Ant costs full price, and so would refund something.
            Assert.AreEqual(TowerPlacer.BuildCost(ant), TowerPlacer.PlacementCost(ant, tokens));
            int secondPaid = TowerPlacer.PlacementCost(ant, tokens);
            int secondSpent = TowerPlacer.RecordPlacement(ant, ref tokens, secondPaid);
            Assert.AreEqual(TowerPlacer.BuildCost(ant), secondSpent);
            Assert.Greater(TowerSellRule.Refund(secondSpent, fraction), 0);
            Assert.AreEqual(0, tokens);
        }

        [Test]
        public void FoundingSwarm_NonAntBuild_KeepsTheTokenAndPaysFull()
        {
            TowerData fire = Load("FireAnt");
            int tokens = 1;

            int paid = TowerPlacer.PlacementCost(fire, tokens);
            int spent = TowerPlacer.RecordPlacement(fire, ref tokens, paid);

            Assert.AreEqual(1, tokens);
            Assert.AreEqual(TowerPlacer.BuildCost(fire), paid);
            Assert.AreEqual(TowerPlacer.BuildCost(fire), spent);
        }

        [Test]
        public void FoundingSwarm_TokenNotUsedByOtherTowers()
        {
            foreach (string name in new[] { "FireAnt", "CarpenterAnt", "SapAnt", "CrazyAnt", "BulletAnt" })
            {
                TowerData data = Load(name);
                Assert.AreEqual(TowerPlacer.BuildCost(data), TowerPlacer.PlacementCost(data, 1), name);
                Assert.IsFalse(TowerPlacer.UsesFreeToken(data, 1), name);
            }

            Assert.AreEqual(0, TowerPlacer.PlacementCost(null, 1));
        }

        [Test]
        public void SecondChance_HoldsOnceAt25Percent()
        {
            var queen = Make<Queen>("Queen");
            queen.SetMaxHealth(100.0, resetCurrentHealth: true);
            queen.SecondChanceArmed = true;

            queen.TakeDamage(500.0);

            Assert.IsFalse(queen.IsGameOver);
            Assert.AreEqual(25.0, queen.CurrentHealth, 1e-9);
            Assert.IsFalse(queen.SecondChanceArmed, "It holds only once.");

            queen.TakeDamage(500.0);

            Assert.IsTrue(queen.IsGameOver);
            Assert.AreEqual(0.0, queen.CurrentHealth);
        }

        [Test]
        public void SecondChance_NotArmed_LethalHitEndsTheRun()
        {
            var queen = Make<Queen>("Queen");
            queen.SetMaxHealth(100.0, resetCurrentHealth: true);

            queen.TakeDamage(100.0);

            Assert.IsTrue(queen.IsGameOver);
        }

        [Test]
        public void SecondChance_SurvivableHit_KeepsTheChance()
        {
            var queen = Make<Queen>("Queen");
            queen.SetMaxHealth(100.0, resetCurrentHealth: true);
            queen.SecondChanceArmed = true;

            queen.TakeDamage(40.0);

            Assert.AreEqual(60.0, queen.CurrentHealth, 1e-9);
            Assert.IsTrue(queen.SecondChanceArmed);
        }

        [Test]
        public void ChillStacks_FreezeAtFive()
        {
            Assert.IsFalse(ChillStacks.ShouldFreeze(4));
            Assert.IsTrue(ChillStacks.ShouldFreeze(5));
            Assert.AreEqual(0.98f, ChillStacks.SlowFor(1), 1e-5f);
            Assert.AreEqual(0.90f, ChillStacks.SlowFor(5), 1e-5f);
        }

        [Test]
        public void ChillStacks_FifthHitFreezesAndClearsStacks()
        {
            var enemy = Make<BasicEnemy>("Enemy");

            for (int i = 1; i <= 4; i++)
            {
                ChillStacks.AddStack(enemy);
                Assert.AreEqual(i, enemy.GetComponent<ChillStacks>().Stacks);
                Assert.AreEqual(ChillStacks.SlowFor(i), enemy.SpeedMultiplier, 1e-5f);
            }

            ChillStacks.AddStack(enemy);

            ChillStacks chill = enemy.GetComponent<ChillStacks>();
            Assert.IsTrue(chill.IsFrozen);
            Assert.AreEqual(0, chill.Stacks);
            Assert.AreEqual(0f, enemy.SpeedMultiplier);

            // A frozen enemy takes no new stacks.
            ChillStacks.AddStack(enemy);
            Assert.AreEqual(0, chill.Stacks);
        }

        // Every boss there is: the five boss classes, and the Centipede, a plain CentipedeEnemy made
        // a boss by its CentipedeBossBar (adding the bar adds the centipede it requires).
        private static readonly System.Type[] BossTypes =
        {
            typeof(StagBeetleBoss), typeof(MarshToadBoss), typeof(AntlionBoss), typeof(MoonQueenBoss),
            typeof(QueenMantisBoss), typeof(CentipedeBossBar),
        };

        [Test]
        public void ChillStacks_NoBossEverFreezes_ButKeepsTheFullSlow([ValueSource(nameof(BossTypes))] System.Type bossType)
        {
            var go = new GameObject(bossType.Name);
            _made.Add(go);
            go.AddComponent(bossType);
            BasicEnemy boss = go.GetComponent<BasicEnemy>();
            Assert.That(boss, Is.Not.Null, bossType.Name + " is not an enemy.");
            Assert.IsTrue(BossBars.IsBoss(boss), bossType.Name + " is not seen as a boss.");

            for (int i = 0; i < ChillStacks.MaxStacks + 2; i++)
            {
                ChillStacks.AddStack(boss);
            }

            ChillStacks chill = boss.GetComponent<ChillStacks>();
            Assert.IsFalse(chill.IsFrozen, bossType.Name + " froze.");
            Assert.AreEqual(ChillStacks.MaxStacks, chill.Stacks, "It stays at 5 stacks.");
            Assert.AreEqual(ChillStacks.SlowFor(ChillStacks.MaxStacks), boss.SpeedMultiplier, 1e-5f, "It keeps the 10% slow.");
        }

        [Test]
        public void ChillStacks_APlainCentipedeWithNoBossBar_StillFreezes()
        {
            var centipede = Make<CentipedeEnemy>("Centipede");
            Assert.IsFalse(BossBars.IsBoss(centipede));

            for (int i = 0; i < ChillStacks.MaxStacks; i++)
            {
                ChillStacks.AddStack(centipede);
            }

            Assert.IsTrue(centipede.GetComponent<ChillStacks>().IsFrozen);
            Assert.AreEqual(0f, centipede.SpeedMultiplier);
        }

        [Test]
        public void BossBars_IsBoss_EveryBossPrefabAndNoOtherEnemy()
        {
            const string folder = "Assets/_Game/Features/Enemies/Prefabs/";
            string[] bosses = { "Enemy_StagBeetle", "Enemy_MarshToad", "Enemy_Antlion", "Enemy_MoonQueen", "Enemy_QueenMantis", "Enemy_Centipede" };
            string[] others = { "Enemy_Basic", "Enemy_WolfSpider", "Enemy_Spiderling", "Enemy_MoonAnt", "Enemy_MantisSpawn", "Enemy_RhinoBeetle" };

            foreach (string name in bosses)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + name + ".prefab");
                Assert.That(prefab, Is.Not.Null, name + " is missing.");
                Assert.IsTrue(BossBars.IsBoss(prefab.GetComponent<BasicEnemy>()), name + " should be a boss.");
            }

            foreach (string name in others)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + name + ".prefab");
                Assert.That(prefab, Is.Not.Null, name + " is missing.");
                Assert.IsFalse(BossBars.IsBoss(prefab.GetComponent<BasicEnemy>()), name + " should not be a boss.");
            }

            Assert.IsFalse(BossBars.IsBoss(null));
        }

        [Test]
        public void Mine_CatchesWalkers_NeverFlyers()
        {
            var walker = Make<BasicEnemy>("Walker");
            var wasp = Make<WaspEnemy>("Wasp");
            var landed = Make<WaspEnemy>("Landed wasp");
            landed.IsFlying = false;

            Assert.IsTrue(Mine.Reaches(walker));
            Assert.IsFalse(Mine.Reaches(wasp), "A flying wasp neither sets a mine off nor takes its blast.");
            Assert.IsTrue(Mine.Reaches(landed), "A wasp on the ground is caught like any walker.");
            Assert.IsFalse(Mine.Reaches(null));
        }

        [Test]
        public void BurnOnHit_Rolls()
        {
            Assert.IsTrue(BurnOnHit.Rolls(0f));
            Assert.IsTrue(BurnOnHit.Rolls(0.149f));
            Assert.IsFalse(BurnOnHit.Rolls(0.15f));
            Assert.IsFalse(BurnOnHit.Rolls(0.9f));
        }

        [Test]
        public void MineChain_NeighboursWithinOneCell()
        {
            Mine origin = Make<Mine>("Origin", Vector3.zero);
            Mine right = Make<Mine>("Right", new Vector3(1f, 0f, 0f));
            Mine diagonal = Make<Mine>("Diagonal", new Vector3(1f, -1f, 0f));
            Mine far = Make<Mine>("Far", new Vector3(2f, 0f, 0f));
            Mine slightlyFar = Make<Mine>("SlightlyFar", new Vector3(0f, 1.2f, 0f));
            var all = new List<Mine> { origin, right, diagonal, far, slightlyFar };

            var found = new List<Mine>(MineChain.Neighbours(origin, all, 1f));

            CollectionAssert.AreEquivalent(new[] { right, diagonal }, found);
            Assert.IsFalse(found.Contains(origin));
        }

        [Test]
        public void RunPerks_WithNoSaveOrCatalogue_HasNoPerks()
        {
            Assert.AreEqual(0, RunPerks.Resolve(null, null, "").Count);
            Assert.AreEqual(0, RunPerks.Resolve(new SaveData(), null, "").Count);
        }

        [Test]
        public void RunPerks_SecondChance_ArmsAndDisarmsTheQueen()
        {
            RunPerks perks = Make<RunPerks>("Perks");
            var queen = Make<Queen>("Queen");

            perks.Activate(new[] { RunPerk.SecondChance }, null, queen);
            Assert.IsTrue(queen.SecondChanceArmed);

            perks.Deactivate();
            Assert.IsFalse(queen.SecondChanceArmed);
        }
    }
}
