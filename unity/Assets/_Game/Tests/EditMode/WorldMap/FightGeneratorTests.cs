using System.Collections.Generic;
using System.Linq;
using System.Text;
using HoldTheHill.Features.WorldMap;
using NUnit.Framework;

namespace HoldTheHill.Tests.WorldMap
{
    /// <summary>The pure fight generator (DESIGN 3.3 and 9.3): budgets, rosters, champions, hazards, seeds.</summary>
    public class FightGeneratorTests
    {
        private static readonly FightTuning Tuning = new FightTuning();

        private static FightSpec Garden() => new FightSpec
        {
            RegionId = "garden",
            Roster =
            {
                new RosterLine { Enemy = "Enemy_Basic", DisplayName = "Basic", Cost = 1.0f, MinWedge = 1, Weight = 3f },
                new RosterLine { Enemy = "Enemy_MantisSpawn", DisplayName = "Mantis Spawn", Cost = 0.5f, MinWedge = 1, Weight = 2f },
                new RosterLine { Enemy = "Enemy_RollyPolly", DisplayName = "Rolly Polly", Cost = 2.5f, MinWedge = 2, Weight = 1.5f },
                new RosterLine { Enemy = "Enemy_Tick", DisplayName = "Tick", Cost = 2.5f, MinWedge = 2, Weight = 1f },
                new RosterLine { Enemy = "Enemy_WolfSpider", DisplayName = "Wolf Spider", Cost = 4.0f, MinWedge = 4, Weight = 1f },
                new RosterLine { Enemy = "Enemy_Bombardier", DisplayName = "Bombardier", Cost = 3.0f, MinWedge = 5, Weight = 1f, Guest = true },
            },
            Boss = "Enemy_StagBeetle", BossName = "Stag Beetle",
            Champion = "Enemy_RollyPolly", ChampionName = "Rolly Polly Brute",
            FirstHazard = "Hazard_WindGust", FirstHazardName = "Wind Gust",
            SecondHazard = "Hazard_BirdShadow", SecondHazardName = "Bird",
            FieldCount = 3,
        };

        private static string Print(FightPlan plan)
        {
            var text = new StringBuilder();
            text.Append(plan.TypeName).Append('|').Append(plan.HealthFactor).Append('|').Append(plan.FieldIndex).Append('|').Append(plan.Champion);
            foreach (PlannedWave wave in plan.Waves)
            {
                text.Append("\n").Append(wave.Budget).Append(':');
                foreach (PlannedGroup group in wave.Groups) text.Append(group.Enemy).Append('x').Append(group.Count).Append(',');
            }

            foreach (PlannedHazard hazard in plan.Hazards) text.Append("\n").Append(hazard.Hazard).Append('@').Append(hazard.Wave).Append('/').Append(hazard.Spot);
            return text.ToString();
        }

        // DESIGN 9.3's worked examples: the last wave's budget and the health factor.
        [TestCase(0, 5, 31f, 1.16f)]
        [TestCase(1, 1, 12f, 1.08f)]
        [TestCase(1, 6, 43f, 1.28f)]
        [TestCase(4, 6, 60f, 1.52f)]
        [TestCase(8, 6, 82f, 1.84f)]
        public void WorkedExamples_MatchTheDesign(int step, int wedge, float lastWaveBudget, float health)
        {
            FightPlan plan = FightGenerator.Build(Garden(), Tuning, step, wedge, bossHex: false, seed: 7);

            Assert.That(plan.Waves[plan.Waves.Count - 1].Budget, Is.EqualTo(lastWaveBudget).Within(0.5f));
            Assert.That(plan.HealthFactor, Is.EqualTo(health).Within(0.001f));
        }

        [Test]
        public void WavesPerWedge_AndFightTypes_AreTheFixedSix()
        {
            int[] waves = { 3, 3, 4, 4, 5, 5 };
            string[] types = { "Scouts", "Raid", "Swarm", "Storm", "Elite", "Champion" };
            for (int wedge = 1; wedge <= 6; wedge++)
            {
                FightPlan plan = FightGenerator.Build(Garden(), Tuning, 2, wedge, false, 11);
                Assert.AreEqual(waves[wedge - 1], plan.Waves.Count, $"wedge {wedge}");
                Assert.AreEqual(types[wedge - 1], plan.TypeName, $"wedge {wedge}");
                Assert.AreEqual(150, plan.StartingHoneydew);
            }
        }

        [Test]
        public void Budgets_RiseWithEveryWedge_AtEveryDistance()
        {
            for (int step = 0; step <= 12; step++)
            {
                float before = 0f;
                float healthBefore = 0f;
                for (int wedge = 1; wedge <= 6; wedge++)
                {
                    FightPlan plan = FightGenerator.Build(Garden(), Tuning, step, wedge, false, 3);
                    Assert.That(plan.TotalBudget, Is.GreaterThan(before), $"step {step}, wedge {wedge}");
                    Assert.That(plan.HealthFactor, Is.GreaterThan(healthBefore), $"step {step}, wedge {wedge} health");
                    before = plan.TotalBudget;
                    healthBefore = plan.HealthFactor;
                }
            }
        }

        [Test]
        public void Budgets_RiseWithEveryStepOfDistance_AtEveryWedge()
        {
            for (int wedge = 1; wedge <= 6; wedge++)
            {
                float before = 0f;
                float healthBefore = 0f;
                for (int step = 0; step <= 12; step++)
                {
                    FightPlan plan = FightGenerator.Build(Garden(), Tuning, step, wedge, false, 3);
                    Assert.That(plan.TotalBudget, Is.GreaterThan(before), $"wedge {wedge}, step {step}");
                    Assert.That(plan.HealthFactor, Is.GreaterThan(healthBefore), $"wedge {wedge}, step {step} health");
                    for (int w = 1; w < plan.Waves.Count; w++)
                    {
                        Assert.That(plan.Waves[w].Budget, Is.GreaterThan(plan.Waves[w - 1].Budget), "each wave is bigger than the one before");
                    }

                    before = plan.TotalBudget;
                    healthBefore = plan.HealthFactor;
                }
            }
        }

        [Test]
        public void NoWaveIsEmpty_AndNoWaveOverspends()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                for (int step = 0; step <= 10; step += 2)
                {
                    for (int wedge = 1; wedge <= 6; wedge++)
                    {
                        FightPlan plan = FightGenerator.Build(Garden(), Tuning, step, wedge, wedge == 6 && seed % 2 == 0, seed);
                        foreach (PlannedWave wave in plan.Waves)
                        {
                            Assert.That(wave.EnemyCount, Is.GreaterThan(0), $"seed {seed}, step {step}, wedge {wedge}");
                            float spent = wave.Groups.Where(g => !g.IsChampion).Sum(g => g.Count * g.Cost);
                            Assert.That(spent, Is.LessThanOrEqualTo(wave.Budget + 0.01f), $"seed {seed}, step {step}, wedge {wedge}");
                            Assert.That(wave.Description, Is.Not.Empty);
                        }
                    }
                }
            }
        }

        [Test]
        public void ARosterOfOnlyDearKinds_StillFieldsOne()
        {
            var spec = new FightSpec { RegionId = "x", Roster = { new RosterLine { Enemy = "Big", Cost = 50f } } };

            FightPlan plan = FightGenerator.Build(spec, Tuning, 0, 1, false, 1);

            Assert.That(plan.Waves.All(w => w.EnemyCount == 1));
        }

        [Test]
        public void SameSeed_SamePlan_DifferentSeed_DifferentPlan()
        {
            for (int wedge = 1; wedge <= 6; wedge++)
            {
                string a = Print(FightGenerator.Build(Garden(), Tuning, 4, wedge, false, 12345));
                string b = Print(FightGenerator.Build(Garden(), Tuning, 4, wedge, false, 12345));
                Assert.AreEqual(a, b, $"wedge {wedge}");
            }

            var prints = new HashSet<string>();
            for (int seed = 0; seed < 10; seed++) prints.Add(Print(FightGenerator.Build(Garden(), Tuning, 4, 4, false, seed)));
            Assert.That(prints.Count, Is.GreaterThan(1), "ten seeds gave ten identical fights");
        }

        [Test]
        public void SeedFor_IsStable_AndDiffersByHexAndWedge()
        {
            int seed = FightGenerator.SeedFor("handmade-v1", new HexCoord(2, 3), 4);

            Assert.AreEqual(seed, FightGenerator.SeedFor("handmade-v1", new HexCoord(2, 3), 4));
            Assert.AreNotEqual(seed, FightGenerator.SeedFor("handmade-v1", new HexCoord(2, 3), 5));
            Assert.AreNotEqual(seed, FightGenerator.SeedFor("handmade-v1", new HexCoord(3, 2), 4));
            Assert.AreNotEqual(seed, FightGenerator.SeedFor("other", new HexCoord(2, 3), 4));
            Assert.That(seed, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void WedgeSixOnABossHex_EndsWithTheBoss_AtItsOwnHealth()
        {
            FightPlan plan = FightGenerator.Build(Garden(), Tuning, 5, 6, bossHex: true, seed: 9);
            PlannedGroup last = plan.Waves[plan.Waves.Count - 1].Groups.Last();

            Assert.AreEqual("Enemy_StagBeetle", plan.Champion);
            Assert.IsTrue(plan.ChampionIsBoss);
            Assert.IsTrue(last.IsChampion);
            Assert.AreEqual("Enemy_StagBeetle", last.Enemy);
            Assert.AreEqual(1, last.Count);

            // A boss keeps its own health: the fight's factor is divided back out for the last enemy.
            Assert.That(plan.ChampionOverFightHealth * plan.HealthFactor, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(plan.EnemyNames, Does.Contain("Stag Beetle"));
        }

        [Test]
        public void WedgeSixOnAPlainHex_EndsWithTheRegionsChampion_FourTimesAsTough()
        {
            FightPlan plan = FightGenerator.Build(Garden(), Tuning, 5, 6, bossHex: false, seed: 9);
            PlannedGroup last = plan.Waves[plan.Waves.Count - 1].Groups.Last();

            Assert.AreEqual("Enemy_RollyPolly", plan.Champion);
            Assert.IsFalse(plan.ChampionIsBoss);
            Assert.IsTrue(last.IsChampion);
            Assert.AreEqual(4f, plan.ChampionOverFightHealth);
            Assert.AreEqual(1.4f, plan.ChampionScale);
        }

        [Test]
        public void FarScaling_RaisesEnemiesAndBossesAlike()
        {
            var far = new FightTuning { FarHealthPerStep = 0.1f, FarFromStep = 0 };
            FightPlan plan = FightGenerator.Build(Garden(), far, 5, 6, bossHex: true, seed: 9);

            // (1 + 0.08 x 5 + 0.04 x 5) x (1 + 0.1 x 5) = 1.6 x 1.5.
            Assert.That(plan.HealthFactor, Is.EqualTo(2.4f).Within(0.0001f));
            Assert.That(plan.ChampionOverFightHealth * plan.HealthFactor, Is.EqualTo(1.5f).Within(0.0001f),
                "the boss gets the far factor, not the fight's step and wedge growth");

            FightPlan brute = FightGenerator.Build(Garden(), far, 5, 6, bossHex: false, seed: 9);
            Assert.AreEqual(4f, brute.ChampionOverFightHealth, "a brute stays four times the (already far-scaled) fight");
        }

        [Test]
        public void FarScaling_StartsAfterFarFromStep()
        {
            var far = new FightTuning { FarHealthPerStep = 0.1f, FarFromStep = 2 };

            Assert.AreEqual(1f, far.FarFactor(0));
            Assert.AreEqual(1f, far.FarFactor(2));
            Assert.That(far.FarFactor(4), Is.EqualTo(1.2f).Within(0.0001f));
            Assert.That(far.HealthFactor(1, 2), Is.EqualTo(Tuning.HealthFactor(1, 2)).Within(0.0001f));
        }

        // KC (12-08, owner "raise both"): late growth starts after LateFromStep and leaves near fights alone.
        [Test]
        public void LateGrowth_LeavesNearFightsAndBossesAlone_AndRaisesTheFarOnes()
        {
            var old = new FightTuning { FarHealthPerStep = 0.1f, FarFromStep = 0 };
            var late = new FightTuning { FarHealthPerStep = 0.1f, FarFromStep = 0, LateFromStep = 2, LateBudgetPerStep = 0.10f, LateHealthPerStep = 0.06f };

            for (int step = 0; step <= 2; step++)
            {
                for (int wedge = 1; wedge <= 6; wedge++)
                {
                    Assert.AreEqual(old.WaveBudget(3, wedge, step), late.WaveBudget(3, wedge, step), $"budget, step {step} wedge {wedge}");
                    Assert.AreEqual(old.HealthFactor(wedge, step), late.HealthFactor(wedge, step), $"health, step {step} wedge {wedge}");
                }
            }

            for (int step = 0; step <= 7; step++)
            {
                Assert.AreEqual(old.FarFactor(step), late.FarFactor(step), $"a boss's own health does not move, step {step}");
            }

            for (int step = 3; step <= 7; step++)
            {
                Assert.Greater(late.WaveBudget(1, 1, step), old.WaveBudget(1, 1, step), $"budget grows, step {step}");
                Assert.Greater(late.HealthFactor(1, step), old.HealthFactor(1, step), $"health grows, step {step}");
            }

            // Step 6 of the 6 x 4 board is what step 8 to 9 of the 8 x 6 board was; step 7 goes past it.
            Assert.That(late.StepBudgetFactor(6), Is.InRange(old.StepBudgetFactor(8), old.StepBudgetFactor(9)));
            Assert.That(late.StepBudgetFactor(7), Is.EqualTo(2.55f).Within(0.001f));
            Assert.That(late.HealthFactor(1, 6), Is.EqualTo(2.752f).Within(0.001f));
            Assert.That(late.HealthFactor(1, 7), Is.EqualTo(3.162f).Within(0.001f));
        }

        [Test]
        public void LateGrowth_IsOffInCode_AndTheMoonsCopyHasNone()
        {
            var plain = new FightTuning();
            Assert.AreEqual(0f, plain.LateBudgetPerStep);
            Assert.AreEqual(0f, plain.LateHealthPerStep);
            Assert.That(plain.StepBudgetFactor(7), Is.EqualTo(2.05f).Within(0.0001f));

            var late = new FightTuning { FarHealthPerStep = 0.1f, LateBudgetPerStep = 0.10f, LateHealthPerStep = 0.06f, MoonMinStep = 6 };
            FightTuning moon = late.WithoutLateGrowth();
            Assert.AreEqual(0f, moon.LateBudgetPerStep);
            Assert.AreEqual(0f, moon.LateHealthPerStep);
            Assert.AreEqual(0.10f, late.LateBudgetPerStep, "the campaign's own numbers are not changed by the copy");
            Assert.AreEqual(late.MoonMinStep, moon.MoonMinStep);
            Assert.That(moon.StepBudgetFactor(6), Is.EqualTo(1.9f).Within(0.0001f));
            Assert.That(moon.HealthFactor(1, 6), Is.EqualTo(1.48f * 1.6f).Within(0.0001f));
        }

        [Test]
        public void EarlierWedges_HaveNoChampion_UnlessTheRegionNamesAMidBoss()
        {
            for (int wedge = 1; wedge <= 5; wedge++)
            {
                Assert.IsNull(FightGenerator.Build(Garden(), Tuning, 3, wedge, true, 2).Champion, $"wedge {wedge}");
            }

            FightSpec moon = Garden();
            moon.MidChampion = "Enemy_QueenMantis";
            moon.MidChampionName = "Queen Mantis";
            moon.MidChampionWedge = 3;
            FightPlan third = FightGenerator.Build(moon, Tuning, 6, 3, true, 2);
            Assert.AreEqual("Enemy_QueenMantis", third.Champion);
            Assert.IsTrue(third.ChampionIsBoss);
            Assert.IsNull(FightGenerator.Build(moon, Tuning, 6, 2, true, 2).Champion);
        }

        [Test]
        public void Hazards_NoneInWedgeOne_OneFromWedgeTwo_BothFromWedgeFour()
        {
            int[] expected = { 0, 1, 1, 2, 2, 2 };
            for (int wedge = 1; wedge <= 6; wedge++)
            {
                FightPlan plan = FightGenerator.Build(Garden(), Tuning, 1, wedge, false, 5);
                Assert.AreEqual(expected[wedge - 1], plan.Hazards.Count, $"wedge {wedge}");
                if (plan.Hazards.Count > 0) Assert.AreEqual("Hazard_WindGust", plan.Hazards[0].Hazard);
                if (plan.Hazards.Count > 1)
                {
                    Assert.AreEqual("Hazard_BirdShadow", plan.Hazards[1].Hazard);
                    Assert.AreNotEqual(plan.Hazards[0].Spot, plan.Hazards[1].Spot, "two hazards, two spots");
                }

                foreach (PlannedHazard hazard in plan.Hazards)
                {
                    Assert.That(hazard.Wave, Is.InRange(1, plan.Waves.Count));
                }
            }
        }

        [Test]
        public void IntroductionOrder_AnEnemyNeverShowsBeforeItsWedge()
        {
            FightSpec spec = Garden();
            Dictionary<string, RosterLine> lines = spec.Roster.ToDictionary(l => l.Enemy);
            for (int seed = 0; seed < 30; seed++)
            {
                for (int wedge = 1; wedge <= 5; wedge++)
                {
                    FightPlan plan = FightGenerator.Build(spec, Tuning, 2, wedge, false, seed);
                    foreach (PlannedGroup group in plan.Waves.SelectMany(w => w.Groups))
                    {
                        Assert.That(lines[group.Enemy].MinWedge, Is.LessThanOrEqualTo(wedge), $"{group.Enemy} in wedge {wedge}, seed {seed}");
                    }
                }
            }
        }

        [Test]
        public void WedgeOne_FieldsOnlyTheTwoCommonestKinds()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                FightPlan plan = FightGenerator.Build(Garden(), Tuning, 0, 1, false, seed);
                foreach (PlannedGroup group in plan.Waves.SelectMany(w => w.Groups))
                {
                    Assert.That(group.Enemy, Is.EqualTo("Enemy_Basic").Or.EqualTo("Enemy_MantisSpawn"), $"seed {seed}");
                }
            }
        }

        [Test]
        public void TheGuest_ShowsOnlyInTheEliteFightsLastWave()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                for (int wedge = 1; wedge <= 6; wedge++)
                {
                    FightPlan plan = FightGenerator.Build(Garden(), Tuning, 3, wedge, false, seed);
                    for (int w = 0; w < plan.Waves.Count; w++)
                    {
                        bool hasGuest = plan.Waves[w].Groups.Any(g => g.Enemy == "Enemy_Bombardier");
                        bool allowed = wedge == 5 && w == plan.Waves.Count - 1;
                        if (!allowed) Assert.IsFalse(hasGuest, $"guest in wedge {wedge}, wave {w + 1}, seed {seed}");
                        else Assert.IsTrue(hasGuest, $"the Elite fight's last wave has its guest (seed {seed})");
                    }
                }
            }
        }

        [Test]
        public void SwarmIsMostlyCheap_EliteIsHalfHeavy()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                FightPlan swarm = FightGenerator.Build(Garden(), Tuning, 3, 3, false, seed);
                foreach (PlannedWave wave in swarm.Waves)
                {
                    float cheap = wave.Groups.Where(g => g.Cost <= Tuning.SwarmCheapCost).Sum(g => g.Count * g.Cost);
                    Assert.That(cheap, Is.GreaterThanOrEqualTo(wave.Budget * Tuning.SwarmCheapShare - 1.01f), $"swarm, seed {seed}");
                }

                FightPlan elite = FightGenerator.Build(Garden(), Tuning, 3, 5, false, seed);
                foreach (PlannedWave wave in elite.Waves)
                {
                    float heavy = wave.Groups.Where(g => g.Cost >= Tuning.EliteHeavyCost).Sum(g => g.Count * g.Cost);
                    Assert.That(heavy, Is.GreaterThanOrEqualTo(wave.Budget * Tuning.EliteHeavyShare - 2.51f), $"elite, seed {seed}");
                }
            }
        }

        [Test]
        public void DifficultyWedge_PlaysAnEasierFightInALaterSlot()
        {
            // The start hex's fights 5 and 6 play at the difficulty of wedges 1 and 2.
            FightPlan fifth = FightGenerator.Build(Garden(), Tuning, 0, 5, false, 4, difficultyWedge: 1);

            Assert.AreEqual(5, fifth.Wedge);
            Assert.AreEqual(1, fifth.DifficultyWedge);
            Assert.AreEqual("Scouts", fifth.TypeName);
            Assert.AreEqual(3, fifth.Waves.Count);
            Assert.IsEmpty(fifth.Hazards);
            Assert.IsNull(fifth.Champion);
        }

        [Test]
        public void Siege_HasNoWavesChampionOrHazards_AndCarriesStepAndSeed()
        {
            FightPlan plan = FightGenerator.BuildSiege(Garden(), Tuning, 4, 21);

            Assert.IsTrue(plan.IsSiege);
            Assert.AreEqual(FightTuning.SiegeFight, plan.Wedge);
            Assert.AreEqual(4, plan.Step);
            Assert.AreEqual(21, plan.Seed);
            Assert.IsEmpty(plan.Waves);
            Assert.IsEmpty(plan.Hazards);
            Assert.IsNull(plan.Champion);
            Assert.AreEqual(Tuning.StartingHoneydew, plan.StartingHoneydew);
        }

        [Test]
        // Rule changed 2026-12-08 (owner, five kingdoms): the Moon opens at 3 threads and each thread past the
        // third takes 15% off (it was 6 of 16 and 5% each, to half at most). Since 2026-12-09 the board has only
        // three threads, so the weakening never counts in play; the rule itself is unchanged.
        public void MoonQueen_LosesFifteenPercentPerThreadBeyondThree_ToHalfAtMost()
        {
            Assert.AreEqual(3, Tuning.ThreadsToReachMoon);
            Assert.That(Tuning.MoonQueenHealthShare(0), Is.EqualTo(1f));
            Assert.That(Tuning.MoonQueenHealthShare(3), Is.EqualTo(1f));
            Assert.That(Tuning.MoonQueenHealthShare(4), Is.EqualTo(0.85f).Within(0.0001f));
            Assert.That(Tuning.MoonQueenHealthShare(5), Is.EqualTo(0.7f).Within(0.0001f));
            Assert.That(Tuning.MoonQueenHealthShare(40), Is.EqualTo(0.5f).Within(0.0001f));

            FightPlan plan = FightGenerator.Build(Garden(), Tuning, 7, 6, bossHex: true, seed: 1);
            float before = plan.ChampionOverFightHealth;
            FightGenerator.WeakenMoonQueen(plan, Tuning, 5);
            Assert.That(plan.ChampionOverFightHealth, Is.EqualTo(before * 0.7f).Within(0.0001f));
        }
    }
}
