using HoldTheHill.Features.WorldMap;
using NUnit.Framework;
using UnityEngine;

namespace HoldTheHill.Tests.WorldMap
{
    public class HexGridTests
    {
        [Test]
        public void Neighbours_ReturnsSixDistinctCoordsAtDistanceOne()
        {
            var centre = new HexCoord(2, -1);
            var seen = new System.Collections.Generic.HashSet<HexCoord>();

            var neighbours = HexGrid.Neighbours(centre);

            Assert.AreEqual(6, neighbours.Count);
            foreach (HexCoord n in neighbours)
            {
                Assert.AreEqual(1, HexGrid.Distance(centre, n));
                Assert.IsTrue(seen.Add(n), $"Duplicate neighbour {n.Q},{n.R}.");
            }
        }

        [Test]
        public void Distance_Examples()
        {
            Assert.AreEqual(3, HexGrid.Distance(new HexCoord(0, 0), new HexCoord(3, 0)));
            Assert.AreEqual(3, HexGrid.Distance(new HexCoord(0, 0), new HexCoord(2, -3)));
            Assert.AreEqual(0, HexGrid.Distance(new HexCoord(1, 2), new HexCoord(1, 2)));
        }

        [Test]
        public void ToWorld_Origin_IsZero()
        {
            Vector2 p = HexGrid.ToWorld(new HexCoord(0, 0), 1f);
            Assert.AreEqual(0f, p.x, 0.001f);
            Assert.AreEqual(0f, p.y, 0.001f);
        }

        [Test]
        public void ToWorld_Q1_IsSqrt3TimesSize()
        {
            Vector2 p = HexGrid.ToWorld(new HexCoord(1, 0), 1f);
            Assert.AreEqual(1.732f, p.x, 0.001f);
            Assert.AreEqual(0f, p.y, 0.001f);
        }

        [Test]
        public void FromWorld_RoundTripsEveryCoordInRadius3()
        {
            const float size = 0.5f;
            for (int q = -3; q <= 3; q++)
            {
                for (int r = -3; r <= 3; r++)
                {
                    var c = new HexCoord(q, r);
                    if (HexGrid.Distance(new HexCoord(0, 0), c) > 3) continue;
                    Assert.AreEqual(c, HexGrid.FromWorld(HexGrid.ToWorld(c, size), size));
                }
            }
        }
    }
}
