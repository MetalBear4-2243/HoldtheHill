using System;
using System.Collections.Generic;
using HoldTheHill.Features.Siege;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.Siege
{
    /// <summary>The defence a besieged hill gets: where its towers stand, how many, and their start levels.</summary>
    public class SiegeDefencePlanTests
    {
        private static readonly RectInt Area = new RectInt(-10, -5, 20, 10);

        // An S-shaped road from the left edge to the right, like the battlefields'.
        private static readonly Vector3[] Road =
        {
            new Vector3(-9.5f, 2.5f), new Vector3(-3.5f, 2.5f), new Vector3(-3.5f, -2.5f),
            new Vector3(3.5f, -2.5f), new Vector3(3.5f, 1.5f), new Vector3(8.5f, 1.5f),
        };

        // Shop prices before BAL2; `priceFactor` scales every build and upgrade price.
        private static List<SiegeDefencePlan.TowerSpec> Towers(float priceFactor = 1f) => new List<SiegeDefencePlan.TowerSpec>
        {
            // In number-key order, like the level's list: the pattern is indexes into it.
            Spec(priceFactor, "Ant", 75, 1.5f, 45, 70),
            Spec(priceFactor, "BulletAnt", 100, 3f, 60, 90),
            Spec(priceFactor, "CrazyAnt", 125, 1.5f, 75, 110),
            Spec(priceFactor, "FireAnt", 200, 2f, 120, 180),
            Spec(priceFactor, "SapAnt", 225, 2f, 135, 200),
            Spec(priceFactor, "CarpenterAnt", 250, 2.5f, 150, 225),
            Spec(priceFactor, "TrapJawAnt", 150, 1.5f, 90, 135),
            Spec(priceFactor, "MatabeleAnt", 275, 2f, 165, 250),
        };

        private static SiegeDefencePlan.TowerSpec Spec(float priceFactor, string id, int cost, float range, params int[] upgrades)
        {
            var scaled = new int[upgrades.Length];
            for (int i = 0; i < upgrades.Length; i++)
            {
                scaled[i] = Mathf.Max(1, Mathf.RoundToInt(upgrades[i] * priceFactor));
            }

            return new SiegeDefencePlan.TowerSpec
            {
                Id = id, Cost = Mathf.Max(1, Mathf.RoundToInt(cost * priceFactor)), Range = range, UpgradeCosts = scaled,
            };
        }

        private static bool OffRoad(Vector2Int cell)
        {
            Vector2 centre = SiegeDefencePlan.Centre(cell);
            foreach (Vector2 sample in SiegeDefencePlan.SampleRoad(Road, 0.25f))
            {
                if (Mathf.Abs(sample.x - centre.x) < 0.5f && Mathf.Abs(sample.y - centre.y) < 0.5f)
                {
                    return false;
                }
            }

            return true;
        }

        private static List<SiegeDefencePlan.Placement> Plan(int seed, int defenders, int startLevels, float priceFactor = 1f) =>
            SiegeDefencePlan.Build(seed, Road, Area, OffRoad, Towers(priceFactor), defenders, startLevels);

        private static int LevelsOf(List<SiegeDefencePlan.Placement> plan)
        {
            int levels = 0;
            foreach (SiegeDefencePlan.Placement p in plan)
            {
                levels += p.Level - 1;
            }

            return levels;
        }

        [Test]
        public void SameSeed_SamePlan()
        {
            List<SiegeDefencePlan.Placement> a = Plan(42, 6, 4);
            List<SiegeDefencePlan.Placement> b = Plan(42, 6, 4);

            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Tower, b[i].Tower);
                Assert.AreEqual(a[i].Cell, b[i].Cell);
                Assert.AreEqual(a[i].Level, b[i].Level);
            }
        }

        [Test]
        public void FirstSiege_PlacesTheOpeningOfThePattern_AndItsStartLevels()
        {
            List<SiegeDefencePlan.TowerSpec> towers = Towers();
            List<SiegeDefencePlan.Placement> plan = Plan(7, 3, 2);

            Assert.AreEqual(3, plan.Count);
            Assert.AreEqual(1, plan[0].Tower, "the pattern opens with the roster's second tower, its anti-air one");
            Assert.AreEqual("BulletAnt", towers[plan[0].Tower].Id);
            Assert.AreEqual(0, plan[1].Tower, "then the starter");
            Assert.AreEqual(2, plan[2].Tower);
            Assert.AreEqual(2, LevelsOf(plan));
        }

        [Test]
        public void ARosterOfFour_DefendsWithItsOwnFour_InPatternOrder()
        {
            // A rival kingdom's roster in key order: starter, anti-air, third, fourth.
            var roster = new List<SiegeDefencePlan.TowerSpec>
            {
                Spec(1f, "EmberGuard", 85, 1.5f, 50, 80),
                Spec(1f, "FlareStinger", 120, 2.8f, 70, 100),
                Spec(1f, "FireAnt", 150, 2f, 90, 135),
                Spec(1f, "MagmaMajor", 185, 2.6f, 115, 170),
            };
            List<SiegeDefencePlan.Placement> plan = SiegeDefencePlan.Build(7, Road, Area, OffRoad, roster, 7, 0);

            Assert.AreEqual(7, plan.Count);
            var order = new List<int>();
            foreach (SiegeDefencePlan.Placement p in plan)
            {
                order.Add(p.Tower);
            }

            // 1, 0, 2, 3, 0 and round again; the indexes a roster of four does not have are skipped.
            CollectionAssert.AreEqual(new[] { 1, 0, 2, 3, 0, 1, 0 }, order);
        }

        [Test]
        public void ThePattern_UsesEveryTowerOfARosterOfSix_AndOfTheMoonsEight()
        {
            foreach (int count in new[] { 4, 6, 8 })
            {
                for (int index = 0; index < count; index++)
                {
                    CollectionAssert.Contains(SiegeDefencePlan.Pattern, index, $"a roster of {count}: tower {index} is never placed");
                }
            }

            Assert.AreEqual(1, SiegeDefencePlan.Pattern[0], "The anti-air tower first.");
            Assert.AreEqual(0, SiegeDefencePlan.Pattern[1]);
        }

        [Test]
        public void ARosterSlotWithNoTower_IsSkipped()
        {
            var roster = new List<SiegeDefencePlan.TowerSpec>
            {
                Spec(1f, "A", 75, 1.5f, 45, 70),
                new SiegeDefencePlan.TowerSpec { Id = string.Empty, Cost = int.MaxValue },
                Spec(1f, "C", 150, 2f, 90, 135),
            };
            List<SiegeDefencePlan.Placement> plan = SiegeDefencePlan.Build(7, Road, Area, OffRoad, roster, 4, 0);

            Assert.AreEqual(4, plan.Count);
            foreach (SiegeDefencePlan.Placement p in plan)
            {
                Assert.AreNotEqual(1, p.Tower);
            }
        }

        [Test]
        public void EveryTower_StandsOffTheRoad_InTheArea_NearTheRoad_AndApart()
        {
            List<SiegeDefencePlan.Placement> plan = Plan(3, 9, 6);
            List<Vector2> samples = SiegeDefencePlan.SampleRoad(Road, 0.25f);

            Assert.GreaterOrEqual(plan.Count, 6);
            for (int i = 0; i < plan.Count; i++)
            {
                Vector2Int cell = plan[i].Cell;
                Assert.IsTrue(Area.Contains(cell), $"{cell} is on the map");
                Assert.IsTrue(OffRoad(cell), $"{cell} is off the road");

                float nearest = float.MaxValue;
                foreach (Vector2 sample in samples)
                {
                    nearest = Mathf.Min(nearest, Vector2.Distance(sample, SiegeDefencePlan.Centre(cell)));
                }

                Assert.LessOrEqual(nearest, SiegeDefencePlan.MaxRoadDistance + 0.001f, $"{cell} can reach the road");

                for (int j = 0; j < i; j++)
                {
                    Vector2Int other = plan[j].Cell;
                    int apart = Mathf.Max(Mathf.Abs(cell.x - other.x), Mathf.Abs(cell.y - other.y));
                    Assert.GreaterOrEqual(apart, SiegeDefencePlan.MinSpacing, $"{cell} and {other} are apart");
                }
            }
        }

        [Test]
        public void MoreDefenders_GivesThatManyTowers_AndKeepsTheFirstOnes()
        {
            List<SiegeDefencePlan.Placement> last = new List<SiegeDefencePlan.Placement>();
            for (int defenders = 1; defenders <= 6; defenders++)
            {
                List<SiegeDefencePlan.Placement> plan = Plan(11, defenders, 0);
                Assert.AreEqual(defenders, plan.Count, $"{defenders} defenders");
                for (int i = 0; i < last.Count; i++)
                {
                    Assert.AreEqual(last[i].Tower, plan[i].Tower, $"tower {i} with {defenders} defenders");
                    Assert.AreEqual(last[i].Cell, plan[i].Cell, $"cell {i} with {defenders} defenders");
                }

                last = plan;
            }
        }

        [Test]
        public void StartLevels_GoNearestTheHillFirst()
        {
            List<SiegeDefencePlan.Placement> plan = Plan(5, 3, 1);

            int nearest = 0;
            for (int i = 0; i < plan.Count; i++)
            {
                if (plan[i].DistanceToHill < plan[nearest].DistanceToHill)
                {
                    nearest = i;
                }
            }

            Assert.AreEqual(1, LevelsOf(plan));
            Assert.AreEqual(2, plan[nearest].Level, "the tower nearest the hill is upgraded first");
        }

        [Test]
        public void StartLevels_StopAtEveryTowersLastLevel()
        {
            // Three towers with two upgrades each can take six levels, however many are offered.
            Assert.AreEqual(6, LevelsOf(Plan(5, 3, 50)));
        }

        /// <summary>
        /// BAL2's cheaper towers bought every hill one more defender while the plan spent Honeydew at
        /// shop prices. Counted in towers and levels, the defence of each step stays put whatever the shop
        /// charges: same towers, same cells, same levels.
        /// </summary>
        [Test]
        public void EachStepsDefence_DoesNotMoveWithShopPrices([Values(0.5f, 0.75f, 1.5f, 2f)] float priceFactor)
        {
            var tuning = new SiegeTuning();
            for (int step = 0; step <= 9; step++)
            {
                List<SiegeDefencePlan.Placement> atShop = Plan(11, tuning.Defenders(step), tuning.StartLevels(step));
                List<SiegeDefencePlan.Placement> repriced = Plan(11, tuning.Defenders(step), tuning.StartLevels(step), priceFactor);

                Assert.AreEqual(tuning.Defenders(step), atShop.Count, $"step {step}: towers");
                Assert.AreEqual(tuning.StartLevels(step), LevelsOf(atShop), $"step {step}: start levels");
                Assert.AreEqual(atShop.Count, repriced.Count, $"step {step}: towers at {priceFactor}x prices");
                for (int i = 0; i < atShop.Count; i++)
                {
                    Assert.AreEqual(atShop[i].Tower, repriced[i].Tower, $"step {step}, tower {i}");
                    Assert.AreEqual(atShop[i].Cell, repriced[i].Cell, $"step {step}, cell {i}");
                    Assert.AreEqual(atShop[i].Level, repriced[i].Level, $"step {step}, level {i}");
                }
            }
        }

        /// <summary>
        /// The numbers the siege balance runs were tuned on. Rule changed 2026-12-08 (owner, five kingdoms):
        /// the 6 x 4 board ends at step 7, so the defence grows every 3 steps (it was every 4: 4 / 3 from
        /// step 4, 5 / 4 from step 8). Tables: reports\KC-five-kingdoms.md. Change them with a new table.
        /// </summary>
        [TestCase(0, 3, 2)]
        [TestCase(1, 3, 2)]
        [TestCase(2, 3, 2)]
        [TestCase(3, 4, 3)]
        [TestCase(5, 4, 3)]
        [TestCase(6, 5, 4)]
        [TestCase(7, 5, 4)]
        public void Defence_PerStep(int step, int towers, int startLevels)
        {
            var tuning = new SiegeTuning();
            Assert.AreEqual(towers, tuning.Defenders(step), "towers");
            Assert.AreEqual(startLevels, tuning.StartLevels(step), "start levels");
        }

        [Test]
        public void NoRoadNoDefendersOrNoFreeCell_GivesAnEmptyPlan()
        {
            Assert.IsEmpty(SiegeDefencePlan.Build(1, null, Area, OffRoad, Towers(), 3, 2));
            Assert.IsEmpty(SiegeDefencePlan.Build(1, Road, Area, OffRoad, Towers(), 0, 2));
            Assert.IsEmpty(SiegeDefencePlan.Build(1, Road, Area, _ => false, Towers(), 3, 2));
            Assert.IsEmpty(SiegeDefencePlan.Build(1, Road, Area, OffRoad, new List<SiegeDefencePlan.TowerSpec>(), 3, 2));
        }

        [Test]
        public void NextToDigIn_IsTheNearestTowerThatCanStillGrow()
        {
            var distance = new List<float> { 6f, 2f, 4f };
            var max = new List<int> { 3, 3, 3 };

            Assert.AreEqual(1, SiegeDefencePlan.NextToDigIn(distance, new List<int> { 1, 1, 1 }, max));
            Assert.AreEqual(2, SiegeDefencePlan.NextToDigIn(distance, new List<int> { 1, 3, 1 }, max));
            Assert.AreEqual(0, SiegeDefencePlan.NextToDigIn(distance, new List<int> { 2, 3, 3 }, max));
            Assert.AreEqual(-1, SiegeDefencePlan.NextToDigIn(distance, new List<int> { 3, 3, 3 }, max));
            Assert.AreEqual(-1, SiegeDefencePlan.NextToDigIn(null, null, null));
        }
    }
}
