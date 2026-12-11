using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoldTheHill.Features.Siege
{
    /// <summary>
    /// Where the spellbound kingdom's towers stand in a siege (DESIGN 5.4). A fixed rule, not a
    /// hand-made layout: the same seed, road and counts always give the same defence.
    /// <list type="number">
    /// <item>A cell is a candidate when it is free and its middle is within <see cref="MaxRoadDistance"/> of the road.</item>
    /// <item>A tower's score on a cell is the length of road inside its range from there, a quarter more in the road's last third.</item>
    /// <item>The given number of towers is placed in the pattern's order (roster indexes: the rival defends with
    /// its own roster), each tower on its best free cell at
    /// least <see cref="MinSpacing"/> cells from every other.</item>
    /// <item>The given number of upgrade levels goes on them, nearest the hill first, one level a round.</item>
    /// </list>
    /// The defence is counted in towers and levels, not Honeydew: shop prices never change what a hill
    /// gets (SG, 12-08; BAL2's cheaper towers had bought every hill one more defender).
    /// Plain C# (vectors only), so EditMode tests cover it.
    /// </summary>
    public static class SiegeDefencePlan
    {
        /// <summary>A tower the defenders can buy.</summary>
        public struct TowerSpec
        {
            /// <summary>The tower's shop data name ("Ant", "BulletAnt", ...).</summary>
            public string Id;
            /// <summary>The shop price. Read by <see cref="CostOf"/> only: the plan never spends it.</summary>
            public int Cost;
            public float Range;
            /// <summary>What each further level costs, in order; its length is how many levels the tower can gain. Empty for a tower with no upgrades.</summary>
            public int[] UpgradeCosts;
            /// <summary>The Matabele Ant: only worth placing with two or more towers in its range.</summary>
            public bool NeedsNeighbours;
        }

        /// <summary>One tower of the plan.</summary>
        public struct Placement
        {
            /// <summary>Index into the tower specs given to <see cref="Build"/>.</summary>
            public int Tower;
            public Vector2Int Cell;
            /// <summary>1 for a new tower; higher when the plan upgraded it.</summary>
            public int Level;
            /// <summary>Distance from the cell's middle to the hill.</summary>
            public float DistanceToHill;
        }

        /// <summary>
        /// The order towers are placed in, as indexes into the defending kingdom's roster (the tower specs
        /// given to <see cref="Build"/>, in number-key order); it repeats until the count is reached. A roster
        /// opens with its starter (0) and its anti-air tower (1): the defence opens with the anti-air tower,
        /// then the starter, then the rest of the roster with the starter once more between. An index the
        /// roster does not have is skipped, so a roster of four and the Moon's list of eight both work.
        /// </summary>
        public static readonly int[] Pattern = { 1, 0, 2, 3, 0, 4, 5, 6, 7 };

        public const float MaxRoadDistance = 1.6f;
        public const int MinSpacing = 2;
        public const float RoadSampleStep = 0.25f;
        public const float LastThirdBonus = 1.25f;

        /// <summary>
        /// Builds the defence for a road. <paramref name="free"/> says whether a cell can take a tower
        /// (on the map, off the road, clear of the two hills). Cells are one unit square, cell (x, y)
        /// covering x..x+1 by y..y+1, like the placer's. <paramref name="defenders"/> towers are placed
        /// (fewer when the road runs out of cells) and <paramref name="startLevels"/> upgrade levels put on them.
        /// </summary>
        public static List<Placement> Build(int seed, IReadOnlyList<Vector3> waypoints, RectInt buildArea,
            Func<Vector2Int, bool> free, IReadOnlyList<TowerSpec> towers, int defenders, int startLevels)
        {
            var plan = new List<Placement>();
            if (waypoints == null || waypoints.Count < 2 || towers == null || towers.Count == 0 || defenders <= 0)
            {
                return plan;
            }

            List<Vector2> samples = SampleRoad(waypoints, RoadSampleStep);
            Vector2 hill = waypoints[waypoints.Count - 1];
            int lastThirdFrom = samples.Count * 2 / 3;

            // Candidate cells, each with the road sample nearest to it.
            var cells = new List<Vector2Int>();
            var nearestSample = new List<int>();
            for (int y = buildArea.yMin; y < buildArea.yMax; y++)
            {
                for (int x = buildArea.xMin; x < buildArea.xMax; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (free != null && !free(cell))
                    {
                        continue;
                    }

                    Vector2 centre = Centre(cell);
                    int nearest = Nearest(samples, centre, out float distance);
                    if (distance <= MaxRoadDistance)
                    {
                        cells.Add(cell);
                        nearestSample.Add(nearest);
                    }
                }
            }

            if (cells.Count == 0)
            {
                return plan;
            }

            var random = new System.Random(seed);
            // A small fixed nudge per cell, so two equal cells are split the same way for the same seed
            // and two tiles with the same road do not always get the same picture.
            var nudge = new float[cells.Count];
            for (int i = 0; i < nudge.Length; i++)
            {
                nudge[i] = 1f + (float)random.NextDouble() * 0.04f;
            }

            bool boughtThisPass = true;
            while (boughtThisPass && plan.Count < defenders)
            {
                boughtThisPass = false;
                foreach (int spec in Pattern)
                {
                    if (spec >= towers.Count || string.IsNullOrEmpty(towers[spec].Id) || plan.Count >= defenders)
                    {
                        continue;
                    }

                    int best = BestCell(cells, nearestSample, nudge, samples, lastThirdFrom, plan, towers, spec);
                    if (best < 0)
                    {
                        continue;
                    }

                    plan.Add(new Placement
                    {
                        Tower = spec,
                        Cell = cells[best],
                        Level = 1,
                        DistanceToHill = Vector2.Distance(Centre(cells[best]), hill),
                    });
                    boughtThisPass = true;
                }
            }

            // The start levels, nearest the hill first, one level a round.
            int left = startLevels;
            bool upgraded = true;
            while (upgraded && left > 0)
            {
                upgraded = false;
                foreach (int index in NearestHillFirst(plan))
                {
                    Placement p = plan[index];
                    int[] costs = towers[p.Tower].UpgradeCosts;
                    if (left <= 0 || costs == null || p.Level - 1 >= costs.Length)
                    {
                        continue;
                    }

                    left--;
                    p.Level++;
                    plan[index] = p;
                    upgraded = true;
                }
            }

            return plan;
        }

        /// <summary>
        /// "The defenders dig in": the index of the tower to upgrade next, the one nearest the hill
        /// that still has a level to gain, or -1 when every tower is at its last level.
        /// </summary>
        public static int NextToDigIn(IReadOnlyList<float> distanceToHill, IReadOnlyList<int> level, IReadOnlyList<int> maxLevel)
        {
            int best = -1;
            if (distanceToHill == null || level == null || maxLevel == null)
            {
                return best;
            }

            int count = Math.Min(distanceToHill.Count, Math.Min(level.Count, maxLevel.Count));
            for (int i = 0; i < count; i++)
            {
                if (level[i] < maxLevel[i] && (best < 0 || distanceToHill[i] < distanceToHill[best]))
                {
                    best = i;
                }
            }

            return best;
        }

        /// <summary>What the plan cost at shop prices: towers plus the upgrades it bought.</summary>
        public static int CostOf(IReadOnlyList<Placement> plan, IReadOnlyList<TowerSpec> towers)
        {
            int cost = 0;
            if (plan == null || towers == null)
            {
                return cost;
            }

            foreach (Placement p in plan)
            {
                cost += towers[p.Tower].Cost;
                int[] upgrades = towers[p.Tower].UpgradeCosts;
                for (int level = 1; level < p.Level && upgrades != null && level - 1 < upgrades.Length; level++)
                {
                    cost += upgrades[level - 1];
                }
            }

            return cost;
        }

        /// <summary>Points along the road every <paramref name="step"/> units, both ends included.</summary>
        public static List<Vector2> SampleRoad(IReadOnlyList<Vector3> waypoints, float step)
        {
            var samples = new List<Vector2>();
            if (waypoints == null || waypoints.Count == 0)
            {
                return samples;
            }

            step = Mathf.Max(0.05f, step);
            samples.Add(waypoints[0]);
            float carry = 0f;
            for (int i = 1; i < waypoints.Count; i++)
            {
                Vector2 from = waypoints[i - 1];
                Vector2 to = waypoints[i];
                float length = Vector2.Distance(from, to);
                float at = step - carry;
                while (at <= length)
                {
                    samples.Add(Vector2.Lerp(from, to, at / length));
                    at += step;
                }

                carry = length - (at - step);
            }

            Vector2 end = waypoints[waypoints.Count - 1];
            if (Vector2.Distance(samples[samples.Count - 1], end) > 0.001f)
            {
                samples.Add(end);
            }

            return samples;
        }

        /// <summary>The middle of a one-unit cell.</summary>
        public static Vector2 Centre(Vector2Int cell) => new Vector2(cell.x + 0.5f, cell.y + 0.5f);

        private static int BestCell(List<Vector2Int> cells, List<int> nearestSample, float[] nudge, List<Vector2> samples,
            int lastThirdFrom, List<Placement> placed, IReadOnlyList<TowerSpec> towers, int spec)
        {
            float range = towers[spec].Range;
            int best = -1;
            float bestScore = 0f;
            for (int i = 0; i < cells.Count; i++)
            {
                if (!FarEnough(cells[i], placed))
                {
                    continue;
                }

                Vector2 centre = Centre(cells[i]);
                if (towers[spec].NeedsNeighbours && NeighboursWithin(centre, range, placed) < 2)
                {
                    continue;
                }

                int inRange = 0;
                float squared = range * range;
                for (int s = 0; s < samples.Count; s++)
                {
                    if ((samples[s] - centre).sqrMagnitude <= squared)
                    {
                        inRange++;
                    }
                }

                float score = inRange * RoadSampleStep * nudge[i];
                if (nearestSample[i] >= lastThirdFrom)
                {
                    score *= LastThirdBonus;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            return best;
        }

        private static bool FarEnough(Vector2Int cell, List<Placement> placed)
        {
            foreach (Placement p in placed)
            {
                if (Math.Max(Math.Abs(p.Cell.x - cell.x), Math.Abs(p.Cell.y - cell.y)) < MinSpacing)
                {
                    return false;
                }
            }

            return true;
        }

        private static int NeighboursWithin(Vector2 centre, float range, List<Placement> placed)
        {
            int count = 0;
            foreach (Placement p in placed)
            {
                if (Vector2.Distance(Centre(p.Cell), centre) <= range)
                {
                    count++;
                }
            }

            return count;
        }

        private static List<int> NearestHillFirst(List<Placement> plan)
        {
            var order = new List<int>();
            for (int i = 0; i < plan.Count; i++)
            {
                order.Add(i);
            }

            // Ties keep the buying order, so the result does not depend on the sort's own tie rule.
            order.Sort((a, b) =>
            {
                int byDistance = plan[a].DistanceToHill.CompareTo(plan[b].DistanceToHill);
                return byDistance != 0 ? byDistance : a.CompareTo(b);
            });
            return order;
        }

        private static int Nearest(List<Vector2> samples, Vector2 point, out float distance)
        {
            int nearest = 0;
            float best = float.MaxValue;
            for (int i = 0; i < samples.Count; i++)
            {
                float d = (samples[i] - point).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    nearest = i;
                }
            }

            distance = Mathf.Sqrt(best);
            return nearest;
        }
    }
}
