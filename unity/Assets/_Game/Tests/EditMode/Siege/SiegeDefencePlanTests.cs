using System;
using System.Collections.Generic;
using HoldTheHill.Features.Siege;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.Siege
{
    /// <summary>The defence a besieged hill gets: where its towers stand and what the budget buys.</summary>
    public class SiegeDefencePlanTests
    {
        private static readonly RectInt Area = new RectInt(-10, -5, 20, 10);

        // An S-shaped road from the left edge to the right, like the battlefields'.
        private static readonly Vector3[] Road =
        {
            new Vector3(-9.5f, 2.5f), new Vector3(-3.5f, 2.5f), new Vector3(-3.5f, -2.5f),
            new Vector3(3.5f, -2.5f), new Vector3(3.5f, 1.5f), new Vector3(8.5f, 1.5f),
        };

        private static List<SiegeDefencePlan.TowerSpec> Towers() => new List<SiegeDefencePlan.TowerSpec>
        {
            Spec("Ant", 75, 1.5f, 45, 70),
            Spec("BulletAnt", 100, 3f, 60, 90),
            Spec("CarpenterAnt", 250, 2.5f, 150, 225),
            Spec("CrazyAnt", 125, 1.5f, 75, 110),
            Spec("FireAnt", 200, 2f, 120, 180),
            Spec("MatabeleAnt", 275, 2f, 165, 250),
            Spec("SapAnt", 225, 2f, 135, 200),
            Spec("TrapJawAnt", 150, 1.5f, 90, 135),
        };

        private static SiegeDefencePlan.TowerSpec Spec(string id, int cost, float range, params int[] upgrades) =>
            new SiegeDefencePlan.TowerSpec { Id = id, Cost = cost, Range = range, UpgradeCosts = upgrades };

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

        private static List<SiegeDefencePlan.Placement> Plan(int seed, int budget) =>
            SiegeDefencePlan.Build(seed, Road, Area, OffRoad, Towers(), budget);

        [Test]
        public void SameSeed_SamePlan()
        {
            List<SiegeDefencePlan.Placement> a = Plan(42, 900);
            List<SiegeDefencePlan.Placement> b = Plan(42, 900);

            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Tower, b[i].Tower);
                Assert.AreEqual(a[i].Cell, b[i].Cell);
                Assert.AreEqual(a[i].Level, b[i].Level);
            }
        }

        [Test]
        public void FirstSiege_BuysTheOpeningOfThePattern_WithinBudget()
        {
            List<SiegeDefencePlan.TowerSpec> towers = Towers();
            List<SiegeDefencePlan.Placement> plan = Plan(7, 600);

            Assert.IsNotEmpty(plan);
            Assert.AreEqual("BulletAnt", towers[plan[0].Tower].Id, "the pattern opens with a Bullet Ant");
            Assert.LessOrEqual(SiegeDefencePlan.CostOf(plan, towers), 600);
            int towerCost = 0;
            foreach (SiegeDefencePlan.Placement p in plan)
            {
                towerCost += towers[p.Tower].Cost;
            }

            Assert.LessOrEqual(towerCost, 450, "three quarters of the budget is for towers");
        }

        [Test]
        public void EveryTower_StandsOffTheRoad_InTheArea_NearTheRoad_AndApart()
        {
            List<SiegeDefencePlan.Placement> plan = Plan(3, 1800);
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
        public void BiggerBudget_NeverCostsLess_AndNeverGoesOver()
        {
            List<SiegeDefencePlan.TowerSpec> towers = Towers();
            int last = 0;
            foreach (int budget in new[] { 600, 900, 1350, 2100 })
            {
                int cost = SiegeDefencePlan.CostOf(Plan(11, budget), towers);
                Assert.LessOrEqual(cost, budget);
                Assert.GreaterOrEqual(cost, last, $"budget {budget}");
                last = cost;
            }
        }

        [Test]
        public void WhatIsLeftBuysUpgrades_NearestTheHillFirst()
        {
            List<SiegeDefencePlan.Placement> plan = Plan(5, 600);

            int nearest = 0;
            int upgraded = 0;
            for (int i = 0; i < plan.Count; i++)
            {
                if (plan[i].DistanceToHill < plan[nearest].DistanceToHill)
                {
                    nearest = i;
                }

                upgraded += plan[i].Level - 1;
            }

            Assert.Greater(upgraded, 0, "150 Honeydew of upgrades buys at least one level");
            Assert.Greater(plan[nearest].Level, 1, "the tower nearest the hill is upgraded first");
        }

        [Test]
        public void NoRoadNoBudgetOrNoFreeCell_GivesAnEmptyPlan()
        {
            Assert.IsEmpty(SiegeDefencePlan.Build(1, null, Area, OffRoad, Towers(), 600));
            Assert.IsEmpty(SiegeDefencePlan.Build(1, Road, Area, OffRoad, Towers(), 0));
            Assert.IsEmpty(SiegeDefencePlan.Build(1, Road, Area, _ => false, Towers(), 600));
            Assert.IsEmpty(SiegeDefencePlan.Build(1, Road, Area, OffRoad, new List<SiegeDefencePlan.TowerSpec>(), 600));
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
